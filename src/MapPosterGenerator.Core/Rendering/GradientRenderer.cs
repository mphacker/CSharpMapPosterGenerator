using System.Drawing;
using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Renders gradient fade overlays at the top and bottom of map posters using SkiaSharp.
/// Gradients create a smooth transition from transparent to opaque using the theme's gradient color.
/// </summary>
public sealed class GradientRenderer : IGradientRenderer
{
    /// <summary>
    /// The percentage of poster height covered by each gradient (25%).
    /// </summary>
    private const float GradientHeightPercentage = 0.25f;

    /// <inheritdoc />
    public void Render(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        var gradientColor = context.Theme.GradientColor;

        // Render bottom gradient (0% to 25% height, opaque at bottom)
        RenderGradient(canvas, gradientColor, GradientLocation.Bottom, context);

        // Render top gradient (75% to 100% height, opaque at top)
        RenderGradient(canvas, gradientColor, GradientLocation.Top, context);
    }

    /// <inheritdoc />
    public void RenderGradient(SKCanvas canvas, Color color, GradientLocation location, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        int width = context.WidthPixels;
        int height = context.HeightPixels;
        int gradientHeight = (int)(height * GradientHeightPercentage);

        SKPoint startPoint;
        SKPoint endPoint;
        SKRect rect;

        if (location == GradientLocation.Bottom)
        {
            // Bottom gradient: starts at 25% from bottom (transparent) and goes to bottom (opaque)
            int startY = height - gradientHeight;
            startPoint = new SKPoint(0, startY);  // Transparent at top of gradient area
            endPoint = new SKPoint(0, height);     // Opaque at bottom
            rect = new SKRect(0, startY, width, height);
        }
        else // Top
        {
            // Top gradient: starts at top (opaque) and goes to 25% from top (transparent)
            startPoint = new SKPoint(0, 0);               // Opaque at top
            endPoint = new SKPoint(0, gradientHeight);    // Transparent at bottom of gradient area
            rect = new SKRect(0, 0, width, gradientHeight);
        }

        var transparentColor = new SKColor(color.R, color.G, color.B, 0);
        var opaqueColor = new SKColor(color.R, color.G, color.B, 255);

        // Create gradient colors array
        // For bottom: transparent -> opaque (top to bottom)
        // For top: opaque -> transparent (top to bottom)
        var colors = location == GradientLocation.Bottom
            ? new[] { transparentColor, opaqueColor }
            : new[] { opaqueColor, transparentColor };

        using var shader = SKShader.CreateLinearGradient(
            startPoint,
            endPoint,
            colors,
            null,
            SKShaderTileMode.Clamp);

        using var paint = new SKPaint
        {
            Shader = shader,
            IsAntialias = true
        };

        canvas.DrawRect(rect, paint);
    }
}
