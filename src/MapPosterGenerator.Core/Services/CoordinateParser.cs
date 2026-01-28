using System.Globalization;
using System.Text.RegularExpressions;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Parses coordinate strings in various formats and converts them to decimal degrees.
/// </summary>
public sealed partial class CoordinateParser : ICoordinateParser
{
    // Pattern for degrees, minutes, seconds format: 40° 42' 46.08" N
    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*[°d]\s*(\d+(?:\.\d+)?)\s*['′]\s*(\d+(?:\.\d+)?)\s*[""″]?\s*([NSEWnsew])?\s*$", RegexOptions.Compiled)]
    private static partial Regex DmsPattern();

    // Pattern for degrees and decimal minutes format: 40° 42.768' N
    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*[°d]\s*(\d+(?:\.\d+)?)\s*['′]\s*([NSEWnsew])?\s*$", RegexOptions.Compiled)]
    private static partial Regex DmPattern();

    // Pattern for decimal degrees with direction: 40.7128 N or 40.7128N
    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*([NSEWnsew])\s*$", RegexOptions.Compiled)]
    private static partial Regex DecimalWithDirectionPattern();

    // Pattern for simple decimal degrees: 40.7128 or -40.7128
    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled)]
    private static partial Regex DecimalPattern();

    // Pattern for degrees only with direction: 40° N
    [GeneratedRegex(@"^\s*(-?\d+(?:\.\d+)?)\s*[°d]\s*([NSEWnsew])?\s*$", RegexOptions.Compiled)]
    private static partial Regex DegreesOnlyPattern();

    /// <inheritdoc />
    public double Parse(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new FormatException("Coordinate input cannot be null or empty.");
        }

        // Normalize input: replace common unicode characters
        var normalized = input
            .Replace('′', '\'')
            .Replace('″', '"')
            .Replace('−', '-')
            .Trim();

        // Try each pattern in order from most specific to least specific

        // 1. Try DMS format: 40° 42' 46.08" N
        var dmsMatch = DmsPattern().Match(normalized);
        if (dmsMatch.Success)
        {
            return ParseDms(dmsMatch);
        }

        // 2. Try DM format: 40° 42.768' N
        var dmMatch = DmPattern().Match(normalized);
        if (dmMatch.Success)
        {
            return ParseDm(dmMatch);
        }

        // 3. Try degrees only with direction: 40° N
        var degreesOnlyMatch = DegreesOnlyPattern().Match(normalized);
        if (degreesOnlyMatch.Success)
        {
            return ParseDegreesOnly(degreesOnlyMatch);
        }

        // 4. Try decimal with direction: 40.7128 N
        var decimalWithDirectionMatch = DecimalWithDirectionPattern().Match(normalized);
        if (decimalWithDirectionMatch.Success)
        {
            return ParseDecimalWithDirection(decimalWithDirectionMatch);
        }

        // 5. Try simple decimal: 40.7128
        var decimalMatch = DecimalPattern().Match(normalized);
        if (decimalMatch.Success)
        {
            return ParseDecimal(decimalMatch);
        }

        throw new FormatException($"Unable to parse coordinate: '{input}'. Supported formats: decimal degrees (40.7128), degrees with direction (40.7128 N), degrees minutes seconds (40° 42' 46.08\" N), or degrees decimal minutes (40° 42.768' N).");
    }

    private static double ParseDms(Match match)
    {
        var degrees = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var minutes = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        var seconds = double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
        var direction = match.Groups[4].Success ? match.Groups[4].Value.ToUpperInvariant() : null;

        ValidateMinutesSeconds(minutes, seconds, match.Value);

        // Convert DMS to decimal degrees using the formula:
        // decimal = degrees + (minutes / 60) + (seconds / 3600)
        // Minutes contribute 1/60 of a degree, seconds contribute 1/3600 of a degree
        var result = Math.Abs(degrees) + (minutes / 60.0) + (seconds / 3600.0);

        // Apply sign from original degrees value
        if (degrees < 0)
        {
            result = -result;
        }

        // Apply direction modifier (S and W are negative)
        return ApplyDirection(result, direction);
    }

    private static double ParseDm(Match match)
    {
        var degrees = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var minutes = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        var direction = match.Groups[3].Success ? match.Groups[3].Value.ToUpperInvariant() : null;

        ValidateMinutes(minutes, match.Value);

        var result = Math.Abs(degrees) + (minutes / 60.0);

        // Apply sign from original degrees value
        if (degrees < 0)
        {
            result = -result;
        }

        // Apply direction modifier
        return ApplyDirection(result, direction);
    }

    private static double ParseDegreesOnly(Match match)
    {
        var degrees = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var direction = match.Groups[2].Success ? match.Groups[2].Value.ToUpperInvariant() : null;

        return ApplyDirection(degrees, direction);
    }

    private static double ParseDecimalWithDirection(Match match)
    {
        var value = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var direction = match.Groups[2].Value.ToUpperInvariant();

        return ApplyDirection(value, direction);
    }

    private static double ParseDecimal(Match match)
    {
        return double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static double ApplyDirection(double value, string? direction)
    {
        if (string.IsNullOrEmpty(direction))
        {
            return value;
        }

        // S (South) and W (West) are negative
        return direction is "S" or "W" ? -Math.Abs(value) : Math.Abs(value);
    }

    private static void ValidateMinutesSeconds(double minutes, double seconds, string original)
    {
        if (minutes < 0 || minutes >= 60)
        {
            throw new FormatException($"Invalid minutes value '{minutes}' in coordinate '{original}'. Minutes must be >= 0 and < 60.");
        }

        if (seconds < 0 || seconds >= 60)
        {
            throw new FormatException($"Invalid seconds value '{seconds}' in coordinate '{original}'. Seconds must be >= 0 and < 60.");
        }
    }

    private static void ValidateMinutes(double minutes, string original)
    {
        if (minutes < 0 || minutes >= 60)
        {
            throw new FormatException($"Invalid minutes value '{minutes}' in coordinate '{original}'. Minutes must be >= 0 and < 60.");
        }
    }
}
