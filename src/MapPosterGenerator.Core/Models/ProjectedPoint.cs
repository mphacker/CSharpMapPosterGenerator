namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents a point projected to a metric coordinate reference system.
/// </summary>
/// <param name="X">The X coordinate (easting) in meters.</param>
/// <param name="Y">The Y coordinate (northing) in meters.</param>
public sealed record ProjectedPoint(double X, double Y)
{
    /// <summary>
    /// Returns a formatted string representation of the projected point.
    /// </summary>
    /// <returns>A string in the format "X: {x}m, Y: {y}m".</returns>
    public override string ToString() => $"X: {X:F2}m, Y: {Y:F2}m";
}
