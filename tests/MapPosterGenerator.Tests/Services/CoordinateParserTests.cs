using MapPosterGenerator.Core.Services;
using Xunit;

namespace MapPosterGenerator.Tests.Services;

/// <summary>
/// Unit tests for <see cref="CoordinateParser"/>.
/// </summary>
public sealed class CoordinateParserTests
{
    private readonly CoordinateParser _parser;

    public CoordinateParserTests()
    {
        _parser = new CoordinateParser();
    }

    #region Input Validation Tests

    [Fact]
    public void Parse_WithNull_ThrowsFormatException()
    {
        // Act & Assert
        var exception = Assert.Throws<FormatException>(() => _parser.Parse(null!));
        Assert.Contains("null or empty", exception.Message);
    }

    [Fact]
    public void Parse_WithEmptyString_ThrowsFormatException()
    {
        // Act & Assert
        var exception = Assert.Throws<FormatException>(() => _parser.Parse(string.Empty));
        Assert.Contains("null or empty", exception.Message);
    }

    [Fact]
    public void Parse_WithWhitespaceOnly_ThrowsFormatException()
    {
        // Act & Assert
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("   "));
        Assert.Contains("null or empty", exception.Message);
    }

    [Fact]
    public void Parse_WithInvalidFormat_ThrowsFormatException()
    {
        // Act & Assert
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("not a coordinate"));
        Assert.Contains("Unable to parse coordinate", exception.Message);
    }

    #endregion

    #region Decimal Degrees Tests

    [Theory]
    [InlineData("40.7128", 40.7128)]
    [InlineData("0", 0.0)]
    [InlineData("90", 90.0)]
    [InlineData("180", 180.0)]
    [InlineData("-40.7128", -40.7128)]
    [InlineData("-90", -90.0)]
    [InlineData("-180", -180.0)]
    [InlineData("40.71280000", 40.7128)]
    [InlineData("0.0", 0.0)]
    public void Parse_DecimalDegrees_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 10);
    }

    [Fact]
    public void Parse_DecimalDegrees_HandlesWhitespace()
    {
        // Act
        var result = _parser.Parse("  40.7128  ");

        // Assert
        Assert.Equal(40.7128, result, precision: 10);
    }

    #endregion

    #region Decimal Degrees with Direction Tests

    [Theory]
    [InlineData("40.7128 N", 40.7128)]
    [InlineData("40.7128 S", -40.7128)]
    [InlineData("73.9352 E", 73.9352)]
    [InlineData("73.9352 W", -73.9352)]
    [InlineData("40.7128N", 40.7128)]
    [InlineData("40.7128S", -40.7128)]
    [InlineData("73.9352E", 73.9352)]
    [InlineData("73.9352W", -73.9352)]
    public void Parse_DecimalWithDirection_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 10);
    }

    [Theory]
    [InlineData("40.7128 n", 40.7128)]
    [InlineData("40.7128 s", -40.7128)]
    [InlineData("73.9352 e", 73.9352)]
    [InlineData("73.9352 w", -73.9352)]
    public void Parse_DecimalWithDirection_IsCaseInsensitive(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 10);
    }

    [Theory]
    [InlineData("-40.7128 N", 40.7128)]
    [InlineData("-40.7128 S", -40.7128)]
    public void Parse_DecimalWithDirection_DirectionOverridesSign(string input, double expected)
    {
        // N/S/E/W direction determines the final sign
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 10);
    }

    #endregion

    #region Degrees Minutes Seconds (DMS) Tests

    [Theory]
    [InlineData("40° 42' 46.08\" N", 40.7128)]
    [InlineData("40° 42' 46.08\" S", -40.7128)]
    [InlineData("73° 56' 6.72\" E", 73.9352)]
    [InlineData("73° 56' 6.72\" W", -73.9352)]
    public void Parse_DMS_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 4);
    }

    [Theory]
    [InlineData("40d 42' 46.08\" N", 40.7128)]
    [InlineData("40° 42′ 46.08″ N", 40.7128)]
    public void Parse_DMS_HandlesAlternateSymbols(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 4);
    }

    [Fact]
    public void Parse_DMS_WithoutDirection_ReturnsPositiveValue()
    {
        // Act
        var result = _parser.Parse("40° 42' 46.08\"");

        // Assert
        Assert.Equal(40.7128, result, precision: 4);
    }

    [Fact]
    public void Parse_DMS_WithNegativeDegrees_ReturnsNegativeValue()
    {
        // Act
        var result = _parser.Parse("-40° 42' 46.08\"");

        // Assert
        Assert.Equal(-40.7128, result, precision: 4);
    }

    [Theory]
    [InlineData("40° 0' 0\" N", 40.0)]
    [InlineData("0° 30' 0\" N", 0.5)]
    [InlineData("0° 0' 36\" N", 0.01)]
    public void Parse_DMS_EdgeCases(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 6);
    }

    [Fact]
    public void Parse_DMS_InvalidMinutes_ThrowsFormatException()
    {
        // Minutes must be 0-59
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("40° 60' 0\" N"));
        Assert.Contains("minutes", exception.Message.ToLowerInvariant());
    }

    [Fact]
    public void Parse_DMS_InvalidSeconds_ThrowsFormatException()
    {
        // Seconds must be 0-59.999...
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("40° 42' 60\" N"));
        Assert.Contains("seconds", exception.Message.ToLowerInvariant());
    }

    [Fact]
    public void Parse_DMS_NegativeMinutes_ThrowsFormatException()
    {
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("40° -5' 0\" N"));
        Assert.Contains("Unable to parse", exception.Message);
    }

    #endregion

    #region Degrees Decimal Minutes (DM) Tests

    [Theory]
    [InlineData("40° 42.768' N", 40.7128)]
    [InlineData("40° 42.768' S", -40.7128)]
    [InlineData("73° 56.112' E", 73.9352)]
    [InlineData("73° 56.112' W", -73.9352)]
    public void Parse_DM_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 4);
    }

    [Theory]
    [InlineData("40d 42.768' N", 40.7128)]
    [InlineData("40° 42.768′ N", 40.7128)]
    public void Parse_DM_HandlesAlternateSymbols(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 4);
    }

    [Fact]
    public void Parse_DM_WithoutDirection_ReturnsPositiveValue()
    {
        // Act
        var result = _parser.Parse("40° 42.768'");

        // Assert
        Assert.Equal(40.7128, result, precision: 4);
    }

    [Fact]
    public void Parse_DM_InvalidMinutes_ThrowsFormatException()
    {
        // Minutes must be 0-59.999...
        var exception = Assert.Throws<FormatException>(() => _parser.Parse("40° 60.5' N"));
        Assert.Contains("minutes", exception.Message.ToLowerInvariant());
    }

    #endregion

    #region Degrees Only with Direction Tests

    [Theory]
    [InlineData("40° N", 40.0)]
    [InlineData("40° S", -40.0)]
    [InlineData("73° E", 73.0)]
    [InlineData("73° W", -73.0)]
    [InlineData("40.5° N", 40.5)]
    [InlineData("40.5d N", 40.5)]
    public void Parse_DegreesOnly_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 10);
    }

    [Fact]
    public void Parse_DegreesOnly_WithoutDirection_ReturnsValue()
    {
        // Act
        var result = _parser.Parse("40°");

        // Assert
        Assert.Equal(40.0, result, precision: 10);
    }

    #endregion

    #region Unicode Character Handling Tests

    [Fact]
    public void Parse_UnicodeMinusSign_IsNormalized()
    {
        // Unicode minus sign (U+2212) should be normalized to hyphen-minus
        var result = _parser.Parse("−40.7128"); // Note: This uses Unicode minus

        Assert.Equal(-40.7128, result, precision: 10);
    }

    [Fact]
    public void Parse_UnicodePrimeSymbols_AreNormalized()
    {
        // Unicode prime (′) and double prime (″) should work
        var result = _parser.Parse("40° 42′ 46.08″ N");

        Assert.Equal(40.7128, result, precision: 4);
    }

    #endregion

    #region Real-World Coordinate Tests

    [Theory]
    [InlineData("51.5074 N", 51.5074)]      // London latitude
    [InlineData("0.1278 W", -0.1278)]        // London longitude
    [InlineData("40.7128 N", 40.7128)]       // NYC latitude
    [InlineData("74.0060 W", -74.0060)]      // NYC longitude
    [InlineData("35.6762 N", 35.6762)]       // Tokyo latitude
    [InlineData("139.6503 E", 139.6503)]     // Tokyo longitude
    [InlineData("33.8688 S", -33.8688)]      // Sydney latitude
    [InlineData("151.2093 E", 151.2093)]     // Sydney longitude
    public void Parse_RealWorldCoordinates_ReturnsCorrectValue(string input, double expected)
    {
        // Act
        var result = _parser.Parse(input);

        // Assert
        Assert.Equal(expected, result, precision: 4);
    }

    #endregion
}
