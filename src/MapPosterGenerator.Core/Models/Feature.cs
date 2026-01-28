namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Specifies the type of geographic feature.
/// </summary>
public enum FeatureType
{
    /// <summary>
    /// Water bodies such as lakes, rivers, and ponds.
    /// </summary>
    Water,

    /// <summary>
    /// Parks, gardens, and green spaces.
    /// </summary>
    Parks
}

/// <summary>
/// Represents a single coordinate point within a geometry.
/// </summary>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
public sealed record GeometryCoordinate(double Latitude, double Longitude);

/// <summary>
/// Represents a ring of coordinates that forms part of a polygon.
/// </summary>
/// <param name="Coordinates">The list of coordinates forming the ring. The first and last coordinates should be identical to close the ring.</param>
public sealed record CoordinateRing(IReadOnlyList<GeometryCoordinate> Coordinates)
{
    /// <summary>
    /// Gets the number of coordinates in this ring.
    /// </summary>
    public int Count => Coordinates.Count;
}

/// <summary>
/// Represents the geometry type of a feature.
/// </summary>
public enum GeometryType
{
    /// <summary>
    /// A single polygon geometry.
    /// </summary>
    Polygon,

    /// <summary>
    /// A geometry composed of multiple polygons.
    /// </summary>
    MultiPolygon
}

/// <summary>
/// Represents the geometry of a geographic feature.
/// </summary>
public sealed class FeatureGeometry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureGeometry"/> class for a Polygon.
    /// </summary>
    /// <param name="rings">The coordinate rings forming the polygon. The first ring is the outer boundary, subsequent rings are holes.</param>
    public FeatureGeometry(IReadOnlyList<CoordinateRing> rings)
    {
        Type = GeometryType.Polygon;
        Rings = rings;
        Polygons = [rings];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureGeometry"/> class for a MultiPolygon.
    /// </summary>
    /// <param name="polygons">The list of polygons, where each polygon is a list of coordinate rings.</param>
    public FeatureGeometry(IReadOnlyList<IReadOnlyList<CoordinateRing>> polygons)
    {
        Type = GeometryType.MultiPolygon;
        Polygons = polygons;
        Rings = polygons.Count > 0 ? polygons[0] : [];
    }

    /// <summary>
    /// Gets the geometry type.
    /// </summary>
    public GeometryType Type { get; }

    /// <summary>
    /// Gets the coordinate rings for a Polygon geometry.
    /// For MultiPolygon, this returns the rings of the first polygon.
    /// </summary>
    public IReadOnlyList<CoordinateRing> Rings { get; }

    /// <summary>
    /// Gets all polygons in the geometry.
    /// For Polygon type, this contains a single polygon.
    /// For MultiPolygon type, this contains all polygons.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<CoordinateRing>> Polygons { get; }

    /// <summary>
    /// Gets a value indicating whether this geometry is empty.
    /// </summary>
    public bool IsEmpty => Polygons.Count == 0 || Polygons.All(p => p.Count == 0 || p.All(r => r.Count == 0));
}

/// <summary>
/// Represents a geographic feature such as a water body or park.
/// </summary>
public sealed class Feature
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Feature"/> class.
    /// </summary>
    /// <param name="id">The unique identifier of the feature.</param>
    /// <param name="geometry">The geometry of the feature.</param>
    /// <param name="featureType">The type of the feature.</param>
    /// <param name="name">The optional name of the feature.</param>
    public Feature(long id, FeatureGeometry geometry, FeatureType featureType, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(geometry);

        Id = id;
        Geometry = geometry;
        FeatureType = featureType;
        Name = name;
    }

    /// <summary>
    /// Gets the unique identifier of the feature from OpenStreetMap.
    /// </summary>
    public long Id { get; }

    /// <summary>
    /// Gets the geometry of the feature.
    /// </summary>
    public FeatureGeometry Geometry { get; }

    /// <summary>
    /// Gets the type of the feature.
    /// </summary>
    public FeatureType FeatureType { get; }

    /// <summary>
    /// Gets the name of the feature, if available.
    /// </summary>
    public string? Name { get; }
}
