using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Models;
using SkiaSharp;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service for saving rendered posters to various output formats.
/// Supports PNG at 300 DPI, SVG vector format, and PDF format.
/// </summary>
public sealed class OutputService : IOutputService
{
    /// <summary>
    /// Default DPI for PNG output.
    /// </summary>
    public const int DefaultDpi = 300;

    /// <summary>
    /// Minimal padding in inches for tight bounding box.
    /// </summary>
    public const double MinimalPaddingInches = 0.05;

    private readonly string _postersDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="OutputService"/> class.
    /// </summary>
    /// <param name="postersDirectory">The directory where posters will be saved. Defaults to "posters" relative to current directory.</param>
    public OutputService(string? postersDirectory = null)
    {
        _postersDirectory = postersDirectory ?? Path.Combine(Environment.CurrentDirectory, "posters");
    }

    /// <inheritdoc />
    public async Task SaveAsync(SKSurface surface, string outputPath, OutputFormat format)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        EnsureDirectoryExists(outputPath);

        try
        {
            await Task.Run(() =>
            {
                switch (format)
                {
                    case OutputFormat.Png:
                        SaveAsPng(surface, outputPath);
                        break;
                    case OutputFormat.Svg:
                        SaveAsSvg(surface, outputPath);
                        break;
                    case OutputFormat.Pdf:
                        SaveAsPdf(surface, outputPath);
                        break;
                    default:
                        throw new RenderException($"Unsupported output format: {format}");
                }
            });
        }
        catch (RenderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new RenderException($"Failed to save poster to '{outputPath}': {ex.Message}", ex);
        }
    }

    /// <inheritdoc />
    public string GenerateFilename(string city, string theme, OutputFormat format)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(theme);

        var sanitizedCity = SanitizeFilename(city);
        var sanitizedTheme = SanitizeFilename(theme);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var extension = GetFileExtension(format);

        return $"{sanitizedCity}_{sanitizedTheme}_{timestamp}.{extension}";
    }

    /// <inheritdoc />
    public void EnsurePostersDirectoryExists()
    {
        if (!Directory.Exists(_postersDirectory))
        {
            Directory.CreateDirectory(_postersDirectory);
        }
    }

    /// <inheritdoc />
    public string GetOutputPath(string filename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);
        EnsurePostersDirectoryExists();
        return Path.Combine(_postersDirectory, filename);
    }

    /// <summary>
    /// Saves the surface as a PNG file at 300 DPI.
    /// </summary>
    private static void SaveAsPng(SKSurface surface, string outputPath)
    {
        using var image = surface.Snapshot();
        if (image == null)
        {
            throw new RenderException("Failed to capture snapshot from surface for PNG output.");
        }

        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        if (data == null)
        {
            throw new RenderException("Failed to encode image as PNG.");
        }

        using var stream = File.OpenWrite(outputPath);
        data.SaveTo(stream);
    }

    /// <summary>
    /// Saves the surface as an SVG file.
    /// </summary>
    private static void SaveAsSvg(SKSurface surface, string outputPath)
    {
        using var image = surface.Snapshot();
        if (image == null)
        {
            throw new RenderException("Failed to capture snapshot from surface for SVG output.");
        }

        var bounds = new SKRect(0, 0, image.Width, image.Height);
        
        using var stream = File.Create(outputPath);
        using var svgCanvas = SKSvgCanvas.Create(bounds, stream);
        
        svgCanvas.DrawImage(image, 0, 0);
    }

    /// <summary>
    /// Saves the surface as a PDF file.
    /// </summary>
    private static void SaveAsPdf(SKSurface surface, string outputPath)
    {
        using var image = surface.Snapshot();
        if (image == null)
        {
            throw new RenderException("Failed to capture snapshot from surface for PDF output.");
        }

        using var stream = File.Create(outputPath);
        using var document = SKDocument.CreatePdf(stream, DefaultDpi);
        
        if (document == null)
        {
            throw new RenderException("Failed to create PDF document.");
        }

        // Apply tight bounding box with minimal padding
        var paddingPixels = (float)(MinimalPaddingInches * DefaultDpi);
        var pageWidth = image.Width + (paddingPixels * 2);
        var pageHeight = image.Height + (paddingPixels * 2);

        using var canvas = document.BeginPage(pageWidth, pageHeight);
        if (canvas == null)
        {
            throw new RenderException("Failed to begin PDF page.");
        }

        // Draw image with padding offset for tight bounding box
        canvas.DrawImage(image, paddingPixels, paddingPixels);
        document.EndPage();
        document.Close();
    }

    /// <summary>
    /// Ensures the directory for the specified file path exists.
    /// </summary>
    private static void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>
    /// Sanitizes a string for use in a filename by replacing invalid characters.
    /// </summary>
    private static string SanitizeFilename(string input)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = input;

        foreach (var invalidChar in invalidChars)
        {
            sanitized = sanitized.Replace(invalidChar, '_');
        }

        // Replace spaces with underscores for cleaner filenames
        sanitized = sanitized.Replace(' ', '_');

        // Remove consecutive underscores
        while (sanitized.Contains("__"))
        {
            sanitized = sanitized.Replace("__", "_");
        }

        return sanitized.Trim('_').ToLowerInvariant();
    }

    /// <summary>
    /// Gets the file extension for the specified output format.
    /// </summary>
    private static string GetFileExtension(OutputFormat format)
    {
        return format switch
        {
            OutputFormat.Png => "png",
            OutputFormat.Svg => "svg",
            OutputFormat.Pdf => "pdf",
            _ => "png"
        };
    }
}
