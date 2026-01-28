using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service interface for orchestrating the complete poster generation process.
/// </summary>
public interface IPosterGenerationService
{
    /// <summary>
    /// Generates one or more map posters based on the provided options.
    /// </summary>
    /// <param name="options">The generation options specifying location, theme(s), dimensions, and output settings.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous generation operation.</returns>
    /// <remarks>
    /// The generation process includes:
    /// <list type="number">
    /// <item><description>Resolving coordinates (from explicit args or via geocoding)</description></item>
    /// <item><description>Loading theme(s) based on options</description></item>
    /// <item><description>Fetching street network data with caching</description></item>
    /// <item><description>Fetching water features with caching</description></item>
    /// <item><description>Fetching park features with caching</description></item>
    /// <item><description>Projecting all coordinates to metric CRS</description></item>
    /// <item><description>Calculating viewport bounds</description></item>
    /// <item><description>Rendering all layers in order</description></item>
    /// <item><description>Saving output file(s)</description></item>
    /// </list>
    /// When <see cref="PosterGenerationOptions.AllThemes"/> is <c>true</c>, 
    /// posters are generated for all available themes.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    /// <exception cref="Exceptions.GeocodingException">Thrown when geocoding fails.</exception>
    /// <exception cref="Exceptions.RenderException">Thrown when rendering fails.</exception>
    Task GenerateAsync(PosterGenerationOptions options, CancellationToken cancellationToken = default);
}
