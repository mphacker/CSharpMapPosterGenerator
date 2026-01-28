using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Integration;

/// <summary>
/// Integration tests for the Overpass API services (<see cref="OverpassStreetNetworkService"/> and <see cref="OverpassFeatureService"/>).
/// </summary>
public sealed class OverpassServiceIntegrationTests : IntegrationTestBase
{
    #region Sample Response Data

    /// <summary>
    /// Sample Overpass API response for street network data.
    /// </summary>
    private const string StreetNetworkResponse = """
        {
            "version": 0.6,
            "generator": "Overpass API",
            "elements": [
                {"type": "node", "id": 1001, "lat": 40.7128, "lon": -74.0060},
                {"type": "node", "id": 1002, "lat": 40.7130, "lon": -74.0062},
                {"type": "node", "id": 1003, "lat": 40.7132, "lon": -74.0058},
                {"type": "node", "id": 1004, "lat": 40.7135, "lon": -74.0055},
                {"type": "way", "id": 2001, "nodes": [1001, 1002, 1003], "tags": {"highway": "primary", "name": "Broadway"}},
                {"type": "way", "id": 2002, "nodes": [1002, 1003, 1004], "tags": {"highway": "residential", "name": "Main St"}}
            ]
        }
        """;

    /// <summary>
    /// Sample Overpass API response for water features.
    /// </summary>
    private const string WaterFeaturesResponse = """
        {
            "version": 0.6,
            "generator": "Overpass API",
            "elements": [
                {"type": "node", "id": 3001, "lat": 40.7100, "lon": -74.0100},
                {"type": "node", "id": 3002, "lat": 40.7100, "lon": -74.0080},
                {"type": "node", "id": 3003, "lat": 40.7120, "lon": -74.0080},
                {"type": "node", "id": 3004, "lat": 40.7120, "lon": -74.0100},
                {"type": "way", "id": 4001, "nodes": [3001, 3002, 3003, 3004, 3001], "tags": {"natural": "water", "name": "Central Lake"}}
            ]
        }
        """;

    /// <summary>
    /// Sample Overpass API response for park features.
    /// </summary>
    private const string ParkFeaturesResponse = """
        {
            "version": 0.6,
            "generator": "Overpass API",
            "elements": [
                {"type": "node", "id": 5001, "lat": 40.7150, "lon": -74.0150},
                {"type": "node", "id": 5002, "lat": 40.7150, "lon": -74.0130},
                {"type": "node", "id": 5003, "lat": 40.7170, "lon": -74.0130},
                {"type": "node", "id": 5004, "lat": 40.7170, "lon": -74.0150},
                {"type": "way", "id": 6001, "nodes": [5001, 5002, 5003, 5004, 5001], "tags": {"leisure": "park", "name": "City Park"}}
            ]
        }
        """;

    /// <summary>
    /// Empty Overpass API response.
    /// </summary>
    private const string EmptyOverpassResponse = """
        {
            "version": 0.6,
            "generator": "Overpass API",
            "elements": []
        }
        """;

    #endregion

    #region OverpassStreetNetworkService Tests

