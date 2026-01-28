using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Defines the interface for rendering polygon feature layers (water, parks) on a map poster.
/// </summary>
public interface IPolygonLayerRenderer
{
    /// <summary>
    /// Renders polygon features onto the canvas.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="features">The feature collection containing polygons to render.</param>
    /// <param name="context">The render context containing theme and viewport information.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void Render(SKCanvas canvas, FeatureCollection features, PosterRenderContext context);

    /// <summary>
    /// Renders water features onto the canvas (zorder=1).
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing water features and theme.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void RenderWater(SKCanvas canvas, PosterRenderContext context);

    /// <summary>
    /// Renders park features onto the canvas (zorder=2).
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing park features and theme.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void RenderParks(SKCanvas canvas, PosterRenderContext context);
}
