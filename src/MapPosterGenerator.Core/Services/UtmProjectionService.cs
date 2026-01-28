using MapPosterGenerator.Core.Models;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Projection service that transforms WGS84 coordinates to UTM (Universal Transverse Mercator).
/// Automatically selects the appropriate UTM zone based on the center longitude.
/// </summary>
public sealed class UtmProjectionService : IProjectionService
{
    private ICoordinateTransformation? _transformation;
    private int _utmZone;
    private bool _isNorthernHemisphere;

    /// <summary>
    /// Gets the UTM zone number that was selected based on the center coordinates.
    /// </summary>
    public int UtmZone => _utmZone;

    /// <summary>
    /// Gets a value indicating whether the projection is for the northern hemisphere.
    /// </summary>
    public bool IsNorthernHemisphere => _isNorthernHemisphere;

    /// <inheritdoc />
    public void SetCenter(Coordinates center)
    {
        ArgumentNullException.ThrowIfNull(center);

        _utmZone = CalculateUtmZone(center.Longitude);
        _isNorthernHemisphere = center.Latitude >= 0;

        var wgs84 = GeographicCoordinateSystem.WGS84;
        var utm = CreateUtmProjection(_utmZone, _isNorthernHemisphere);

        var factory = new CoordinateTransformationFactory();
        _transformation = factory.CreateFromCoordinateSystems(wgs84, utm);
    }

    /// <inheritdoc />
    public ProjectedPoint Project(Coordinates wgs84)
    {
        ArgumentNullException.ThrowIfNull(wgs84);
        return ProjectPoint(wgs84.Latitude, wgs84.Longitude);
    }

    /// <inheritdoc />
    public ProjectedPoint ProjectPoint(double lat, double lon)
    {
        if (_transformation is null)
        {
            throw new InvalidOperationException(
                "SetCenter must be called before projecting coordinates.");
        }

        // ProjNet expects coordinates as (longitude, latitude) for geographic systems
        var source = new double[] { lon, lat };
        var result = _transformation.MathTransform.Transform(source);

        return new ProjectedPoint(result[0], result[1]);
    }

    /// <summary>
    /// Calculates the UTM zone number based on longitude.
    /// </summary>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <returns>The UTM zone number (1-60).</returns>
    /// <remarks>
    /// UTM (Universal Transverse Mercator) divides the Earth into 60 zones, each 6° wide.
    /// Zone 1 starts at 180°W and each subsequent zone covers the next 6° eastward.
    /// </remarks>
    private static int CalculateUtmZone(double longitude)
    {
        // Normalize longitude to -180 to 180 range to handle wrap-around cases
        var normalizedLon = longitude;
        while (normalizedLon > 180)
        {
            normalizedLon -= 360;
        }

        while (normalizedLon < -180)
        {
            normalizedLon += 360;
        }

        // UTM zones span 6 degrees each, starting from zone 1 at 180°W (-180°)
        // Formula: zone = floor((lon + 180) / 6) + 1
        // Example: lon = 0° → (0 + 180) / 6 = 30 → zone 31 (covers -6° to 6°)
        var zone = (int)Math.Floor((normalizedLon + 180) / 6) + 1;

        // Clamp to valid range (1-60)
        return Math.Clamp(zone, 1, 60);
    }

    /// <summary>
    /// Creates a UTM projected coordinate system for the specified zone.
    /// </summary>
    /// <param name="zone">The UTM zone number (1-60).</param>
    /// <param name="isNorth">True for northern hemisphere, false for southern.</param>
    /// <returns>The UTM projected coordinate system.</returns>
    /// <remarks>
    /// UTM projection parameters:
    /// - Scale factor: 0.9996 (reduces distortion at zone edges)
    /// - False easting: 500,000m (ensures all X values are positive)
    /// - False northing: 0 for north, 10,000,000m for south (avoids negative Y in southern hemisphere)
    /// </remarks>
    private static ProjectedCoordinateSystem CreateUtmProjection(int zone, bool isNorth)
    {
        // Calculate central meridian: each zone is 6° wide, centered on odd multiples of 3°
        // Zone 1 center = -180 + 3 = -177°, Zone 31 center = 0 + 3 = 3°
        var centralMeridian = (zone - 1) * 6 - 180 + 3;

        // False northing: 0 for north, 10,000,000 for south (to avoid negative values)
        var falseNorthing = isNorth ? 0.0 : 10000000.0;

        var wgs84 = GeographicCoordinateSystem.WGS84;

        var projection = new CoordinateSystemFactory().CreateProjection(
            name: $"UTM Zone {zone}{(isNorth ? "N" : "S")}",
            wktProjectionClass: "Transverse_Mercator",
            parameters:
            [
                new ProjectionParameter("latitude_of_origin", 0),
                new ProjectionParameter("central_meridian", centralMeridian),
                new ProjectionParameter("scale_factor", 0.9996),
                new ProjectionParameter("false_easting", 500000),
                new ProjectionParameter("false_northing", falseNorthing)
            ]);

        var hemisphereText = isNorth ? "North" : "South";

        return new CoordinateSystemFactory().CreateProjectedCoordinateSystem(
            name: $"WGS 84 / UTM zone {zone}{(isNorth ? "N" : "S")}",
            gcs: wgs84,
            projection: projection,
            linearUnit: LinearUnit.Metre,
            axis0: new AxisInfo("Easting", AxisOrientationEnum.East),
            axis1: new AxisInfo($"Northing ({hemisphereText})", AxisOrientationEnum.North));
    }
}
