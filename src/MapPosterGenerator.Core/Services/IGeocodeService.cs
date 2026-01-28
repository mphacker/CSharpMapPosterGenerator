using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for geocoding services that convert location names to coordinates.
/// </summary>
public interface IGeocodeService
{
    /// <summary>
    /// Asynchronously retrieves the geographic coordinates for a specified city and country.
    /// </summary>
    /// <param name="city">The name of the city to geocode.</param>
    /// <param name="country">The name of the country where the city is located.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the coordinates.</returns>
    /// <exception cref="MapPosterGenerator.Core.Exceptions.GeocodingException">
    /// Thrown when the geocoding operation fails or no results are found.
    /// </exception>
    Task<Coordinates> GetCoordinatesAsync(string city, string country, CancellationToken cancellationToken = default);
}
