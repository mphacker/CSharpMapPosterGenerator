namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Specifies the output format for the rendered poster.
/// </summary>
public enum OutputFormat
{
    /// <summary>
    /// PNG raster image format at 300 DPI.
    /// </summary>
    Png,

    /// <summary>
    /// SVG vector image format.
    /// </summary>
    Svg,

    /// <summary>
    /// PDF document format.
    /// </summary>
    Pdf
}
