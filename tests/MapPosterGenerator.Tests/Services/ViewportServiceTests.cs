using MapPosterGenerator.Core.Models;
using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Services;

/// <summary>
/// Unit tests for <see cref="ViewportService"/>.
/// </summary>
public sealed class ViewportServiceTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_Default_UsesDefaultCompensationFactor()
    {
        // Act
        var service = new ViewportService();

        // Assert - indirectly verify by calculating bounds
        var center = new ProjectedPoint(0, 0);
        var bounds = service.CalculateCropBounds(center, 1000, 12, 16);
        
        // With factor 1.0 and portrait 12x16 (aspect 0.75), radius 1000
        // halfHeight = 1000, halfWidth = 1000 * 0.75 = 750
        Assert.Equal(-750, bounds.MinX, precision: 0);
        Assert.Equal(750, bounds.MaxX, precision: 0);
        Assert.Equal(-1000, bounds.MinY, precision: 0);
        Assert.Equal(1000, bounds.MaxY, precision: 0);
    }

    [Fact]
    public void Constructor_WithValidFactor_DoesNotThrow()
    {
        // Act & Assert
        var service = new ViewportService(1.5);
        Assert.NotNull(service);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.5)]
    public void Constructor_WithInvalidFactor_ThrowsArgumentOutOfRangeException(double factor)
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new ViewportService(factor));
        Assert.Contains("Distance compensation factor must be greater than zero", exception.Message);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    [InlineData(10.0)]
    public void Constructor_WithVariousPositiveFactors_DoesNotThrow(double factor)
    {
        // Act & Assert
        var service = new ViewportService(factor);
        Assert.NotNull(service);
    }

    #endregion

    #region CalculateCropBounds Parameter Validation Tests

    [Fact]
    public void CalculateCropBounds_WithNullCenter_ThrowsArgumentNullException()
    {
        // Arrange
        var service = new ViewportService();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => 
            service.CalculateCropBounds(null!, 1000, 12, 16));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1000)]
    public void CalculateCropBounds_WithInvalidRadius_ThrowsArgumentOutOfRangeException(double radius)
    {
        // Arrange
        var service = new ViewportService();
        var center = new ProjectedPoint(0, 0);

        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => 
            service.CalculateCropBounds(center, radius, 12, 16));
        Assert.Contains("Radius must be greater than zero", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-12)]
    public void CalculateCropBounds_WithInvalidWidth_ThrowsArgumentOutOfRangeException(double width)
    {
        // Arrange
        var service = new ViewportService();
        var center = new ProjectedPoint(0, 0);

        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => 
            service.CalculateCropBounds(center, 1000, width, 16));
        Assert.Contains("Figure width must be greater than zero", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-16)]
    public void CalculateCropBounds_WithInvalidHeight_ThrowsArgumentOutOfRangeException(double height)
    {
        // Arrange
        var service = new ViewportService();
        var center = new ProjectedPoint(0, 0);

        // Act & Assert
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => 
            service.CalculateCropBounds(center, 1000, 12, height));
        Assert.Contains("Figure height must be greater than zero", exception.Message);
    }

    #endregion

    #region Portrait Orientation Tests

    [Fact]
    public void CalculateCropBounds_Portrait_CalculatesCorrectly()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(1000, 2000);
        const double radius = 5000;
        const double width = 12.0;  // Portrait: width < height
        const double height = 16.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        // Portrait: aspect = 12/16 = 0.75
        // halfHeight = radius = 5000
        // halfWidth = radius * aspect = 5000 * 0.75 = 3750
        Assert.Equal(1000 - 3750, bounds.MinX, precision: 0);
        Assert.Equal(1000 + 3750, bounds.MaxX, precision: 0);
        Assert.Equal(2000 - 5000, bounds.MinY, precision: 0);
        Assert.Equal(2000 + 5000, bounds.MaxY, precision: 0);
    }

    [Fact]
    public void CalculateCropBounds_Portrait_MaintainsAspectRatio()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(0, 0);
        const double radius = 10000;
        const double width = 8.0;
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        var expectedAspectRatio = width / height;
        var actualAspectRatio = bounds.Width / bounds.Height;
        Assert.Equal(expectedAspectRatio, actualAspectRatio, precision: 6);
    }

    #endregion

    #region Landscape Orientation Tests

    [Fact]
    public void CalculateCropBounds_Landscape_CalculatesCorrectly()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(1000, 2000);
        const double radius = 5000;
        const double width = 16.0;  // Landscape: width > height
        const double height = 12.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        // Landscape: aspect = 16/12 = 1.333...
        // halfWidth = radius = 5000
        // halfHeight = radius / aspect = 5000 / 1.333 = 3750
        Assert.Equal(1000 - 5000, bounds.MinX, precision: 0);
        Assert.Equal(1000 + 5000, bounds.MaxX, precision: 0);
        Assert.Equal(2000 - 3750, bounds.MinY, precision: 0);
        Assert.Equal(2000 + 3750, bounds.MaxY, precision: 0);
    }

    [Fact]
    public void CalculateCropBounds_Landscape_MaintainsAspectRatio()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(0, 0);
        const double radius = 10000;
        const double width = 20.0;
        const double height = 12.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        var expectedAspectRatio = width / height;
        var actualAspectRatio = bounds.Width / bounds.Height;
        Assert.Equal(expectedAspectRatio, actualAspectRatio, precision: 6);
    }

    #endregion

    #region Square Orientation Tests

    [Fact]
    public void CalculateCropBounds_Square_CalculatesCorrectly()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(500, 500);
        const double radius = 2000;
        const double width = 10.0;  // Square: width == height
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        // Square: aspect = 1.0, treated as landscape (aspect >= 1.0)
        // halfWidth = radius = 2000
        // halfHeight = radius / 1.0 = 2000
        Assert.Equal(500 - 2000, bounds.MinX, precision: 0);
        Assert.Equal(500 + 2000, bounds.MaxX, precision: 0);
        Assert.Equal(500 - 2000, bounds.MinY, precision: 0);
        Assert.Equal(500 + 2000, bounds.MaxY, precision: 0);
    }

    [Fact]
    public void CalculateCropBounds_Square_MaintainsAspectRatio()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(0, 0);
        const double radius = 5000;
        const double width = 15.0;
        const double height = 15.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.Equal(1.0, bounds.AspectRatio, precision: 6);
        Assert.Equal(bounds.Width, bounds.Height, precision: 6);
    }

    #endregion

    #region Distance Compensation Factor Tests

    [Fact]
    public void CalculateCropBounds_WithCompensationFactor_ScalesRadius()
    {
        // Arrange
        const double factor = 1.5;
        var service = new ViewportService(factor);
        var center = new ProjectedPoint(0, 0);
        const double radius = 1000;
        const double width = 10.0;
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        // With factor 1.5: compensatedRadius = 1000 * 1.5 = 1500
        // Square: halfWidth = halfHeight = 1500
        Assert.Equal(-1500, bounds.MinX, precision: 0);
        Assert.Equal(1500, bounds.MaxX, precision: 0);
        Assert.Equal(-1500, bounds.MinY, precision: 0);
        Assert.Equal(1500, bounds.MaxY, precision: 0);
    }

    [Theory]
    [InlineData(0.5, 500)]   // Smaller factor = smaller viewport
    [InlineData(1.0, 1000)]  // Default factor
    [InlineData(2.0, 2000)]  // Larger factor = larger viewport
    [InlineData(3.0, 3000)]
    public void CalculateCropBounds_VariousCompensationFactors_ScaleCorrectly(double factor, double expectedHalf)
    {
        // Arrange
        var service = new ViewportService(factor);
        var center = new ProjectedPoint(0, 0);
        const double radius = 1000;
        const double width = 10.0;
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.Equal(-expectedHalf, bounds.MinX, precision: 0);
        Assert.Equal(expectedHalf, bounds.MaxX, precision: 0);
    }

    #endregion

    #region Center Point Tests

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1000, 2000)]
    [InlineData(-5000, -3000)]
    [InlineData(123456.789, 987654.321)]
    public void CalculateCropBounds_VariousCenterPoints_CentersBoundsCorrectly(double centerX, double centerY)
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(centerX, centerY);
        const double radius = 1000;
        const double width = 10.0;
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.Equal(centerX, bounds.CenterX, precision: 6);
        Assert.Equal(centerY, bounds.CenterY, precision: 6);
    }

    [Fact]
    public void CalculateCropBounds_LargeCoordinates_HandlesCorrectly()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(1e9, 1e9);
        const double radius = 50000;
        const double width = 12.0;
        const double height = 16.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.Equal(1e9, bounds.CenterX, precision: 0);
        Assert.Equal(1e9, bounds.CenterY, precision: 0);
    }

    #endregion

    #region ViewportBounds Properties Tests

    [Fact]
    public void CalculateCropBounds_ResultHasCorrectWidthAndHeight()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(0, 0);
        const double radius = 5000;
        const double figWidth = 12.0;
        const double figHeight = 16.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, figWidth, figHeight);

        // Assert
        // Portrait: halfHeight = 5000, halfWidth = 5000 * 0.75 = 3750
        Assert.Equal(7500, bounds.Width, precision: 0);   // 2 * 3750
        Assert.Equal(10000, bounds.Height, precision: 0); // 2 * 5000
    }

    [Fact]
    public void CalculateCropBounds_ResultContainsCenter()
    {
        // Arrange
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(1234, 5678);
        const double radius = 1000;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, 12, 16);

        // Assert
        Assert.True(bounds.Contains(center));
    }

    #endregion

    #region Real-World Scenario Tests

    [Fact]
    public void CalculateCropBounds_TypicalPosterDimensions_CalculatesCorrectly()
    {
        // Arrange - typical poster dimensions used in the application
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(500000, 4500000); // UTM-like coordinates
        const double radius = 18000;   // 18km default distance
        const double width = 12.0;     // 12 inches
        const double height = 16.0;    // 16 inches

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        // Portrait aspect: 12/16 = 0.75
        // halfHeight = 18000
        // halfWidth = 18000 * 0.75 = 13500
        Assert.Equal(500000 - 13500, bounds.MinX, precision: 0);
        Assert.Equal(500000 + 13500, bounds.MaxX, precision: 0);
        Assert.Equal(4500000 - 18000, bounds.MinY, precision: 0);
        Assert.Equal(4500000 + 18000, bounds.MaxY, precision: 0);

        // Verify aspect ratio
        var expectedAspect = width / height;
        Assert.Equal(expectedAspect, bounds.AspectRatio, precision: 6);
    }

    [Fact]
    public void CalculateCropBounds_SmallRadius_StillWorksCorrectly()
    {
        // Arrange - small area (e.g., neighborhood-level)
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(100, 100);
        const double radius = 100;  // 100 meters
        const double width = 8.0;
        const double height = 10.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.True(bounds.Width > 0);
        Assert.True(bounds.Height > 0);
        Assert.True(bounds.Contains(center));
    }

    [Fact]
    public void CalculateCropBounds_LargeRadius_StillWorksCorrectly()
    {
        // Arrange - large area (e.g., country-level)
        var service = new ViewportService(1.0);
        var center = new ProjectedPoint(0, 0);
        const double radius = 500000;  // 500 km
        const double width = 20.0;
        const double height = 16.0;

        // Act
        var bounds = service.CalculateCropBounds(center, radius, width, height);

        // Assert
        Assert.True(bounds.Width > 0);
        Assert.True(bounds.Height > 0);
        Assert.True(bounds.Contains(center));
    }

    #endregion
}
