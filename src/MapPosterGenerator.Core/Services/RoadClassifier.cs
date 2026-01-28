using System.Drawing;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Provides static methods for classifying roads by type and determining their visual properties.
/// </summary>
public static class RoadClassifier
{
    /// <summary>
    /// Base line width for motorway roads.
    /// </summary>
    private const double MotorwayWidth = 1.2;

    /// <summary>
    /// Base line width for primary roads.
    /// </summary>
    private const double PrimaryWidth = 1.0;

    /// <summary>
    /// Base line width for secondary roads.
    /// </summary>
    private const double SecondaryWidth = 0.8;

    /// <summary>
    /// Base line width for tertiary roads.
    /// </summary>
    private const double TertiaryWidth = 0.6;

    /// <summary>
    /// Base line width for residential and default roads.
    /// </summary>
    private const double DefaultWidth = 0.4;

    /// <summary>
    /// Multiplier applied to line widths when in highways-only mode.
    /// </summary>
    private const double HighwaysOnlyMultiplier = 2.5;

    /// <summary>
    /// Gets the road category for a given OpenStreetMap highway type.
    /// </summary>
    /// <param name="highwayType">The OSM highway type string (e.g., "motorway", "primary", "residential").</param>
    /// <returns>The corresponding <see cref="RoadCategory"/> for the highway type.</returns>
    public static RoadCategory GetRoadCategory(string? highwayType)
    {
        if (string.IsNullOrWhiteSpace(highwayType))
        {
            return RoadCategory.Default;
        }

        return highwayType.ToLowerInvariant() switch
        {
            "motorway" or "motorway_link" => RoadCategory.Motorway,
            "trunk" or "trunk_link" or "primary" or "primary_link" => RoadCategory.Primary,
            "secondary" or "secondary_link" => RoadCategory.Secondary,
            "tertiary" or "tertiary_link" => RoadCategory.Tertiary,
            "residential" or "living_street" or "unclassified" => RoadCategory.Residential,
            _ => RoadCategory.Default
        };
    }

    /// <summary>
    /// Gets the color for a road category based on the specified theme.
    /// </summary>
    /// <param name="category">The road category.</param>
    /// <param name="theme">The theme containing road colors.</param>
    /// <returns>The <see cref="Color"/> to use for rendering roads of the specified category.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="theme"/> is null.</exception>
    public static Color GetColor(RoadCategory category, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        return category switch
        {
            RoadCategory.Motorway => theme.RoadMotorway,
            RoadCategory.Primary => theme.RoadPrimary,
            RoadCategory.Secondary => theme.RoadSecondary,
            RoadCategory.Tertiary => theme.RoadTertiary,
            RoadCategory.Residential => theme.RoadResidential,
            RoadCategory.Default => theme.RoadDefault,
            _ => theme.RoadDefault
        };
    }

    /// <summary>
    /// Gets the line width for a road category.
    /// </summary>
    /// <param name="category">The road category.</param>
    /// <param name="highwaysOnly">
    /// When <c>true</c>, line widths are multiplied by 2.5 for enhanced visibility in highways-only mode.
    /// </param>
    /// <returns>The line width to use for rendering roads of the specified category.</returns>
    public static double GetWidth(RoadCategory category, bool highwaysOnly = false)
    {
        double baseWidth = category switch
        {
            RoadCategory.Motorway => MotorwayWidth,
            RoadCategory.Primary => PrimaryWidth,
            RoadCategory.Secondary => SecondaryWidth,
            RoadCategory.Tertiary => TertiaryWidth,
            RoadCategory.Residential => DefaultWidth,
            RoadCategory.Default => DefaultWidth,
            _ => DefaultWidth
        };

        return highwaysOnly ? baseWidth * HighwaysOnlyMultiplier : baseWidth;
    }
}
