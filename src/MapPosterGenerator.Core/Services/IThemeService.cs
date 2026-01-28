using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service interface for loading and managing color themes.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Gets a list of available theme names from the themes directory.
    /// </summary>
    /// <returns>A read-only list of theme names.</returns>
    IReadOnlyList<string> GetAvailableThemes();

    /// <summary>
    /// Loads a theme by name from the themes directory.
    /// </summary>
    /// <param name="themeName">The name of the theme to load.</param>
    /// <returns>The loaded <see cref="Theme"/>.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the theme file is not found.</exception>
    Theme LoadTheme(string themeName);

    /// <summary>
    /// Gets the default (terracotta) theme.
    /// </summary>
    /// <returns>The default <see cref="Theme"/>.</returns>
    Theme GetDefaultTheme();
}
