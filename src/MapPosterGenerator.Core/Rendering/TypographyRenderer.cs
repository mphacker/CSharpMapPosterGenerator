using System.Drawing;
using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Rendering;

/// <summary>
/// Renders typography elements on map posters using SkiaSharp.
/// Includes city name, country, coordinates, separator line, and attribution.
/// Typography is rendered at zorder=11 (above gradients).
/// </summary>
public sealed class TypographyRenderer : ITypographyRenderer
{
    /// <summary>
    /// Reference poster height in inches for vertical position scaling.
    /// </summary>
    private const double ReferenceHeightInches = 16.0;

    /// <summary>
    /// Reference poster width in inches for font scaling.
    /// </summary>
    private const double ReferenceWidthInches = 12.0;

    /// <summary>
    /// Base font size for city name at reference width (60pt).
    /// </summary>
    private const float BaseCityFontSize = 60f;

    /// <summary>
    /// Base font size for country at reference width (22pt).
    /// </summary>
    private const float BaseCountryFontSize = 22f;

    /// <summary>
    /// Base font size for coordinates at reference width (14pt).
    /// </summary>
    private const float BaseCoordinatesFontSize = 14f;

    /// <summary>
    /// Base font size for attribution at reference width (8pt).
    /// </summary>
    private const float BaseAttributionFontSize = 8f;

    /// <summary>
    /// Character threshold for reducing city name font size.
    /// </summary>
    private const int CityNameLengthThreshold = 10;

    /// <summary>
    /// Vertical position for city name as percentage from bottom.
    /// </summary>
    private const float CityNamePositionPercent = 0.14f;

    /// <summary>
    /// Vertical position for separator line as percentage from bottom.
    /// </summary>
    private const float SeparatorPositionPercent = 0.125f;

    /// <summary>
    /// Vertical position for country as percentage from bottom.
    /// </summary>
    private const float CountryPositionPercent = 0.10f;

    /// <summary>
    /// Vertical position for coordinates as percentage from bottom.
    /// </summary>
    private const float CoordinatesPositionPercent = 0.07f;

    /// <summary>
    /// Attribution text opacity (50%).
    /// </summary>
    private const byte AttributionOpacity = 128;

    /// <summary>
    /// Attribution text.
    /// </summary>
    private const string AttributionText = "© OpenStreetMap contributors";

    /// <summary>
    /// Margin for attribution from edge in pixels (scaled by width).
    /// </summary>
    private const float AttributionMarginPercent = 0.02f;

    /// <summary>
    /// Separator line width relative to poster width.
    /// </summary>
    private const float SeparatorLineWidthPercent = 0.15f;

    /// <summary>
    /// Separator line stroke thickness in pixels (scaled by DPI).
    /// </summary>
    private const float SeparatorLineThickness = 1.5f;

    private readonly string? _fontsDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="TypographyRenderer"/> class.
    /// </summary>
    /// <param name="fontsDirectory">Optional path to the fonts directory. If null, uses "fonts" relative to current directory.</param>
    public TypographyRenderer(string? fontsDirectory = null)
    {
        _fontsDirectory = fontsDirectory ?? "fonts";
    }

    /// <inheritdoc />
    public void Render(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        // Render city name if provided
        if (!string.IsNullOrWhiteSpace(context.CityName))
        {
            RenderCityName(canvas, context, context.CityName);
        }

        // Render separator line
        RenderSeparatorLine(canvas, context);

        // Render country if provided
        if (!string.IsNullOrWhiteSpace(context.CountryLabel))
        {
            RenderCountry(canvas, context, context.CountryLabel);
        }

        // Render coordinates if provided
        if (!string.IsNullOrWhiteSpace(context.CoordinatesLabel))
        {
            RenderCoordinates(canvas, context, context.CoordinatesLabel);
        }

        // Always render attribution
        RenderAttribution(canvas, context);
    }

