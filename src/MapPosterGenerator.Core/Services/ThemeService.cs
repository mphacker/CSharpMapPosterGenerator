using System.Drawing;
using System.Text.Json;
using MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service for loading and managing color themes from the file system.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private const string DefaultThemeName = "terracotta";
    private readonly string _themesDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeService"/> class.
    /// </summary>
    /// <param name="themesDirectory">The directory containing theme JSON files.</param>
    public ThemeService(string themesDirectory)
    {
        _themesDirectory = themesDirectory ?? throw new ArgumentNullException(nameof(themesDirectory));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetAvailableThemes()
    {
        if (!Directory.Exists(_themesDirectory))
        {
            return [DefaultThemeName];
        }

        var themeFiles = Directory.GetFiles(_themesDirectory, "*.json");
        var themeNames = themeFiles
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (themeNames.Count == 0)
        {
            return [DefaultThemeName];
        }

        return themeNames!;
    }

    /// <inheritdoc/>
    public Theme LoadTheme(string themeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(themeName);

        var filePath = Path.Combine(_themesDirectory, $"{themeName}.json");

        if (!File.Exists(filePath))
        {
            if (themeName.Equals(DefaultThemeName, StringComparison.OrdinalIgnoreCase))
            {
                return GetDefaultTheme();
            }

            throw new FileNotFoundException($"Theme file not found: '{filePath}'", filePath);
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var theme = JsonSerializer.Deserialize<Theme>(json, _jsonOptions);

            if (theme is null)
            {
                throw new InvalidOperationException($"Failed to deserialize theme from '{filePath}'.");
            }

            return theme;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON in theme file '{filePath}': {ex.Message}", ex);
        }
    }

    /// <inheritdoc/>
    public Theme GetDefaultTheme()
    {
        // First try to load from file if it exists
        var filePath = Path.Combine(_themesDirectory, $"{DefaultThemeName}.json");
        if (File.Exists(filePath))
        {
            try
            {
                var json = File.ReadAllText(filePath);
                var theme = JsonSerializer.Deserialize<Theme>(json, _jsonOptions);
                if (theme is not null)
                {
                    return theme;
                }
            }
            catch (JsonException)
            {
                // Fall through to embedded default
            }
        }

        // Return embedded terracotta theme as fallback
        return CreateEmbeddedTerracottaTheme();
    }

    /// <summary>
    /// Creates the embedded terracotta theme as a fallback.
    /// </summary>
    private static Theme CreateEmbeddedTerracottaTheme()
    {
        return new Theme
        {
            Name = "terracotta",
            Description = "Warm terracotta tones with cream background",
            Background = HexColorConverter.ParseHexColor("#F5EDE4"),
            Text = HexColorConverter.ParseHexColor("#2C2825"),
            GradientColor = HexColorConverter.ParseHexColor("#F5EDE4"),
            Water = HexColorConverter.ParseHexColor("#C8D4D8"),
            Parks = HexColorConverter.ParseHexColor("#D4DFD0"),
            RoadMotorway = HexColorConverter.ParseHexColor("#B87B5C"),
            RoadPrimary = HexColorConverter.ParseHexColor("#C49478"),
            RoadSecondary = HexColorConverter.ParseHexColor("#D4A88C"),
            RoadTertiary = HexColorConverter.ParseHexColor("#D9B89A"),
            RoadResidential = HexColorConverter.ParseHexColor("#DEC7AC"),
            RoadDefault = HexColorConverter.ParseHexColor("#E3D5BE")
        };
    }
}
