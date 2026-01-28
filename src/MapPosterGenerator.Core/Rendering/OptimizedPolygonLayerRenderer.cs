using System.Buffers;
using System.Collections.Concurrent;
using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Performance;
using MapPosterGenerator.Core.Services;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// High-performance polygon renderer with parallel processing and object pooling.
/// Optimized for rendering large numbers of polygons efficiently.
/// </summary>
public sealed class OptimizedPolygonLayerRenderer : IPolygonLayerRenderer
{
    private readonly IProjectionService _projectionService;
    private readonly ParallelRenderingOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="OptimizedPolygonLayerRenderer"/> class.
    /// </summary>
    /// <param name="projectionService">The projection service for coordinate transformation.</param>
    /// <param name="options">Optional parallel rendering options.</param>
    public OptimizedPolygonLayerRenderer(
        IProjectionService projectionService,
        ParallelRenderingOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(projectionService);
        _projectionService = projectionService;
        _options = options ?? ParallelRenderingOptions.Default;
    }

    /// <inheritdoc />
    public void Render(SKCanvas canvas, FeatureCollection features, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(context);

        var color = features.FeatureType == FeatureType.Water
            ? context.Theme.Water
            : context.Theme.Parks;

        RenderFeaturesOptimized(canvas, features, context, color);
    }

    /// <inheritdoc />
    public void RenderWater(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        RenderFeaturesOptimized(canvas, context.WaterFeatures, context, context.Theme.Water);
    }

    /// <inheritdoc />
    public void RenderParks(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        RenderFeaturesOptimized(canvas, context.ParkFeatures, context, context.Theme.Parks);
    }

    /// <summary>
    /// Renders all features from a collection using optimized parallel processing.
    /// </summary>
    private void RenderFeaturesOptimized(
        SKCanvas canvas,
        FeatureCollection features,
        PosterRenderContext context,
        Color color)
    {
        if (!features.HasFeatures)
        {
            return;
        }

        var featureList = features.Features;
        var featureCount = featureList.Count;

        // Use parallel rendering for large feature sets
        if (_options.EnableParallelPolygons && featureCount >= _options.ParallelThreshold)
        {
            RenderFeaturesParallel(canvas, featureList, context, color);
        }
        else
        {
            RenderFeaturesSequential(canvas, featureList, context, color);
        }
    }

    /// <summary>
    /// Renders features sequentially with object pooling.
    /// </summary>
    private void RenderFeaturesSequential(
        SKCanvas canvas,
        IReadOnlyList<Feature> features,
        PosterRenderContext context,
        Color color)
    {
        using var pathHandle = RenderingPools.Paths.RentDisposable();
        using var paintHandle = RenderingPools.FillPaints.RentDisposable();

        var path = pathHandle.Value;
        var paint = paintHandle.Value;
        ConfigureFillPaint(paint, color);

        foreach (var feature in features)
        {
            if (feature.Geometry.IsEmpty)
            {
                continue;
            }

            RenderFeatureToPath(path, feature.Geometry, context);
            canvas.DrawPath(path, paint);
            path.Reset();
        }
    }

    /// <summary>
    /// Renders features in parallel, batching paths for thread safety.
    /// </summary>
    private void RenderFeaturesParallel(
        SKCanvas canvas,
        IReadOnlyList<Feature> features,
        PosterRenderContext context,
        Color color)
    {
        // Pre-build all paths in parallel (thread-safe operation)
        var pathData = new ConcurrentBag<SKPath>();

        Parallel.ForEach(
            Partitioner.Create(0, features.Count, _options.BatchSize),
            _options.ToParallelOptions(),
            range =>
            {
                // Each thread gets its own path from the pool
                var localPath = RenderingPools.Paths.Rent();

                try
                {
                    for (int i = range.Item1; i < range.Item2; i++)
                    {
                        var feature = features[i];
                        if (feature.Geometry.IsEmpty)
                        {
                            continue;
                        }

                        RenderFeatureToPath(localPath, feature.Geometry, context);

                        if (!localPath.IsEmpty)
                        {
                            // Create a copy for the bag since we're reusing localPath
                            var pathCopy = new SKPath(localPath);
                            pathData.Add(pathCopy);
                            localPath.Reset();
                        }
                    }
                }
                finally
                {
                    RenderingPools.Paths.Return(localPath);
                }
            });

        // Render all paths on the main thread (canvas operations must be single-threaded)
        using var paintHandle = RenderingPools.FillPaints.RentDisposable();
        var paint = paintHandle.Value;
        ConfigureFillPaint(paint, color);

        foreach (var path in pathData)
        {
            canvas.DrawPath(path, paint);
            path.Dispose();
        }
    }

