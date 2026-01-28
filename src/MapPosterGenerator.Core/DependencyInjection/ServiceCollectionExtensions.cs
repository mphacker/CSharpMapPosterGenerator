using MapPosterGenerator.Core.Rendering;
using MapPosterGenerator.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// Extension methods for configuring Map Poster Generator services in an <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds all Map Poster Generator services to the specified <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="themesDirectory">Optional path to the themes directory.</param>
    /// <param name="fontsDirectory">Optional path to the fonts directory.</param>
    /// <param name="cacheDirectory">Optional path to the cache directory.</param>
    /// <param name="postersDirectory">Optional path to the posters output directory.</param>
    /// <param name="enableLogging">Whether to enable structured logging with decorators.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMapPosterGenerator(
        this IServiceCollection services,
        string? themesDirectory = null,
        string? fontsDirectory = null,
        string? cacheDirectory = null,
        string? postersDirectory = null,
        bool enableLogging = false)
    {
        // Register singleton services (stateful, shared across requests)
        services.AddSingletonServices(themesDirectory, fontsDirectory, cacheDirectory, enableLogging);

        // Register transient services (stateless, new instance per request)
        services.AddTransientServices(postersDirectory);

        // Register scoped services (per-operation lifetime)
        services.AddScopedServices(enableLogging);

        // Configure HTTP clients with resilience policies
        services.AddMapPosterHttpClients(enableLogging);

        return services;
    }

    /// <summary>
    /// Adds singleton services to the service collection.
    /// These services maintain state and are shared across the application lifetime.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="themesDirectory">Optional path to the themes directory.</param>
    /// <param name="fontsDirectory">Optional path to the fonts directory.</param>
    /// <param name="cacheDirectory">Optional path to the cache directory.</param>
    /// <param name="enableLogging">Whether to enable logging decorators.</param>
    /// <returns>The service collection for chaining.</returns>
    private static IServiceCollection AddSingletonServices(
        this IServiceCollection services,
        string? themesDirectory,
        string? fontsDirectory,
        string? cacheDirectory,
        bool enableLogging)
    {
        // ThemeService - loads and caches theme definitions
        var resolvedThemesDir = themesDirectory ?? Path.Combine(Directory.GetCurrentDirectory(), "themes");
        services.AddSingleton<IThemeService>(sp => new ThemeService(resolvedThemesDir));

        // FontService - loads and caches font typefaces
        services.AddSingleton<IFontService>(sp =>
        {
            var resolvedFontsDir = fontsDirectory ?? Path.Combine(Directory.GetCurrentDirectory(), "fonts");
            return new FontService(resolvedFontsDir, message => Console.Error.WriteLine($"Warning: {message}"));
        });

        // CacheService - file-based caching for API responses (with optional logging decorator)
        services.AddSingleton<ICacheService>(sp =>
        {
            ICacheService cacheService = new FileCacheService(cacheDirectory);
            
            if (enableLogging)
            {
                var loggerFactory = sp.GetService<ILoggerFactory>();
                if (loggerFactory is not null)
                {
                    var logger = loggerFactory.CreateLogger(LoggingConfiguration.Categories.Cache);
                    cacheService = new LoggingCacheServiceDecorator(cacheService, logger);
                }
            }
            
            return cacheService;
        });

        return services;
    }

    /// <summary>
    /// Adds transient services to the service collection.
    /// These services are stateless and a new instance is created for each request.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="postersDirectory">Optional path to the posters output directory.</param>
    /// <returns>The service collection for chaining.</returns>
    private static IServiceCollection AddTransientServices(
        this IServiceCollection services,
        string? postersDirectory)
    {
        // CoordinateParser - stateless parsing utility
        services.AddTransient<ICoordinateParser, CoordinateParser>();

        // ProjectionService - coordinate projection (scoped so SetCenter is shared across all services in same operation)
        services.AddScoped<IProjectionService, UtmProjectionService>();

        // ViewportService - viewport calculation (stateless)
        services.AddTransient<IViewportService, ViewportService>();

        // OutputService - file output (stateless)
        services.AddTransient<IOutputService>(sp => new OutputService(postersDirectory));

        // GeocodeService - uses HttpClient from factory
        services.AddTransient<IGeocodeService>(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var cacheService = sp.GetRequiredService<ICacheService>();
            var httpClient = httpClientFactory.CreateClient(HttpClientConfiguration.NominatimClientName);
            return new NominatimGeocodeService(cacheService, httpClient);
        });

        // StreetNetworkService - uses HttpClient from factory
        services.AddTransient<IStreetNetworkService>(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var cacheService = sp.GetRequiredService<ICacheService>();
            var httpClient = httpClientFactory.CreateClient(HttpClientConfiguration.OverpassClientName);
            return new OverpassStreetNetworkService(cacheService, httpClient);
        });

        // FeatureService - uses HttpClient from factory
        services.AddTransient<IFeatureService>(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var cacheService = sp.GetRequiredService<ICacheService>();
            var httpClient = httpClientFactory.CreateClient(HttpClientConfiguration.OverpassClientName);
            return new OverpassFeatureService(cacheService, httpClient);
        });

        return services;
    }

    /// <summary>
    /// Adds scoped services to the service collection.
    /// These services have per-operation lifetime.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="enableLogging">Whether to enable logging decorators.</param>
    /// <returns>The service collection for chaining.</returns>
    private static IServiceCollection AddScopedServices(this IServiceCollection services, bool enableLogging)
    {
        // Renderers - scoped to allow for per-operation state if needed
        services.AddScoped<IGradientRenderer, GradientRenderer>();
        services.AddScoped<ITypographyRenderer, TypographyRenderer>();

        // Use optimized renderers with parallel processing and object pooling
        services.AddScoped<IRoadLayerRenderer>(sp =>
        {
            var projectionService = sp.GetRequiredService<IProjectionService>();
            return new OptimizedRoadLayerRenderer(projectionService, Performance.ParallelRenderingOptions.Default);
        });

        services.AddScoped<IPolygonLayerRenderer>(sp =>
        {
            var projectionService = sp.GetRequiredService<IProjectionService>();
            return new OptimizedPolygonLayerRenderer(projectionService, Performance.ParallelRenderingOptions.Default);
        });

        // PosterRenderer - scoped, uses optimized renderer with full layer coordination
        services.AddScoped<IPosterRenderer>(sp =>
        {
            var polygonRenderer = sp.GetRequiredService<IPolygonLayerRenderer>();
            var roadRenderer = sp.GetRequiredService<IRoadLayerRenderer>();
            var gradientRenderer = sp.GetRequiredService<IGradientRenderer>();
            var typographyRenderer = sp.GetRequiredService<ITypographyRenderer>();
            return new OptimizedSkiaPosterRenderer(polygonRenderer, roadRenderer, gradientRenderer, typographyRenderer);
        });

        // PosterGenerationService - scoped, uses optimized service with parallel data fetching
        services.AddScoped<IPosterGenerationService>(sp =>
        {
            var geocodeService = sp.GetRequiredService<IGeocodeService>();
            var coordinateParser = sp.GetRequiredService<ICoordinateParser>();
            var themeService = sp.GetRequiredService<IThemeService>();
            var streetNetworkService = sp.GetRequiredService<IStreetNetworkService>();
            var featureService = sp.GetRequiredService<IFeatureService>();
            var projectionService = sp.GetRequiredService<IProjectionService>();
            var viewportService = sp.GetRequiredService<IViewportService>();
            var posterRenderer = sp.GetRequiredService<IPosterRenderer>();
            var outputService = sp.GetRequiredService<IOutputService>();
            var progressReporter = sp.GetRequiredService<IProgressReporter>();

            // Wrap progress reporter with logging decorator if enabled
            IProgressReporter effectiveReporter = progressReporter;
            if (enableLogging)
            {
                var loggerFactory = sp.GetService<ILoggerFactory>();
                if (loggerFactory is not null)
                {
                    var logger = loggerFactory.CreateLogger(LoggingConfiguration.Categories.Rendering);
                    effectiveReporter = new LoggingProgressReporterDecorator(progressReporter, logger);
                }
            }

            return new OptimizedPosterGenerationService(
                geocodeService,
                coordinateParser,
                themeService,
                streetNetworkService,
                featureService,
                projectionService,
                viewportService,
                posterRenderer,
                outputService,
                effectiveReporter);
        });

        return services;
    }

    /// <summary>
    /// Adds a custom progress reporter to the service collection.
    /// </summary>
    /// <typeparam name="TReporter">The type of progress reporter to register.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddProgressReporter<TReporter>(this IServiceCollection services)
        where TReporter : class, IProgressReporter
    {
        services.AddScoped<IProgressReporter, TReporter>();
        return services;
    }

    /// <summary>
    /// Adds a progress reporter instance to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="progressReporter">The progress reporter instance to use.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddProgressReporter(
        this IServiceCollection services,
        IProgressReporter progressReporter)
    {
        ArgumentNullException.ThrowIfNull(progressReporter);
        services.AddSingleton(progressReporter);
        return services;
    }
}
