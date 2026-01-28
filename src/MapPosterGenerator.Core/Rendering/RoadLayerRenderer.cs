using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Renders road network layers on a map poster using SkiaSharp with hierarchical styling.
/// Roads are rendered with colors and widths based on their classification (motorway, primary, secondary, etc.).
/// </summary>
public sealed class RoadLayerRenderer : IRoadLayerRenderer
{
    private readonly IProjectionService _projectionService;

    /// <summary>
    /// Initializes a new instance of the <see cref="RoadLayerRenderer"/> class.
    /// </summary>
    /// <param name="projectionService">The projection service for coordinate transformation.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="projectionService"/> is null.</exception>
    public RoadLayerRenderer(IProjectionService projectionService)
    {
        ArgumentNullException.ThrowIfNull(projectionService);
        _projectionService = projectionService;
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

        // Group edges by road category for efficient rendering with consistent styling
        // Render in order from lowest to highest priority (default -> motorway)
        // This ensures more important roads are drawn on top
        var edgesByCategory = GroupEdgesByCategory(streetNetwork.Edges);

        // Render roads in zorder: Default first, Motorway last (on top)
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Default);
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Residential);
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Tertiary);
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Secondary);
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Primary);
        RenderCategoryRoads(canvas, streetNetwork, context, edgesByCategory, RoadCategory.Motorway);
    }

    /// <summary>
    /// Groups street edges by their road category for efficient batch rendering.
    /// </summary>
    private static Dictionary<RoadCategory, List<StreetEdge>> GroupEdgesByCategory(IReadOnlyList<StreetEdge> edges)
    {
        var grouped = new Dictionary<RoadCategory, List<StreetEdge>>();

        foreach (var edge in edges)
        {
            var category = RoadClassifier.GetRoadCategory(edge.HighwayType);

            if (!grouped.TryGetValue(category, out var list))
            {
                list = [];
                grouped[category] = list;
            }

            list.Add(edge);
        }

        return grouped;
    }

    /// <summary>
    /// Renders all roads of a specific category with the appropriate styling.
    /// </summary>
    private void RenderCategoryRoads(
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

        using var paint = CreateLinePaint(color, width);

        foreach (var edge in edges)
        {
            RenderEdge(canvas, streetNetwork, edge, context, paint);
        }
    }

    /// <summary>
    /// Renders a single street edge (road segment) onto the canvas.
    /// </summary>
    private void RenderEdge(
        SKCanvas canvas,
        StreetNetwork streetNetwork,
        StreetEdge edge,
        PosterRenderContext context,
        SKPaint paint)
    {
        var geometry = streetNetwork.GetEdgeGeometry(edge);

        if (geometry.Count < 2)
        {
            return;
        }

        using var path = new SKPath();

        // Transform first point and move to it
        var firstPoint = TransformToCanvas(geometry[0].Latitude, geometry[0].Longitude, context);
        path.MoveTo(firstPoint.x, firstPoint.y);

        // Add lines to subsequent points
        for (int i = 1; i < geometry.Count; i++)
        {
            var point = TransformToCanvas(geometry[i].Latitude, geometry[i].Longitude, context);
            path.LineTo(point.x, point.y);
        }

        canvas.DrawPath(path, paint);
    }

    /// <summary>
    /// Transforms geographic coordinates to canvas pixel coordinates.
    /// </summary>
    private (float x, float y) TransformToCanvas(double latitude, double longitude, PosterRenderContext context)
    {
        // Project lat/lon to metric coordinates
        var projected = _projectionService.ProjectPoint(latitude, longitude);

        // Transform projected coordinates to canvas coordinates
        var viewport = context.ViewportBounds;

        // Calculate the scale factors
        double scaleX = context.WidthPixels / viewport.Width;
        double scaleY = context.HeightPixels / viewport.Height;

        // Transform: map projected (metric) coordinates to canvas pixels
        // X: left edge of viewport maps to 0, right edge maps to WidthPixels
        // Y: top edge of viewport (MaxY) maps to 0, bottom edge (MinY) maps to HeightPixels (inverted Y axis)
        float canvasX = (float)((projected.X - viewport.MinX) * scaleX);
        float canvasY = (float)((viewport.MaxY - projected.Y) * scaleY);

        return (canvasX, canvasY);
    }

    /// <summary>
    /// Creates a paint for rendering road lines with anti-aliasing.
    /// </summary>
    private static SKPaint CreateLinePaint(Color color, double width)
    {
        return new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = new SKColor(color.R, color.G, color.B, color.A),
            StrokeWidth = (float)width,
            IsAntialias = true,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        };
    }
}
