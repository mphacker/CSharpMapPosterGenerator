using System.Drawing;
using System.Text.Json.Serialization;

namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents a color theme for map poster rendering.
/// </summary>
public sealed record Theme
{
    /// <summary>
    /// Gets the theme name identifier.
    /// </summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>
    /// Gets the human-readable description of the theme.
    /// </summary>
    [JsonPropertyName("description")]
    public required string Description { get; init; }

    /// <summary>
    /// Gets the background color of the poster.
    /// </summary>
    [JsonPropertyName("bg")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color Background { get; init; }

    /// <summary>
    /// Gets the text color for typography.
    /// </summary>
    [JsonPropertyName("text")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color Text { get; init; }

    /// <summary>
    /// Gets the gradient overlay color.
    /// </summary>
    [JsonPropertyName("gradient_color")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color GradientColor { get; init; }

    /// <summary>
    /// Gets the water feature color.
    /// </summary>
    [JsonPropertyName("water")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color Water { get; init; }

    /// <summary>
    /// Gets the parks and green spaces color.
    /// </summary>
    [JsonPropertyName("parks")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color Parks { get; init; }

    /// <summary>
    /// Gets the motorway road color.
    /// </summary>
    [JsonPropertyName("road_motorway")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadMotorway { get; init; }

    /// <summary>
    /// Gets the primary road color.
    /// </summary>
    [JsonPropertyName("road_primary")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadPrimary { get; init; }

    /// <summary>
    /// Gets the secondary road color.
    /// </summary>
    [JsonPropertyName("road_secondary")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadSecondary { get; init; }

    /// <summary>
    /// Gets the tertiary road color.
    /// </summary>
    [JsonPropertyName("road_tertiary")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadTertiary { get; init; }

    /// <summary>
    /// Gets the residential road color.
    /// </summary>
    [JsonPropertyName("road_residential")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadResidential { get; init; }

    /// <summary>
    /// Gets the default road color for unclassified roads.
    /// </summary>
    [JsonPropertyName("road_default")]
    [JsonConverter(typeof(HexColorConverter))]
    public required Color RoadDefault { get; init; }
}
