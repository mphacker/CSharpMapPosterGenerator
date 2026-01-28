using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Defines the interface for rendering map posters.
/// </summary>
public interface IPosterRenderer
{
    /// <summary>
    /// Renders a map poster using the specified context.
    /// </summary>
    /// <param name="context">The render context containing all data needed for rendering.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
    /// <exception cref="RenderException">Thrown when rendering fails.</exception>
    void Render(PosterRenderContext context);
}
