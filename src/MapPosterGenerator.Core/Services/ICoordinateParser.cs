namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for parsing coordinate strings in various formats.
/// </summary>
public interface ICoordinateParser
{
    /// <summary>
    /// Parses a coordinate string and returns the decimal degree value.
    /// </summary>
    /// <param name="input">The coordinate string to parse. Supported formats include:
    /// <list type="bullet">
    ///   <item><description>Decimal degrees: <c>40.7128</c></description></item>
    ///   <item><description>Degrees with direction: <c>40.7128 N</c>, <c>73.9352 W</c></description></item>
    ///   <item><description>Degrees minutes seconds: <c>40° 42' 46.08" N</c></description></item>
    ///   <item><description>Degrees decimal minutes: <c>40° 42.768' N</c></description></item>
    /// </list>
    /// </param>
    /// <returns>The coordinate value in decimal degrees. Negative values indicate South (latitude) or West (longitude).</returns>
    /// <exception cref="FormatException">Thrown when the input string cannot be parsed as a valid coordinate.</exception>
    double Parse(string input);
}
