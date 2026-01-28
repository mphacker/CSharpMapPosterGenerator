using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service for projecting geographic coordinates from WGS84 to a metric coordinate reference system.
/// </summary>
public interface IProjectionService
{
    /// <summary>
    /// Sets the center coordinates to determine the appropriate projection zone.
    /// Must be called before projecting coordinates.
    /// </summary>
    /// <param name="center">The center coordinates in WGS84.</param>
    void SetCenter(Coordinates center);

    /// <summary>
    /// Projects WGS84 coordinates to the metric coordinate reference system.
    /// </summary>
    /// <param name="wgs84">The coordinates in WGS84 (latitude/longitude).</param>
    /// <returns>The projected point in meters.</returns>
    ProjectedPoint Project(Coordinates wgs84);

    /// <summary>
    /// Projects WGS84 coordinates to the metric coordinate reference system.
    /// </summary>
    /// <param name="lat">The latitude in decimal degrees.</param>
    /// <param name="lon">The longitude in decimal degrees.</param>
    /// <returns>The projected point in meters.</returns>
    ProjectedPoint ProjectPoint(double lat, double lon);
}
