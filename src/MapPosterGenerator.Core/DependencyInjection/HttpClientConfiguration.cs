using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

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
    /// Overpass queries can be slower due to data volume, so 60 seconds allows for complex queries.
    /// </summary>
    public static readonly TimeSpan OverpassTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Maximum number of retry attempts for transient failures.
    /// </summary>
    public const int MaxRetryAttempts = 5;

    /// <summary>
    /// Base delay for exponential backoff between retries.
    /// </summary>
    public static readonly TimeSpan BaseRetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Maximum delay cap for exponential backoff.
    /// </summary>
    public static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(60);

    /// <summary>
    /// HTTP status codes considered transient and eligible for retry.
    /// </summary>
    private static readonly HashSet<HttpStatusCode> TransientStatusCodes = new()
    {
        HttpStatusCode.RequestTimeout,        // 408
        HttpStatusCode.TooManyRequests,       // 429 - Rate limiting
        HttpStatusCode.InternalServerError,   // 500
        HttpStatusCode.BadGateway,            // 502
        HttpStatusCode.ServiceUnavailable,    // 503
        HttpStatusCode.GatewayTimeout         // 504
    };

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
        
        nominatimBuilder.AddResilienceHandler("nominatim-resilience", ConfigureNominatimResilience);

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
        
        overpassBuilder.AddResilienceHandler("overpass-resilience", ConfigureOverpassResilience);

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
    /// Uses exponential backoff with jitter for retries on transient failures.
    /// Respects Retry-After header for rate limiting.
    /// </summary>
    /// <param name="builder">The resilience pipeline builder to configure.</param>
    private static void ConfigureNominatimResilience(ResiliencePipelineBuilder<HttpResponseMessage> builder)
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = MaxRetryAttempts,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            Delay = BaseRetryDelay,
            MaxDelay = MaxRetryDelay,
            ShouldHandle = IsTransientError,
            DelayGenerator = GetRetryDelay,
            OnRetry = static args =>
            {
                Console.WriteLine($"  ⟳ Nominatim retry attempt {args.AttemptNumber + 1}/{MaxRetryAttempts} after {args.RetryDelay.TotalSeconds:F1}s delay...");
                return ValueTask.CompletedTask;
            }
        });

        builder.AddTimeout(TimeSpan.FromMinutes(2)); // Total timeout for all attempts
    }

    /// <summary>
    /// Configures resilience policies for Overpass requests.
    /// Uses exponential backoff with jitter and longer timeouts for larger data queries.
    /// Respects Retry-After header for rate limiting.
    /// </summary>
    /// <param name="builder">The resilience pipeline builder to configure.</param>
    private static void ConfigureOverpassResilience(ResiliencePipelineBuilder<HttpResponseMessage> builder)
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = MaxRetryAttempts,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            Delay = TimeSpan.FromSeconds(3), // Longer base delay for Overpass
            MaxDelay = TimeSpan.FromSeconds(90),
            ShouldHandle = IsTransientError,
            DelayGenerator = GetRetryDelay,
            OnRetry = static args =>
            {
                Console.WriteLine($"  ⟳ Overpass retry attempt {args.AttemptNumber + 1}/{MaxRetryAttempts} after {args.RetryDelay.TotalSeconds:F1}s delay...");
                return ValueTask.CompletedTask;
            }
        });

        builder.AddTimeout(TimeSpan.FromMinutes(5)); // Total timeout for all attempts
    }

    /// <summary>
    /// Determines if an error is transient and eligible for retry.
    /// </summary>
    private static ValueTask<bool> IsTransientError(RetryPredicateArguments<HttpResponseMessage> args)
    {
        // Retry on HTTP request exceptions (network errors, timeouts, etc.)
        if (args.Outcome.Exception is not null)
        {
            return ValueTask.FromResult(
                args.Outcome.Exception is HttpRequestException ||
                args.Outcome.Exception is TaskCanceledException ||
                args.Outcome.Exception is TimeoutException);
        }

        // Retry on transient HTTP status codes
        if (args.Outcome.Result is { } response)
        {
            return ValueTask.FromResult(TransientStatusCodes.Contains(response.StatusCode));
        }

        return ValueTask.FromResult(false);
    }

    /// <summary>
    /// Calculates the retry delay, respecting the Retry-After header if present.
    /// Falls back to exponential backoff with jitter if no Retry-After header.
    /// </summary>
    private static ValueTask<TimeSpan?> GetRetryDelay(RetryDelayGeneratorArguments<HttpResponseMessage> args)
    {
        // Check for Retry-After header in the response
        if (args.Outcome.Result?.Headers.RetryAfter is { } retryAfter)
        {
            TimeSpan? retryAfterDelay = null;

            // Retry-After can be either a delay in seconds or an HTTP date
            if (retryAfter.Delta.HasValue)
            {
                retryAfterDelay = retryAfter.Delta.Value;
            }
            else if (retryAfter.Date.HasValue)
            {
                var delay = retryAfter.Date.Value - DateTimeOffset.UtcNow;
                if (delay > TimeSpan.Zero)
                {
                    retryAfterDelay = delay;
                }
            }

            if (retryAfterDelay.HasValue)
            {
                // Cap the Retry-After delay to prevent extremely long waits
                var cappedDelay = retryAfterDelay.Value > MaxRetryDelay ? MaxRetryDelay : retryAfterDelay.Value;
                Console.WriteLine($"  ℹ Server requested retry after {retryAfterDelay.Value.TotalSeconds:F1}s (using {cappedDelay.TotalSeconds:F1}s)");
                return ValueTask.FromResult<TimeSpan?>(cappedDelay);
            }
        }

        // Return null to use the default exponential backoff with jitter
        return ValueTask.FromResult<TimeSpan?>(null);
    }
}
