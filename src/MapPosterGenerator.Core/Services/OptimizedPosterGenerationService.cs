using System.Diagnostics;
using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Performance;
using MapPosterGenerator.Core.Rendering;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// High-performance poster generation service with async operations, 
/// parallel data fetching, and optimized rendering pipeline.
/// </summary>
public sealed class OptimizedPosterGenerationService : IPosterGenerationService
{
    private readonly IGeocodeService _geocodeService;
    private readonly ICoordinateParser _coordinateParser;
    private readonly IThemeService _themeService;
    private readonly IStreetNetworkService _streetNetworkService;
    private readonly IFeatureService _featureService;
    private readonly IProjectionService _projectionService;
    private readonly IViewportService _viewportService;
    private readonly IPosterRenderer _posterRenderer;
    private readonly IOutputService _outputService;
    private readonly IProgressReporter _progressReporter;

    /// <summary>
    /// Initializes a new instance of the <see cref="OptimizedPosterGenerationService"/> class.
    /// </summary>
    public OptimizedPosterGenerationService(
        IGeocodeService geocodeService,
        ICoordinateParser coordinateParser,
        IThemeService themeService,
        IStreetNetworkService streetNetworkService,
        IFeatureService featureService,
        IProjectionService projectionService,
        IViewportService viewportService,
        IPosterRenderer posterRenderer,
        IOutputService outputService,
        IProgressReporter progressReporter)
    {
        _geocodeService = geocodeService ?? throw new ArgumentNullException(nameof(geocodeService));
        _coordinateParser = coordinateParser ?? throw new ArgumentNullException(nameof(coordinateParser));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
        _streetNetworkService = streetNetworkService ?? throw new ArgumentNullException(nameof(streetNetworkService));
        _featureService = featureService ?? throw new ArgumentNullException(nameof(featureService));
        _projectionService = projectionService ?? throw new ArgumentNullException(nameof(projectionService));
        _viewportService = viewportService ?? throw new ArgumentNullException(nameof(viewportService));
        _posterRenderer = posterRenderer ?? throw new ArgumentNullException(nameof(posterRenderer));
        _outputService = outputService ?? throw new ArgumentNullException(nameof(outputService));
        _progressReporter = progressReporter ?? throw new ArgumentNullException(nameof(progressReporter));
    }

