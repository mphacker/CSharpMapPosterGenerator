using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapPosterGenerator.Core.Models;

/// <summary>
/// JSON converter for parsing hex color strings (e.g., "#F5EDE4") to <see cref="Color"/>.
/// </summary>
public sealed class HexColorConverter : JsonConverter<Color>
{
    /// <inheritdoc/>
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var hexString = reader.GetString();
        return ParseHexColor(hexString);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
    {
        var hex = $"#{value.R:X2}{value.G:X2}{value.B:X2}";
        writer.WriteStringValue(hex);
    }

    /// <summary>
    /// Parses a hex color string to a <see cref="Color"/> value.
    /// </summary>
    /// <param name="hexString">The hex string (e.g., "#F5EDE4" or "F5EDE4").</param>
    /// <returns>The parsed <see cref="Color"/>.</returns>
    /// <exception cref="FormatException">Thrown when the hex string is invalid.</exception>
    public static Color ParseHexColor(string? hexString)
    {
        if (string.IsNullOrWhiteSpace(hexString))
        {
            throw new FormatException("Color hex string cannot be null or empty.");
        }

        var hex = hexString.TrimStart('#');

        if (hex.Length == 6)
        {
            if (int.TryParse(hex[..2], System.Globalization.NumberStyles.HexNumber, null, out var r) &&
                int.TryParse(hex[2..4], System.Globalization.NumberStyles.HexNumber, null, out var g) &&
                int.TryParse(hex[4..6], System.Globalization.NumberStyles.HexNumber, null, out var b))
            {
                return Color.FromArgb(r, g, b);
            }
        }
        else if (hex.Length == 8)
        {
            if (int.TryParse(hex[..2], System.Globalization.NumberStyles.HexNumber, null, out var a) &&
                int.TryParse(hex[2..4], System.Globalization.NumberStyles.HexNumber, null, out var r) &&
                int.TryParse(hex[4..6], System.Globalization.NumberStyles.HexNumber, null, out var g) &&
                int.TryParse(hex[6..8], System.Globalization.NumberStyles.HexNumber, null, out var b))
            {
                return Color.FromArgb(a, r, g, b);
            }
        }

        throw new FormatException($"Invalid hex color string: '{hexString}'. Expected format: '#RRGGBB' or '#AARRGGBB'.");
    }
}
