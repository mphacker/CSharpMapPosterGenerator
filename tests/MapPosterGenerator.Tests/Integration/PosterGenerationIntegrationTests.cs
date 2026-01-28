using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Rendering;
using MapPosterGenerator.Core.Services;
using Moq;
using Xunit;

namespace MapPosterGenerator.Tests.Integration;

/// <summary>
/// Integration tests for the full poster generation pipeline.
/// Tests the <see cref="PosterGenerationService"/> with mocked dependencies.
/// </summary>
public sealed class PosterGenerationIntegrationTests : IntegrationTestBase
{
    #region Test Data

    /// <summary>
    /// Creates a test theme for integration testing.
    /// </summary>
    private static Theme CreateTestTheme() => new()
    {
        Name = "test-theme",
        Description = "Test Theme for Integration Tests",
        Background = Color.FromArgb(255, 245, 237, 228),
        Text = Color.FromArgb(255, 64, 48, 32),
        GradientColor = Color.FromArgb(255, 245, 237, 228),
        Water = Color.FromArgb(255, 160, 200, 220),
        Parks = Color.FromArgb(255, 180, 210, 150),
        RoadMotorway = Color.FromArgb(255, 180, 130, 100),
        RoadPrimary = Color.FromArgb(255, 160, 120, 90),
        RoadSecondary = Color.FromArgb(255, 140, 110, 80),
        RoadTertiary = Color.FromArgb(255, 120, 100, 70),
        RoadResidential = Color.FromArgb(255, 100, 90, 60),
        RoadDefault = Color.FromArgb(255, 80, 70, 50)
    };

    /// <summary>
    /// Creates test coordinates for New York.
    /// </summary>
    private static Coordinates CreateTestCoordinates() => new(40.7128, -74.0060);

    /// <summary>
    /// Creates test poster generation options.
    /// </summary>
    private static PosterGenerationOptions CreateTestOptions() => new()
    {
        City = "New York",
        Country = "USA",
        Theme = "test-theme",
        DistanceMeters = 5000,
        WidthInches = 12.0,
        HeightInches = 16.0,
        Format = OutputFormat.Png
    };

    /// <summary>
    /// Creates a minimal street network for testing.
    /// </summary>
    private static StreetNetwork CreateTestStreetNetwork()
    {
        var center = CreateTestCoordinates();
        var nodes = new[]
        {
            new StreetNode(1, 40.7128, -74.0060),
            new StreetNode(2, 40.7130, -74.0062),
            new StreetNode(3, 40.7132, -74.0058)
        };

        var edges = new[]
        {
            new StreetEdge(100, 1, 2, "primary", new List<long> { 1, 2 }.AsReadOnly(), "Broadway")
        };

        return new StreetNetwork(nodes, edges, center, 5000);
    }

    /// <summary>
    /// Creates an empty feature collection for testing.
    /// </summary>
    private static FeatureCollection CreateEmptyFeatureCollection(FeatureType type)
    {
        return new FeatureCollection(type, CreateTestCoordinates(), 5000);
    }

    #endregion

    #region Mock Setup Helpers

    /// <summary>
    /// Creates mocks for all dependencies of <see cref="PosterGenerationService"/>.
    /// </summary>
    private static (Mock<IGeocodeService> Geocode, Mock<ICoordinateParser> Parser, Mock<IThemeService> Theme,
        Mock<IStreetNetworkService> Streets, Mock<IFeatureService> Features, Mock<IProjectionService> Projection,
        Mock<IViewportService> Viewport, Mock<IPosterRenderer> Renderer, Mock<IOutputService> Output,
        Mock<IProgressReporter> Progress) CreateMocks()
    {
        var geocodeMock = new Mock<IGeocodeService>();
        var parserMock = new Mock<ICoordinateParser>();
        var themeMock = new Mock<IThemeService>();
        var streetsMock = new Mock<IStreetNetworkService>();
        var featuresMock = new Mock<IFeatureService>();
        var projectionMock = new Mock<IProjectionService>();
        var viewportMock = new Mock<IViewportService>();
        var rendererMock = new Mock<IPosterRenderer>();
        var outputMock = new Mock<IOutputService>();
        var progressMock = new Mock<IProgressReporter>();

        return (geocodeMock, parserMock, themeMock, streetsMock, featuresMock,
            projectionMock, viewportMock, rendererMock, outputMock, progressMock);
    }

