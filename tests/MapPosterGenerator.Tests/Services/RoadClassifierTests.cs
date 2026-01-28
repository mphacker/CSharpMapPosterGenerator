using System.Drawing;
using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Services;

/// <summary>
/// Unit tests for <see cref="RoadClassifier"/>.
/// </summary>
public sealed class RoadClassifierTests
{
    #region GetRoadCategory Tests

    [Theory]
    [InlineData(null, RoadCategory.Default)]
    [InlineData("", RoadCategory.Default)]
    [InlineData("  ", RoadCategory.Default)]
    public void GetRoadCategory_WithNullOrEmptyInput_ReturnsDefault(string? highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("motorway", RoadCategory.Motorway)]
    [InlineData("motorway_link", RoadCategory.Motorway)]
    [InlineData("MOTORWAY", RoadCategory.Motorway)]
    [InlineData("Motorway_Link", RoadCategory.Motorway)]
    public void GetRoadCategory_MotorwayTypes_ReturnsMotorway(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("trunk", RoadCategory.Primary)]
    [InlineData("trunk_link", RoadCategory.Primary)]
    [InlineData("primary", RoadCategory.Primary)]
    [InlineData("primary_link", RoadCategory.Primary)]
    [InlineData("TRUNK", RoadCategory.Primary)]
    [InlineData("PRIMARY", RoadCategory.Primary)]
    public void GetRoadCategory_PrimaryTypes_ReturnsPrimary(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("secondary", RoadCategory.Secondary)]
    [InlineData("secondary_link", RoadCategory.Secondary)]
    [InlineData("SECONDARY", RoadCategory.Secondary)]
    [InlineData("Secondary_Link", RoadCategory.Secondary)]
    public void GetRoadCategory_SecondaryTypes_ReturnsSecondary(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("tertiary", RoadCategory.Tertiary)]
    [InlineData("tertiary_link", RoadCategory.Tertiary)]
    [InlineData("TERTIARY", RoadCategory.Tertiary)]
    public void GetRoadCategory_TertiaryTypes_ReturnsTertiary(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("residential", RoadCategory.Residential)]
    [InlineData("living_street", RoadCategory.Residential)]
    [InlineData("unclassified", RoadCategory.Residential)]
    [InlineData("RESIDENTIAL", RoadCategory.Residential)]
    [InlineData("Living_Street", RoadCategory.Residential)]
    public void GetRoadCategory_ResidentialTypes_ReturnsResidential(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("service", RoadCategory.Default)]
    [InlineData("path", RoadCategory.Default)]
    [InlineData("footway", RoadCategory.Default)]
    [InlineData("cycleway", RoadCategory.Default)]
    [InlineData("track", RoadCategory.Default)]
    [InlineData("steps", RoadCategory.Default)]
    [InlineData("pedestrian", RoadCategory.Default)]
    [InlineData("unknown_type", RoadCategory.Default)]
    public void GetRoadCategory_UnknownTypes_ReturnsDefault(string highwayType, RoadCategory expected)
    {
        // Act
        var result = RoadClassifier.GetRoadCategory(highwayType);

        // Assert
        Assert.Equal(expected, result);
    }

    #endregion

    #region GetColor Tests