    /// <inheritdoc />
    public async Task GenerateAsync(PosterGenerationOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var overallStopwatch = Stopwatch.StartNew();

        try
        {
            // Step 1: Resolve coordinates
            _progressReporter.ReportStatus($"Generating poster for {options.EffectiveDisplayName}, {options.EffectiveCountryLabel}...");
            var coordinates = await ResolveCoordinatesAsync(options, cancellationToken).ConfigureAwait(false);
            _progressReporter.ReportSuccess($"Coordinates: {coordinates.Latitude:F4}° N, {Math.Abs(coordinates.Longitude):F4}° {(coordinates.Longitude >= 0 ? "E" : "W")}");

            // Step 2: Determine themes to generate
            var themes = GetThemesToGenerate(options);
            _progressReporter.ReportStatus($"Theme(s) to generate: {string.Join(", ", themes.Select(t => t.Name))}");

            // Step 3: Fetch geographic data in parallel for better performance
            var (streetNetwork, waterFeatures, parkFeatures) = await FetchGeographicDataParallelAsync(
                coordinates, options.DistanceMeters, options.HighwaysOnly, cancellationToken).ConfigureAwait(false);

            // Step 4: Project coordinates (synchronous, but fast)
            _progressReporter.ReportStatus("Projecting coordinates...");
            _projectionService.SetCenter(coordinates);
            var projectedCenter = _projectionService.Project(coordinates);

            // Step 5: Calculate viewport bounds
            var viewportBounds = _viewportService.CalculateCropBounds(
                projectedCenter, options.DistanceMeters, options.WidthInches, options.HeightInches);

            // Step 6: Ensure output directory exists
            _outputService.EnsurePostersDirectoryExists();

            // Step 7: Generate poster for each theme
            var totalThemes = themes.Count;
            for (var i = 0; i < totalThemes; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var theme = themes[i];
                if (totalThemes > 1)
                {
                    _progressReporter.ReportProgress($"Generating with theme '{theme.Name}'", i + 1, totalThemes);
                }
                else
                {
                    _progressReporter.ReportStatus($"Rendering with theme '{theme.Name}'...");
                }

                var renderStopwatch = Stopwatch.StartNew();

                await GeneratePosterForThemeAsync(
                    options, coordinates, theme, streetNetwork, waterFeatures, parkFeatures, viewportBounds, cancellationToken)
                    .ConfigureAwait(false);

                renderStopwatch.Stop();
                _progressReporter.ReportStatus($"Rendering completed in {renderStopwatch.ElapsedMilliseconds}ms");
            }

            overallStopwatch.Stop();
            var totalTime = overallStopwatch.Elapsed;

            _progressReporter.ReportSuccess(totalThemes > 1
                ? $"Successfully generated {totalThemes} posters in {totalTime.TotalSeconds:F1}s!"
                : $"Poster generation complete in {totalTime.TotalSeconds:F1}s!");
        }
        catch (OperationCanceledException)
        {
            _progressReporter.ReportWarning("Operation was cancelled.");
            throw;
        }
        catch (GeocodingException ex)
        {
            _progressReporter.ReportError($"Geocoding failed: {ex.Message}");
            throw;
        }
        catch (RenderException ex)
        {
            _progressReporter.ReportError($"Rendering failed: {ex.Message}");
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not GeocodingException and not RenderException)
        {
            _progressReporter.ReportError($"An unexpected error occurred: {ex.Message}");
            throw new InvalidOperationException($"Poster generation failed: {ex.Message}", ex);
        }
        finally
        {
            // Clean up rendering pools to free memory
            RenderingPools.ClearAll();
        }
    }