    /// <summary>
    /// Sets up mocks with standard test data.
    /// </summary>
    private static void SetupStandardMocks(
        Mock<IGeocodeService> geocodeMock,
        Mock<IThemeService> themeMock,
        Mock<IStreetNetworkService> streetsMock,
        Mock<IFeatureService> featuresMock,
        Mock<IProjectionService> projectionMock,
        Mock<IViewportService> viewportMock,
        Mock<IOutputService> outputMock)
    {
        var coordinates = CreateTestCoordinates();
        var theme = CreateTestTheme();
        var streetNetwork = CreateTestStreetNetwork();
        var waterFeatures = CreateEmptyFeatureCollection(FeatureType.Water);
        var parkFeatures = CreateEmptyFeatureCollection(FeatureType.Parks);
        var projectedPoint = new ProjectedPoint(0, 0);
        var viewportBounds = new ViewportBounds(-5000, 5000, -5000, 5000);

        geocodeMock
            .Setup(x => x.GetCoordinatesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(coordinates);

        themeMock
            .Setup(x => x.LoadTheme(It.IsAny<string>()))
            .Returns(theme);

        themeMock
            .Setup(x => x.GetDefaultTheme())
            .Returns(theme);

        themeMock
            .Setup(x => x.GetAvailableThemes())
            .Returns(new List<string> { "test-theme" });

        streetsMock
            .Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(streetNetwork);

        featuresMock
            .Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), FeatureType.Water, It.IsAny<CancellationToken>()))
            .ReturnsAsync(waterFeatures);

        featuresMock
            .Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), FeatureType.Parks, It.IsAny<CancellationToken>()))
            .ReturnsAsync(parkFeatures);

        projectionMock
            .Setup(x => x.Project(It.IsAny<Coordinates>()))
            .Returns(projectedPoint);

        projectionMock
            .Setup(x => x.SetCenter(It.IsAny<Coordinates>()));

        viewportMock
            .Setup(x => x.CalculateCropBounds(It.IsAny<ProjectedPoint>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>()))
            .Returns(viewportBounds);

        outputMock
            .Setup(x => x.GenerateFilename(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<OutputFormat>()))
            .Returns("test_output.png");

        outputMock
            .Setup(x => x.GetOutputPath(It.IsAny<string>()))
            .Returns(Path.Combine(Path.GetTempPath(), "test_output.png"));

        outputMock
            .Setup(x => x.EnsurePostersDirectoryExists());
    }

    #endregion

    #region Pipeline Integration Tests

    [Fact]
    public async Task GenerateAsync_CallsAllServicesInCorrectOrder()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        var callOrder = new List<string>();

        mocks.Geocode.Setup(x => x.GetCoordinatesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Geocode"))
            .ReturnsAsync(CreateTestCoordinates());

        mocks.Streets.Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Streets"))
            .ReturnsAsync(CreateTestStreetNetwork());

        mocks.Features.Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), FeatureType.Water, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Water"))
            .ReturnsAsync(CreateEmptyFeatureCollection(FeatureType.Water));

        mocks.Features.Setup(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), FeatureType.Parks, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Parks"))
            .ReturnsAsync(CreateEmptyFeatureCollection(FeatureType.Parks));

        mocks.Renderer.Setup(x => x.Render(It.IsAny<PosterRenderContext>()))
            .Callback(() => callOrder.Add("Render"));

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act
        await service.GenerateAsync(options);

        // Assert - Verify all services were called
        mocks.Geocode.Verify(x => x.GetCoordinatesAsync("New York", "USA", It.IsAny<CancellationToken>()), Times.Once);
        mocks.Theme.Verify(x => x.LoadTheme("test-theme"), Times.Once);
        mocks.Streets.Verify(x => x.FetchAsync(It.IsAny<Coordinates>(), 5000, false, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Features.Verify(x => x.FetchAsync(It.IsAny<Coordinates>(), 5000, FeatureType.Water, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Features.Verify(x => x.FetchAsync(It.IsAny<Coordinates>(), 5000, FeatureType.Parks, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Renderer.Verify(x => x.Render(It.IsAny<PosterRenderContext>()), Times.Once);

        // Assert - Verify correct order
        Assert.Equal("Geocode", callOrder[0]);
        Assert.Equal("Streets", callOrder[1]);
        Assert.Contains("Water", callOrder);
        Assert.Contains("Parks", callOrder);
        Assert.Equal("Render", callOrder[^1]);
    }

    [Fact]
    public async Task GenerateAsync_WithExplicitCoordinates_SkipsGeocoding()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        mocks.Parser.Setup(x => x.Parse("40.7128"))
            .Returns(40.7128);
        mocks.Parser.Setup(x => x.Parse("-74.0060"))
            .Returns(-74.0060);

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = new PosterGenerationOptions
        {
            City = "New York",
            Country = "USA",
            Latitude = "40.7128",
            Longitude = "-74.0060",
            Theme = "test-theme"
        };

        // Act
        await service.GenerateAsync(options);

        // Assert - Geocoding should NOT be called
        mocks.Geocode.Verify(x => x.GetCoordinatesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        mocks.Parser.Verify(x => x.Parse(It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GenerateAsync_WithAllThemes_GeneratesMultiplePosters()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        var themes = new List<string> { "theme1", "theme2", "theme3" };
        mocks.Theme.Setup(x => x.GetAvailableThemes()).Returns(themes);
        mocks.Theme.Setup(x => x.LoadTheme(It.IsAny<string>())).Returns(CreateTestTheme());

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = new PosterGenerationOptions
        {
            City = "New York",
            Country = "USA",
            AllThemes = true
        };

        // Act
        await service.GenerateAsync(options);

        // Assert - Should render 3 times (once per theme)
        mocks.Renderer.Verify(x => x.Render(It.IsAny<PosterRenderContext>()), Times.Exactly(3));

        // Assert - Data fetching should only happen once
        mocks.Streets.Verify(x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_WithHighwaysOnly_PassesCorrectParameter()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = new PosterGenerationOptions
        {
            City = "New York",
            Country = "USA",
            Theme = "test-theme",
            HighwaysOnly = true
        };

        // Act
        await service.GenerateAsync(options);

        // Assert
        mocks.Streets.Verify(
            x => x.FetchAsync(It.IsAny<Coordinates>(), It.IsAny<double>(), true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        mocks.Geocode.Setup(x => x.GetCoordinatesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => service.GenerateAsync(options, cts.Token));
    }

    [Fact]
    public async Task GenerateAsync_ReportsProgressCorrectly()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        var progressMessages = new List<string>();

        mocks.Progress.Setup(x => x.ReportStatus(It.IsAny<string>()))
            .Callback<string>(msg => progressMessages.Add($"Status: {msg}"));
        mocks.Progress.Setup(x => x.ReportProgress(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
            .Callback<string, int, int>((msg, curr, total) => progressMessages.Add($"Progress: {msg} ({curr}/{total})"));
        mocks.Progress.Setup(x => x.ReportSuccess(It.IsAny<string>()))
            .Callback<string>(msg => progressMessages.Add($"Success: {msg}"));

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act
        await service.GenerateAsync(options);

        // Assert - Verify progress was reported
        Assert.NotEmpty(progressMessages);
        Assert.Contains(progressMessages, m => m.Contains("New York"));
        Assert.Contains(progressMessages, m => m.Contains("street network") || m.Contains("Fetching"));
    }

    [Fact]
    public async Task GenerateAsync_WithCustomDimensions_PassesDimensionsCorrectly()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        PosterRenderContext? capturedContext = null;
        mocks.Renderer.Setup(x => x.Render(It.IsAny<PosterRenderContext>()))
            .Callback<PosterRenderContext>(ctx => capturedContext = ctx);

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = new PosterGenerationOptions
        {
            City = "New York",
            Country = "USA",
            Theme = "test-theme",
            WidthInches = 18.0,
            HeightInches = 24.0
        };

        // Act
        await service.GenerateAsync(options);

        // Assert
        Assert.NotNull(capturedContext);
        Assert.Equal(18.0, capturedContext.WidthInches);
        Assert.Equal(24.0, capturedContext.HeightInches);
    }

    [Fact]
    public async Task GenerateAsync_SetsCorrectLabelsInRenderContext()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        PosterRenderContext? capturedContext = null;
        mocks.Renderer.Setup(x => x.Render(It.IsAny<PosterRenderContext>()))
            .Callback<PosterRenderContext>(ctx => capturedContext = ctx);

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = new PosterGenerationOptions
        {
            City = "New York",
            Country = "USA",
            CountryLabel = "United States",
            DisplayName = "NYC",
            Theme = "test-theme"
        };

        // Act
        await service.GenerateAsync(options);

        // Assert
        Assert.NotNull(capturedContext);
        Assert.Equal("NYC", capturedContext.CityName);
        Assert.Equal("United States", capturedContext.CountryLabel);
    }

    [Fact]
    public async Task GenerateAsync_EnsuresOutputDirectoryExists()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act
        await service.GenerateAsync(options);

        // Assert
        mocks.Output.Verify(x => x.EnsurePostersDirectoryExists(), Times.Once);
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task GenerateAsync_WithNullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var mocks = CreateMocks();
        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.GenerateAsync(null!));
    }

    [Fact]
    public async Task GenerateAsync_WhenGeocodingFails_ReportsError()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        mocks.Geocode.Setup(x => x.GetCoordinatesAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Core.Exceptions.GeocodingException("City", "Country", "Not found"));

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act & Assert
        await Assert.ThrowsAsync<Core.Exceptions.GeocodingException>(
            () => service.GenerateAsync(options));

        mocks.Progress.Verify(x => x.ReportError(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_WhenRenderingFails_ReportsError()
    {
        // Arrange
        var mocks = CreateMocks();
        SetupStandardMocks(mocks.Geocode, mocks.Theme, mocks.Streets, mocks.Features,
            mocks.Projection, mocks.Viewport, mocks.Output);

        mocks.Renderer.Setup(x => x.Render(It.IsAny<PosterRenderContext>()))
            .Throws(new Core.Exceptions.RenderException("Rendering failed"));

        var service = new PosterGenerationService(
            mocks.Geocode.Object, mocks.Parser.Object, mocks.Theme.Object,
            mocks.Streets.Object, mocks.Features.Object, mocks.Projection.Object,
            mocks.Viewport.Object, mocks.Renderer.Object, mocks.Output.Object,
            mocks.Progress.Object);

        var options = CreateTestOptions();

        // Act & Assert
        await Assert.ThrowsAsync<Core.Exceptions.RenderException>(
            () => service.GenerateAsync(options));

        mocks.Progress.Verify(x => x.ReportError(It.IsAny<string>()), Times.Once);
    }

    #endregion
}