    /// <inheritdoc />
    public void RenderCityName(SKCanvas canvas, PosterRenderContext context, string cityName)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(cityName))
        {
            return;
        }

        // Convert to spaced uppercase letters
        string spacedName = ToSpacedUppercase(cityName);

        // Calculate font size with scaling and dynamic reduction for long names
        float scaledFontSize = ScaleFontSize(BaseCityFontSize, context.WidthInches, context.Dpi);
        
        // Reduce font size for names longer than threshold
        if (cityName.Length > CityNameLengthThreshold)
        {
            float reductionFactor = (float)CityNameLengthThreshold / cityName.Length;
            scaledFontSize *= reductionFactor;
        }

        float yPosition = CalculateYPosition(CityNamePositionPercent, context);

        // Use custom font if provided, otherwise use system default bold
        using var typeface = context.FontCity != null 
            ? LoadTypeface(context.FontCity) 
            : SKTypeface.FromFamilyName(null, SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, scaledFontSize);
        using var paint = CreateTextPaint(context.Theme.Text);

        DrawCenteredText(canvas, spacedName, yPosition, font, paint, context.WidthPixels);
    }

    /// <inheritdoc />
    public void RenderCountry(SKCanvas canvas, PosterRenderContext context, string country)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(country))
        {
            return;
        }

        string upperCountry = country.ToUpperInvariant();
        float scaledFontSize = ScaleFontSize(BaseCountryFontSize, context.WidthInches, context.Dpi);
        float yPosition = CalculateYPosition(CountryPositionPercent, context);

        // Use custom font if provided, otherwise use system default light
        using var typeface = context.FontCountry != null 
            ? LoadTypeface(context.FontCountry) 
            : SKTypeface.FromFamilyName(null, SKFontStyleWeight.Light, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, scaledFontSize);
        using var paint = CreateTextPaint(context.Theme.Text);

        DrawCenteredText(canvas, upperCountry, yPosition, font, paint, context.WidthPixels);
    }

    /// <inheritdoc />
    public void RenderCoordinates(SKCanvas canvas, PosterRenderContext context, string coordinates)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(coordinates))
        {
            return;
        }

        float scaledFontSize = ScaleFontSize(BaseCoordinatesFontSize, context.WidthInches, context.Dpi);
        float yPosition = CalculateYPosition(CoordinatesPositionPercent, context);

        // Use custom font if provided, otherwise use system default
        using var typeface = context.FontCoordinates != null 
            ? LoadTypeface(context.FontCoordinates) 
            : SKTypeface.Default;
        using var font = new SKFont(typeface, scaledFontSize);
        using var paint = CreateTextPaint(context.Theme.Text);

        DrawCenteredText(canvas, coordinates, yPosition, font, paint, context.WidthPixels);
    }

    /// <inheritdoc />
    public void RenderSeparatorLine(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        float yPosition = CalculateYPosition(SeparatorPositionPercent, context);
        float lineWidth = context.WidthPixels * SeparatorLineWidthPercent;
        float startX = (context.WidthPixels - lineWidth) / 2f;
        float endX = startX + lineWidth;
        float strokeWidth = SeparatorLineThickness * context.Dpi / 72f; // Scale to DPI

        using var paint = new SKPaint
        {
            Color = ToSkColor(context.Theme.Text),
            StrokeWidth = strokeWidth,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke
        };

        canvas.DrawLine(startX, yPosition, endX, yPosition, paint);
    }

    /// <inheritdoc />
    public void RenderAttribution(SKCanvas canvas, PosterRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(context);

        float scaledFontSize = ScaleFontSize(BaseAttributionFontSize, context.WidthInches, context.Dpi);
        float margin = context.WidthPixels * AttributionMarginPercent;

        // Use custom font if provided, otherwise use system default light
        using var typeface = context.FontAttribution != null 
            ? LoadTypeface(context.FontAttribution) 
            : SKTypeface.FromFamilyName(null, SKFontStyleWeight.Light, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        using var font = new SKFont(typeface, scaledFontSize);
        using var paint = CreateTextPaint(context.Theme.Text, AttributionOpacity);

        // Measure text to position at bottom right
        float textWidth = font.MeasureText(AttributionText);
        float x = context.WidthPixels - textWidth - margin;
        float y = context.HeightPixels - margin;

        canvas.DrawText(AttributionText, x, y, SKTextAlign.Left, font, paint);
    }

    /// <summary>
    /// Converts text to spaced uppercase letters (e.g., "New York" -> "N E W   Y O R K").
    /// </summary>
    /// <param name="text">The text to convert.</param>
    /// <returns>The spaced uppercase text.</returns>
    private static string ToSpacedUppercase(string text)
    {
        var upper = text.ToUpperInvariant();
        var chars = new List<char>();

        foreach (char c in upper)
        {
            if (c == ' ')
            {
                // Add extra space for word separation
                chars.Add(' ');
                chars.Add(' ');
            }
            else
            {
                if (chars.Count > 0 && chars[^1] != ' ')
                {
                    chars.Add(' ');
                }
                chars.Add(c);
            }
        }

        return new string(chars.ToArray());
    }

    /// <summary>
    /// Scales a base font size based on poster width relative to reference width.
    /// </summary>
    /// <param name="baseFontSize">The base font size in points at reference width.</param>
    /// <param name="widthInches">The actual poster width in inches.</param>
    /// <param name="dpi">The DPI of the output.</param>
    /// <returns>The scaled font size in pixels.</returns>
    private static float ScaleFontSize(float baseFontSize, double widthInches, int dpi)
    {
        // Scale font size proportionally to width
        float scaleFactor = (float)(widthInches / ReferenceWidthInches);
        float scaledPoints = baseFontSize * scaleFactor;
        
        // Convert points to pixels (1 point = 1/72 inch)
        return scaledPoints * dpi / 72f;
    }

    /// <summary>
    /// Calculates the Y position in pixels from a percentage from the bottom.
    /// Adjusts for landscape aspect ratios by scaling positions based on height ratio.
    /// This matches the Python implementation's height_scale logic.
    /// </summary>
    /// <param name="percentFromBottom">The percentage from the bottom (0.0 to 1.0).</param>
    /// <param name="context">The render context.</param>
    /// <returns>The Y position in pixels from the top.</returns>
    private static float CalculateYPosition(float percentFromBottom, PosterRenderContext context)
    {
        float adjustedPercent = percentFromBottom;

        // Calculate height scale factor (reference height is 16 inches for portrait)
        // When height_scale < 1 (landscape), we divide by it to push text higher
        float heightScale = (float)(context.HeightInches / ReferenceHeightInches);
        
        if (heightScale < 1.0f)
        {
            // For landscape (smaller height), scale positions up proportionally
            adjustedPercent = percentFromBottom / heightScale;
            
            // Clamp to valid range (matching Python's clamp values)
            // city_y max = 0.35, country_y max = 0.25, coords_y max = 0.18, line_y max = 0.30
            adjustedPercent = Math.Min(adjustedPercent, 0.35f);
        }

        // Convert from "percent from bottom" to actual Y coordinate from top
        return context.HeightPixels * (1.0f - adjustedPercent);
    }

    /// <summary>
    /// Loads a typeface from either a font file or system font name.
    /// If the font specification ends with a font file extension (.ttf, .otf, .ttc),
    /// it's treated as a file path and loaded from the fonts directory.
    /// Otherwise, it's treated as a system font family name.
    /// </summary>
    /// <param name="fontSpec">The font file name (e.g., "Roboto-Bold.ttf") or system font name (e.g., "Arial").</param>
    /// <returns>The loaded typeface or default if not found.</returns>
    private SKTypeface LoadTypeface(string fontSpec)
    {
        // Check if this is a font file (has font extension)
        if (IsFontFile(fontSpec))
        {
            return LoadTypefaceFromFile(fontSpec);
        }
        
        // Otherwise, try to load as a system font family name
        return LoadTypefaceFromSystem(fontSpec);
    }

    /// <summary>
    /// Determines if the font specification is a font file path.
    /// </summary>
    private static bool IsFontFile(string fontSpec)
    {
        var extension = Path.GetExtension(fontSpec).ToLowerInvariant();
        return extension is ".ttf" or ".otf" or ".ttc" or ".woff" or ".woff2";
    }

    /// <summary>
    /// Loads a typeface from a font file in the fonts directory.
    /// </summary>
    private SKTypeface LoadTypefaceFromFile(string fontFileName)
    {
        string fontPath = Path.Combine(_fontsDirectory!, fontFileName);

        if (File.Exists(fontPath))
        {
            var typeface = SKTypeface.FromFile(fontPath);
            if (typeface != null)
            {
                return typeface;
            }
        }

        // Fallback to system default
        return SKTypeface.Default;
    }

    /// <summary>
    /// Loads a typeface from the system fonts by family name.
    /// Supports specifying style with font name (e.g., "Arial Bold", "Times New Roman Italic").
    /// </summary>
    private static SKTypeface LoadTypefaceFromSystem(string fontFamilyName)
    {
        // Parse font family and style from the name
        var (family, style) = ParseFontFamilyAndStyle(fontFamilyName);
        
        var typeface = SKTypeface.FromFamilyName(family, style);
        if (typeface != null && typeface.FamilyName != SKTypeface.Default.FamilyName)
        {
            return typeface;
        }

        // Try without parsing style (exact family name)
        typeface = SKTypeface.FromFamilyName(fontFamilyName);
        if (typeface != null && typeface.FamilyName != SKTypeface.Default.FamilyName)
        {
            return typeface;
        }

        // Fallback to system default
        return SKTypeface.Default;
    }

    /// <summary>
    /// Parses a font family name and extracts any style keywords.
    /// E.g., "Arial Bold" -> ("Arial", Bold), "Times New Roman Italic" -> ("Times New Roman", Italic)
    /// </summary>
    private static (string Family, SKFontStyle Style) ParseFontFamilyAndStyle(string fontName)
    {
        var name = fontName.Trim();
        var weight = SKFontStyleWeight.Normal;
        var slant = SKFontStyleSlant.Upright;
        
        // Check for weight keywords (check longer names first)
        if (name.EndsWith(" Black", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.Black;
            name = name[..^6].Trim();
        }
        else if (name.EndsWith(" ExtraBold", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.ExtraBold;
            name = name[..^10].Trim();
        }
        else if (name.EndsWith(" Bold", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.Bold;
            name = name[..^5].Trim();
        }
        else if (name.EndsWith(" SemiBold", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.SemiBold;
            name = name[..^9].Trim();
        }
        else if (name.EndsWith(" Medium", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.Medium;
            name = name[..^7].Trim();
        }
        else if (name.EndsWith(" Light", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.Light;
            name = name[..^6].Trim();
        }
        else if (name.EndsWith(" ExtraLight", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.ExtraLight;
            name = name[..^11].Trim();
        }
        else if (name.EndsWith(" Thin", StringComparison.OrdinalIgnoreCase))
        {
            weight = SKFontStyleWeight.Thin;
            name = name[..^5].Trim();
        }
        
        // Check for slant keywords
        if (name.EndsWith(" Italic", StringComparison.OrdinalIgnoreCase))
        {
            slant = SKFontStyleSlant.Italic;
            name = name[..^7].Trim();
        }
        else if (name.EndsWith(" Oblique", StringComparison.OrdinalIgnoreCase))
        {
            slant = SKFontStyleSlant.Oblique;
            name = name[..^8].Trim();
        }
        
        return (name, new SKFontStyle(weight, SKFontStyleWidth.Normal, slant));
    }

    /// <summary>
    /// Creates a text paint with the specified settings.
    /// </summary>
    /// <param name="color">The text color.</param>
    /// <param name="alpha">Optional alpha override (0-255).</param>
    /// <returns>The configured paint object.</returns>
    private static SKPaint CreateTextPaint(Color color, byte? alpha = null)
    {
        var skColor = alpha.HasValue
            ? new SKColor(color.R, color.G, color.B, alpha.Value)
            : ToSkColor(color);

        return new SKPaint
        {
            Color = skColor,
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };
    }

    /// <summary>
    /// Draws text centered horizontally on the canvas.
    /// </summary>
    /// <param name="canvas">The canvas to draw on.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="y">The Y position.</param>
    /// <param name="font">The font to use.</param>
    /// <param name="paint">The paint to use.</param>
    /// <param name="canvasWidth">The canvas width for centering.</param>
    private static void DrawCenteredText(SKCanvas canvas, string text, float y, SKFont font, SKPaint paint, int canvasWidth)
    {
        float textWidth = font.MeasureText(text);
        float x = (canvasWidth - textWidth) / 2f;
        canvas.DrawText(text, x, y, SKTextAlign.Left, font, paint);
    }

    /// <summary>
    /// Converts a System.Drawing.Color to an SKColor.
    /// </summary>
    /// <param name="color">The color to convert.</param>
    /// <returns>The equivalent SKColor.</returns>
    private static SKColor ToSkColor(Color color) =>
        new(color.R, color.G, color.B, color.A);
}
