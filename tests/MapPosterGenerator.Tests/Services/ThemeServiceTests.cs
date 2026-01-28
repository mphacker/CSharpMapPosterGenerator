using System.Drawing;
using System.Text.Json;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Services;

/// <summary>
/// Unit tests for <see cref="ThemeService"/>.
/// </summary>
public sealed class ThemeServiceTests : IDisposable
{
    private readonly string _testThemesDirectory;

    public ThemeServiceTests()
    {
        _testThemesDirectory = Path.Combine(Path.GetTempPath(), $"ThemeServiceTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testThemesDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testThemesDirectory))
        {
            Directory.Delete(_testThemesDirectory, recursive: true);
        }
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullDirectory_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new ThemeService(null!));
    }

    [Fact]
    public void Constructor_WithValidDirectory_DoesNotThrow()
    {
        // Act
        var service = new ThemeService(_testThemesDirectory);

        // Assert
        Assert.NotNull(service);
    }

    #endregion

    #region GetAvailableThemes Tests

    [Fact]
    public void GetAvailableThemes_WhenDirectoryDoesNotExist_ReturnsDefaultThemeName()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var service = new ThemeService(nonExistentPath);

        // Act
        var themes = service.GetAvailableThemes();

        // Assert
        Assert.Single(themes);
        Assert.Equal("terracotta", themes[0]);
    }

    [Fact]
    public void GetAvailableThemes_WhenDirectoryIsEmpty_ReturnsDefaultThemeName()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var themes = service.GetAvailableThemes();

        // Assert
        Assert.Single(themes);
        Assert.Equal("terracotta", themes[0]);
    }

    [Fact]
    public void GetAvailableThemes_WithMultipleThemeFiles_ReturnsAllThemeNames()
    {
        // Arrange
        CreateThemeFile("arctic");
        CreateThemeFile("midnight");
        CreateThemeFile("terracotta");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var themes = service.GetAvailableThemes();

        // Assert
        Assert.Equal(3, themes.Count);
        Assert.Contains("arctic", themes);
        Assert.Contains("midnight", themes);
        Assert.Contains("terracotta", themes);
    }

    [Fact]
    public void GetAvailableThemes_ReturnsThemesSortedAlphabetically()
    {
        // Arrange
        CreateThemeFile("zebra");
        CreateThemeFile("alpha");
        CreateThemeFile("middle");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var themes = service.GetAvailableThemes();

        // Assert
        Assert.Equal(new[] { "alpha", "middle", "zebra" }, themes);
    }

    [Fact]
    public void GetAvailableThemes_IgnoresNonJsonFiles()
    {
        // Arrange
        CreateThemeFile("valid");
        File.WriteAllText(Path.Combine(_testThemesDirectory, "readme.txt"), "Not a theme");
        File.WriteAllText(Path.Combine(_testThemesDirectory, "config.xml"), "<config/>");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var themes = service.GetAvailableThemes();

        // Assert
        Assert.Single(themes);
        Assert.Equal("valid", themes[0]);
    }

    #endregion

    #region LoadTheme Tests

    [Fact]
    public void LoadTheme_WithNullThemeName_ThrowsArgumentNullException()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => service.LoadTheme(null!));
    }

    [Fact]
    public void LoadTheme_WithEmptyThemeName_ThrowsArgumentException()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => service.LoadTheme(string.Empty));
    }

    [Fact]
    public void LoadTheme_WithWhitespaceThemeName_ThrowsArgumentException()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => service.LoadTheme("   "));
    }

    [Fact]
    public void LoadTheme_WhenThemeFileDoesNotExist_ThrowsFileNotFoundException()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act & Assert
        var exception = Assert.Throws<FileNotFoundException>(() => service.LoadTheme("nonexistent"));
        Assert.Contains("nonexistent", exception.Message);
    }

    [Fact]
    public void LoadTheme_WithValidThemeFile_ReturnsTheme()
    {
        // Arrange
        CreateThemeFile("test-theme", "Test Theme", "A test theme");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.LoadTheme("test-theme");

        // Assert
        Assert.NotNull(theme);
        Assert.Equal("Test Theme", theme.Name);
        Assert.Equal("A test theme", theme.Description);
    }

    [Fact]
    public void LoadTheme_WithValidThemeFile_ParsesColorsCorrectly()
    {
        // Arrange
        CreateThemeFile("color-test");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.LoadTheme("color-test");

        // Assert
        Assert.Equal(Color.FromArgb(255, 245, 237, 228), theme.Background);
        Assert.Equal(Color.FromArgb(255, 44, 40, 37), theme.Text);
    }

    [Fact]
    public void LoadTheme_WithInvalidJson_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = Path.Combine(_testThemesDirectory, "invalid.json");
        File.WriteAllText(filePath, "{ not valid json ]");
        var service = new ThemeService(_testThemesDirectory);

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => service.LoadTheme("invalid"));
        Assert.Contains("Invalid JSON", exception.Message);
    }

    [Fact]
    public void LoadTheme_TerracottaNotFound_ReturnsFallbackTheme()
    {
        // Arrange - use a directory without any files
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.LoadTheme("terracotta");

        // Assert - should get embedded default
        Assert.NotNull(theme);
        Assert.Equal("terracotta", theme.Name);
        Assert.Equal("Warm terracotta tones with cream background", theme.Description);
    }

    [Fact]
    public void LoadTheme_WithCommentsInJson_ParsesSuccessfully()
    {
        // Arrange
        var filePath = Path.Combine(_testThemesDirectory, "with-comments.json");
        var jsonWithComments = """
            {
                // This is a comment
                "name": "with-comments",
                "description": "Theme with comments",
                "background": "#F5EDE4",
                "text": "#2C2825",
                "gradient_color": "#F5EDE4",
                "water": "#C8D4D8",
                "parks": "#D4DFD0",
                "road_motorway": "#B87B5C",
                "road_primary": "#C49478",
                "road_secondary": "#D4A88C",
                "road_tertiary": "#D9B89A",
                "road_residential": "#DEC7AC",
                "road_default": "#E3D5BE"
            }
            """;
        File.WriteAllText(filePath, jsonWithComments);
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.LoadTheme("with-comments");

        // Assert
        Assert.Equal("with-comments", theme.Name);
    }

    [Fact]
    public void LoadTheme_WithTrailingCommas_ParsesSuccessfully()
    {
        // Arrange
        var filePath = Path.Combine(_testThemesDirectory, "trailing-commas.json");
        var jsonWithTrailingCommas = """
            {
                "name": "trailing-commas",
                "description": "Theme with trailing commas",
                "background": "#F5EDE4",
                "text": "#2C2825",
                "gradient_color": "#F5EDE4",
                "water": "#C8D4D8",
                "parks": "#D4DFD0",
                "road_motorway": "#B87B5C",
                "road_primary": "#C49478",
                "road_secondary": "#D4A88C",
                "road_tertiary": "#D9B89A",
                "road_residential": "#DEC7AC",
                "road_default": "#E3D5BE",
            }
            """;
        File.WriteAllText(filePath, jsonWithTrailingCommas);
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.LoadTheme("trailing-commas");

        // Assert
        Assert.Equal("trailing-commas", theme.Name);
    }

    #endregion

    #region GetDefaultTheme Tests

    [Fact]
    public void GetDefaultTheme_WhenFileDoesNotExist_ReturnsEmbeddedTerracottaTheme()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.GetDefaultTheme();

        // Assert
        Assert.NotNull(theme);
        Assert.Equal("terracotta", theme.Name);
        Assert.Equal("Warm terracotta tones with cream background", theme.Description);
    }

    [Fact]
    public void GetDefaultTheme_WhenFileExists_ReturnsFileTheme()
    {
        // Arrange
        CreateThemeFile("terracotta", "terracotta", "Custom terracotta theme from file");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.GetDefaultTheme();

        // Assert
        Assert.Equal("terracotta", theme.Name);
        Assert.Equal("Custom terracotta theme from file", theme.Description);
    }

    [Fact]
    public void GetDefaultTheme_WhenFileIsInvalidJson_ReturnsEmbeddedTheme()
    {
        // Arrange
        var filePath = Path.Combine(_testThemesDirectory, "terracotta.json");
        File.WriteAllText(filePath, "{ invalid json");
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.GetDefaultTheme();

        // Assert
        Assert.NotNull(theme);
        Assert.Equal("terracotta", theme.Name);
        Assert.Equal("Warm terracotta tones with cream background", theme.Description);
    }

    [Fact]
    public void GetDefaultTheme_ReturnsThemeWithAllRequiredColors()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.GetDefaultTheme();

        // Assert
        Assert.NotEqual(Color.Empty, theme.Background);
        Assert.NotEqual(Color.Empty, theme.Text);
        Assert.NotEqual(Color.Empty, theme.GradientColor);
        Assert.NotEqual(Color.Empty, theme.Water);
        Assert.NotEqual(Color.Empty, theme.Parks);
        Assert.NotEqual(Color.Empty, theme.RoadMotorway);
        Assert.NotEqual(Color.Empty, theme.RoadPrimary);
        Assert.NotEqual(Color.Empty, theme.RoadSecondary);
        Assert.NotEqual(Color.Empty, theme.RoadTertiary);
        Assert.NotEqual(Color.Empty, theme.RoadResidential);
        Assert.NotEqual(Color.Empty, theme.RoadDefault);
    }

    [Fact]
    public void GetDefaultTheme_VerifyEmbeddedTerracottaColors()
    {
        // Arrange
        var service = new ThemeService(_testThemesDirectory);

        // Act
        var theme = service.GetDefaultTheme();

        // Assert - verify specific embedded terracotta colors
        Assert.Equal(Color.FromArgb(255, 245, 237, 228), theme.Background); // #F5EDE4
        Assert.Equal(Color.FromArgb(255, 44, 40, 37), theme.Text);          // #2C2825
        Assert.Equal(Color.FromArgb(255, 184, 123, 92), theme.RoadMotorway); // #B87B5C
    }

    #endregion

    #region Helper Methods

    private void CreateThemeFile(string name, string? themeName = null, string? description = null)
    {
        var filePath = Path.Combine(_testThemesDirectory, $"{name}.json");
        var themeJson = $$"""
            {
                "name": "{{themeName ?? name}}",
                "description": "{{description ?? $"Test theme {name}"}}",
                "background": "#F5EDE4",
                "text": "#2C2825",
                "gradient_color": "#F5EDE4",
                "water": "#C8D4D8",
                "parks": "#D4DFD0",
                "road_motorway": "#B87B5C",
                "road_primary": "#C49478",
                "road_secondary": "#D4A88C",
                "road_tertiary": "#D9B89A",
                "road_residential": "#DEC7AC",
                "road_default": "#E3D5BE"
            }
            """;
        File.WriteAllText(filePath, themeJson);
    }

    #endregion
}
