namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents the classification categories for road types in the map poster.
/// </summary>
public enum RoadCategory
{
    /// <summary>
    /// Motorways and motorway links (highest priority roads).
    /// </summary>
    Motorway,

    /// <summary>
    /// Primary roads including trunk roads, trunk links, primary roads, and primary links.
    /// </summary>
    Primary,

    /// <summary>
    /// Secondary roads and secondary links.
    /// </summary>
    Secondary,

    /// <summary>
    /// Tertiary roads and tertiary links.
    /// </summary>
    Tertiary,

    /// <summary>
    /// Residential streets, living streets, and unclassified roads.
    /// </summary>
    Residential,

    /// <summary>
    /// Default category for all other road types.
    /// </summary>
    Default
}
