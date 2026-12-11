using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace Adoroid.CarService.API.VehicleCatalog;

internal sealed class VeriApiVehicleCatalog(
    IHttpClientFactory clientFactory,
    IConfiguration configuration,
    IMemoryCache cache,
    ILogger<VeriApiVehicleCatalog> logger)
{
    public const string HttpClientName = "VeriApi";
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(1);
    private static readonly StringComparer NameComparer = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);
    private const int TypePageSize = 500;
    private readonly SemaphoreSlim cacheMissGate = new(1);

    public Task<CatalogOption[]?> GetBrandsAsync(int? year, CancellationToken cancellationToken) =>
        GetAsync<BrandList, CatalogOption[]>($"veriapi:brands:{year}",
            "v1/arac/markalar" + (year.HasValue ? $"?yil={year}" : ""), data => MapOptions(data.Brands), cancellationToken);

    public async Task<CatalogOption[]?> GetModelsAsync(string brand, int? year, CancellationToken cancellationToken)
    {
        var brands = await GetBrandsAsync(year, cancellationToken);
        if (brands is null)
            return null;

        var match = Array.Find(brands, item => item.Id.Equals(brand, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            return [];

        var path = $"v1/arac/modeller?marka={Uri.EscapeDataString(match.Id)}" + (year.HasValue ? $"&yil={year}" : "");
        return await GetAsync<ModelList, CatalogOption[]>($"veriapi:models:{match.Id}:{year}", path,
            data => MapOptions(data.Models), cancellationToken);
    }

    public async Task<VehicleTypeOption[]?> GetTypesAsync(string brand, string model, int year, CancellationToken cancellationToken)
    {
        var brandId = brand.ToLowerInvariant();
        var models = await GetModelsAsync(brand, year, cancellationToken);
        if (models is null)
            return null;

        var match = Array.Find(models, item =>
            item.Id.Equals(model, StringComparison.OrdinalIgnoreCase) || NameComparer.Equals(item.Name, model));
        if (match is null)
            return [];

        var path = $"v1/arac/tipler?marka={Uri.EscapeDataString(brandId)}&yil={year}" +
            $"&model={Uri.EscapeDataString(match.Id)}&limit={TypePageSize}";
        var options = new Dictionary<string, VehicleTypeOption>();
        for (var page = 1; ; page++)
        {
            var result = await GetAsync<TypeList, TypeList>($"veriapi:types:{brandId}:{match.Id}:{year}:{page}",
                $"{path}&sayfa={page}", data => data.Types is null ? null : data, cancellationToken);
            if (result?.Types is not { } types)
                return null;

            var previousCount = options.Count;
            foreach (var type in types)
            {
                if (!string.IsNullOrWhiteSpace(type.Code) && !string.IsNullOrWhiteSpace(type.Name))
                    options.TryAdd(type.Code, new(type.Code, type.Name, type.DisplacementCc, type.PowerHp, type.PowerKw,
                        type.Fuel, type.Transmission, type.Body));
            }

            var pageSize = result.Limit is > 0 ? result.Limit.Value : TypePageSize;
            if (types.Length < pageSize || (result.Total is int total && page * (long)pageSize >= total) ||
                (page > 1 && (options.Count == previousCount || (result.Page is int returnedPage && returnedPage != page))))
                return options.Values.OrderBy(option => option.Name, NameComparer).ToArray();
        }
    }

    private static CatalogOption[]? MapOptions(ProviderOption[]? options) => options?
        .Where(option => !string.IsNullOrWhiteSpace(option.Slug) && !string.IsNullOrWhiteSpace(option.Name))
        .DistinctBy(option => option.Slug, StringComparer.OrdinalIgnoreCase)
        .Select(option => new CatalogOption(option.Slug, option.Name))
        .OrderBy(option => option.Name, NameComparer)
        .ToArray();

    private async Task<TResult?> GetAsync<T, TResult>(string key, string path,
        Func<T, TResult?> select, CancellationToken cancellationToken) where T : class where TResult : class
    {
        if (cache.TryGetValue<TResult>(key, out var cached))
            return cached;

        var apiKey = configuration["VeriApi:ApiKey"]?.Trim();
        if (string.IsNullOrEmpty(apiKey))
            return null;

        await cacheMissGate.WaitAsync(cancellationToken);
        try
        {
            if (cache.TryGetValue<TResult>(key, out cached))
                return cached;

            using var client = clientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("X-API-Key", apiKey);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("VeriApi catalog returned HTTP {Status} for {Catalog}.", (int)response.StatusCode, key);
                return cache.Set<TResult?>(key, null, TimeSpan.FromMinutes(1));
            }

            var result = await response.Content.ReadFromJsonAsync<Envelope<T>>(cancellationToken);
            var options = result?.Data is { } data ? select(data) : null;
            if (options is null)
            {
                logger.LogWarning("VeriApi catalog response omitted the list for {Catalog}.", key);
                return cache.Set<TResult?>(key, null, TimeSpan.FromMinutes(1));
            }

            return cache.Set(key, options, CacheLifetime);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("VeriApi catalog could not load {Catalog} ({ErrorType}).", key, exception.GetType().Name);
            return cache.Set<TResult?>(key, null, TimeSpan.FromMinutes(1));
        }
        finally
        {
            cacheMissGate.Release();
        }
    }

    internal sealed record CatalogOption(string Id, string Name);
    internal sealed record VehicleTypeOption(string Code, string Name, int? DisplacementCc, decimal? PowerHp,
        decimal? PowerKw, string? Fuel, string? Transmission, string? Body);
    private sealed record Envelope<T>([property: JsonPropertyName("veri")] T? Data);
    private sealed record BrandList([property: JsonPropertyName("markalar")] ProviderOption[]? Brands);
    private sealed record ModelList([property: JsonPropertyName("modeller")] ProviderOption[]? Models);
    private sealed record TypeList(
        [property: JsonPropertyName("tipler")] ProviderType[]? Types,
        [property: JsonPropertyName("adet")] int? Total,
        [property: JsonPropertyName("limit")] int? Limit,
        [property: JsonPropertyName("sayfa")] int? Page);
    private sealed record ProviderType(
        [property: JsonPropertyName("tam_kod")] string Code,
        [property: JsonPropertyName("ad")] string Name,
        [property: JsonPropertyName("motor_hacmi")] int? DisplacementCc,
        [property: JsonPropertyName("guc_hp")] decimal? PowerHp,
        [property: JsonPropertyName("guc_kw")] decimal? PowerKw,
        [property: JsonPropertyName("yakit")] string? Fuel,
        [property: JsonPropertyName("vites")] string? Transmission,
        [property: JsonPropertyName("kasa")] string? Body);
    private sealed record ProviderOption(
        [property: JsonPropertyName("slug")] string Slug,
        [property: JsonPropertyName("ad")] string Name);
}
