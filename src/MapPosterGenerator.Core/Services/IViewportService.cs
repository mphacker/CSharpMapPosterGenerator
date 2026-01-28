using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service for calculating viewport bounds to maintain poster aspect ratio.
/// </summary>
public interface IViewportService
{
    /// <summary>
    /// Calculates the crop bounds for the map viewport based on the center point,
    /// radius, and desired figure dimensions while maintaining the correct aspect ratio.
    /// </summary>
    /// <param name="center">The center point in projected (metric) coordinates.</param>
    /// <param name="radius">The requested radius in meters from the center point.</param>
    /// <param name="figureWidth">The width of the figure/poster in inches.</param>
    /// <param name="figureHeight">The height of the figure/poster in inches.</param>
    /// <returns>The calculated viewport bounds in projected (metric) coordinates.</returns>
    /// <remarks>
    /// The calculation adjusts the viewport to match the aspect ratio of the figure dimensions:
    /// <list type="bullet">
    /// <item><description>For landscape orientation (aspect &gt; 1): height is reduced to width / aspect</description></item>
    /// <item><description>For portrait orientation: width is reduced to height × aspect</description></item>
    /// </list>
    /// A distance compensation factor may be applied to ensure the requested area is fully visible.
    /// </remarks>
    ViewportBounds CalculateCropBounds(ProjectedPoint center, double radius, double figureWidth, double figureHeight);
}