    [Fact]
    public async Task StreetNetworkService_FetchAsync_ParsesResponseCorrectly()
    {
        // Arrange
        var mockHandler = CreateMockHandler(StreetNetworkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Assert
        Assert.Equal(4, result.Nodes.Count);
        Assert.Equal(2, result.Edges.Count);
        Assert.Equal(center.Latitude, result.Center.Latitude);
        Assert.Equal(center.Longitude, result.Center.Longitude);
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_ParsesRoadTypes()
    {
        // Arrange
        var mockHandler = CreateMockHandler(StreetNetworkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Assert
        var primaryRoad = result.Edges.FirstOrDefault(e => e.HighwayType == "primary");
        var residentialRoad = result.Edges.FirstOrDefault(e => e.HighwayType == "residential");

        Assert.NotNull(primaryRoad);
        Assert.NotNull(residentialRoad);
        Assert.Equal("Broadway", primaryRoad.Name);
        Assert.Equal("Main St", residentialRoad.Name);
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_CachesResults()
    {
        // Arrange
        var mockHandler = CreateMockHandler(StreetNetworkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act - First call
        var result1 = await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Act - Second call (should use cache)
        var result2 = await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Assert
        Assert.Equal(result1.Edges.Count, result2.Edges.Count);
        Assert.Single(mockHandler.AllRequests); // Only one HTTP request should have been made
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_HighwaysOnlyChangesQuery()
    {
        // Arrange
        var mockHandler = CreateMockHandler(StreetNetworkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act - Fetch with highways only
        await service.FetchAsync(center, 5000, highwaysOnly: true);

        // Act - Fetch without highways only (different cache key)
        mockHandler.QueueResponse(StreetNetworkResponse);
        await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Assert - Both requests should have been made (different cache keys)
        Assert.Equal(2, mockHandler.AllRequests.Count);
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_WithEmptyResponse_ReturnsEmptyNetwork()
    {
        // Arrange
        var mockHandler = CreateMockHandler(EmptyOverpassResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, highwaysOnly: false);

        // Assert
        Assert.Empty(result.Nodes);
        Assert.Empty(result.Edges);
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_WithHttpError_ThrowsException()
    {
        // Arrange
        var mockHandler = CreateMockHandler("Rate limit exceeded", System.Net.HttpStatusCode.TooManyRequests);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.FetchAsync(center, 5000, highwaysOnly: false));
    }

    [Fact]
    public async Task StreetNetworkService_FetchAsync_WithInvalidRadius_ThrowsArgumentException()
    {
        // Arrange
        var mockHandler = CreateMockHandler(StreetNetworkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.FetchAsync(center, -1000, highwaysOnly: false));
    }

    #endregion

    #region OverpassFeatureService Tests

    [Fact]
    public async Task FeatureService_FetchAsync_ParsesWaterFeaturesCorrectly()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, FeatureType.Water);

        // Assert
        Assert.Equal(FeatureType.Water, result.FeatureType);
        Assert.Single(result.Features);
        Assert.Equal("Central Lake", result.Features[0].Name);
    }

    [Fact]
    public async Task FeatureService_FetchAsync_ParsesParkFeaturesCorrectly()
    {
        // Arrange
        var mockHandler = CreateMockHandler(ParkFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, FeatureType.Parks);

        // Assert
        Assert.Equal(FeatureType.Parks, result.FeatureType);
        Assert.Single(result.Features);
        Assert.Equal("City Park", result.Features[0].Name);
    }

    [Fact]
    public async Task FeatureService_FetchAsync_CachesResults()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act - First call
        var result1 = await service.FetchAsync(center, 5000, FeatureType.Water);

        // Act - Second call (should use cache)
        var result2 = await service.FetchAsync(center, 5000, FeatureType.Water);

        // Assert
        Assert.Equal(result1.Features.Count, result2.Features.Count);
        Assert.Single(mockHandler.AllRequests); // Only one HTTP request should have been made
    }

    [Fact]
    public async Task FeatureService_FetchAsync_DifferentTypesUsesDifferentCacheKeys()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act - Fetch water features
        await service.FetchAsync(center, 5000, FeatureType.Water);

        // Act - Fetch park features (different cache key)
        mockHandler.QueueResponse(ParkFeaturesResponse);
        await service.FetchAsync(center, 5000, FeatureType.Parks);

        // Assert - Both requests should have been made
        Assert.Equal(2, mockHandler.AllRequests.Count);
    }

    [Fact]
    public async Task FeatureService_FetchAsync_WithEmptyResponse_ReturnsEmptyCollection()
    {
        // Arrange
        var mockHandler = CreateMockHandler(EmptyOverpassResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, FeatureType.Water);

        // Assert
        Assert.Empty(result.Features);
        Assert.False(result.HasFeatures);
    }

    [Fact]
    public async Task FeatureService_FetchAsync_ParsesPolygonGeometry()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        var result = await service.FetchAsync(center, 5000, FeatureType.Water);

        // Assert
        var feature = result.Features[0];
        Assert.NotNull(feature.Geometry);
        Assert.Equal(GeometryType.Polygon, feature.Geometry.Type);
        Assert.Single(feature.Geometry.Rings);
        Assert.Equal(5, feature.Geometry.Rings[0].Count); // 4 corners + closing point
    }

    [Fact]
    public async Task FeatureService_FetchAsync_SetsCorrectUserAgent()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);

        // Act
        await service.FetchAsync(center, 5000, FeatureType.Water);

        // Assert
        var request = mockHandler.LastRequest;
        Assert.NotNull(request);
        Assert.Contains("MapPosterGenerator", request.Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task FeatureService_FetchAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        var mockHandler = CreateMockHandler(WaterFeaturesResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new OverpassFeatureService(CacheService, httpClient);
        var center = new Coordinates(40.7128, -74.0060);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert - TaskCanceledException derives from OperationCanceledException
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.FetchAsync(center, 5000, FeatureType.Water, cts.Token));
    }

    #endregion

    #region Live API Tests (Skipped in CI)

    [SkippableFact]
    public async Task StreetNetworkService_LiveApi_FetchesRealData()
    {
        // Skip in CI or when network tests are disabled
        Skip.If(ShouldSkipNetworkTests, "Network tests are disabled in CI environment");

        // Arrange
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        var service = new OverpassStreetNetworkService(CacheService, httpClient);
        // Use a small radius for faster test
        var center = new Coordinates(48.8588897, 2.3200410); // Paris

        // Act
        var result = await service.FetchAsync(center, 1000, highwaysOnly: true);

        // Assert - Paris should have some roads
        Assert.NotEmpty(result.Edges);
    }

    [SkippableFact]
    public async Task FeatureService_LiveApi_FetchesRealData()
    {
        // Skip in CI or when network tests are disabled
        Skip.If(ShouldSkipNetworkTests, "Network tests are disabled in CI environment");

        // Arrange
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        var service = new OverpassFeatureService(CacheService, httpClient);
        // Central Park area in NYC
        var center = new Coordinates(40.7829, -73.9654);

        // Act
        var result = await service.FetchAsync(center, 2000, FeatureType.Parks);

        // Assert - Central Park area should have parks
        Assert.NotEmpty(result.Features);
    }

    #endregion
}
