namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for reporting progress during long-running operations.
/// </summary>
public interface IProgressReporter
{
    /// <summary>
    /// Reports progress for an operation with current and total step counts.
    /// </summary>
    /// <param name="message">Description of the current operation.</param>
    /// <param name="current">The current step number (1-based).</param>
    /// <param name="total">The total number of steps.</param>
    void ReportProgress(string message, int current, int total);

    /// <summary>
    /// Reports a general status message.
    /// </summary>
    /// <param name="message">The status message to display.</param>
    void ReportStatus(string message);

    /// <summary>
    /// Reports a success message.
    /// </summary>
    /// <param name="message">The success message to display.</param>
    void ReportSuccess(string message);

    /// <summary>
    /// Reports a warning message.
    /// </summary>
    /// <param name="message">The warning message to display.</param>
    void ReportWarning(string message);

    /// <summary>
    /// Reports an error message.
    /// </summary>
    /// <param name="message">The error message to display.</param>
    void ReportError(string message);
}
