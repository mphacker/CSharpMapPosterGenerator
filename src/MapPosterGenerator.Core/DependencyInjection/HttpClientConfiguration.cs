using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// Configuration for HTTP clients used by the Map Poster Generator.
/// Provides named HttpClient instances with proper timeouts, headers, and retry policies.
/// </summary>
public static class HttpClientConfiguration
{
    /// <summary>
    /// Named client for Nominatim geocoding API requests.
    /// </summary>
    public const string NominatimClientName = "Nominatim";

    /// <summary>
    /// Named client for Overpass OSM data API requests.
    /// </summary>
    public const string OverpassClientName = "Overpass";

    /// <summary>
    /// Default User-Agent header for HTTP requests.
    /// Identifies the application to external APIs per their usage policies.
    /// </summary>
    public const string DefaultUserAgent = "MapPosterGenerator/1.0 (https://github.com/yourrepo)";

    /// <summary>
    /// Timeout for Nominatim (geocoding) requests.
    /// Nominatim is typically fast, so 10 seconds is sufficient.
    /// </summary>
    public static readonly TimeSpan NominatimTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Timeout for Overpass (OSM data) requests.
    /// Overpass queries can be slower due to data volume, so 30 seconds allows for complex queries.
    /// </summary>
    public static readonly TimeSpan OverpassTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Maximum number of retry attempts for transient failures.
    /// </summary>
    public const int MaxRetryAttempts = 3;

    /// <summary>
    /// Base delay for exponential backoff between retries.
    /// </summary>
    public static readonly TimeSpan BaseRetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Configures all HTTP clients with proper timeouts, headers, and retry policies
    /// using the <see cref="IHttpClientFactory"/> pattern.
    /// </summary>
    /// <param name="services">The service collection to add HTTP clients to.</param>
    /// <param name="enableLogging">Whether to enable HTTP request/response logging.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMapPosterHttpClients(this IServiceCollection services, bool enableLogging = false)
    {
        // Configure Nominatim HTTP client for geocoding
        var nominatimBuilder = services.AddHttpClient(NominatimClientName, ConfigureNominatimClient);
        
        if (enableLogging)
        {
            nominatimBuilder.AddHttpMessageHandler(sp =>
            {
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var logger = loggerFactory.CreateLogger(LoggingConfiguration.Categories.Api);
                return new LoggingHttpMessageHandler(logger);
            });
        }
        
        nominatimBuilder.AddStandardResilienceHandler(ConfigureNominatimResilience);

        // Configure Overpass HTTP client for OSM data
        var overpassBuilder = services.AddHttpClient(OverpassClientName, ConfigureOverpassClient);
        
        if (enableLogging)
        {
            overpassBuilder.AddHttpMessageHandler(sp =>
            {
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var logger = loggerFactory.CreateLogger(LoggingConfiguration.Categories.Api);
                return new LoggingHttpMessageHandler(logger);
            });
        }
        
        overpassBuilder.AddStandardResilienceHandler(ConfigureOverpassResilience);

        return services;
    }

    /// <summary>
    /// Configures the Nominatim HTTP client with appropriate timeout and headers.
    /// </summary>
    /// <param name="client">The HttpClient to configure.</param>
    private static void ConfigureNominatimClient(HttpClient client)
    {
        client.Timeout = NominatimTimeout;
        client.DefaultRequestHeaders.Add("User-Agent", DefaultUserAgent);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    /// <summary>
    /// Configures the Overpass HTTP client with appropriate timeout and headers.
    /// </summary>
    /// <param name="client">The HttpClient to configure.</param>
    private static void ConfigureOverpassClient(HttpClient client)
    {
        client.Timeout = OverpassTimeout;
        client.DefaultRequestHeaders.Add("User-Agent", DefaultUserAgent);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    /// <summary>
    /// Configures resilience policies for Nominatim requests.
    /// Uses exponential backoff for retries on transient failures.
    /// </summary>
    /// <param name="options">The resilience handler options to configure.</param>
    private static void ConfigureNominatimResilience(HttpStandardResilienceOptions options)
    {
        // Configure retry policy with exponential backoff
        options.Retry.MaxRetryAttempts = MaxRetryAttempts;
        options.Retry.Delay = BaseRetryDelay;
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.UseJitter = true;

        // Configure circuit breaker to prevent overwhelming failing service
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        options.CircuitBreaker.FailureRatio = 0.5;
        options.CircuitBreaker.MinimumThroughput = 5;
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);

        // Configure total request timeout (includes all retries)
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(60);

        // Configure attempt timeout (per single attempt)
        options.AttemptTimeout.Timeout = NominatimTimeout;
    }

    /// <summary>
    /// Configures resilience policies for Overpass requests.
    /// Uses exponential backoff with longer timeouts for larger data queries.
    /// </summary>
    /// <param name="options">The resilience handler options to configure.</param>
    private static void ConfigureOverpassResilience(HttpStandardResilienceOptions options)
    {
        // Configure retry policy with exponential backoff
        options.Retry.MaxRetryAttempts = MaxRetryAttempts;
        options.Retry.Delay = TimeSpan.FromSeconds(2); // Longer base delay for Overpass
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.UseJitter = true;

        // Configure circuit breaker to prevent overwhelming failing service
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
        options.CircuitBreaker.FailureRatio = 0.5;
        options.CircuitBreaker.MinimumThroughput = 3;
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

        // Configure total request timeout (includes all retries)
        // Overpass can take longer, allow more time
        options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(3);

        // Configure attempt timeout (per single attempt)
        options.AttemptTimeout.Timeout = OverpassTimeout;
    }
}
