using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Renders polygon feature layers (water, parks) on a map poster using SkiaSharp.
/// </summary>
public sealed class PolygonLayerRenderer : IPolygonLayerRenderer
{
    private readonly IProjectionService _projectionService;

    /// <summary>
    /// Initializes a new instance of the <see cref="PolygonLayerRenderer"/> class.
    /// </summary>
    /// <param name="projectionService">The projection service for coordinate transformation.</param>
    public PolygonLayerRenderer(IProjectionService projectionService)
    {
        ArgumentNullException.ThrowIfNull(projectionService);
        _projectionService = projectionService;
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

        RenderFeatures(canvas, features, context, color);
    }

    /// <inheritdoc />
    public void RenderWater(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        RenderFeatures(canvas, context.WaterFeatures, context, context.Theme.Water);
    }

    /// <inheritdoc />
    public void RenderParks(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        RenderFeatures(canvas, context.ParkFeatures, context, context.Theme.Parks);
    }

    /// <summary>
    /// Renders all features from a collection onto the canvas with the specified color.
    /// </summary>
    private void RenderFeatures(SKCanvas canvas, FeatureCollection features, PosterRenderContext context, Color color)
    {
        if (!features.HasFeatures)
        {
            return;
        }

        using var paint = CreateFillPaint(color);

        foreach (var feature in features.Features)
        {
            if (feature.Geometry.IsEmpty)
            {
                continue;
            }

            RenderFeatureGeometry(canvas, feature.Geometry, context, paint);
        }
    }

    /// <summary>
    /// Renders a feature geometry (Polygon or MultiPolygon) onto the canvas.
    /// </summary>
    private void RenderFeatureGeometry(SKCanvas canvas, FeatureGeometry geometry, PosterRenderContext context, SKPaint paint)
    {
        // Handle both Polygon and MultiPolygon geometries
        foreach (var polygon in geometry.Polygons)
        {
            RenderPolygon(canvas, polygon, context, paint);
        }
    }

    /// <summary>
    /// Renders a single polygon (outer ring and optional holes) onto the canvas.
    /// </summary>
    private void RenderPolygon(SKCanvas canvas, IReadOnlyList<CoordinateRing> rings, PosterRenderContext context, SKPaint paint)
    {
        if (rings.Count == 0)
        {
            return;
        }

        using var path = new SKPath();

        // First ring is the outer boundary
        AddRingToPath(path, rings[0], context, isHole: false);

        // Subsequent rings are holes
        for (int i = 1; i < rings.Count; i++)
        {
            AddRingToPath(path, rings[i], context, isHole: true);
        }

        canvas.DrawPath(path, paint);
    }

    /// <summary>
    /// Adds a coordinate ring to the path.
    /// </summary>
    private void AddRingToPath(SKPath path, CoordinateRing ring, PosterRenderContext context, bool isHole)
    {
        if (ring.Count < 3)
        {
            return;
        }

        var firstCoord = ring.Coordinates[0];
        var firstCanvas = TransformToCanvas(firstCoord.Latitude, firstCoord.Longitude, context);

        if (isHole)
        {
            // For holes, we need to use even-odd fill rule
            path.FillType = SKPathFillType.EvenOdd;
        }

        path.MoveTo(firstCanvas.x, firstCanvas.y);

        for (int i = 1; i < ring.Count; i++)
        {
            var coord = ring.Coordinates[i];
            var canvasPoint = TransformToCanvas(coord.Latitude, coord.Longitude, context);
            path.LineTo(canvasPoint.x, canvasPoint.y);
        }

        path.Close();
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
    /// Creates a fill paint for rendering polygons without borders.
    /// </summary>
    private static SKPaint CreateFillPaint(Color color)
    {
        return new SKPaint
        {
            Style = SKPaintStyle.Fill,
            Color = new SKColor(color.R, color.G, color.B, color.A),
            IsAntialias = true
        };
    }
}
