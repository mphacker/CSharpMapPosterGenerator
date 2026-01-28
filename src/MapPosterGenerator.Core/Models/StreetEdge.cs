namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents an edge (road segment) in the street network graph.
/// </summary>
public sealed class StreetEdge
{
    /// <summary>
    /// Gets the OpenStreetMap way identifier.
    /// </summary>
    public long Id { get; }

    /// <summary>
    /// Gets the ID of the starting node.
    /// </summary>
    public long FromNodeId { get; }

    /// <summary>
    /// Gets the ID of the ending node.
    /// </summary>
    public long ToNodeId { get; }

    /// <summary>
    /// Gets the highway type from OpenStreetMap (e.g., "motorway", "primary", "residential").
    /// </summary>
    public string HighwayType { get; }

    /// <summary>
    /// Gets the list of node IDs that make up the geometry of this edge.
    /// </summary>
    public IReadOnlyList<long> Geometry { get; }

    /// <summary>
    /// Gets the optional name of the road.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreetEdge"/> class.
    /// </summary>
    /// <param name="id">The OpenStreetMap way identifier.</param>
    /// <param name="fromNodeId">The ID of the starting node.</param>
    /// <param name="toNodeId">The ID of the ending node.</param>
    /// <param name="highwayType">The highway type from OpenStreetMap.</param>
    /// <param name="geometry">The list of node IDs that make up the geometry.</param>
    /// <param name="name">The optional name of the road.</param>
    public StreetEdge(long id, long fromNodeId, long toNodeId, string highwayType, IReadOnlyList<long> geometry, string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(highwayType);
        ArgumentNullException.ThrowIfNull(geometry);

        Id = id;
        FromNodeId = fromNodeId;
        ToNodeId = toNodeId;
        HighwayType = highwayType;
        Geometry = geometry;
        Name = name;
    }

    /// <summary>
    /// Returns a string representation of the edge.
    /// </summary>
    /// <returns>A string containing the edge ID, endpoints, and highway type.</returns>
    public override string ToString() => $"Edge({Id}: {FromNodeId} -> {ToNodeId}, {HighwayType})";
}
