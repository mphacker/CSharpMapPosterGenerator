using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Defines the interface for rendering road network layers on a map poster.
/// </summary>
public interface IRoadLayerRenderer
{
    /// <summary>
    /// Renders the road network onto the canvas with hierarchical styling based on road classification.
    /// Roads are rendered above polygon layers (water, parks) with appropriate zorder.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing street network, theme, and viewport information.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void Render(SKCanvas canvas, PosterRenderContext context);

    /// <summary>
    /// Renders specific road segments onto the canvas.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="streetNetwork">The street network containing nodes and edges to render.</param>
    /// <param name="context">The render context containing theme and viewport information.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void RenderRoads(SKCanvas canvas, StreetNetwork streetNetwork, PosterRenderContext context);
}
