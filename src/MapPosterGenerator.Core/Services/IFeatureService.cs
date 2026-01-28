using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for fetching geographic feature data (water bodies, parks).
/// </summary>
public interface IFeatureService
{
    /// <summary>
    /// Fetches the geographic features of the specified type for the given area.
    /// </summary>
    /// <param name="center">The center coordinates of the area.</param>
    /// <param name="radiusMeters">The radius in meters around the center to fetch.</param>
    /// <param name="type">The type of features to fetch (Water or Parks).</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A <see cref="FeatureCollection"/> containing the fetched features.</returns>
    Task<FeatureCollection> FetchAsync(Coordinates center, double radiusMeters, FeatureType type, CancellationToken cancellationToken = default);
}
