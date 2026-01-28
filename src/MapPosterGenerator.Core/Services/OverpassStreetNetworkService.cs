using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Implementation of <see cref="IStreetNetworkService"/> using the Overpass API.
/// </summary>
public class OverpassStreetNetworkService : IStreetNetworkService, IDisposable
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
    /// Initializes a new instance of the <see cref="OverpassStreetNetworkService"/> class.
    /// </summary>
    /// <param name="cacheService">The cache service for storing street network data.</param>
    public OverpassStreetNetworkService(ICacheService cacheService)
        : this(cacheService, new HttpClient())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OverpassStreetNetworkService"/> class with a custom HTTP client.
    /// </summary>
    /// <param name="cacheService">The cache service for storing street network data.</param>
    /// <param name="httpClient">The HTTP client to use for requests.</param>
    public OverpassStreetNetworkService(ICacheService cacheService, HttpClient httpClient)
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
    public async Task<StreetNetwork> FetchAsync(Coordinates center, double radiusMeters, bool highwaysOnly, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(center);
        if (radiusMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radiusMeters), "Radius must be positive.");
        }

        var cacheKey = GenerateCacheKey(center, radiusMeters, highwaysOnly);

        // Try to get from cache first
        var cachedResult = await _cacheService.GetAsync<StreetNetworkCacheData>(cacheKey).ConfigureAwait(false);
        if (cachedResult is not null)
        {
            return cachedResult.ToStreetNetwork(center, radiusMeters);
        }

        // Not in cache, make API request
        var streetNetwork = await FetchFromApiAsync(center, radiusMeters, highwaysOnly, cancellationToken).ConfigureAwait(false);

        // Store in cache
        var cacheData = StreetNetworkCacheData.FromStreetNetwork(streetNetwork);
        await _cacheService.SetAsync(cacheKey, cacheData).ConfigureAwait(false);

        return streetNetwork;
    }

    private async Task<StreetNetwork> FetchFromApiAsync(Coordinates center, double radiusMeters, bool highwaysOnly, CancellationToken cancellationToken)
    {
        await EnforceRateLimitAsync(cancellationToken).ConfigureAwait(false);

        var query = BuildOverpassQuery(center, radiusMeters, highwaysOnly);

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

            return ParseOsmResponse(osmData, center, radiusMeters);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"Network error while fetching street network data. Please check your internet connection.", ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            throw new InvalidOperationException(
                $"Request timed out while fetching street network data.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Failed to parse Overpass API response.", ex);
        }
    }

    private static string BuildOverpassQuery(Coordinates center, double radiusMeters, bool highwaysOnly)
    {
        var highwayFilter = highwaysOnly
            ? "[\"highway\"~\"motorway|motorway_link|trunk|trunk_link|primary|primary_link|secondary|secondary_link\"]"
            : "[\"highway\"]";

        // Build Overpass QL query to fetch ways with geometry
        var query = $@"
[out:json][timeout:180];
(
  way{highwayFilter}(around:{radiusMeters},{center.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},{center.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)});
);
out body;
>;
out skel qt;";

        return $"data={Uri.EscapeDataString(query.Trim())}";
    }

    private static StreetNetwork ParseOsmResponse(OverpassResponse response, Coordinates center, double radiusMeters)
    {
        var nodes = new Dictionary<long, StreetNode>();
        var edges = new List<StreetEdge>();

        // First pass: collect all nodes from the response
        // Nodes contain the actual geographic coordinates (lat/lon)
        foreach (var element in response.Elements)
        {
            if (element.Type == "node" && element.Id.HasValue && element.Lat.HasValue && element.Lon.HasValue)
            {
                var node = new StreetNode(element.Id.Value, element.Lat.Value, element.Lon.Value);
                nodes[element.Id.Value] = node;
            }
        }

        // Second pass: collect all ways (edges)
        // Ways define the road segments as ordered sequences of node IDs
        foreach (var element in response.Elements)
        {
            if (element.Type == "way" && element.Id.HasValue && element.Nodes is not null && element.Nodes.Count >= 2)
            {
                // Extract highway type from tags (e.g., "motorway", "primary", "residential")
                var highwayType = element.Tags?.GetValueOrDefault("highway") ?? "unknown";
                var name = element.Tags?.GetValueOrDefault("name");

                // Store first and last nodes for quick edge traversal
                var fromNodeId = element.Nodes[0];
                var toNodeId = element.Nodes[^1];

                var edge = new StreetEdge(
                    element.Id.Value,
                    fromNodeId,
                    toNodeId,
                    highwayType,
                    element.Nodes.AsReadOnly(),
                    name);

                edges.Add(edge);
            }
        }

        // Filter nodes to only those referenced by edges to reduce memory footprint
        var referencedNodeIds = new HashSet<long>();
        foreach (var edge in edges)
        {
            foreach (var nodeId in edge.Geometry)
            {
                referencedNodeIds.Add(nodeId);
            }
        }

        var filteredNodes = nodes.Values.Where(n => referencedNodeIds.Contains(n.Id));

        return new StreetNetwork(filteredNodes, edges, center, radiusMeters);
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

    private static string GenerateCacheKey(Coordinates center, double radiusMeters, bool highwaysOnly)
    {
        return $"streetnetwork:{center.Latitude:F4}:{center.Longitude:F4}:{radiusMeters:F0}:{(highwaysOnly ? "highways" : "all")}";
    }

    /// <summary>
    /// Releases resources used by the <see cref="OverpassStreetNetworkService"/>.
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

        [JsonPropertyName("tags")]
        public Dictionary<string, string>? Tags { get; set; }
    }

    #endregion

    #region Cache Data Models

    /// <summary>
    /// Serializable cache representation of a street network.
    /// </summary>
    private sealed class StreetNetworkCacheData
    {
        [JsonPropertyName("nodes")]
        public List<StreetNodeCacheData> Nodes { get; set; } = [];

        [JsonPropertyName("edges")]
        public List<StreetEdgeCacheData> Edges { get; set; } = [];

        public static StreetNetworkCacheData FromStreetNetwork(StreetNetwork network)
        {
            return new StreetNetworkCacheData
            {
                Nodes = network.Nodes.Values.Select(StreetNodeCacheData.FromStreetNode).ToList(),
                Edges = network.Edges.Select(StreetEdgeCacheData.FromStreetEdge).ToList()
            };
        }

        public StreetNetwork ToStreetNetwork(Coordinates center, double radiusMeters)
        {
            var nodes = Nodes.Select(n => n.ToStreetNode());
            var edges = Edges.Select(e => e.ToStreetEdge());
            return new StreetNetwork(nodes, edges, center, radiusMeters);
        }
    }

    private sealed class StreetNodeCacheData
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("lat")]
        public double Latitude { get; set; }

        [JsonPropertyName("lon")]
        public double Longitude { get; set; }

        public static StreetNodeCacheData FromStreetNode(StreetNode node)
        {
            return new StreetNodeCacheData
            {
                Id = node.Id,
                Latitude = node.Latitude,
                Longitude = node.Longitude
            };
        }

        public StreetNode ToStreetNode()
        {
            return new StreetNode(Id, Latitude, Longitude);
        }
    }

    private sealed class StreetEdgeCacheData
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("from")]
        public long FromNodeId { get; set; }

        [JsonPropertyName("to")]
        public long ToNodeId { get; set; }

        [JsonPropertyName("highway")]
        public string HighwayType { get; set; } = string.Empty;

        [JsonPropertyName("geometry")]
        public List<long> Geometry { get; set; } = [];

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        public static StreetEdgeCacheData FromStreetEdge(StreetEdge edge)
        {
            return new StreetEdgeCacheData
            {
                Id = edge.Id,
                FromNodeId = edge.FromNodeId,
                ToNodeId = edge.ToNodeId,
                HighwayType = edge.HighwayType,
                Geometry = edge.Geometry.ToList(),
                Name = edge.Name
            };
        }

        public StreetEdge ToStreetEdge()
        {
            return new StreetEdge(Id, FromNodeId, ToNodeId, HighwayType, Geometry.AsReadOnly(), Name);
        }
    }

    #endregion
}
