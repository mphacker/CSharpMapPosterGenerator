using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// A delegating handler that logs HTTP requests and responses at Debug level.
/// Used to capture all API interactions for diagnostic purposes.
/// </summary>
#pragma warning disable CA1848 // Use the LoggerMessage delegates for performance - acceptable for HTTP handler
public sealed class LoggingHttpMessageHandler : DelegatingHandler
{
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingHttpMessageHandler"/> class.
    /// </summary>
    /// <param name="logger">The logger for HTTP request/response logging.</param>
    public LoggingHttpMessageHandler(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingHttpMessageHandler"/> class with an inner handler.
    /// </summary>
    /// <param name="logger">The logger for HTTP request/response logging.</param>
    /// <param name="innerHandler">The inner handler to delegate to.</param>
    public LoggingHttpMessageHandler(ILogger logger, HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid().ToString("N")[..8];
        var stopwatch = Stopwatch.StartNew();

        // Log the request
        _logger.LogDebug(
            "[{RequestId}] API Request: {Method} {Uri}",
            requestId,
            request.Method,
            SanitizeUri(request.RequestUri));

        if (request.Content is not null && _logger.IsEnabled(LogLevel.Trace))
        {
            var contentPreview = await GetContentPreviewAsync(request.Content).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(contentPreview))
            {
                _logger.LogTrace("[{RequestId}] Request body preview: {Content}", requestId, contentPreview);
            }
        }

        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogDebug(
                "[{RequestId}] API Request FAILED after {ElapsedMs}ms: {ErrorMessage}",
                requestId,
                stopwatch.ElapsedMilliseconds,
                ex.Message);
            throw;
        }

        stopwatch.Stop();

        // Log the response
        _logger.LogDebug(
            "[{RequestId}] API Response: {StatusCode} ({ReasonPhrase}) in {ElapsedMs}ms",
            requestId,
            (int)response.StatusCode,
            response.ReasonPhrase,
            stopwatch.ElapsedMilliseconds);

        if (!response.IsSuccessStatusCode && response.Content is not null && _logger.IsEnabled(LogLevel.Debug))
        {
            var errorPreview = await GetContentPreviewAsync(response.Content).ConfigureAwait(false);
            if (!string.IsNullOrEmpty(errorPreview))
            {
                _logger.LogDebug("[{RequestId}] Error response body preview: {Content}", requestId, errorPreview);
            }
        }

        return response;
    }

    /// <summary>
    /// Sanitizes the URI for logging by removing potentially sensitive query parameters.
    /// </summary>
    private static string SanitizeUri(Uri? uri)
    {
        if (uri is null)
        {
            return "(null)";
        }

        // For most cases, return the full URI. Could be enhanced to redact sensitive params if needed.
        var uriString = uri.ToString();
        const int MaxUriLength = 200;
        return uriString.Length <= MaxUriLength ? uriString : uriString[..MaxUriLength] + "...";
    }

    /// <summary>
    /// Gets a preview of the HTTP content for logging purposes.
    /// </summary>
    private static async Task<string> GetContentPreviewAsync(HttpContent content)
    {
        try
        {
            // Only read content if it's small enough and supports seeking
            if (content.Headers.ContentLength.HasValue && content.Headers.ContentLength.Value > 1000)
            {
                return $"[Content too large: {content.Headers.ContentLength.Value} bytes]";
            }

            var preview = await content.ReadAsStringAsync().ConfigureAwait(false);
            const int MaxPreviewLength = 500;
            return preview.Length <= MaxPreviewLength ? preview : preview[..MaxPreviewLength] + "...";
        }
        catch
        {
            return "[Unable to read content]";
        }
    }
}
#pragma warning restore CA1848
