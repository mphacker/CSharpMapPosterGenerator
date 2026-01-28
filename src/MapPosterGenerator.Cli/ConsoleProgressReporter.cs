using MapPosterGenerator.Core.Services;

namespace MapPosterGenerator.Cli;

/// <summary>
/// Console-based implementation of <see cref="IProgressReporter"/> that displays
/// progress bars and colored status messages for long-running operations.
/// </summary>
public sealed class ConsoleProgressReporter : IProgressReporter
{
    private const int ProgressBarWidth = 30;
    private const char ProgressFilledChar = '█';
    private const char ProgressEmptyChar = '░';

    private const string SuccessSymbol = "✓";
    private const string WarningSymbol = "⚠";
    private const string ErrorSymbol = "✗";
    private const string InfoSymbol = "•";

    /// <summary>
    /// Reports progress for an operation with a visual progress bar.
    /// </summary>
    /// <param name="message">Description of the current operation.</param>
    /// <param name="current">The current step number (1-based).</param>
    /// <param name="total">The total number of steps.</param>
    public void ReportProgress(string message, int current, int total)
    {
        if (total <= 0)
        {
            ReportStatus(message);
            return;
        }

        var percentage = (double)current / total;
        var filledWidth = (int)(percentage * ProgressBarWidth);
        var emptyWidth = ProgressBarWidth - filledWidth;

        var progressBar = new string(ProgressFilledChar, filledWidth) +
                          new string(ProgressEmptyChar, emptyWidth);

        var percentText = $"{percentage * 100:F0}%".PadLeft(4);

        WriteColored($"[{progressBar}] {percentText} ", ConsoleColor.Cyan);
        WriteColored($"({current}/{total}) ", ConsoleColor.DarkGray);
        Console.WriteLine(message);
    }

    /// <summary>
    /// Reports a general status message with an info indicator.
    /// </summary>
    /// <param name="message">The status message to display.</param>
    public void ReportStatus(string message)
    {
        WriteColored($"{InfoSymbol} ", ConsoleColor.Cyan);
        Console.WriteLine(message);
    }

    /// <summary>
    /// Reports a success message with a green checkmark indicator.
    /// </summary>
    /// <param name="message">The success message to display.</param>
    public void ReportSuccess(string message)
    {
        WriteColored($"{SuccessSymbol} ", ConsoleColor.Green);
        Console.WriteLine(message);
    }

    /// <summary>
    /// Reports a warning message with a yellow warning indicator.
    /// </summary>
    /// <param name="message">The warning message to display.</param>
    public void ReportWarning(string message)
    {
        WriteColored($"{WarningSymbol} ", ConsoleColor.Yellow);
        Console.WriteLine(message);
    }

    /// <summary>
    /// Reports an error message with a red error indicator.
    /// </summary>
    /// <param name="message">The error message to display.</param>
    public void ReportError(string message)
    {
        WriteColored($"{ErrorSymbol} ", ConsoleColor.Red);
        WriteLineColored(message, ConsoleColor.Red);
    }

    /// <summary>
    /// Reports progress for the three standard fetch steps: street network, water, and parks.
    /// </summary>
    /// <param name="step">The step identifier: "streets", "water", or "parks".</param>
    /// <param name="status">The status of the step: "start", "complete", or "error".</param>
    public void ReportFetchStep(string step, string status)
    {
        var stepNumber = step.ToLowerInvariant() switch
        {
            "streets" or "street network" => 1,
            "water" => 2,
            "parks" => 3,
            _ => 0
        };

        var stepDescription = step.ToLowerInvariant() switch
        {
            "streets" or "street network" => "Fetching street network data",
            "water" => "Fetching water features",
            "parks" => "Fetching parks and green spaces",
            _ => $"Processing {step}"
        };

        if (status.Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            ReportProgress(stepDescription, stepNumber, 3);
        }
        else if (status.Equals("complete", StringComparison.OrdinalIgnoreCase))
        {
            ReportSuccess($"{stepDescription} - Complete");
        }
        else if (status.Equals("error", StringComparison.OrdinalIgnoreCase))
        {
            ReportError($"{stepDescription} - Failed");
        }
    }

    private static void WriteColored(string text, ConsoleColor color)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = originalColor;
    }

    private static void WriteLineColored(string text, ConsoleColor color)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = originalColor;
    }
}
