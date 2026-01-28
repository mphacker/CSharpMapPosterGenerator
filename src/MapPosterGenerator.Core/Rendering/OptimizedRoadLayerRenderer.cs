using System.Buffers;
using System.Collections.Concurrent;
using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Performance;
using MapPosterGenerator.Core.Services;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// High-performance road renderer with parallel processing and object pooling.
/// Optimized for rendering large numbers of road segments efficiently.
/// </summary>
public sealed class OptimizedRoadLayerRenderer : IRoadLayerRenderer
{
    private readonly IProjectionService _projectionService;
    private readonly ParallelRenderingOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="OptimizedRoadLayerRenderer"/> class.
    /// </summary>
    /// <param name="projectionService">The projection service for coordinate transformation.</param>
    /// <param name="options">Optional parallel rendering options.</param>
    public OptimizedRoadLayerRenderer(
        IProjectionService projectionService,
        ParallelRenderingOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(projectionService);
        _projectionService = projectionService;
        _options = options ?? ParallelRenderingOptions.Default;
    }

    /// <inheritdoc />
    public void Render(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        RenderRoads(canvas, context.StreetNetwork, context);
    }

    /// <inheritdoc />
    public void RenderRoads(SKCanvas canvas, StreetNetwork streetNetwork, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(streetNetwork);
        ArgumentNullException.ThrowIfNull(context);

        if (streetNetwork.Edges.Count == 0)
        {
            return;
        }

        // Group edges by road category for efficient rendering
        var edgesByCategory = GroupEdgesByCategoryOptimized(streetNetwork.Edges);

        // Render roads in zorder: Default first, Motorway last (on top)
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Default);
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Residential);
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Tertiary);
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Secondary);
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Primary);
        RenderCategoryRoadsOptimized(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Motorway);
    }

    /// <summary>
    /// Groups edges by road category using optimized allocation.
    /// </summary>
    private static Dictionary<RoadCategory, List<StreetEdge>> GroupEdgesByCategoryOptimized(IReadOnlyList<StreetEdge> edges)
    {
        // Pre-allocate with estimated sizes
        var grouped = new Dictionary<RoadCategory, List<StreetEdge>>(6);

        foreach (var edge in edges)
        {
            var category = RoadClassifier.GetRoadCategory(edge.HighwayType);

            if (!grouped.TryGetValue(category, out var list))
            {
                // Estimate initial capacity based on typical road distributions
                int estimatedCapacity = category switch
                {
                    RoadCategory.Residential => edges.Count / 2, // Usually the most common
                    RoadCategory.Default => edges.Count / 4,
                    _ => edges.Count / 8
                };
                list = new List<StreetEdge>(estimatedCapacity);
                grouped[category] = list;
            }

            list.Add(edge);
        }

        return grouped;
    }

    /// <summary>
    /// Renders all roads of a specific category with optimized path generation.
    /// </summary>
    private void RenderCategoryRoadsOptimized(
        SKCanvas canvas,
        StreetNetwork streetNetwork,
        PosterRenderContext context,
        Dictionary<RoadCategory, List<StreetEdge>> edgesByCategory,
        RoadCategory category)
    {
        if (!edgesByCategory.TryGetValue(category, out var edges) || edges.Count == 0)
        {
            return;
        }

        var color = RoadClassifier.GetColor(category, context.Theme);
        var width = RoadClassifier.GetWidth(category, context.HighwaysOnly);

        // Use parallel rendering for large edge sets
        if (_options.EnableParallelRoads && edges.Count >= _options.ParallelThreshold)
        {
            RenderEdgesParallel(canvas, streetNetwork, edges, context, color, width);
        }
        else
        {
            RenderEdgesSequential(canvas, streetNetwork, edges, context, color, width);
        }
    }

    /// <summary>
    /// Renders edges sequentially with object pooling.
    /// </summary>
    private void RenderEdgesSequential(
        SKCanvas canvas,
        StreetNetwork streetNetwork,
        List<StreetEdge> edges,
        PosterRenderContext context,
        Color color,
        double width)
    {
        using var pathHandle = RenderingPools.Paths.RentDisposable();
        using var paintHandle = RenderingPools.StrokePaints.RentDisposable();

        var path = pathHandle.Value;
        var paint = paintHandle.Value;
        ConfigureStrokePaint(paint, color, width);

        foreach (var edge in edges)
        {
            RenderEdgeToPath(path, streetNetwork, edge, context);
            if (!path.IsEmpty)
            {
                canvas.DrawPath(path, paint);
                path.Reset();
            }
        }
    }

    /// <summary>
    /// Renders edges in parallel, batching paths for thread safety.
    /// </summary>
    private void RenderEdgesParallel(
        SKCanvas canvas,
        StreetNetwork streetNetwork,
        List<StreetEdge> edges,
        PosterRenderContext context,
        Color color,
        double width)
    {
        // Pre-build all paths in parallel (thread-safe operation)
        var pathData = new ConcurrentBag<SKPath>();

        Parallel.ForEach(
            Partitioner.Create(0, edges.Count, _options.BatchSize),
            _options.ToParallelOptions(),
            range =>
            {
                var localPath = RenderingPools.Paths.Rent();

                try
                {
                    for (int i = range.Item1; i < range.Item2; i++)
                    {
                        var edge = edges[i];
                        RenderEdgeToPath(localPath, streetNetwork, edge, context);

                        if (!localPath.IsEmpty)
                        {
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

        // Render all paths on the main thread
        using var paintHandle = RenderingPools.StrokePaints.RentDisposable();
        var paint = paintHandle.Value;
        ConfigureStrokePaint(paint, color, width);

        foreach (var path in pathData)
        {
            canvas.DrawPath(path, paint);
            path.Dispose();
        }
    }

    /// <summary>
    /// Renders a single edge to a path using optimized coordinate transformation.
    /// </summary>
    private void RenderEdgeToPath(
        SKPath path,
        StreetNetwork streetNetwork,
        StreetEdge edge,
        PosterRenderContext context)
    {
        var geometry = streetNetwork.GetEdgeGeometry(edge);
        var coordCount = geometry.Count;

        if (coordCount < 2)
        {
            return;
        }

        // Use ArrayPool for coordinate buffers
        var xBuffer = ArrayPool<float>.Shared.Rent(coordCount);
        var yBuffer = ArrayPool<float>.Shared.Rent(coordCount);

        try
        {
            // Transform all coordinates using span operations
            TransformCoordinatesSpan(geometry, xBuffer.AsSpan(0, coordCount), yBuffer.AsSpan(0, coordCount), context);

            // Build path from transformed coordinates
            path.MoveTo(xBuffer[0], yBuffer[0]);
            for (int i = 1; i < coordCount; i++)
            {
                path.LineTo(xBuffer[i], yBuffer[i]);
            }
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
        IReadOnlyList<Coordinates> coords,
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
    /// Configures a paint object for stroke rendering.
    /// </summary>
    private static void ConfigureStrokePaint(SKPaint paint, Color color, double width)
    {
        paint.Style = SKPaintStyle.Stroke;
        paint.Color = new SKColor(color.R, color.G, color.B, color.A);
        paint.StrokeWidth = (float)width;
        paint.IsAntialias = true;
        paint.StrokeCap = SKStrokeCap.Round;
        paint.StrokeJoin = SKStrokeJoin.Round;
    }
}
