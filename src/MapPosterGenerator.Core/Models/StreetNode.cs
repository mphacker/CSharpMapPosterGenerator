namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents a node (point) in the street network graph.
/// </summary>
/// <param name="Id">The unique OpenStreetMap node identifier.</param>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
public sealed record StreetNode(long Id, double Latitude, double Longitude)
{
    /// <summary>
    /// Returns a string representation of the node.
    /// </summary>
    /// <returns>A string containing the node ID and coordinates.</returns>
    public override string ToString() => $"Node({Id}: {Latitude:F6}, {Longitude:F6})";
}
