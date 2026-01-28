using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Implementation of <see cref="IFeatureService"/> using the Overpass API.
/// </summary>
public class OverpassFeatureService : IFeatureService, IDisposable
{
    private const string OverpassBaseUrl = "https://overpass-api.de/api/interpreter";
    private const string UserAgent = "MapPosterGenerator/1.0";
    private static readonly TimeSpan RateLimitDelay = TimeSpan.FromMilliseconds(500);

    private readonly HttpClient _httpClient;
    private readonly ICacheService _cacheService;
    private readonly SemaphoreSlim _rateLimitSemaphore = new(1, 1);
    private DateTime _lastRequestTime = DateTime.MinValue;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="OverpassFeatureService"/> class.
    /// </summary>
    /// <param name="cacheService">The cache service for storing feature data.</param>
    public OverpassFeatureService(ICacheService cacheService)
        : this(cacheService, new HttpClient())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OverpassFeatureService"/> class with a custom HTTP client.
    /// </summary>
    /// <param name="cacheService">The cache service for storing feature data.</param>
    /// <param name="httpClient">The HTTP client to use for requests.</param>
    public OverpassFeatureService(ICacheService cacheService, HttpClient httpClient)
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
    public async Task<FeatureCollection> FetchAsync(Coordinates center, double radiusMeters, FeatureType type, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(center);
        if (radiusMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radiusMeters), "Radius must be positive.");
        }

        var cacheKey = GenerateCacheKey(center, radiusMeters, type);

        // Try to get from cache first
        var cachedResult = await _cacheService.GetAsync<FeatureCollectionCacheData>(cacheKey).ConfigureAwait(false);
        if (cachedResult is not null)
        {
            return cachedResult.ToFeatureCollection(center, radiusMeters, type);
        }

        // Not in cache, make API request
        var featureCollection = await FetchFromApiAsync(center, radiusMeters, type, cancellationToken).ConfigureAwait(false);

        // Store in cache
        var cacheData = FeatureCollectionCacheData.FromFeatureCollection(featureCollection);
        await _cacheService.SetAsync(cacheKey, cacheData).ConfigureAwait(false);

        return featureCollection;
    }

    private async Task<FeatureCollection> FetchFromApiAsync(Coordinates center, double radiusMeters, FeatureType type, CancellationToken cancellationToken)
    {
        await EnforceRateLimitAsync(cancellationToken).ConfigureAwait(false);

        var query = BuildOverpassQuery(center, radiusMeters, type);

        try
        {
            var content = new StringContent(query, Encoding.UTF8, "application/x-www-form-urlencoded");
            var response = await _httpClient.PostAsync(OverpassBaseUrl, content, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw new InvalidOperationException(
                    $"Overpass API request failed with status code {(int)response.StatusCode} ({response.StatusCode}). Response: {errorContent}");
            }

            var osmData = await response.Content.ReadFromJsonAsync<OverpassResponse>(cancellationToken: cancellationToken).ConfigureAwait(false);

            if (osmData is null)
            {
                throw new InvalidOperationException("Failed to parse Overpass API response.");
            }

            return ParseOsmResponse(osmData, center, radiusMeters, type);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"Network error while fetching {type} feature data. Please check your internet connection.", ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            throw new InvalidOperationException(
                $"Request timed out while fetching {type} feature data.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Failed to parse Overpass API response for {type} features.", ex);
        }
    }

    private static string BuildOverpassQuery(Coordinates center, double radiusMeters, FeatureType type)
    {
        var lat = center.Latitude.ToString(CultureInfo.InvariantCulture);
        var lon = center.Longitude.ToString(CultureInfo.InvariantCulture);
        var radius = radiusMeters.ToString(CultureInfo.InvariantCulture);

        // Build different queries for water and parks
        string query = type switch
        {
            FeatureType.Water => $@"
[out:json][timeout:180];
(
  way[""natural""=""water""](around:{radius},{lat},{lon});
  relation[""natural""=""water""](around:{radius},{lat},{lon});
  way[""waterway""=""riverbank""](around:{radius},{lat},{lon});
  relation[""waterway""=""riverbank""](around:{radius},{lat},{lon});
  way[""water""](around:{radius},{lat},{lon});
  relation[""water""](around:{radius},{lat},{lon});
);
out body;
>;
out skel qt;",
            FeatureType.Parks => $@"
[out:json][timeout:180];
(
  way[""leisure""=""park""](around:{radius},{lat},{lon});
  relation[""leisure""=""park""](around:{radius},{lat},{lon});
  way[""landuse""=""grass""](around:{radius},{lat},{lon});
  relation[""landuse""=""grass""](around:{radius},{lat},{lon});
  way[""leisure""=""garden""](around:{radius},{lat},{lon});
  relation[""leisure""=""garden""](around:{radius},{lat},{lon});
  way[""landuse""=""recreation_ground""](around:{radius},{lat},{lon});
  relation[""landuse""=""recreation_ground""](around:{radius},{lat},{lon});
);
out body;
>;
out skel qt;",
            _ => throw new ArgumentOutOfRangeException(nameof(type), $"Unknown feature type: {type}")
        };

        return $"data={Uri.EscapeDataString(query.Trim())}";
    }

    private static FeatureCollection ParseOsmResponse(OverpassResponse response, Coordinates center, double radiusMeters, FeatureType type)
    {
        var collection = new FeatureCollection(type, center, radiusMeters);
        var nodes = new Dictionary<long, GeometryCoordinate>();

        // First pass: collect all nodes
        foreach (var element in response.Elements)
        {
            if (element.Type == "node" && element.Id.HasValue && element.Lat.HasValue && element.Lon.HasValue)
            {
                nodes[element.Id.Value] = new GeometryCoordinate(element.Lat.Value, element.Lon.Value);
            }
        }

        // Second pass: process ways (simple polygons)
        foreach (var element in response.Elements)
        {
            if (element.Type == "way" && element.Id.HasValue && element.Nodes is not null && element.Nodes.Count >= 3)
            {
                var feature = ParseWayAsPolygon(element, nodes, type);
                if (feature is not null)
                {
                    collection.Add(feature);
                }
            }
        }

        // Third pass: process relations (multipolygons)
        foreach (var element in response.Elements)
        {
            if (element.Type == "relation" && element.Id.HasValue && element.Members is not null)
            {
                var feature = ParseRelationAsMultiPolygon(element, response.Elements, nodes, type);
                if (feature is not null)
                {
                    collection.Add(feature);
                }
            }
        }

        return collection;
    }

    private static Feature? ParseWayAsPolygon(OverpassElement element, Dictionary<long, GeometryCoordinate> nodes, FeatureType type)
    {
        var coordinates = new List<GeometryCoordinate>();

        foreach (var nodeId in element.Nodes!)
        {
            if (nodes.TryGetValue(nodeId, out var coord))
            {
                coordinates.Add(coord);
            }
        }

        // Must have at least 3 points to form a polygon
        if (coordinates.Count < 3)
        {
            return null;
        }

        // Ensure the ring is closed
        if (coordinates[0] != coordinates[^1])
        {
            coordinates.Add(coordinates[0]);
        }

        var ring = new CoordinateRing(coordinates.AsReadOnly());
        var geometry = new FeatureGeometry([ring]);
        var name = element.Tags?.GetValueOrDefault("name");

        return new Feature(element.Id!.Value, geometry, type, name);
    }

    private static Feature? ParseRelationAsMultiPolygon(
        OverpassElement relation,
        List<OverpassElement> allElements,
        Dictionary<long, GeometryCoordinate> nodes,
        FeatureType type)
    {
        var outerRings = new List<CoordinateRing>();
        var innerRings = new List<CoordinateRing>();

        // Build a lookup for ways by ID (use DistinctBy to handle potential duplicates in API response)
        var waysById = allElements
            .Where(e => e.Type == "way" && e.Id.HasValue && e.Nodes is not null)
            .DistinctBy(e => e.Id!.Value)
            .ToDictionary(e => e.Id!.Value);

        foreach (var member in relation.Members!)
        {
            if (member.Type != "way" || !member.Ref.HasValue)
            {
                continue;
            }

            if (!waysById.TryGetValue(member.Ref.Value, out var wayElement) || wayElement.Nodes is null)
            {
                continue;
            }

            var coordinates = new List<GeometryCoordinate>();
            foreach (var nodeId in wayElement.Nodes)
            {
                if (nodes.TryGetValue(nodeId, out var coord))
                {
                    coordinates.Add(coord);
                }
            }

            if (coordinates.Count < 3)
            {
                continue;
            }

            // Ensure the ring is closed
            if (coordinates[0] != coordinates[^1])
            {
                coordinates.Add(coordinates[0]);
            }

            var ring = new CoordinateRing(coordinates.AsReadOnly());

            if (member.Role == "outer")
            {
                outerRings.Add(ring);
            }
            else if (member.Role == "inner")
            {
                innerRings.Add(ring);
            }
        }

        // Must have at least one outer ring
        if (outerRings.Count == 0)
        {
            return null;
        }

        // Create polygons - for simplicity, associate all inner rings with all outer rings
        // A more sophisticated approach would geometrically determine containment
        var polygons = new List<IReadOnlyList<CoordinateRing>>();

        foreach (var outer in outerRings)
        {
            var polygonRings = new List<CoordinateRing> { outer };
            polygonRings.AddRange(innerRings);
            polygons.Add(polygonRings.AsReadOnly());
        }

        var geometry = new FeatureGeometry(polygons.AsReadOnly());
        var name = relation.Tags?.GetValueOrDefault("name");

        return new Feature(relation.Id!.Value, geometry, type, name);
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

    private static string GenerateCacheKey(Coordinates center, double radiusMeters, FeatureType type)
    {
        var typeKey = type.ToString().ToLowerInvariant();
        return $"features:{typeKey}:{center.Latitude:F4}:{center.Longitude:F4}:{radiusMeters:F0}";
    }

    /// <summary>
    /// Releases resources used by the <see cref="OverpassFeatureService"/>.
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

    #region Overpass API Response Models

    private sealed class OverpassResponse
    {
        [JsonPropertyName("version")]
        public double Version { get; set; }

        [JsonPropertyName("generator")]
        public string? Generator { get; set; }

        [JsonPropertyName("elements")]
        public List<OverpassElement> Elements { get; set; } = [];
    }

    private sealed class OverpassElement
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("lat")]
        public double? Lat { get; set; }

        [JsonPropertyName("lon")]
        public double? Lon { get; set; }

        [JsonPropertyName("nodes")]
        public List<long>? Nodes { get; set; }

        [JsonPropertyName("members")]
        public List<OverpassMember>? Members { get; set; }

        [JsonPropertyName("tags")]
        public Dictionary<string, string>? Tags { get; set; }
    }

    private sealed class OverpassMember
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("ref")]
        public long? Ref { get; set; }

        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;
    }

    #endregion

    #region Cache Data Models

    /// <summary>
    /// Serializable cache representation of a feature collection.
    /// </summary>
    private sealed class FeatureCollectionCacheData
    {
        [JsonPropertyName("features")]
        public List<FeatureCacheData> Features { get; set; } = [];

        public static FeatureCollectionCacheData FromFeatureCollection(FeatureCollection collection)
        {
            return new FeatureCollectionCacheData
            {
                Features = collection.Features.Select(FeatureCacheData.FromFeature).ToList()
            };
        }

        public FeatureCollection ToFeatureCollection(Coordinates center, double radiusMeters, FeatureType type)
        {
            var features = Features.Select(f => f.ToFeature(type));
            return new FeatureCollection(type, center, radiusMeters, features);
        }
    }

    private sealed class FeatureCacheData
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("geometryType")]
        public string GeometryType { get; set; } = "Polygon";

        [JsonPropertyName("polygons")]
        public List<List<List<double[]>>> Polygons { get; set; } = [];

        public static FeatureCacheData FromFeature(Feature feature)
        {
            var polygons = new List<List<List<double[]>>>();

            foreach (var polygon in feature.Geometry.Polygons)
            {
                var rings = new List<List<double[]>>();
                foreach (var ring in polygon)
                {
                    var coords = ring.Coordinates.Select(c => new[] { c.Latitude, c.Longitude }).ToList();
                    rings.Add(coords);
                }
                polygons.Add(rings);
            }

            return new FeatureCacheData
            {
                Id = feature.Id,
                Name = feature.Name,
                GeometryType = feature.Geometry.Type.ToString(),
                Polygons = polygons
            };
        }

        public Feature ToFeature(FeatureType type)
        {
            var polygonsList = new List<IReadOnlyList<CoordinateRing>>();

            foreach (var polygon in Polygons)
            {
                var rings = new List<CoordinateRing>();
                foreach (var ring in polygon)
                {
                    var coords = ring.Select(c => new GeometryCoordinate(c[0], c[1])).ToList();
                    rings.Add(new CoordinateRing(coords.AsReadOnly()));
                }
                polygonsList.Add(rings.AsReadOnly());
            }

            FeatureGeometry geometry;
            if (GeometryType == "MultiPolygon" || polygonsList.Count > 1)
            {
                geometry = new FeatureGeometry(polygonsList.AsReadOnly());
            }
            else if (polygonsList.Count == 1)
            {
                geometry = new FeatureGeometry(polygonsList[0]);
            }
            else
            {
                geometry = new FeatureGeometry((IReadOnlyList<CoordinateRing>)[]);
            }

            return new Feature(Id, geometry, type, Name);
        }
    }

    #endregion
}
