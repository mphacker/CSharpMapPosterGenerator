using SkiaSharp;

namespace MapPosterGenerator.Core.Performance;

/// <summary>
/// Provides object pools for frequently allocated rendering objects.
/// These pools reduce GC pressure during rendering operations.
/// </summary>
public static class RenderingPools
{
    private const int DefaultPoolSize = 32;
    private const int PathPoolSize = 64;
    private const int PaintPoolSize = 32;

    /// <summary>
    /// Pool for SKPath objects used during polygon and road rendering.
    /// </summary>
    public static ObjectPool<SKPath> Paths { get; } = new(
        factory: () => new SKPath(),
        reset: path =>
        {
            path.Reset();
        },
        maxSize: PathPoolSize
    );

    /// <summary>
    /// Pool for SKPaint objects used for fill operations.
    /// </summary>
    public static ObjectPool<SKPaint> FillPaints { get; } = new(
        factory: () => new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        },
        reset: paint =>
        {
            paint.Color = SKColors.Transparent;
            paint.Style = SKPaintStyle.Fill;
            paint.IsAntialias = true;
            paint.Shader = null;
            paint.MaskFilter = null;
            paint.ColorFilter = null;
            paint.ImageFilter = null;
            paint.PathEffect = null;
        },
        maxSize: PaintPoolSize
    );

    /// <summary>
    /// Pool for SKPaint objects used for stroke operations.
    /// </summary>
    public static ObjectPool<SKPaint> StrokePaints { get; } = new(
        factory: () => new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            IsAntialias = true,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        },
        reset: paint =>
        {
            paint.Color = SKColors.Transparent;
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = 1.0f;
            paint.StrokeCap = SKStrokeCap.Round;
            paint.StrokeJoin = SKStrokeJoin.Round;
            paint.IsAntialias = true;
            paint.Shader = null;
            paint.MaskFilter = null;
            paint.ColorFilter = null;
            paint.ImageFilter = null;
            paint.PathEffect = null;
        },
        maxSize: PaintPoolSize
    );

    /// <summary>
    /// Pool for coordinate lists used during geometry processing.
    /// </summary>
    public static ObjectPool<List<SKPoint>> PointLists { get; } = new(
        factory: () => new List<SKPoint>(256),
        reset: list => list.Clear(),
        maxSize: DefaultPoolSize
    );

    /// <summary>
    /// Pool for generic float arrays used during rendering calculations.
    /// </summary>
    public static ObjectPool<float[]> FloatArrays { get; } = new(
        factory: () => new float[1024],
        reset: null, // No reset needed, values will be overwritten
        maxSize: DefaultPoolSize
    );

    /// <summary>
    /// Clears all rendering pools. Call during shutdown or when memory pressure is high.
    /// </summary>
    public static void ClearAll()
    {
        Paths.Clear();
        FillPaints.Clear();
        StrokePaints.Clear();
        PointLists.Clear();
        FloatArrays.Clear();
    }
}
