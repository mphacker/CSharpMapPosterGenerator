using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Implementation of <see cref="IViewportService"/> that calculates viewport bounds
/// to maintain the poster's aspect ratio while cropping the map view.
/// </summary>
public sealed class ViewportService : IViewportService
{
    /// <summary>
    /// The default distance compensation factor applied to the viewport radius.
    /// This factor slightly expands the viewport to ensure full coverage of the requested area.
    /// </summary>
    public const double DefaultDistanceCompensationFactor = 1.0;

    private readonly double _distanceCompensationFactor;

    /// <summary>
    /// Initializes a new instance of the <see cref="ViewportService"/> class
    /// with the default distance compensation factor.
    /// </summary>
    public ViewportService() : this(DefaultDistanceCompensationFactor)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ViewportService"/> class
    /// with a custom distance compensation factor.
    /// </summary>
    /// <param name="distanceCompensationFactor">
    /// The factor to multiply the radius by for distance compensation.
    /// Values greater than 1.0 expand the viewport; values less than 1.0 contract it.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="distanceCompensationFactor"/> is less than or equal to zero.
    /// </exception>
    public ViewportService(double distanceCompensationFactor)
    {
        if (distanceCompensationFactor <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(distanceCompensationFactor),
                distanceCompensationFactor,
                "Distance compensation factor must be greater than zero.");
        }

        _distanceCompensationFactor = distanceCompensationFactor;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The viewport calculation ensures the map maintains the poster's aspect ratio:
    /// 1. Start with the requested radius as the base dimension
    /// 2. Calculate aspect ratio from figure width/height
    /// 3. For landscape (aspect > 1): width uses full radius, height is reduced
    /// 4. For portrait (aspect &lt; 1): height uses full radius, width is reduced
    /// This ensures no map area is "stretched" to fit the poster dimensions.
    /// </remarks>
    public ViewportBounds CalculateCropBounds(
        ProjectedPoint center,
        double radius,
        double figureWidth,
        double figureHeight)
    {
        ArgumentNullException.ThrowIfNull(center);

        if (radius <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(radius),
                radius,
                "Radius must be greater than zero.");
        }

        if (figureWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(figureWidth),
                figureWidth,
                "Figure width must be greater than zero.");
        }

        if (figureHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(figureHeight),
                figureHeight,
                "Figure height must be greater than zero.");
        }

        // Apply distance compensation factor to slightly expand the viewport
        var compensatedRadius = radius * _distanceCompensationFactor;

        // Calculate the aspect ratio from figure dimensions
        var aspectRatio = figureWidth / figureHeight;

        // Determine viewport dimensions based on aspect ratio
        // The goal is to fit the maximum map area while preserving aspect ratio
        double viewportHalfWidth;
        double viewportHalfHeight;

        if (aspectRatio >= 1.0)
        {
            // Landscape or square orientation: width takes full radius
            // Height is reduced proportionally to maintain aspect ratio
            viewportHalfWidth = compensatedRadius;
            viewportHalfHeight = compensatedRadius / aspectRatio;
        }
        else
        {
            // Portrait orientation: height takes full radius
            // Width is reduced proportionally to maintain aspect ratio
            viewportHalfHeight = compensatedRadius;
            viewportHalfWidth = compensatedRadius * aspectRatio;
        }

        // Calculate bounds centered on the projected point
        var minX = center.X - viewportHalfWidth;
        var maxX = center.X + viewportHalfWidth;
        var minY = center.Y - viewportHalfHeight;
        var maxY = center.Y + viewportHalfHeight;

        return new ViewportBounds(minX, maxX, minY, maxY);
    }
}
