using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Defines the interface for saving rendered posters to various output formats.
/// </summary>
public interface IOutputService
{
    /// <summary>
    /// Saves the rendered poster canvas to a file in the specified format.
    /// </summary>
    /// <param name="surface">The SkiaSharp surface containing the rendered poster.</param>
    /// <param name="outputPath">The file path where the output will be saved.</param>
    /// <param name="format">The output format (PNG, SVG, or PDF).</param>
    /// <returns>A task representing the asynchronous save operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="surface"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="outputPath"/> is null or whitespace.</exception>
    /// <exception cref="Exceptions.RenderException">Thrown when saving fails.</exception>
    Task SaveAsync(SKSurface surface, string outputPath, OutputFormat format);

    /// <summary>
    /// Generates an output filename based on city, theme, and current timestamp.
    /// </summary>
    /// <param name="city">The city name.</param>
    /// <param name="theme">The theme name.</param>
    /// <param name="format">The output format.</param>
    /// <returns>A filename in the format: {city}_{theme}_{yyyyMMdd_HHmmss}.{ext}</returns>
    string GenerateFilename(string city, string theme, OutputFormat format);

    /// <summary>
    /// Ensures the posters directory exists, creating it if necessary.
    /// </summary>
    void EnsurePostersDirectoryExists();

    /// <summary>
    /// Gets the full output path for a poster file.
    /// </summary>
    /// <param name="filename">The filename to place in the posters directory.</param>
    /// <returns>The full path to the output file.</returns>
    string GetOutputPath(string filename);
}
