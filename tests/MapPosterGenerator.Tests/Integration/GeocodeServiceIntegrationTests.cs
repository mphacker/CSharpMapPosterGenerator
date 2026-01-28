using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Integration;

/// <summary>
/// Integration tests for the <see cref="NominatimGeocodeService"/>.
/// </summary>
public sealed class GeocodeServiceIntegrationTests : IntegrationTestBase
{
    #region Sample Response Data

    /// <summary>
    /// Sample Nominatim API response for New York, USA.
    /// </summary>
    private const string NewYorkResponse = """
        [{"place_id":298085,"licence":"Data © OpenStreetMap contributors, ODbL 1.0.","osm_type":"relation","osm_id":175905,"lat":"40.7127281","lon":"-74.0060152","class":"boundary","type":"administrative","place_rank":8,"importance":0.8492144611,"addresstype":"city","name":"New York","display_name":"New York, United States"}]
        """;

    /// <summary>
    /// Sample Nominatim API response for Paris, France.
    /// </summary>
    private const string ParisResponse = """
        [{"place_id":282743,"licence":"Data © OpenStreetMap contributors, ODbL 1.0.","osm_type":"relation","osm_id":7444,"lat":"48.8588897","lon":"2.3200410","class":"boundary","type":"administrative","place_rank":12,"importance":0.8682754571,"addresstype":"city","name":"Paris","display_name":"Paris, Île-de-France, France"}]
        """;

    /// <summary>
    /// Sample Nominatim API response for an unknown location.
    /// </summary>
    private const string EmptyResponse = "[]";

    #endregion

    [Fact]
    public async Task GetCoordinatesAsync_WithCachedResponse_ReturnsCoordinatesFromCache()
    {
        // Arrange
        var expectedCoordinates = new Coordinates(40.7127281, -74.0060152);
        await SeedCacheAsync("geocode:new york:usa", expectedCoordinates);

        var mockHandler = CreateMockHandler(EmptyResponse); // Should not be called
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act
        var result = await service.GetCoordinatesAsync("New York", "USA");

        // Assert
        Assert.Equal(expectedCoordinates.Latitude, result.Latitude, precision: 6);
        Assert.Equal(expectedCoordinates.Longitude, result.Longitude, precision: 6);
        Assert.Empty(mockHandler.AllRequests); // Verify no HTTP request was made
    }

    [Fact]
    public async Task GetCoordinatesAsync_WithMockedHttpResponse_ParsesResponseCorrectly()
    {
        // Arrange
        var mockHandler = CreateMockHandler(NewYorkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act
        var result = await service.GetCoordinatesAsync("New York", "USA");

        // Assert
        Assert.Equal(40.7127281, result.Latitude, precision: 6);
        Assert.Equal(-74.0060152, result.Longitude, precision: 6);
        Assert.Single(mockHandler.AllRequests);
    }

    [Fact]
    public async Task GetCoordinatesAsync_AfterFetching_CachesResult()
    {
        // Arrange
        var mockHandler = CreateMockHandler(ParisResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act - First call
        var result1 = await service.GetCoordinatesAsync("Paris", "France");

        // Act - Second call (should use cache)
        var result2 = await service.GetCoordinatesAsync("Paris", "France");

        // Assert
        Assert.Equal(result1.Latitude, result2.Latitude, precision: 6);
        Assert.Equal(result1.Longitude, result2.Longitude, precision: 6);
        Assert.Single(mockHandler.AllRequests); // Only one HTTP request should have been made
    }

    [Fact]
    public async Task GetCoordinatesAsync_WithEmptyResponse_ThrowsGeocodingException()
    {
        // Arrange
        var mockHandler = CreateMockHandler(EmptyResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<GeocodingException>(
            () => service.GetCoordinatesAsync("NonExistentCity", "NonExistentCountry"));

        Assert.Contains("No geocoding results found", exception.Message);
    }

    [Fact]
    public async Task GetCoordinatesAsync_WithHttpError_ThrowsGeocodingException()
    {
        // Arrange
        var mockHandler = CreateMockHandler("Service Unavailable", System.Net.HttpStatusCode.ServiceUnavailable);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<GeocodingException>(
            () => service.GetCoordinatesAsync("London", "UK"));

        Assert.Contains("503", exception.Message);
    }

    [Fact]
    public async Task GetCoordinatesAsync_SetsCorrectUserAgent()
    {
        // Arrange
        var mockHandler = CreateMockHandler(NewYorkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act
        await service.GetCoordinatesAsync("New York", "USA");

        // Assert
        var request = mockHandler.LastRequest;
        Assert.NotNull(request);
        Assert.Contains("MapPosterGenerator", request.Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task GetCoordinatesAsync_EncodesQueryCorrectly()
    {
        // Arrange
        var mockHandler = CreateMockHandler(NewYorkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act
        await service.GetCoordinatesAsync("São Paulo", "Brazil");

        // Assert
        var request = mockHandler.LastRequest;
        Assert.NotNull(request?.RequestUri);
        Assert.Contains("nominatim.openstreetmap.org/search", request.RequestUri.ToString());
        Assert.Contains("format=json", request.RequestUri.Query);
    }

    [Fact]
    public async Task GetCoordinatesAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        var mockHandler = CreateMockHandler(NewYorkResponse);
        using var httpClient = new HttpClient(mockHandler);
        var service = new NominatimGeocodeService(CacheService, httpClient);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert - TaskCanceledException derives from OperationCanceledException
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetCoordinatesAsync("New York", "USA", cts.Token));
    }

    [SkippableFact]
    public async Task GetCoordinatesAsync_LiveApi_ReturnsValidCoordinates()
    {
        // Skip in CI or when network tests are disabled
        Skip.If(ShouldSkipNetworkTests, "Network tests are disabled in CI environment");

        // Arrange
        using var httpClient = new HttpClient();
        var service = new NominatimGeocodeService(CacheService, httpClient);

        // Act
        var result = await service.GetCoordinatesAsync("Seattle", "USA");

        // Assert - Seattle is approximately at 47.6° N, 122.3° W
        Assert.InRange(result.Latitude, 47.5, 47.7);
        Assert.InRange(result.Longitude, -122.5, -122.2);
    }
}