    /// <summary>
    /// Resolves coordinates from options or via geocoding.
    /// </summary>
    private async Task<Coordinates> ResolveCoordinatesAsync(PosterGenerationOptions options, CancellationToken cancellationToken)
    {
        if (options.HasExplicitCoordinates)
        {
            _progressReporter.ReportStatus("Parsing provided coordinates...");
            try
            {
                var latitude = _coordinateParser.Parse(options.Latitude!);
                var longitude = _coordinateParser.Parse(options.Longitude!);
                return new Coordinates(latitude, longitude);
            }
            catch (FormatException ex)
            {
                throw new GeocodingException($"Invalid coordinate format: {ex.Message}", ex);
            }
        }

        _progressReporter.ReportStatus($"Geocoding {options.City}, {options.Country}...");
        return await _geocodeService.GetCoordinatesAsync(options.City, options.Country, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the list of themes to generate posters for.
    /// </summary>
    private List<Theme> GetThemesToGenerate(PosterGenerationOptions options)
    {
        if (options.AllThemes)
        {
            var themeNames = _themeService.GetAvailableThemes();
            var themes = new List<Theme>(themeNames.Count);
            foreach (var themeName in themeNames)
            {
                try
                {
                    themes.Add(_themeService.LoadTheme(themeName));
                }
                catch (FileNotFoundException)
                {
                    _progressReporter.ReportWarning($"Theme '{themeName}' could not be loaded, skipping.");
                }
            }
            if (themes.Count == 0)
            {
                _progressReporter.ReportWarning("No themes found, using default theme.");
                themes.Add(_themeService.GetDefaultTheme());
            }
            return themes;
        }

        try
        {
            return [_themeService.LoadTheme(options.Theme)];
        }
        catch (FileNotFoundException)
        {
            _progressReporter.ReportWarning($"Theme '{options.Theme}' not found, using default theme.");
            return [_themeService.GetDefaultTheme()];
        }
    }

    /// <summary>
    /// Fetches geographic data with parallel requests for improved performance.
    /// </summary>
    private async Task<(StreetNetwork Streets, FeatureCollection Water, FeatureCollection Parks)> FetchGeographicDataParallelAsync(
        Coordinates coordinates, double radiusMeters, bool highwaysOnly, CancellationToken cancellationToken)
    {
        _progressReporter.ReportStatus("Fetching geographic data (parallel)...");
        var fetchStopwatch = Stopwatch.StartNew();

        // Start all fetch operations in parallel
        var streetNetworkTask = _streetNetworkService.FetchAsync(coordinates, radiusMeters, highwaysOnly, cancellationToken);
        var waterFeaturesTask = _featureService.FetchAsync(coordinates, radiusMeters, FeatureType.Water, cancellationToken);
        var parkFeaturesTask = _featureService.FetchAsync(coordinates, radiusMeters, FeatureType.Parks, cancellationToken);

        // Await all tasks together
        await Task.WhenAll(streetNetworkTask, waterFeaturesTask, parkFeaturesTask).ConfigureAwait(false);

        var streetNetwork = await streetNetworkTask.ConfigureAwait(false);
        var waterFeatures = await waterFeaturesTask.ConfigureAwait(false);
        var parkFeatures = await parkFeaturesTask.ConfigureAwait(false);

        fetchStopwatch.Stop();
        _progressReporter.ReportSuccess($"Fetched data in {fetchStopwatch.ElapsedMilliseconds}ms: " +
            $"{streetNetwork.Edges.Count} roads, {waterFeatures.Features.Count} water, {parkFeatures.Features.Count} parks");

        return (streetNetwork, waterFeatures, parkFeatures);
    }

    /// <summary>
    /// Generates a poster for a specific theme.
    /// </summary>
    private async Task GeneratePosterForThemeAsync(
        PosterGenerationOptions options,
        Coordinates coordinates,
        Theme theme,
        StreetNetwork streetNetwork,
        FeatureCollection waterFeatures,
        FeatureCollection parkFeatures,
        ViewportBounds viewportBounds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Generate output filename and path
        var filename = _outputService.GenerateFilename(options.EffectiveDisplayName, theme.Name, options.Format);
        var outputPath = _outputService.GetOutputPath(filename);

        // Create render context
        var renderContext = new PosterRenderContext(
            theme: theme,
            streetNetwork: streetNetwork,
            waterFeatures: waterFeatures,
            parkFeatures: parkFeatures,
            viewportBounds: viewportBounds,
            widthInches: options.WidthInches,
            heightInches: options.HeightInches,
            outputPath: outputPath)
        {
            CityName = options.EffectiveDisplayName,
            CountryLabel = options.EffectiveCountryLabel,
            CoordinatesLabel = FormatCoordinatesLabel(coordinates),
            HighwaysOnly = options.HighwaysOnly,
            FontCity = options.FontCity,
            FontCountry = options.FontCountry,
            FontCoordinates = options.FontCoordinates,
            FontAttribution = options.FontAttribution
        };

        // Render the poster (synchronous, but optimized)
        await Task.Run(() => _posterRenderer.Render(renderContext), cancellationToken).ConfigureAwait(false);

        _progressReporter.ReportSuccess($"Saved: {outputPath}");
    }

    /// <summary>
    /// Formats the coordinates label string.
    /// </summary>
    private static string FormatCoordinatesLabel(Coordinates coordinates)
    {
        var latDirection = coordinates.Latitude >= 0 ? "N" : "S";
        var lonDirection = coordinates.Longitude >= 0 ? "E" : "W";
        return $"{Math.Abs(coordinates.Latitude):F4}° {latDirection} / {Math.Abs(coordinates.Longitude):F4}° {lonDirection}";
    }
}
