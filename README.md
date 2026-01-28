# Map Poster Generator (C# Port)

Generate beautiful, minimalist map posters for any city in the world.

![.NET 10](https://img.shields.io/badge/.NET-10.0-purple)
![License](https://img.shields.io/badge/License-MIT-blue)

> **Attribution**: This is a C# port of the original [Python Map Poster Generator](https://github.com/originalankur/maptoposter). Full credit goes to the original Python implementation for the concept, themes, design approach, and rendering methodology. This port maintains feature parity while leveraging .NET 10 and SkiaSharp for cross-platform rendering.

## Overview

Map Poster Generator is a cross-platform command-line application that creates high-quality, customizable map posters. It fetches OpenStreetMap data, renders roads with hierarchical styling, water features, and parks, then overlays elegant typography with the city name, country, and coordinates.

### Features

- 🗺️ **Any Location** - Generate posters for any city in the world using geocoding or explicit coordinates
- 🎨 **Customizable Themes** - Multiple color themes with easy JSON-based customization
- 📐 **Flexible Dimensions** - Adjustable poster size up to 20×20 inches
- 🖼️ **Multiple Formats** - Export to PNG (300 DPI), SVG, or PDF
- 🚗 **Road Hierarchy** - Roads rendered with colors and widths based on type (motorway, primary, secondary, etc.)
- 💧 **Natural Features** - Water bodies and parks rendered with theme colors
- ⚡ **Smart Caching** - API responses are cached to speed up repeated generations
- ✨ **Gradient Effects** - Elegant fade effects at top and bottom of the poster

## Installation

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later

### Build from Source

```bash
# Clone the repository
git clone https://github.com/yourusername/MapPosterGenerator.git
cd MapPosterGenerator

# Build the solution
dotnet build

# Run the application
dotnet run --project src/MapPosterGenerator.Cli -- --help
```

### Install as Global Tool (Optional)

```bash
# Pack and install as a global tool
dotnet pack src/MapPosterGenerator.Cli -c Release
dotnet tool install --global --add-source ./src/MapPosterGenerator.Cli/bin/Release MapPosterGenerator.Cli
```

## Usage

### Basic Usage

```bash
# Generate a poster for New York City
MapPosterGenerator.Cli --city "New York" --country "USA"

# Or using short options
MapPosterGenerator.Cli -c "Paris" -C "France"
```

### With Custom Theme and Dimensions

```bash
MapPosterGenerator.Cli -c "Tokyo" -C "Japan" -t midnight -W 18 -H 24
```

### Using Explicit Coordinates

```bash
# Decimal degrees
MapPosterGenerator.Cli -c "Custom Location" -C "Country" -lat "35.6762" -long "139.6503"

# Degrees, minutes, seconds (DMS) format
MapPosterGenerator.Cli -c "Rome" -C "Italy" -lat "41° 54' 10\" N" -long "12° 29' 47\" E"
```

### Generate All Themes

```bash
MapPosterGenerator.Cli -c "London" -C "UK" --all-themes
```

### Export as PDF

```bash
MapPosterGenerator.Cli -c "Sydney" -C "Australia" -f pdf
```

### Highways Only Mode

```bash
# Only render major roads for a cleaner look
MapPosterGenerator.Cli -c "Los Angeles" -C "USA" --highways-only
```

### Custom Fonts

You can specify fonts as either:
- **Font files** - Place `.ttf`/`.otf` files in the `fonts/` directory and reference by filename
- **System fonts** - Use installed system font names with optional style (e.g., "Arial Bold")

```bash
# Using font files from fonts/ folder
MapPosterGenerator.Cli -c "Tokyo" -C "Japan" \
  --font-city "MyFont-Bold.ttf" \
  --font-country "MyFont-Light.ttf"

# Using system fonts
MapPosterGenerator.Cli -c "Paris" -C "France" \
  --font-city "Georgia Bold" \
  --font-country "Georgia" \
  --font-coordinates "Consolas"

# Mix and match
MapPosterGenerator.Cli -c "London" -C "UK" \
  --font-city "CustomBrand.ttf" \
  --font-country "Arial Light"
```

**Supported style keywords:** Bold, SemiBold, Medium, Light, ExtraLight, Thin, Black, ExtraBold, Italic, Oblique

## Command-Line Options

| Option | Short | Description | Default |
|--------|-------|-------------|---------|
| `--city` | `-c` | City name (required) | - |
| `--country` | `-C` | Country name (required) | - |
| `--latitude` | `-lat` | Latitude coordinate (optional) | Auto-geocoded |
| `--longitude` | `-long` | Longitude coordinate (optional) | Auto-geocoded |
| `--country-label` | - | Override country display label | Same as country |
| `--name` | - | Override city display name | Same as city |
| `--theme` | `-t` | Color theme name | `terracotta` |
| `--all-themes` | - | Generate posters for all themes | `false` |
| `--distance` | `-d` | Map radius in meters | `18000` |
| `--width` | `-W` | Poster width in inches (max: 20) | `12.0` |
| `--height` | `-H` | Poster height in inches (max: 20) | `16.0` |
| `--list-themes` | - | List available themes and exit | - |
| `--list-fonts` | - | List installed system fonts and exit | - |
| `--format` | `-f` | Output format: `png`, `svg`, `pdf` | `png` |
| `--highways-only` | - | Only include major highways | `false` |
| `--verbose` | `-v` | Enable verbose output with stack traces | `false` |
| `--font-city` | - | Font for city name (file or system) | `System default` |
| `--font-country` | - | Font for country name (file or system) | `System default` |
| `--font-coordinates` | - | Font for coordinates (file or system) | `System default` |
| `--font-attribution` | - | Font for attribution (file or system) | `System default` |
| `--help` | `-h` | Show help information | - |

### Coordinate Formats

The latitude and longitude options support multiple formats:

| Format | Example |
|--------|---------|
| Decimal degrees | `40.7128` |
| With direction | `40.7128 N`, `73.9352 W` |
| Degrees, minutes, seconds | `40° 42' 46.08" N` |
| Degrees, decimal minutes | `40° 42.768' N` |

## Themes

Themes are defined as JSON files in the `themes/` directory. Each theme specifies colors for:

- Background
- Text/typography
- Gradient overlay
- Water features
- Parks/green spaces
- Road hierarchy (motorway, primary, secondary, tertiary, residential, default)

### Default Theme: Terracotta

```json
{
  "name": "terracotta",
  "description": "Warm terracotta tones with cream background",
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
```

### Creating Custom Themes

1. Create a new JSON file in the `themes/` directory (e.g., `mytheme.json`)
2. Define all required color properties using hex color codes
3. Use the theme with `--theme mytheme`

### Listing Available Themes

```bash
MapPosterGenerator.Cli --list-themes
```

### Listing Installed System Fonts

```bash
MapPosterGenerator.Cli --list-fonts
```

## Resolution Guide

The output resolution is 300 DPI. Here are recommended dimensions for common print sizes:

| Print Size | Width (inches) | Height (inches) | Pixels (at 300 DPI) |
|------------|---------------|-----------------|---------------------|
| A4 Portrait | 8.27 | 11.69 | 2481 × 3507 |
| A3 Portrait | 11.69 | 16.54 | 3507 × 4962 |
| Letter | 8.5 | 11 | 2550 × 3300 |
| 12×16 | 12 | 16 | 3600 × 4800 |
| 16×20 | 16 | 20 | 4800 × 6000 |
| 4K Wallpaper | 12.8 | 7.2 | 3840 × 2160 |

**Note:** Maximum supported dimensions are 20×20 inches.

## Distance Guide

The `--distance` option controls the map radius in meters. Here are recommended values:

| Distance (m) | Best For |
|--------------|----------|
| 5,000 | City center / downtown area |
| 10,000 | Small city or focused neighborhood |
| 15,000 | Medium city |
| 18,000 | Large city (default) |
| 25,000 | Metropolitan area |
| 40,000 | Regional view |
| 50,000+ | Wide area / multiple cities |

**Tip:** For cleaner results at large distances, use `--highways-only` to show only major roads.

## Output

Generated posters are saved to the `posters/` directory with the naming convention:

```
{city}_{theme}_{yyyyMMdd_HHmmss}.{format}
```

Example: `NewYork_terracotta_20250127_143052.png`

## Caching

API responses from OpenStreetMap services are cached in the `cache/` directory to:

- Speed up repeated generations for the same location
- Reduce load on public APIs
- Allow offline re-generation with cached data

To clear the cache, simply delete the contents of the `cache/` directory.

You can also set a custom cache directory using the `CACHE_DIR` environment variable:

```bash
export CACHE_DIR=/path/to/custom/cache
```




## Architecture

The application follows clean architecture principles with dependency injection:

```
MapPosterGenerator/
├── src/
│   ├── MapPosterGenerator.Cli/        # Console application
│   │   ├── Program.cs                 # Entry point and DI setup
│   │   ├── CommandLineOptions.cs      # CLI argument parsing
│   │   └── ConsoleProgressReporter.cs # Progress output
│   └── MapPosterGenerator.Core/       # Core library
│       ├── Models/                    # Data models
│       ├── Services/                  # Business logic services
│       ├── Rendering/                 # Image rendering
│       ├── Exceptions/                # Custom exceptions
│       └── DependencyInjection/       # Service registration
├── tests/
│   └── MapPosterGenerator.Tests/      # Unit and integration tests
├── themes/                            # Theme JSON files
├── fonts/                             # Font files
├── posters/                           # Generated output
└── cache/                             # Cached API responses
```

### Key Services

| Service | Description |
|---------|-------------|
| `IPosterGenerationService` | Main orchestration service |
| `IGeocodeService` | Converts city/country to coordinates |
| `IStreetNetworkService` | Fetches road network from OpenStreetMap |
| `IFeatureService` | Fetches water bodies and parks |
| `IProjectionService` | Projects coordinates to UTM |
| `IThemeService` | Loads and manages color themes |
| `ICacheService` | File-based caching |
| `IPosterRenderer` | Renders the final image |

## Data Sources

- **Geocoding:** [OpenStreetMap Nominatim](https://nominatim.openstreetmap.org/)
- **Map Data:** [OpenStreetMap Overpass API](https://overpass-api.de/)

Please respect the usage policies of these free services. The application includes rate limiting and caching to minimize API load.

## Error Codes

| Code | Description |
|------|-------------|
| 0 | Success |
| 1 | General error |
| 2 | Geocoding error (city/country not found) |
| 3 | Data fetch error (API issues) |
| 4 | Rendering error |
| 5 | Theme not found |
| 6 | Cache error |
| 10 | Other application error |

Use `--verbose` to see full stack traces for debugging.

## Theme Gallery

Below are examples of all 17 built-in themes, rendered for Detroit, Michigan. Click any image to view full size.

<table>
  <tr>
    <td align="center">
      <img src="examples/detroit_terracotta_20260127_204101.png" width="180" alt="Terracotta Theme"/><br/>
      <strong>Terracotta</strong><br/>
      <em>Warm earth tones</em>
    </td>
    <td align="center">
      <img src="examples/detroit_midnight_blue_20260127_204048.png" width="180" alt="Midnight Blue Theme"/><br/>
      <strong>Midnight Blue</strong><br/>
      <em>Deep night sky</em>
    </td>
    <td align="center">
      <img src="examples/detroit_noir_20260127_204053.png" width="180" alt="Noir Theme"/><br/>
      <strong>Noir</strong><br/>
      <em>Classic black & white</em>
    </td>
    <td align="center">
      <img src="examples/detroit_blueprint_20260127_204035.png" width="180" alt="Blueprint Theme"/><br/>
      <strong>Blueprint</strong><br/>
      <em>Technical drawing style</em>
    </td>
  </tr>
  <tr>
    <td align="center">
      <img src="examples/detroit_ocean_20260127_204055.png" width="180" alt="Ocean Theme"/><br/>
      <strong>Ocean</strong><br/>
      <em>Coastal blues</em>
    </td>
    <td align="center">
      <img src="examples/detroit_forest_20260127_204042.png" width="180" alt="Forest Theme"/><br/>
      <strong>Forest</strong><br/>
      <em>Natural greens</em>
    </td>
    <td align="center">
      <img src="examples/detroit_sunset_20260127_204059.png" width="180" alt="Sunset Theme"/><br/>
      <strong>Sunset</strong><br/>
      <em>Golden hour warmth</em>
    </td>
    <td align="center">
      <img src="examples/detroit_autumn_20260127_204033.png" width="180" alt="Autumn Theme"/><br/>
      <strong>Autumn</strong><br/>
      <em>Fall foliage colors</em>
    </td>
  </tr>
  <tr>
    <td align="center">
      <img src="examples/detroit_warm_beige_20260127_204103.png" width="180" alt="Warm Beige Theme"/><br/>
      <strong>Warm Beige</strong><br/>
      <em>Soft neutral tones</em>
    </td>
    <td align="center">
      <img src="examples/detroit_pastel_dream_20260127_204057.png" width="180" alt="Pastel Dream Theme"/><br/>
      <strong>Pastel Dream</strong><br/>
      <em>Soft muted colors</em>
    </td>
    <td align="center">
      <img src="examples/detroit_japanese_ink_20260127_204046.png" width="180" alt="Japanese Ink Theme"/><br/>
      <strong>Japanese Ink</strong><br/>
      <em>Sumi-e inspired</em>
    </td>
    <td align="center">
      <img src="examples/detroit_monochrome_blue_20260127_204050.png" width="180" alt="Monochrome Blue Theme"/><br/>
      <strong>Monochrome Blue</strong><br/>
      <em>Single-tone elegance</em>
    </td>
  </tr>
  <tr>
    <td align="center">
      <img src="examples/detroit_emerald_city_20260127_204040.png" width="180" alt="Emerald City Theme"/><br/>
      <strong>Emerald City</strong><br/>
      <em>Vibrant greens</em>
    </td>
    <td align="center">
      <img src="examples/detroit_copper_patina_20260127_204038.png" width="180" alt="Copper Patina Theme"/><br/>
      <strong>Copper Patina</strong><br/>
      <em>Aged copper tones</em>
    </td>
    <td align="center">
      <img src="examples/detroit_neon_cyberpunk_20260127_204051.png" width="180" alt="Neon Cyberpunk Theme"/><br/>
      <strong>Neon Cyberpunk</strong><br/>
      <em>Futuristic neon</em>
    </td>
    <td align="center">
      <img src="examples/detroit_gradient_roads_20260127_204044.png" width="180" alt="Gradient Roads Theme"/><br/>
      <strong>Gradient Roads</strong><br/>
      <em>Color transitions</em>
    </td>
  </tr>
  <tr>
    <td align="center">
      <img src="examples/detroit_contrast_zones_20260127_204037.png" width="180" alt="Contrast Zones Theme"/><br/>
      <strong>Contrast Zones</strong><br/>
      <em>Bold contrasts</em>
    </td>
    <td align="center" colspan="3">
      <em>Create your own custom themes! See the <a href="#creating-custom-themes">Creating Custom Themes</a> section above.</em>
    </td>
  </tr>
</table>

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

## Acknowledgments

- **Original Python Implementation** - This C# port is based on the [Python Map Poster Generator](https://github.com/originalankur/maptoposter). All credit for the concept, themes, design, and rendering approach goes to the original project.
- Map data © [OpenStreetMap](https://www.openstreetmap.org/) contributors
- Geocoding powered by [Nominatim](https://nominatim.openstreetmap.org/)
- Built with [SkiaSharp](https://github.com/mono/SkiaSharp) for cross-platform rendering
- Coordinate projection using [ProjNet](https://github.com/NetTopologySuite/ProjNet4GeoAPI)

## Contributing

Contributions are welcome! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines.
