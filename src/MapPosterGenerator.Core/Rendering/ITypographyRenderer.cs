using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Defines the interface for rendering typography elements on a map poster.
/// </summary>
public interface ITypographyRenderer
{
    /// <summary>
    /// Renders all typography elements (city name, country, coordinates, separator, attribution)
    /// on the map poster. Typography is rendered at zorder=11 (above gradients).
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme, labels, and dimensions.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    void Render(SKCanvas canvas, PosterRenderContext context);

    /// <summary>
    /// Renders the city name with spaced uppercase letters.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <param name="cityName">The city name to render.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderCityName(SKCanvas canvas, PosterRenderContext context, string cityName);

    /// <summary>
    /// Renders the country label in uppercase.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <param name="country">The country name to render.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderCountry(SKCanvas canvas, PosterRenderContext context, string country);

    /// <summary>
    /// Renders the coordinates in the format "lat° N/S / lon° E/W".
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <param name="coordinates">The formatted coordinates string to render.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderCoordinates(SKCanvas canvas, PosterRenderContext context, string coordinates);

    /// <summary>
    /// Renders the horizontal separator line between city name and country.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderSeparatorLine(SKCanvas canvas, PosterRenderContext context);

    /// <summary>
    /// Renders the OpenStreetMap attribution text at the bottom right.
    /// </summary>
    /// <param name="canvas">The SkiaSharp canvas to draw on.</param>
    /// <param name="context">The render context containing theme and dimensions.</param>
    /// <exception cref="ArgumentNullException">Thrown when canvas or context is null.</exception>
    void RenderAttribution(SKCanvas canvas, PosterRenderContext context);
}
