using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Defines the interface for rendering gradient fade overlays on a map poster.
/// </summary>
public interface IGradientRenderer
{
    /// <summary>
    /// Renders gradient fade overlays at the top and bottom of the map poster.
    /// Gradients are rendered at zorder=10 (above roads).
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void Render(SKCanvas canvas, PosterRenderContext context);

    /// <summary>
    /// Renders a vertical gradient at a specific location on the canvas.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="color">The gradient color (typically theme gradient_color).</param>
    /// <param name="location">The location of the gradient (Top or Bottom).</param>
    /// <param name="context">The render context containing dimensions.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderGradient(SKCanvas canvas, System.Drawing.Color color, GradientLocation location, PosterRenderContext context);
}

/// <summary>
/// Specifies the location of a gradient overlay on the poster.
/// </summary>
public enum GradientLocation
{
    /// <summary>
    /// Top gradient covering 75% to 100% of height, opaque at top.
    /// </summary>
    Top,

    /// <summary>
    /// Bottom gradient covering 0% to 25% of height, opaque at bottom.
    /// </summary>
    Bottom
}