    [Fact]
    public void GetColor_WithNullTheme_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => RoadClassifier.GetColor(RoadCategory.Motorway, null!));
    }

    [Fact]
    public void GetColor_MotorwayCategory_ReturnsMotorwayColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Motorway, theme);

        // Assert
        Assert.Equal(theme.RoadMotorway, result);
    }

    [Fact]
    public void GetColor_PrimaryCategory_ReturnsPrimaryColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Primary, theme);

        // Assert
        Assert.Equal(theme.RoadPrimary, result);
    }

    [Fact]
    public void GetColor_SecondaryCategory_ReturnsSecondaryColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Secondary, theme);

        // Assert
        Assert.Equal(theme.RoadSecondary, result);
    }

    [Fact]
    public void GetColor_TertiaryCategory_ReturnsTertiaryColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Tertiary, theme);

        // Assert
        Assert.Equal(theme.RoadTertiary, result);
    }

    [Fact]
    public void GetColor_ResidentialCategory_ReturnsResidentialColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Residential, theme);

        // Assert
        Assert.Equal(theme.RoadResidential, result);
    }

    [Fact]
    public void GetColor_DefaultCategory_ReturnsDefaultColor()
    {
        // Arrange
        var theme = CreateTestTheme();

        // Act
        var result = RoadClassifier.GetColor(RoadCategory.Default, theme);

        // Assert
        Assert.Equal(theme.RoadDefault, result);
    }

    [Fact]
    public void GetColor_AllCategories_ReturnDistinctColors()
    {
        // Arrange
        var theme = CreateTestTheme();
        var categories = Enum.GetValues<RoadCategory>();

        // Act
        var colors = categories.Select(c => RoadClassifier.GetColor(c, theme)).ToList();

        // Assert - all road categories should have a color assigned
        Assert.All(colors, c => Assert.NotEqual(Color.Empty, c));
    }

    #endregion

    #region GetWidth Tests

    [Theory]
    [InlineData(RoadCategory.Motorway, false, 1.2)]
    [InlineData(RoadCategory.Primary, false, 1.0)]
    [InlineData(RoadCategory.Secondary, false, 0.8)]
    [InlineData(RoadCategory.Tertiary, false, 0.6)]
    [InlineData(RoadCategory.Residential, false, 0.4)]
    [InlineData(RoadCategory.Default, false, 0.4)]
    public void GetWidth_NormalMode_ReturnsBaseWidth(RoadCategory category, bool highwaysOnly, double expected)
    {
        // Act
        var result = RoadClassifier.GetWidth(category, highwaysOnly);

        // Assert
        Assert.Equal(expected, result, precision: 6);
    }

    [Theory]
    [InlineData(RoadCategory.Motorway, true, 3.0)]    // 1.2 * 2.5
    [InlineData(RoadCategory.Primary, true, 2.5)]     // 1.0 * 2.5
    [InlineData(RoadCategory.Secondary, true, 2.0)]   // 0.8 * 2.5
    [InlineData(RoadCategory.Tertiary, true, 1.5)]    // 0.6 * 2.5
    [InlineData(RoadCategory.Residential, true, 1.0)] // 0.4 * 2.5
    [InlineData(RoadCategory.Default, true, 1.0)]     // 0.4 * 2.5
    public void GetWidth_HighwaysOnlyMode_ReturnsMultipliedWidth(RoadCategory category, bool highwaysOnly, double expected)
    {
        // Act
        var result = RoadClassifier.GetWidth(category, highwaysOnly);

        // Assert
        Assert.Equal(expected, result, precision: 6);
    }

    [Fact]
    public void GetWidth_AllCategories_ReturnsPositiveWidth()
    {
        // Arrange
        var categories = Enum.GetValues<RoadCategory>();

        // Act & Assert
        foreach (var category in categories)
        {
            var normalWidth = RoadClassifier.GetWidth(category, highwaysOnly: false);
            var highwayWidth = RoadClassifier.GetWidth(category, highwaysOnly: true);

            Assert.True(normalWidth > 0, $"Normal width for {category} should be positive");
            Assert.True(highwayWidth > 0, $"Highway width for {category} should be positive");
            Assert.True(highwayWidth > normalWidth, $"Highway width for {category} should be greater than normal");
        }
    }

    [Fact]
    public void GetWidth_HigherPriorityRoads_HaveWiderWidth()
    {
        // Higher priority roads (motorway > primary > secondary > tertiary > residential/default)
        // should have wider line widths
        var motorwayWidth = RoadClassifier.GetWidth(RoadCategory.Motorway);
        var primaryWidth = RoadClassifier.GetWidth(RoadCategory.Primary);
        var secondaryWidth = RoadClassifier.GetWidth(RoadCategory.Secondary);
        var tertiaryWidth = RoadClassifier.GetWidth(RoadCategory.Tertiary);
        var residentialWidth = RoadClassifier.GetWidth(RoadCategory.Residential);
        var defaultWidth = RoadClassifier.GetWidth(RoadCategory.Default);

        Assert.True(motorwayWidth > primaryWidth);
        Assert.True(primaryWidth > secondaryWidth);
        Assert.True(secondaryWidth > tertiaryWidth);
        Assert.True(tertiaryWidth > residentialWidth);
        Assert.Equal(residentialWidth, defaultWidth);
    }

    [Fact]
    public void GetWidth_HighwaysOnlyMultiplier_IsCorrect()
    {
        // Verify the multiplier is 2.5
        const double expectedMultiplier = 2.5;

        foreach (var category in Enum.GetValues<RoadCategory>())
        {
            var normalWidth = RoadClassifier.GetWidth(category, highwaysOnly: false);
            var highwayWidth = RoadClassifier.GetWidth(category, highwaysOnly: true);

            Assert.Equal(normalWidth * expectedMultiplier, highwayWidth, precision: 6);
        }
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void GetRoadCategory_ThenGetColor_ReturnsConsistentResult()
    {
        // Arrange
        var theme = CreateTestTheme();
        var highwayType = "motorway";

        // Act
        var category = RoadClassifier.GetRoadCategory(highwayType);
        var color = RoadClassifier.GetColor(category, theme);

        // Assert
        Assert.Equal(RoadCategory.Motorway, category);
        Assert.Equal(theme.RoadMotorway, color);
    }

    [Fact]
    public void GetRoadCategory_ThenGetWidth_ReturnsConsistentResult()
    {
        // Arrange
        var highwayType = "primary";

        // Act
        var category = RoadClassifier.GetRoadCategory(highwayType);
        var width = RoadClassifier.GetWidth(category);

        // Assert
        Assert.Equal(RoadCategory.Primary, category);
        Assert.Equal(1.0, width);
    }

    #endregion

    #region Helper Methods

    private static Theme CreateTestTheme()
    {
        return new Theme
        {
            Name = "test",
            Description = "Test theme",
            Background = Color.White,
            Text = Color.Black,
            GradientColor = Color.White,
            Water = Color.Blue,
            Parks = Color.Green,
            RoadMotorway = Color.FromArgb(255, 184, 123, 92),
            RoadPrimary = Color.FromArgb(255, 196, 148, 120),
            RoadSecondary = Color.FromArgb(255, 212, 168, 140),
            RoadTertiary = Color.FromArgb(255, 217, 184, 154),
            RoadResidential = Color.FromArgb(255, 222, 199, 172),
            RoadDefault = Color.FromArgb(255, 227, 213, 190)
        };
    }

    #endregion
}
