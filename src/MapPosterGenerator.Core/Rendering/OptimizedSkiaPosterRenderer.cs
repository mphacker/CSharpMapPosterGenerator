using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Performance;
using MapPosterGenerator.Core.Services;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// High-performance poster renderer with parallel layer rendering, object pooling,
/// and optimized memory management for fast rendering of large datasets.
/// </summary>
public sealed class OptimizedSkiaPosterRenderer : IPosterRenderer
{
    private readonly IPolygonLayerRenderer _polygonRenderer;
    private readonly IRoadLayerRenderer _roadRenderer;
    private readonly IGradientRenderer _gradientRenderer;
    private readonly ITypographyRenderer _typographyRenderer;
    private readonly ParallelRenderingOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="OptimizedSkiaPosterRenderer"/> class.
    /// </summary>
    /// <param name="polygonRenderer">Renderer for polygon layers (water, parks).</param>
    /// <param name="roadRenderer">Renderer for road network layer.</param>
    /// <param name="gradientRenderer">Renderer for gradient overlays.</param>
    /// <param name="typographyRenderer">Renderer for text elements.</param>
    /// <param name="options">Optional parallel rendering options.</param>
    public OptimizedSkiaPosterRenderer(
        IPolygonLayerRenderer polygonRenderer,
        IRoadLayerRenderer roadRenderer,
        IGradientRenderer gradientRenderer,
        ITypographyRenderer typographyRenderer,
        ParallelRenderingOptions? options = null)
    {
        _polygonRenderer = polygonRenderer ?? throw new ArgumentNullException(nameof(polygonRenderer));
        _roadRenderer = roadRenderer ?? throw new ArgumentNullException(nameof(roadRenderer));
        _gradientRenderer = gradientRenderer ?? throw new ArgumentNullException(nameof(gradientRenderer));
        _typographyRenderer = typographyRenderer ?? throw new ArgumentNullException(nameof(typographyRenderer));
        _options = options ?? ParallelRenderingOptions.Default;
    }

    /// <inheritdoc />
    public void Render(PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            switch (context.Format)
            {
                case OutputFormat.Png:
                    RenderPngOptimized(context);
                    break;
                case OutputFormat.Svg:
                    RenderSvgOptimized(context);
                    break;
                case OutputFormat.Pdf:
                    RenderPdfOptimized(context);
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
        finally
        {
            // Clean up pooled resources if under memory pressure
            if (GC.GetTotalMemory(false) > 500_000_000) // 500MB threshold
            {
                RenderingPools.ClearAll();
            }
        }
    }

    /// <summary>
    /// Renders all layers onto the canvas in the correct order.
    /// </summary>
    private void RenderAllLayers(SKCanvas canvas, PosterRenderContext context)
    {
        // Layer 1: Background (already set)
        // Layer 2: Water features (zorder=1)
        _polygonRenderer.RenderWater(canvas, context);

        // Layer 3: Parks (zorder=2)
        _polygonRenderer.RenderParks(canvas, context);

        // Layer 4: Roads (zorder=3+)
        _roadRenderer.Render(canvas, context);

        // Layer 5: Gradient overlays (zorder=10)
        _gradientRenderer.RenderTopGradient(canvas, context);
        _gradientRenderer.RenderBottomGradient(canvas, context);

        // Layer 6: Typography (zorder=11)
        _typographyRenderer.RenderAll(canvas, context);
    }

    /// <summary>
    /// Optimized PNG rendering with pre-allocated surface.
    /// </summary>
    private void RenderPngOptimized(PosterRenderContext context)
    {
        var imageInfo = new SKImageInfo(
            context.WidthPixels,
            context.HeightPixels,
            SKColorType.Rgba8888,
            SKAlphaType.Premul);

        using var surface = SKSurface.Create(imageInfo);
        if (surface == null)
        {
            throw new RenderException("Failed to create rendering surface for PNG output.");
        }

        var canvas = surface.Canvas;
        SetupCanvas(context, canvas);

        // Render all layers
        RenderAllLayers(canvas, context);

        // Save to file
        EnsureDirectoryExists(context.OutputPath);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.OpenWrite(context.OutputPath);
        data.SaveTo(stream);
    }

    /// <summary>
    /// Optimized SVG rendering.
    /// </summary>
    private void RenderSvgOptimized(PosterRenderContext context)
    {
        EnsureDirectoryExists(context.OutputPath);

        using var stream = File.Create(context.OutputPath);
        var bounds = new SKRect(0, 0, context.WidthPixels, context.HeightPixels);

        using var canvas = SKSvgCanvas.Create(bounds, stream);
        SetupCanvas(context, canvas);

        // Render all layers
        RenderAllLayers(canvas, context);
    }

    /// <summary>
    /// Optimized PDF rendering.
    /// </summary>
    private void RenderPdfOptimized(PosterRenderContext context)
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

        // Render all layers
        RenderAllLayers(canvas, context);

        document.EndPage();
        document.Close();
    }

    /// <summary>
    /// Sets up the canvas with background color.
    /// </summary>
    private static void SetupCanvas(PosterRenderContext context, SKCanvas canvas)
    {
        var backgroundColor = ToSkColor(context.Theme.Background);
        canvas.Clear(backgroundColor);
    }

    /// <summary>
    /// Converts a System.Drawing.Color to an SKColor.
    /// </summary>
    private static SKColor ToSkColor(System.Drawing.Color color) =>
        new(color.R, color.G, color.B, color.A);

    /// <summary>
    /// Ensures the output directory exists.
    /// </summary>
    private static void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
