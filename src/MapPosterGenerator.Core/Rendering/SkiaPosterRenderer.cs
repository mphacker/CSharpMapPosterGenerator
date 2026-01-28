using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Renders map posters using SkiaSharp for cross-platform raster and vector graphics.
/// </summary>
public sealed class SkiaPosterRenderer : IPosterRenderer
{
    /// <inheritdoc />
    public void Render(PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            switch (context.Format)
            {
                case OutputFormat.Png:
                    RenderPng(context);
                    break;
                case OutputFormat.Svg:
                    RenderSvg(context);
                    break;
                case OutputFormat.Pdf:
                    RenderPdf(context);
                    break;
                default:
                    throw new RenderException($"Unsupported output format: {context.Format}");
            }
        }
        catch (RenderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RenderException($"Failed to render poster: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Creates a canvas at the specified dimensions and fills it with the background color.
    /// </summary>
    /// <param name="context">The render context.</param>
    /// <param name="canvas">The canvas to draw on.</param>
    internal static void SetupCanvas(PosterRenderContext context, SKCanvas canvas)
    {
        var backgroundColor = ToSkColor(context.Theme.Background);
        canvas.Clear(backgroundColor);
    }

    /// <summary>
    /// Converts a System.Drawing.Color to an SKColor.
    /// </summary>
    /// <param name="color">The color to convert.</param>
    /// <returns>The equivalent SKColor.</returns>
    internal static SKColor ToSkColor(System.Drawing.Color color) =>
        new(color.R, color.G, color.B, color.A);

    private static void RenderPng(PosterRenderContext context)
    {
        var imageInfo = new SKImageInfo(context.WidthPixels, context.HeightPixels, SKColorType.Rgba8888, SKAlphaType.Premul);

        using var surface = SKSurface.Create(imageInfo);
        if (surface == null)
        {
            throw new RenderException("Failed to create rendering surface for PNG output.");
        }

        var canvas = surface.Canvas;
        SetupCanvas(context, canvas);

        // Save to file
        EnsureDirectoryExists(context.OutputPath);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.OpenWrite(context.OutputPath);
        data.SaveTo(stream);
    }

    private static void RenderSvg(PosterRenderContext context)
    {
        EnsureDirectoryExists(context.OutputPath);
        
        using var stream = File.Create(context.OutputPath);
        var bounds = new SKRect(0, 0, context.WidthPixels, context.HeightPixels);
        
        using var canvas = SKSvgCanvas.Create(bounds, stream);
        SetupCanvas(context, canvas);
    }

    private static void RenderPdf(PosterRenderContext context)
    {
        EnsureDirectoryExists(context.OutputPath);
        
        using var stream = File.Create(context.OutputPath);
        using var document = SKDocument.CreatePdf(stream, context.Dpi);
        
        if (document == null)
        {
            throw new RenderException("Failed to create PDF document.");
        }

        var pageSize = new SKSize(context.WidthPixels, context.HeightPixels);
        using var canvas = document.BeginPage(pageSize.Width, pageSize.Height);
        
        if (canvas == null)
        {
            throw new RenderException("Failed to begin PDF page.");
        }

        SetupCanvas(context, canvas);
        document.EndPage();
        document.Close();
    }

    private static void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
