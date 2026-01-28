using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for fetching street network data.
/// </summary>
public interface IStreetNetworkService
{
    /// <summary>
    /// Fetches the street network data for the specified area.
    /// </summary>
    /// <param name="center">The center coordinates of the area.</param>
    /// <param name="radiusMeters">The radius in meters around the center to fetch.</param>
    /// <param name="highwaysOnly">If <c>true</c>, only fetches major highways (motorway, trunk, primary, secondary); otherwise fetches all roads.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A <see cref="StreetNetwork"/> containing the road network graph.</returns>
    Task<StreetNetwork> FetchAsync(Coordinates center, double radiusMeters, bool highwaysOnly, CancellationToken cancellationToken = default);
}