    /// <summary>
    /// Renders a feature geometry to a path using optimized coordinate transformation.
    /// </summary>
    private void RenderFeatureToPath(SKPath path, FeatureGeometry geometry, PosterRenderContext context)
    {
        foreach (var polygon in geometry.Polygons)
        {
            RenderPolygonToPath(path, polygon, context);
        }
    }

    /// <summary>
    /// Renders a single polygon to the path.
    /// </summary>
    private void RenderPolygonToPath(
        SKPath path,
        IReadOnlyList<CoordinateRing> rings,
        PosterRenderContext context)
    {
        if (rings.Count == 0)
        {
            return;
        }

        // First ring is the outer boundary
        AddRingToPathOptimized(path, rings[0], context, isHole: false);

        // Subsequent rings are holes
        for (int i = 1; i < rings.Count; i++)
        {
            AddRingToPathOptimized(path, rings[i], context, isHole: true);
        }
    }

    /// <summary>
    /// Adds a coordinate ring to the path using optimized span-based coordinate transformation.
    /// </summary>
    private void AddRingToPathOptimized(
        SKPath path,
        CoordinateRing ring,
        PosterRenderContext context,
        bool isHole)
    {
        var coordCount = ring.Count;
        if (coordCount < 3)
        {
            return;
        }

        if (isHole)
        {
            path.FillType = SKPathFillType.EvenOdd;
        }

        // Use ArrayPool for coordinate buffers to reduce allocations
        var xBuffer = ArrayPool<float>.Shared.Rent(coordCount);
        var yBuffer = ArrayPool<float>.Shared.Rent(coordCount);

        try
        {
            // Transform all coordinates using span operations
            TransformCoordinatesSpan(ring.Coordinates, xBuffer.AsSpan(0, coordCount), yBuffer.AsSpan(0, coordCount), context);

            // Build path from transformed coordinates
            path.MoveTo(xBuffer[0], yBuffer[0]);
            for (int i = 1; i < coordCount; i++)
            {
                path.LineTo(xBuffer[i], yBuffer[i]);
            }
            path.Close();
        }
        finally
        {
            ArrayPool<float>.Shared.Return(xBuffer);
            ArrayPool<float>.Shared.Return(yBuffer);
        }
    }

    /// <summary>
    /// Transforms coordinates using span-based operations for better memory efficiency.
    /// </summary>
    private void TransformCoordinatesSpan(
        IReadOnlyList<GeometryCoordinate> coords,
        Span<float> canvasX,
        Span<float> canvasY,
        PosterRenderContext context)
    {
        var viewport = context.ViewportBounds;
        double scaleX = context.WidthPixels / viewport.Width;
        double scaleY = context.HeightPixels / viewport.Height;

        for (int i = 0; i < coords.Count; i++)
        {
            var coord = coords[i];
            var projected = _projectionService.ProjectPoint(coord.Latitude, coord.Longitude);

            canvasX[i] = (float)((projected.X - viewport.MinX) * scaleX);
            canvasY[i] = (float)((viewport.MaxY - projected.Y) * scaleY);
        }
    }

    /// <summary>
    /// Configures a paint object for fill rendering.
    /// </summary>
    private static void ConfigureFillPaint(SKPaint paint, Color color)
    {
        paint.Style = SKPaintStyle.Fill;
        paint.Color = new SKColor(color.R, color.G, color.B, color.A);
        paint.IsAntialias = true;
    }
}
