using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Adoroid.CarService.Domain.Entities;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace Adoroid.CarService.API.VehicleCatalog;

internal sealed class EmshCloudPartsCatalog(
    IHttpClientFactory clientFactory,
    IConfiguration configuration,
    IMemoryCache cache,
    ILogger<EmshCloudPartsCatalog> logger)
{
    public const string HttpClientName = "EmshCloud";
    public static readonly Uri BaseAddress = new("https://katalog.emshcloud.com/v1/");

    private const string PassengerCar = "PassengerCar";
    private const int PageSize = 20;
    private const int SearchLimit = 5;
    private const int FitmentPageLimit = 3;
    private const int FitmentPageSize = 100;
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(10);

    private readonly SemaphoreSlim requestGate = new(1);
    private long nextRequestTime;

    public async Task<ModelOptions> GetModelsAsync(Vehicle vehicle, CancellationToken ct)
    {
        var models = await GetModelsForVehicleAsync(vehicle, ct);
        return new(vehicle.Brand, vehicle.Model, vehicle.Year, vehicle.Engine, models);
    }

    public async Task<VariantOption[]> GetVariantsAsync(Vehicle vehicle, int modelId, CancellationToken ct)
    {
        var models = await GetModelsForVehicleAsync(vehicle, ct);
        if (!models.Any(model => model.ModelId == modelId) || vehicle.Year <= 0)
            return [];

        var variants = await GetReferenceAsync<ProviderVariant[]>(Query("arac-motor", ("model", Number(modelId))), ct);
        return variants.Where(item => item.CarId > 0 && item.Type == PassengerCar &&
                IncludesYear(item.ProductionFrom, item.ProductionTo, vehicle.Year))
            .DistinctBy(item => item.CarId)
            .Select(item => new VariantOption(item.CarId, item.Name, item.Fuel, item.PowerKw,
                item.EngineCode?.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [],
                item.ProductionFrom, item.ProductionTo))
            .ToArray();
    }

    public async Task<PartPage?> GetPartsAsync(Vehicle vehicle, int modelId, int carId, string? query,
        bool searchByOe, int page, CancellationToken ct)
    {
        var variants = await GetVariantsAsync(vehicle, modelId, ct);
        if (!variants.Any(item => item.CarId == carId))
            return null;

        if (!string.IsNullOrWhiteSpace(query))
            return await SearchPartsAsync(carId, query, searchByOe, ct);

        using var client = clientFactory.CreateClient(HttpClientName);
        var result = await GetAsync<ProviderPartPage>(client, Query("arac-parca", ("tip", PassengerCar),
            ("ktype", Number(carId)), ("s", Number(page)), ("limit", Number(PageSize))), ct);

        return new(AvailableParts(result.Parts).Select(part => MapPart(part, null)).ToArray(), page < result.PageCount);
    }

    private async Task<PartPage> SearchPartsAsync(int carId, string query, bool searchByOe, CancellationToken ct)
    {
        using var client = clientFactory.CreateClient(HttpClientName);
        var candidates = await GetAsync<ProviderPart[]>(client,
            Query(searchByOe ? "oem" : "ara", ("kod", query), ("limit", Number(SearchLimit + 1))),
            ct, notFoundResult: []);
        var matches = new List<PartOption>();
        var limited = candidates.Length > SearchLimit;

        foreach (var candidate in AvailableParts(candidates).DistinctBy(part => part.Id).Take(SearchLimit))
        {
            for (var page = 1; page <= FitmentPageLimit; page++)
            {
                var fitment = await GetReferenceAsync<ProviderFitmentPage>(
                    Query("arac-uyumluluk", ("id", Number(candidate.Id)), ("s", Number(page)),
                        ("limit", Number(FitmentPageSize))), ct);

                if (fitment.Vehicles?.Any(item => item.Type == PassengerCar && item.CarId == carId) == true)
                {
                    matches.Add(MapPart(candidate, searchByOe ? query : null));
                    break;
                }
                if (!fitment.HasMore)
                    break;

                limited |= page == FitmentPageLimit;
            }
        }

        return new(matches.ToArray(), false, limited);
    }

    private async Task<ModelOption[]> GetModelsForVehicleAsync(Vehicle vehicle, CancellationToken ct)
    {
        var makes = await GetReferenceAsync<ProviderMake[]>(Query("arac-marka"), ct);
        var make = makes.FirstOrDefault(item => item.Id > 0 &&
            NormalizeName(item.Name) == NormalizeName(vehicle.Brand));
        if (make is null)
            return [];

        var models = await GetReferenceAsync<ProviderModel[]>(Query("arac-model", ("marka", Number(make.Id))), ct);
        var modelName = NormalizeName(vehicle.Model);
        if (modelName.EndsWith(" SERISI", StringComparison.Ordinal) ||
            modelName.EndsWith(" SERIES", StringComparison.Ordinal))
            modelName = modelName[..modelName.LastIndexOf(' ')];
        if (modelName.Length == 0)
            return [];

        return models.Where(item => item.Id > 0 && !string.IsNullOrWhiteSpace(item.Name) &&
                IncludesYear(item.ProductionFrom, item.ProductionTo, vehicle.Year) &&
                (NormalizeName(item.Series) == modelName || NormalizeName(item.Name) == modelName ||
                 NormalizeName(item.Name).StartsWith(modelName + " ", StringComparison.Ordinal)))
            .DistinctBy(item => item.Id)
            .Select(item => new ModelOption(item.Id, item.Name!))
            .ToArray();
    }

    private async Task<T> GetReferenceAsync<T>(string path, CancellationToken ct) where T : class
    {
        var result = await cache.GetOrCreateAsync("emshcloud:" + path, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheLifetime;
            using var client = clientFactory.CreateClient(HttpClientName);
            return await GetAsync<T>(client, path, ct);
        });
        return result ?? throw new PartsCatalogUnavailableException();
    }

    private async Task<T> GetAsync<T>(HttpClient client, string path, CancellationToken ct, T? notFoundResult = null)
        where T : class
    {
        var key = configuration["EmshCloud:ApiKey"]?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new PartsCatalogUnavailableException();

        var operation = path.Split('?', 2)[0];
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-API-Key", key);

        try
        {
            await WaitForRequestSlotAsync(ct);
            using var response = await client.SendAsync(request, ct);
            if (notFoundResult is not null && response.StatusCode == HttpStatusCode.NotFound)
                return notFoundResult;

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("EmshCloud returned HTTP {Status} for {Operation}.", (int)response.StatusCode, operation);
                throw new PartsCatalogUnavailableException();
            }

            var payload = await response.Content.ReadFromJsonAsync<ProviderResponse<T>>(ct);
            return payload?.Result ?? throw new PartsCatalogUnavailableException();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException ||
            (exception is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("EmshCloud {Operation} failed ({ErrorType}).", operation, exception.GetType().Name);
            throw new PartsCatalogUnavailableException();
        }
    }

    private async Task WaitForRequestSlotAsync(CancellationToken ct)
    {
        await requestGate.WaitAsync(ct);
        try
        {
            var wait = nextRequestTime - Environment.TickCount64;
            if (wait > 0)
                await Task.Delay((int)wait, ct);

            nextRequestTime = Environment.TickCount64 + 220;
        }
        finally
        {
            requestGate.Release();
        }
    }

    private static bool IncludesYear(string? from, string? to, int year)
    {
        return (from is null || !DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var start) || start.Year <= year)
            && (to is null || !DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var end) || end.Year >= year);
    }

    private static string NormalizeName(string? value)
    {
        return string.Join(' ', (value ?? "").Replace('ı', 'i').Replace('İ', 'I')
            .Replace('(', ' ').Replace(')', ' ').Replace('-', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    }

    private static string Query(string operation, params (string Key, string Value)[] parameters)
        => QueryHelpers.AddQueryString(operation, parameters.Append((Key: "dil", Value: "tr"))
            .ToDictionary(item => item.Key, item => (string?)item.Value));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static IEnumerable<ProviderPart> AvailableParts(ProviderPart[]? parts)
        => (parts ?? []).Where(part => part.Id > 0 && !string.IsNullOrWhiteSpace(part.ArticleNumber));

    private static PartOption MapPart(ProviderPart part, string? oeNumber)
        => new(part.ArticleNumber!, part.Brand, part.Name, oeNumber is null ? [] : [oeNumber]);

    internal sealed record ModelOptions(string Brand, string Model, int Year, string? Engine, ModelOption[] Models);
    internal sealed record ModelOption(int ModelId, string ModelName);
    internal sealed record VariantOption(int CarId, string? Name, string? Fuel, int? PowerKw,
        string[] EngineCodes, string? ProductionFrom, string? ProductionTo);
    internal sealed record PartOption(string ArticleNumber, string? Brand, string? Name, string[] OeNumbers);
    internal sealed record PartPage(PartOption[] Parts, bool HasMore, bool SearchLimited = false);

    private sealed record ProviderResponse<T>([property: JsonPropertyName("sonuc")] T? Result);
    private sealed record ProviderMake(int Id, [property: JsonPropertyName("ad")] string? Name);
    private sealed record ProviderModel(int Id, [property: JsonPropertyName("ad")] string? Name,
        [property: JsonPropertyName("seri")] string? Series,
        [property: JsonPropertyName("uretim_bas")] string? ProductionFrom,
        [property: JsonPropertyName("uretim_bit")] string? ProductionTo);
    private sealed record ProviderVariant([property: JsonPropertyName("ktype")] int CarId,
        [property: JsonPropertyName("tip")] string? Type, [property: JsonPropertyName("ad")] string? Name,
        [property: JsonPropertyName("yakit")] string? Fuel, [property: JsonPropertyName("guc_kw")] int? PowerKw,
        [property: JsonPropertyName("motor_kodu")] string? EngineCode,
        [property: JsonPropertyName("uretim_bas")] string? ProductionFrom,
        [property: JsonPropertyName("uretim_bit")] string? ProductionTo);
    private sealed record ProviderPart(int Id, [property: JsonPropertyName("parca_no")] string? ArticleNumber,
        [property: JsonPropertyName("marka_adi")] string? Brand, [property: JsonPropertyName("ad")] string? Name);
    private sealed record ProviderPartPage([property: JsonPropertyName("parcalar")] ProviderPart[]? Parts,
        [property: JsonPropertyName("sayfa_sayisi")] int PageCount);
    private sealed record ProviderFitmentPage([property: JsonPropertyName("araclar")] ProviderFitment[]? Vehicles,
        [property: JsonPropertyName("sonraki_var")] bool HasMore);
    private sealed record ProviderFitment([property: JsonPropertyName("ktype")] int CarId,
        [property: JsonPropertyName("arac_tip")] string? Type);
}

internal sealed class PartsCatalogUnavailableException : Exception;
