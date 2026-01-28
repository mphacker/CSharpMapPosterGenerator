namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Options for generating a map poster.
/// </summary>
public sealed class PosterGenerationOptions
{
    /// <summary>
    /// Gets or sets the city name.
    /// </summary>
    public required string City { get; init; }

    /// <summary>
    /// Gets or sets the country name.
    /// </summary>
    public required string Country { get; init; }

    /// <summary>
    /// Gets or sets the optional latitude coordinate string.
    /// When provided, geocoding is skipped and this coordinate is used directly.
    /// </summary>
    public string? Latitude { get; init; }

    /// <summary>
    /// Gets or sets the optional longitude coordinate string.
    /// When provided, geocoding is skipped and this coordinate is used directly.
    /// </summary>
    public string? Longitude { get; init; }

    /// <summary>
    /// Gets or sets the optional country label override for display on the poster.
    /// </summary>
    public string? CountryLabel { get; init; }

    /// <summary>
    /// Gets or sets the optional display name override for the city.
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// Gets or sets the color theme name. Default is "terracotta".
    /// </summary>
    public string Theme { get; init; } = "terracotta";

    /// <summary>
    /// Gets or sets whether to generate posters for all available themes.
    /// </summary>
    public bool AllThemes { get; init; }

    /// <summary>
    /// Gets or sets the map radius in meters. Default is 18000.
    /// </summary>
    public double DistanceMeters { get; init; } = 18000;

    /// <summary>
    /// Gets or sets the poster width in inches. Default is 12.0.
    /// </summary>
    public double WidthInches { get; init; } = 12.0;

    /// <summary>
    /// Gets or sets the poster height in inches. Default is 16.0.
    /// </summary>
    public double HeightInches { get; init; } = 16.0;

    /// <summary>
    /// Gets or sets the output format. Default is PNG.
    /// </summary>
    public OutputFormat Format { get; init; } = OutputFormat.Png;

    /// <summary>
    /// Gets or sets whether to only include major highways in the map.
    /// </summary>
    public bool HighwaysOnly { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the city name.
    /// </summary>
    public string? FontCity { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the country name.
    /// </summary>
    public string? FontCountry { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the coordinates.
    /// </summary>
    public string? FontCoordinates { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the attribution text.
    /// </summary>
    public string? FontAttribution { get; init; }

    /// <summary>
    /// Gets the effective display name (uses DisplayName override or City).
    /// </summary>
    public string EffectiveDisplayName => DisplayName ?? City;

    /// <summary>
    /// Gets the effective country label (uses CountryLabel override or Country).
    /// </summary>
    public string EffectiveCountryLabel => CountryLabel ?? Country;

    /// <summary>
    /// Determines whether explicit coordinates have been provided.
    /// </summary>
    /// <returns><c>true</c> if both latitude and longitude are specified; otherwise, <c>false</c>.</returns>
    public bool HasExplicitCoordinates => !string.IsNullOrWhiteSpace(Latitude) && !string.IsNullOrWhiteSpace(Longitude);
}
