using SkiaSharp;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service interface for loading and managing fonts used in poster rendering.
/// </summary>
public interface IFontService
{
    /// <summary>
    /// Loads a font typeface from the specified font file path.
    /// </summary>
    /// <param name="fontPath">The path to the font file (e.g., "Roboto-Bold.ttf").</param>
    /// <returns>The loaded <see cref="SKTypeface"/>, or a fallback typeface if not found.</returns>
    SKTypeface LoadFont(string fontPath);

    /// <summary>
    /// Checks if all required Roboto fonts are available in the fonts directory.
    /// </summary>
    /// <returns><c>true</c> if all required fonts exist; otherwise, <c>false</c>.</returns>
    bool AreFontsAvailable();

    /// <summary>
    /// Gets the font collection containing all loaded fonts.
    /// </summary>
    /// <returns>An <see cref="SKFontManager"/> instance with the loaded fonts.</returns>
    SKFontManager GetFontCollection();

    /// <summary>
    /// Gets the Roboto Bold typeface for city names and headings.
    /// </summary>
    /// <returns>The Roboto Bold typeface or a fallback.</returns>
    SKTypeface GetBoldTypeface();

    /// <summary>
    /// Gets the Roboto Regular typeface for coordinates.
    /// </summary>
    /// <returns>The Roboto Regular typeface or a fallback.</returns>
    SKTypeface GetRegularTypeface();

    /// <summary>
    /// Gets the Roboto Light typeface for country names and attribution.
    /// </summary>
    /// <returns>The Roboto Light typeface or a fallback.</returns>
    SKTypeface GetLightTypeface();
}
