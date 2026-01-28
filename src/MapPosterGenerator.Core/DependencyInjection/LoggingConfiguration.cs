using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// Configuration for the logging infrastructure used by Map Poster Generator.
/// Provides console logging with configurable levels and verbose mode support.
/// </summary>
public static class LoggingConfiguration
{
    /// <summary>
    /// Adds logging services to the specified <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="services">The service collection to add logging services to.</param>
    /// <param name="verbose">When true, sets minimum log level to Debug; otherwise, sets to Information.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMapPosterLogging(
        this IServiceCollection services,
        bool verbose = false)
    {
        var minimumLevel = verbose ? LogLevel.Debug : LogLevel.Information;

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(minimumLevel);
            builder.AddSimpleConsole(options =>
            {
                options.SingleLine = true;
                options.TimestampFormat = "[HH:mm:ss] ";
                options.IncludeScopes = false;
            });

            // Configure log levels for specific categories
            builder.AddFilter("MapPosterGenerator", minimumLevel);
            builder.AddFilter("System.Net.Http", verbose ? LogLevel.Debug : LogLevel.Warning);
            builder.AddFilter("Microsoft", LogLevel.Warning);
        });

        return services;
    }

    /// <summary>
    /// Log category names used throughout the application.
    /// </summary>
    public static class Categories
    {
        /// <summary>Category for API request/response logging.</summary>
        public const string Api = "MapPosterGenerator.Api";

        /// <summary>Category for cache operations logging.</summary>
        public const string Cache = "MapPosterGenerator.Cache";

        /// <summary>Category for rendering progress logging.</summary>
        public const string Rendering = "MapPosterGenerator.Rendering";

        /// <summary>Category for geocoding operations logging.</summary>
        public const string Geocoding = "MapPosterGenerator.Geocoding";

        /// <summary>Category for street network operations logging.</summary>
        public const string StreetNetwork = "MapPosterGenerator.StreetNetwork";

        /// <summary>Category for feature operations (water, parks) logging.</summary>
        public const string Features = "MapPosterGenerator.Features";
    }
}
