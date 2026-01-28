using MapPosterGenerator.Core.Services;
using Microsoft.Extensions.Logging;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// A decorator for <see cref="IProgressReporter"/> that logs rendering progress and status updates.
/// </summary>
#pragma warning disable CA1848 // Use the LoggerMessage delegates for performance - acceptable for decorator pattern
public sealed class LoggingProgressReporterDecorator : IProgressReporter
{
    private readonly IProgressReporter _innerReporter;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingProgressReporterDecorator"/> class.
    /// </summary>
    /// <param name="innerReporter">The underlying progress reporter to decorate.</param>
    /// <param name="logger">The logger for rendering progress.</param>
    public LoggingProgressReporterDecorator(IProgressReporter innerReporter, ILogger logger)
    {
        _innerReporter = innerReporter ?? throw new ArgumentNullException(nameof(innerReporter));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public void ReportProgress(string message, int current, int total)
    {
        _logger.LogDebug("Rendering progress: [{Current}/{Total}] {Message}", current, total, message);
        _innerReporter.ReportProgress(message, current, total);
    }

    /// <inheritdoc/>
    public void ReportStatus(string message)
    {
        _logger.LogDebug("Status: {Message}", message);
        _innerReporter.ReportStatus(message);
    }

    /// <inheritdoc/>
    public void ReportSuccess(string message)
    {
        _logger.LogInformation("Success: {Message}", message);
        _innerReporter.ReportSuccess(message);
    }

    /// <inheritdoc/>
    public void ReportWarning(string message)
    {
        _logger.LogWarning("Warning: {Message}", message);
        _innerReporter.ReportWarning(message);
    }

    /// <inheritdoc/>
    public void ReportError(string message)
    {
        _logger.LogError("Error: {Message}", message);
        _innerReporter.ReportError(message);
    }
}
#pragma warning restore CA1848
