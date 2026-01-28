using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Geocoding service implementation using the OpenStreetMap Nominatim API.
/// </summary>
public class NominatimGeocodeService : IGeocodeService, IDisposable
{
    private const string NominatimBaseUrl = "https://nominatim.openstreetmap.org/search";
    private const string UserAgent = "MapPosterGenerator/1.0";
    private static readonly TimeSpan RateLimitDelay = TimeSpan.FromSeconds(1);

    private readonly HttpClient _httpClient;
    private readonly ICacheService _cacheService;
    private readonly SemaphoreSlim _rateLimitSemaphore = new(1, 1);
    private DateTime _lastRequestTime = DateTime.MinValue;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="NominatimGeocodeService"/> class.
    /// </summary>
    /// <param name="cacheService">The cache service for storing geocoding results.</param>
    public NominatimGeocodeService(ICacheService cacheService)
        : this(cacheService, new HttpClient())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NominatimGeocodeService"/> class with a custom HTTP client.
    /// </summary>
    /// <param name="cacheService">The cache service for storing geocoding results.</param>
    /// <param name="httpClient">The HTTP client to use for requests.</param>
    public NominatimGeocodeService(ICacheService cacheService, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(cacheService);
        ArgumentNullException.ThrowIfNull(httpClient);

        _cacheService = cacheService;
        _httpClient = httpClient;

        // Configure the HttpClient with proper headers
        if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
        {
            _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgent);
        }
    }

    /// <inheritdoc/>
    public async Task<Coordinates> GetCoordinatesAsync(string city, string country, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(country);

        var cacheKey = GenerateCacheKey(city, country);

        // Try to get from cache first
        var cachedResult = await _cacheService.GetAsync<Coordinates>(cacheKey).ConfigureAwait(false);
        if (cachedResult is not null)
        {
            return cachedResult;
        }

        // Not in cache, make API request
        var coordinates = await FetchCoordinatesFromApiAsync(city, country, cancellationToken).ConfigureAwait(false);

        // Store in cache
        await _cacheService.SetAsync(cacheKey, coordinates).ConfigureAwait(false);

        return coordinates;
    }

    private async Task<Coordinates> FetchCoordinatesFromApiAsync(string city, string country, CancellationToken cancellationToken)
    {
        await EnforceRateLimitAsync(cancellationToken).ConfigureAwait(false);

        var query = Uri.EscapeDataString($"{city}, {country}");
        var requestUrl = $"{NominatimBaseUrl}?q={query}&format=json&limit=1";

        try
        {
            var response = await _httpClient.GetAsync(requestUrl, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new GeocodingException(
                    city,
                    country,
                    $"Nominatim API request failed with status code {(int)response.StatusCode} ({response.StatusCode}).");
            }

            var results = await response.Content.ReadFromJsonAsync<NominatimResult[]>(cancellationToken).ConfigureAwait(false);

            if (results is null || results.Length == 0)
            {
                throw new GeocodingException(
                    city,
                    country,
                    $"No geocoding results found for '{city}, {country}'. Please verify the location name is correct.");
            }

            var result = results[0];

            if (!double.TryParse(result.Latitude, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var latitude) ||
                !double.TryParse(result.Longitude, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var longitude))
            {
                throw new GeocodingException(
                    city,
                    country,
                    $"Failed to parse coordinates from Nominatim response. Latitude: '{result.Latitude}', Longitude: '{result.Longitude}'.");
            }

            return new Coordinates(latitude, longitude);
        }
        catch (HttpRequestException ex)
        {
            throw new GeocodingException(
                city,
                country,
                $"Network error while geocoding '{city}, {country}'. Please check your internet connection.",
                ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            throw new GeocodingException(
                city,
                country,
                $"Request timed out while geocoding '{city}, {country}'.",
                ex);
        }
        catch (System.Text.Json.JsonException ex)
        {
            throw new GeocodingException(
                city,
                country,
                $"Failed to parse Nominatim API response for '{city}, {country}'.",
                ex);
        }
    }

    private async Task EnforceRateLimitAsync(CancellationToken cancellationToken)
    {
        await _rateLimitSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var timeSinceLastRequest = DateTime.UtcNow - _lastRequestTime;
            if (timeSinceLastRequest < RateLimitDelay)
            {
                var delayTime = RateLimitDelay - timeSinceLastRequest;
                await Task.Delay(delayTime, cancellationToken).ConfigureAwait(false);
            }
            _lastRequestTime = DateTime.UtcNow;
        }
        finally
        {
            _rateLimitSemaphore.Release();
        }
    }

    private static string GenerateCacheKey(string city, string country)
    {
        return $"geocode:{city.ToLowerInvariant()}:{country.ToLowerInvariant()}";
    }

    /// <summary>
    /// Releases the unmanaged resources used by the <see cref="NominatimGeocodeService"/> and optionally releases the managed resources.
    /// </summary>
    /// <param name="disposing">true to release both managed and unmanaged resources; false to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _rateLimitSemaphore.Dispose();
            }
            _disposed = true;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Represents a result from the Nominatim API.
    /// </summary>
    private sealed class NominatimResult
    {
        /// <summary>
        /// Gets or sets the latitude.
        /// </summary>
        [JsonPropertyName("lat")]
        public string Latitude { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the longitude.
        /// </summary>
        [JsonPropertyName("lon")]
        public string Longitude { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;
    }
}
