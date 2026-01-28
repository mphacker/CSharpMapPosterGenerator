namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents geographic coordinates with latitude and longitude.
/// </summary>
/// <param name="Latitude">The latitude in decimal degrees. Positive values indicate north, negative values indicate south.</param>
/// <param name="Longitude">The longitude in decimal degrees. Positive values indicate east, negative values indicate west.</param>
public sealed record Coordinates(double Latitude, double Longitude)
{
    /// <summary>
    /// Returns a formatted string representation of the coordinates.
    /// </summary>
    /// <returns>A string in the format "lat, lon".</returns>
    public override string ToString() => $"{Latitude:F6}, {Longitude:F6}";
}
