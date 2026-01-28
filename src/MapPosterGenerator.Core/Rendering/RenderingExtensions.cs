using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Extension methods for rendering interfaces to provide convenience methods.
/// </summary>
public static class RenderingExtensions
{
    /// <summary>
    /// Renders all typography elements on the canvas.
    /// </summary>
    /// <param name="renderer">The typography renderer.</param>
    /// <param name="canvas">The canvas to render on.</param>
    /// <param name="context">The render context.</param>
    public static void RenderAll(this ITypographyRenderer renderer, SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        renderer.Render(canvas, context);
    }

    /// <summary>
    /// Renders the top gradient overlay.
    /// </summary>
    /// <param name="renderer">The gradient renderer.</param>
    /// <param name="canvas">The canvas to render on.</param>
    /// <param name="context">The render context.</param>
    public static void RenderTopGradient(this IGradientRenderer renderer, SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        renderer.RenderGradient(canvas, context.Theme.GradientColor, GradientLocation.Top, context);
    }

    /// <summary>
    /// Renders the bottom gradient overlay.
    /// </summary>
    /// <param name="renderer">The gradient renderer.</param>
    /// <param name="canvas">The canvas to render on.</param>
    /// <param name="context">The render context.</param>
    public static void RenderBottomGradient(this IGradientRenderer renderer, SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        renderer.RenderGradient(canvas, context.Theme.GradientColor, GradientLocation.Bottom, context);
    }
}
