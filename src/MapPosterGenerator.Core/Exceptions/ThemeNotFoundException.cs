namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when a requested theme cannot be found.
/// </summary>
public class ThemeNotFoundException : MapPosterException
{
    /// <summary>
    /// Gets the name of the theme that was not found.
    /// </summary>
    public string? ThemeName { get; }

    /// <summary>
    /// Gets the list of available themes, if known.
    /// </summary>
    public IReadOnlyList<string>? AvailableThemes { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class.
    /// </summary>
    public ThemeNotFoundException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public ThemeNotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public ThemeNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class with the theme name.
    /// </summary>
    /// <param name="themeName">The name of the theme that was not found.</param>
    /// <param name="message">The message that describes the error.</param>
    public ThemeNotFoundException(string themeName, string message)
        : base(message)
    {
        ThemeName = themeName;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class with theme details
    /// and available themes.
    /// </summary>
    /// <param name="themeName">The name of the theme that was not found.</param>
    /// <param name="availableThemes">The list of available themes.</param>
    /// <param name="message">The message that describes the error.</param>
    public ThemeNotFoundException(string themeName, IReadOnlyList<string> availableThemes, string message)
        : base(message)
    {
        ThemeName = themeName;
        AvailableThemes = availableThemes;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeNotFoundException"/> class with full details.
    /// </summary>
    /// <param name="themeName">The name of the theme that was not found.</param>
    /// <param name="availableThemes">The list of available themes.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public ThemeNotFoundException(string themeName, IReadOnlyList<string> availableThemes, string message, Exception innerException)
        : base(message, innerException)
    {
        ThemeName = themeName;
        AvailableThemes = availableThemes;
    }

    /// <summary>
    /// Creates a <see cref="ThemeNotFoundException"/> with a standard message format.
    /// </summary>
    /// <param name="themeName">The name of the theme that was not found.</param>
    /// <param name="availableThemes">The list of available themes.</param>
    /// <returns>A new <see cref="ThemeNotFoundException"/> instance.</returns>
    public static ThemeNotFoundException Create(string themeName, IReadOnlyList<string> availableThemes)
    {
        var availableList = availableThemes.Count > 0
            ? string.Join(", ", availableThemes)
            : "none";

        return new ThemeNotFoundException(
            themeName,
            availableThemes,
            $"Theme '{themeName}' was not found. Available themes: {availableList}");
    }
}
