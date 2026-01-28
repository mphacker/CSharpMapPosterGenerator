namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents the bounding box for the viewport in projected (metric) coordinates.
/// Used to define the visible area of the map that will be rendered.
/// </summary>
/// <param name="MinX">The minimum X coordinate (western boundary) in meters.</param>
/// <param name="MaxX">The maximum X coordinate (eastern boundary) in meters.</param>
/// <param name="MinY">The minimum Y coordinate (southern boundary) in meters.</param>
/// <param name="MaxY">The maximum Y coordinate (northern boundary) in meters.</param>
public sealed record ViewportBounds(double MinX, double MaxX, double MinY, double MaxY)
{
    /// <summary>
    /// Gets the width of the viewport in meters.
    /// </summary>
    public double Width => MaxX - MinX;

    /// <summary>
    /// Gets the height of the viewport in meters.
    /// </summary>
    public double Height => MaxY - MinY;

    /// <summary>
    /// Gets the center X coordinate of the viewport in meters.
    /// </summary>
    public double CenterX => (MinX + MaxX) / 2.0;

    /// <summary>
    /// Gets the center Y coordinate of the viewport in meters.
    /// </summary>
    public double CenterY => (MinY + MaxY) / 2.0;

    /// <summary>
    /// Gets the aspect ratio (width / height) of the viewport.
    /// </summary>
    public double AspectRatio => Width / Height;

    /// <summary>
    /// Determines whether a projected point is within the viewport bounds.
    /// </summary>
    /// <param name="point">The projected point to check.</param>
    /// <returns><c>true</c> if the point is within bounds; otherwise, <c>false</c>.</returns>
    public bool Contains(ProjectedPoint point) =>
        point.X >= MinX && point.X <= MaxX &&
        point.Y >= MinY && point.Y <= MaxY;

    /// <summary>
    /// Returns a formatted string representation of the viewport bounds.
    /// </summary>
    /// <returns>A string describing the viewport bounds.</returns>
    public override string ToString() =>
        $"ViewportBounds [X: {MinX:F2} to {MaxX:F2}m, Y: {MinY:F2} to {MaxY:F2}m, Size: {Width:F2}m × {Height:F2}m]";
}
