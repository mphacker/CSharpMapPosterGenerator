namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Contains all data required to render a map poster.
/// </summary>
public sealed class PosterRenderContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PosterRenderContext"/> class.
    /// </summary>
    /// <param name="theme">The color theme for rendering.</param>
    /// <param name="streetNetwork">The street network to render.</param>
    /// <param name="waterFeatures">The water features to render.</param>
    /// <param name="parkFeatures">The park features to render.</param>
    /// <param name="viewportBounds">The viewport bounds in projected coordinates.</param>
    /// <param name="widthInches">The output width in inches.</param>
    /// <param name="heightInches">The output height in inches.</param>
    /// <param name="outputPath">The file path for the output image.</param>
    public PosterRenderContext(
        Theme theme,
        StreetNetwork streetNetwork,
        FeatureCollection waterFeatures,
        FeatureCollection parkFeatures,
        ViewportBounds viewportBounds,
        double widthInches,
        double heightInches,
        string outputPath)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(streetNetwork);
        ArgumentNullException.ThrowIfNull(waterFeatures);
        ArgumentNullException.ThrowIfNull(parkFeatures);
        ArgumentNullException.ThrowIfNull(viewportBounds);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        if (widthInches <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(widthInches), "Width must be positive.");
        }

        if (heightInches <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(heightInches), "Height must be positive.");
        }

        Theme = theme;
        StreetNetwork = streetNetwork;
        WaterFeatures = waterFeatures;
        ParkFeatures = parkFeatures;
        ViewportBounds = viewportBounds;
        WidthInches = widthInches;
        HeightInches = heightInches;
        OutputPath = outputPath;
    }

    /// <summary>
    /// Gets the color theme for rendering.
    /// </summary>
    public Theme Theme { get; }

    /// <summary>
    /// Gets the street network to render.
    /// </summary>
    public StreetNetwork StreetNetwork { get; }

    /// <summary>
    /// Gets the water features to render.
    /// </summary>
    public FeatureCollection WaterFeatures { get; }

    /// <summary>
    /// Gets the park features to render.
    /// </summary>
    public FeatureCollection ParkFeatures { get; }

    /// <summary>
    /// Gets the viewport bounds in projected coordinates.
    /// </summary>
    public ViewportBounds ViewportBounds { get; }

    /// <summary>
    /// Gets the output width in inches.
    /// </summary>
    public double WidthInches { get; }

    /// <summary>
    /// Gets the output height in inches.
    /// </summary>
    public double HeightInches { get; }

    /// <summary>
    /// Gets the file path for the output image.
    /// </summary>
    public string OutputPath { get; }

    /// <summary>
    /// Gets or sets the city name label.
    /// </summary>
    public string? CityName { get; set; }

    /// <summary>
    /// Gets or sets the country label.
    /// </summary>
    public string? CountryLabel { get; set; }

    /// <summary>
    /// Gets or sets the coordinates label text.
    /// </summary>
    public string? CoordinatesLabel { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to render in highways-only mode.
    /// </summary>
    public bool HighwaysOnly { get; set; }

    /// <summary>
    /// Gets or sets the custom font file for the city name.
    /// </summary>
    public string? FontCity { get; set; }

    /// <summary>
    /// Gets or sets the custom font file for the country name.
    /// </summary>
    public string? FontCountry { get; set; }

    /// <summary>
    /// Gets or sets the custom font file for the coordinates.
    /// </summary>
    public string? FontCoordinates { get; set; }

    /// <summary>
    /// Gets or sets the custom font file for the attribution text.
    /// </summary>
    public string? FontAttribution { get; set; }

    /// <summary>
    /// Gets the DPI (dots per inch) for rendering. Default is 300 DPI.
    /// </summary>
    public int Dpi { get; init; } = 300;

    /// <summary>
    /// Gets the output width in pixels at the current DPI.
    /// </summary>
    public int WidthPixels => (int)(WidthInches * Dpi);

    /// <summary>
    /// Gets the output height in pixels at the current DPI.
    /// </summary>
    public int HeightPixels => (int)(HeightInches * Dpi);

    /// <summary>
    /// Gets the output format based on the file extension of the output path.
    /// </summary>
    public OutputFormat Format => GetOutputFormat();

    private OutputFormat GetOutputFormat()
    {
        var extension = Path.GetExtension(OutputPath).ToUpperInvariant();
        return extension switch
        {
            ".PNG" => OutputFormat.Png,
            ".SVG" => OutputFormat.Svg,
            ".PDF" => OutputFormat.Pdf,
            _ => OutputFormat.Png
        };
    }
}
