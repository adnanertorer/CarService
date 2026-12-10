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
    private readonly SemaphoreSlim cacheMissGate = new(1);

    public Task<CatalogOption[]?> GetBrandsAsync(CancellationToken cancellationToken) =>
        GetAsync<BrandList>("veriapi:brands", "v1/arac/markalar", data => data.Brands, cancellationToken);

    public async Task<CatalogOption[]?> GetModelsAsync(string brand, CancellationToken cancellationToken)
    {
        var brands = await GetBrandsAsync(cancellationToken);
        if (brands is null)
            return null;

        var match = Array.Find(brands, item => item.Id.Equals(brand, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            return [];

        return await GetAsync<ModelList>($"veriapi:models:{match.Id}",
            $"v1/arac/modeller?marka={Uri.EscapeDataString(match.Id)}", data => data.Models, cancellationToken);
    }

    private async Task<CatalogOption[]?> GetAsync<T>(string key, string path,
        Func<T, ProviderOption[]?> select, CancellationToken cancellationToken) where T : class
    {
        if (cache.TryGetValue<CatalogOption[]>(key, out var cached))
            return cached;

        var apiKey = configuration["VeriApi:ApiKey"]?.Trim();
        if (string.IsNullOrEmpty(apiKey))
            return null;

        await cacheMissGate.WaitAsync(cancellationToken);
        try
        {
            if (cache.TryGetValue<CatalogOption[]>(key, out cached))
                return cached;

            using var client = clientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("X-API-Key", apiKey);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("VeriApi catalog returned HTTP {Status} for {Catalog}.", (int)response.StatusCode, key);
                return cache.Set<CatalogOption[]?>(key, null, TimeSpan.FromMinutes(1));
            }

            var result = await response.Content.ReadFromJsonAsync<Envelope<T>>(cancellationToken);
            var options = result?.Data is { } data ? select(data) : null;
            if (options is null)
            {
                logger.LogWarning("VeriApi catalog response omitted the list for {Catalog}.", key);
                return cache.Set<CatalogOption[]?>(key, null, TimeSpan.FromMinutes(1));
            }

            return cache.Set(key, options
                .Where(option => !string.IsNullOrWhiteSpace(option.Slug) && !string.IsNullOrWhiteSpace(option.Name))
                .DistinctBy(option => option.Slug, StringComparer.OrdinalIgnoreCase)
                .Select(option => new CatalogOption(option.Slug, option.Name))
                .OrderBy(option => option.Name, NameComparer)
                .ToArray(), CacheLifetime);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("VeriApi catalog could not load {Catalog} ({ErrorType}).", key, exception.GetType().Name);
            return cache.Set<CatalogOption[]?>(key, null, TimeSpan.FromMinutes(1));
        }
        finally
        {
            cacheMissGate.Release();
        }
    }

    internal sealed record CatalogOption(string Id, string Name);
    private sealed record Envelope<T>([property: JsonPropertyName("veri")] T? Data);
    private sealed record BrandList([property: JsonPropertyName("markalar")] ProviderOption[]? Brands);
    private sealed record ModelList([property: JsonPropertyName("modeller")] ProviderOption[]? Models);
    private sealed record ProviderOption(
        [property: JsonPropertyName("slug")] string Slug,
        [property: JsonPropertyName("ad")] string Name);
}
