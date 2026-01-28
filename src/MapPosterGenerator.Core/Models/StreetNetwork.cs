using System.Collections.Frozen;

namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents a street network graph containing nodes and edges.
/// </summary>
public sealed class StreetNetwork
{
    /// <summary>
    /// Gets the collection of nodes indexed by their ID.
    /// </summary>
    public IReadOnlyDictionary<long, StreetNode> Nodes { get; }

    /// <summary>
    /// Gets the list of edges in the network.
    /// </summary>
    public IReadOnlyList<StreetEdge> Edges { get; }

    /// <summary>
    /// Gets the center coordinates of the network.
    /// </summary>
    public Coordinates Center { get; }

    /// <summary>
    /// Gets the radius in meters that was used to fetch this network.
    /// </summary>
    public double RadiusMeters { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreetNetwork"/> class.
    /// </summary>
    /// <param name="nodes">The collection of nodes.</param>
    /// <param name="edges">The collection of edges.</param>
    /// <param name="center">The center coordinates of the network.</param>
    /// <param name="radiusMeters">The radius in meters used to fetch this network.</param>
    public StreetNetwork(IEnumerable<StreetNode> nodes, IEnumerable<StreetEdge> edges, Coordinates center, double radiusMeters)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(center);

        // Use DistinctBy to handle potential duplicate node IDs
        Nodes = nodes.DistinctBy(n => n.Id).ToFrozenDictionary(n => n.Id);
        Edges = edges.ToList().AsReadOnly();
        Center = center;
        RadiusMeters = radiusMeters;
    }

    /// <summary>
    /// Gets a node by its ID.
    /// </summary>
    /// <param name="nodeId">The node ID.</param>
    /// <returns>The node if found; otherwise, <c>null</c>.</returns>
    public StreetNode? GetNode(long nodeId)
    {
        return Nodes.TryGetValue(nodeId, out var node) ? node : null;
    }

    /// <summary>
    /// Gets the coordinates for all nodes in an edge's geometry.
    /// </summary>
    /// <param name="edge">The edge to get geometry coordinates for.</param>
    /// <returns>A list of coordinates representing the edge's geometry.</returns>
    public IReadOnlyList<Coordinates> GetEdgeGeometry(StreetEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);

        var coordinates = new List<Coordinates>(edge.Geometry.Count);
        foreach (var nodeId in edge.Geometry)
        {
            if (Nodes.TryGetValue(nodeId, out var node))
            {
                coordinates.Add(new Coordinates(node.Latitude, node.Longitude));
            }
        }
        return coordinates.AsReadOnly();
    }

    /// <summary>
    /// Returns a summary string representation of the street network.
    /// </summary>
    /// <returns>A string containing the node and edge counts.</returns>
    public override string ToString() => $"StreetNetwork(Nodes: {Nodes.Count}, Edges: {Edges.Count})";
}
