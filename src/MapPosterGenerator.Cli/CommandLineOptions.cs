using System.CommandLine;
using System.CommandLine.Invocation;
using System.CommandLine.Parsing;

namespace MapPosterGenerator.Cli;

/// <summary>
/// Defines all command-line options for the Map Poster Generator CLI.
/// </summary>
public sealed class CommandLineOptions
{
    /// <summary>
    /// Gets or sets the city name for the map poster.
    /// </summary>
    public required string City { get; init; }

    /// <summary>
    /// Gets or sets the country name for the map poster.
    /// </summary>
    public required string Country { get; init; }

    /// <summary>
    /// Gets or sets the optional latitude coordinate. Supports various formats.
    /// </summary>
    public string? Latitude { get; init; }

    /// <summary>
    /// Gets or sets the optional longitude coordinate. Supports various formats.
    /// </summary>
    public string? Longitude { get; init; }

    /// <summary>
    /// Gets or sets the optional country label override for display.
    /// </summary>
    public string? CountryLabel { get; init; }

    /// <summary>
    /// Gets or sets the optional display name override for the city.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets or sets the color theme name. Default is "terracotta".
    /// </summary>
    public string Theme { get; init; } = "terracotta";

    /// <summary>
    /// Gets or sets whether to generate posters for all available themes.
    /// </summary>
    public bool AllThemes { get; init; }

    /// <summary>
    /// Gets or sets the map radius in meters. Default is 18000.
    /// </summary>
    public int Distance { get; init; } = 18000;

    /// <summary>
    /// Gets or sets the poster width in inches. Default is 12.0, max is 20.0.
    /// </summary>
    public double Width { get; init; } = 12.0;

    /// <summary>
    /// Gets or sets the poster height in inches. Default is 16.0, max is 20.0.
    /// </summary>
    public double Height { get; init; } = 16.0;

    /// <summary>
    /// Gets or sets whether to list available themes and exit.
    /// </summary>
    public bool ListThemes { get; init; }

    /// <summary>
    /// Gets or sets whether to list installed system fonts and exit.
    /// </summary>
    public bool ListFonts { get; init; }

    /// <summary>
    /// Gets or sets the output format. Default is "png".
    /// </summary>
    public OutputFormat Format { get; init; } = OutputFormat.Png;

    /// <summary>
    /// Gets or sets whether to only include major highways in the map.
    /// </summary>
    public bool HighwaysOnly { get; init; }

    /// <summary>
    /// Gets or sets whether to enable verbose output mode, including full stack traces.
    /// </summary>
    public bool Verbose { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the city name (e.g., "MyFont-Bold.ttf").
    /// </summary>
    public string? FontCity { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the country name (e.g., "MyFont-Light.ttf").
    /// </summary>
    public string? FontCountry { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the coordinates (e.g., "MyFont-Regular.ttf").
    /// </summary>
    public string? FontCoordinates { get; init; }

    /// <summary>
    /// Gets or sets the custom font file for the attribution text (e.g., "MyFont-Light.ttf").
    /// </summary>
    public string? FontAttribution { get; init; }
}

/// <summary>
/// Supported output formats for the generated poster.
/// </summary>
public enum OutputFormat
{
    /// <summary>PNG raster image format.</summary>
    Png,
    /// <summary>SVG vector image format.</summary>
    Svg,
    /// <summary>PDF document format.</summary>
    Pdf
}

/// <summary>
/// Holds all the command-line option definitions.
/// </summary>
public sealed class CommandLineOptionDefinitions
{
    private const double MaxDimension = 20.0;

    /// <summary>Gets the city option.</summary>
    public Option<string> City { get; }

    /// <summary>Gets the country option.</summary>
    public Option<string> Country { get; }

    /// <summary>Gets the latitude option.</summary>
    public Option<string?> Latitude { get; }

    /// <summary>Gets the longitude option.</summary>
    public Option<string?> Longitude { get; }

    /// <summary>Gets the country label option.</summary>
    public Option<string?> CountryLabel { get; }

    /// <summary>Gets the name option.</summary>
    public Option<string?> Name { get; }

    /// <summary>Gets the theme option.</summary>
    public Option<string> Theme { get; }

    /// <summary>Gets the all-themes option.</summary>
    public Option<bool> AllThemes { get; }

    /// <summary>Gets the distance option.</summary>
    public Option<int> Distance { get; }

    /// <summary>Gets the width option.</summary>
    public Option<double> Width { get; }

    /// <summary>Gets the height option.</summary>
    public Option<double> Height { get; }

    /// <summary>Gets the list-themes option.</summary>
    public Option<bool> ListThemes { get; }

    /// <summary>Gets the list-fonts option.</summary>
    public Option<bool> ListFonts { get; }

    /// <summary>Gets the format option.</summary>
    public Option<OutputFormat> Format { get; }

    /// <summary>Gets the highways-only option.</summary>
    public Option<bool> HighwaysOnly { get; }

    /// <summary>Gets the verbose option.</summary>
    public Option<bool> Verbose { get; }

    /// <summary>Gets the font-city option.</summary>
    public Option<string?> FontCity { get; }

    /// <summary>Gets the font-country option.</summary>
    public Option<string?> FontCountry { get; }

    /// <summary>Gets the font-coordinates option.</summary>
    public Option<string?> FontCoordinates { get; }

    /// <summary>Gets the font-attribution option.</summary>
    public Option<string?> FontAttribution { get; }

    /// <summary>
    /// Initializes all command-line option definitions.
    /// </summary>
    public CommandLineOptionDefinitions()
    {
        City = new Option<string>(
            aliases: ["--city", "-c"],
            description: "City name (required for poster generation)");

        Country = new Option<string>(
            aliases: ["--country", "-C"],
            description: "Country name (required for poster generation)");

        Latitude = new Option<string?>(
            aliases: ["--latitude", "-lat"],
            description: "Latitude coordinate (supports various formats: decimal, DMS, etc.)");

        Longitude = new Option<string?>(
            aliases: ["--longitude", "-long"],
            description: "Longitude coordinate (supports various formats: decimal, DMS, etc.)");

        CountryLabel = new Option<string?>(
            name: "--country-label",
            description: "Optional country label override for display");

        Name = new Option<string?>(
            name: "--name",
            description: "Optional display name override for the city");

        Theme = new Option<string>(
            aliases: ["--theme", "-t"],
            getDefaultValue: () => "terracotta",
            description: "Color theme name (default: terracotta)");

        AllThemes = new Option<bool>(
            name: "--all-themes",
            description: "Generate poster with all available themes");

        Distance = new Option<int>(
            aliases: ["--distance", "-d"],
            getDefaultValue: () => 18000,
            description: "Map radius in meters (default: 18000)");

        Width = new Option<double>(
            aliases: ["--width", "-W"],
            getDefaultValue: () => 12.0,
            description: $"Poster width in inches (default: 12.0, max: {MaxDimension})");
        Width.AddValidator(result =>
        {
            var value = result.GetValueOrDefault<double>();
            if (value <= 0)
            {
                result.ErrorMessage = "Width must be greater than 0.";
            }
            else if (value > MaxDimension)
            {
                result.ErrorMessage = $"Width cannot exceed {MaxDimension} inches.";
            }
        });

        Height = new Option<double>(
            aliases: ["--height", "-H"],
            getDefaultValue: () => 16.0,
            description: $"Poster height in inches (default: 16.0, max: {MaxDimension})");
        Height.AddValidator(result =>
        {
            var value = result.GetValueOrDefault<double>();
            if (value <= 0)
            {
                result.ErrorMessage = "Height must be greater than 0.";
            }
            else if (value > MaxDimension)
            {
                result.ErrorMessage = $"Height cannot exceed {MaxDimension} inches.";
            }
        });

        ListThemes = new Option<bool>(
            name: "--list-themes",
            description: "List available themes and exit");

        ListFonts = new Option<bool>(
            name: "--list-fonts",
            description: "List installed system fonts and exit");

        Format = new Option<OutputFormat>(
            aliases: ["--format", "-f"],
            getDefaultValue: () => OutputFormat.Png,
            description: "Output format: png, svg, pdf (default: png)");

        HighwaysOnly = new Option<bool>(
            name: "--highways-only",
            description: "Only include major highways/roads in the map");

        Verbose = new Option<bool>(
            aliases: ["--verbose", "-v"],
            description: "Enable verbose output with full stack traces on error");

        FontCity = new Option<string?>(
            name: "--font-city",
            description: "Font for city name: file (e.g., MyFont.ttf) or system font (e.g., 'Arial Bold'). Default: system bold");

        FontCountry = new Option<string?>(
            name: "--font-country",
            description: "Font for country name: file (e.g., MyFont.ttf) or system font (e.g., 'Arial Light'). Default: system light");

        FontCoordinates = new Option<string?>(
            name: "--font-coordinates",
            description: "Font for coordinates: file (e.g., MyFont.ttf) or system font (e.g., 'Arial'). Default: system default");

        FontAttribution = new Option<string?>(
            name: "--font-attribution",
            description: "Font for attribution: file (e.g., MyFont.ttf) or system font (e.g., 'Arial Light'). Default: system light");
    }

    /// <summary>
    /// Adds all options to the specified command.
    /// </summary>
    /// <param name="command">The command to add options to.</param>
    public void AddToCommand(Command command)
    {
        command.AddOption(City);
        command.AddOption(Country);
        command.AddOption(Latitude);
        command.AddOption(Longitude);
        command.AddOption(CountryLabel);
        command.AddOption(Name);
        command.AddOption(Theme);
        command.AddOption(AllThemes);
        command.AddOption(Distance);
        command.AddOption(Width);
        command.AddOption(Height);
        command.AddOption(ListThemes);
        command.AddOption(ListFonts);
        command.AddOption(Format);
        command.AddOption(HighwaysOnly);
        command.AddOption(Verbose);
        command.AddOption(FontCity);
        command.AddOption(FontCountry);
        command.AddOption(FontCoordinates);
        command.AddOption(FontAttribution);
    }
}

/// <summary>
/// Configures and provides the command-line parser for the Map Poster Generator.
/// </summary>
public static class CommandLineParser
{
    /// <summary>
    /// Creates and configures the root command with all options and arguments.
    /// </summary>
    /// <param name="options">Output parameter containing all option definitions.</param>
    /// <returns>The configured root command.</returns>
    public static RootCommand CreateRootCommand(out CommandLineOptionDefinitions options)
    {
        options = new CommandLineOptionDefinitions();

        var rootCommand = new RootCommand("Map Poster Generator - Generate beautiful, minimalist map posters for any city");
        options.AddToCommand(rootCommand);

        // Add custom validator to ensure city and country are provided unless --list-themes is specified
        var optionsCopy = options;
        rootCommand.AddValidator(result =>
        {
            var listThemes = result.GetValueForOption(optionsCopy.ListThemes);
            var listFonts = result.GetValueForOption(optionsCopy.ListFonts);
            if (!listThemes && !listFonts)
            {
                var city = result.GetValueForOption(optionsCopy.City);
                var country = result.GetValueForOption(optionsCopy.Country);

                if (string.IsNullOrEmpty(city))
                {
                    result.ErrorMessage = "Option '--city' is required for poster generation.";
                }
                else if (string.IsNullOrEmpty(country))
                {
                    result.ErrorMessage = "Option '--country' is required for poster generation.";
                }
            }
        });

        return rootCommand;
    }

    /// <summary>
    /// Extracts command-line options from an invocation context.
    /// </summary>
    /// <param name="context">The invocation context from command-line parsing.</param>
    /// <param name="options">The option definitions.</param>
    /// <returns>A populated <see cref="CommandLineOptions"/> instance.</returns>
    public static CommandLineOptions GetOptions(InvocationContext context, CommandLineOptionDefinitions options)
    {
        return new CommandLineOptions
        {
            City = context.ParseResult.GetValueForOption(options.City) ?? string.Empty,
            Country = context.ParseResult.GetValueForOption(options.Country) ?? string.Empty,
            Latitude = context.ParseResult.GetValueForOption(options.Latitude),
            Longitude = context.ParseResult.GetValueForOption(options.Longitude),
            CountryLabel = context.ParseResult.GetValueForOption(options.CountryLabel),
            Name = context.ParseResult.GetValueForOption(options.Name),
            Theme = context.ParseResult.GetValueForOption(options.Theme)!,
            AllThemes = context.ParseResult.GetValueForOption(options.AllThemes),
            Distance = context.ParseResult.GetValueForOption(options.Distance),
            Width = context.ParseResult.GetValueForOption(options.Width),
            Height = context.ParseResult.GetValueForOption(options.Height),
            ListThemes = context.ParseResult.GetValueForOption(options.ListThemes),
            ListFonts = context.ParseResult.GetValueForOption(options.ListFonts),
            Format = context.ParseResult.GetValueForOption(options.Format),
            HighwaysOnly = context.ParseResult.GetValueForOption(options.HighwaysOnly),
            Verbose = context.ParseResult.GetValueForOption(options.Verbose),
            FontCity = context.ParseResult.GetValueForOption(options.FontCity),
            FontCountry = context.ParseResult.GetValueForOption(options.FontCountry),
            FontCoordinates = context.ParseResult.GetValueForOption(options.FontCoordinates),
            FontAttribution = context.ParseResult.GetValueForOption(options.FontAttribution)
        };
    }

    /// <summary>
    /// Displays help text with usage examples.
    /// </summary>
    public static void ShowHelpWithExamples()
    {
        Console.WriteLine();
        Console.WriteLine("Map Poster Generator");
        Console.WriteLine("====================");
        Console.WriteLine();
        Console.WriteLine("Generate beautiful, minimalist map posters for any city in the world.");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  MapPosterGenerator --city <city> --country <country> [options]");
        Console.WriteLine();
        Console.WriteLine("Required Arguments:");
        Console.WriteLine("  -c, --city <city>              City name");
        Console.WriteLine("  -C, --country <country>        Country name");
        Console.WriteLine();
        Console.WriteLine("Optional Arguments:");
        Console.WriteLine("  -lat, --latitude <coord>       Latitude (supports decimal, DMS formats)");
        Console.WriteLine("  -long, --longitude <coord>     Longitude (supports decimal, DMS formats)");
        Console.WriteLine("  --country-label <label>        Override country display label");
        Console.WriteLine("  --name <name>                  Override city display name");
        Console.WriteLine("  -t, --theme <theme>            Color theme (default: terracotta)");
        Console.WriteLine("  --all-themes                   Generate poster with all themes");
        Console.WriteLine("  -d, --distance <meters>        Map radius in meters (default: 18000)");
        Console.WriteLine("  -W, --width <inches>           Poster width (default: 12.0, max: 20.0)");
        Console.WriteLine("  -H, --height <inches>          Poster height (default: 16.0, max: 20.0)");
        Console.WriteLine("  --list-themes                  List available themes and exit");
        Console.WriteLine("  -f, --format <png|svg|pdf>     Output format (default: png)");
        Console.WriteLine("  --highways-only                Only include major highways");
        Console.WriteLine("  -v, --verbose                  Enable verbose output with stack traces");
        Console.WriteLine();
        Console.WriteLine("Font Options (use font file or system font name):");
        Console.WriteLine("  --font-city <font>             Font for city (file: MyFont.ttf, system: 'Arial Bold')");
        Console.WriteLine("  --font-country <font>          Font for country name");
        Console.WriteLine("  --font-coordinates <font>      Font for coordinates");
        Console.WriteLine("  --font-attribution <font>      Font for attribution text");
        Console.WriteLine();
        Console.WriteLine("  -h, --help                     Show help information");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine();
        Console.WriteLine("  Basic usage:");
        Console.WriteLine("    MapPosterGenerator --city \"New York\" --country \"USA\"");
        Console.WriteLine();
        Console.WriteLine("  With custom theme and dimensions:");
        Console.WriteLine("    MapPosterGenerator -c \"Paris\" -C \"France\" -t midnight -W 18 -H 24");
        Console.WriteLine();
        Console.WriteLine("  Using explicit coordinates:");
        Console.WriteLine("    MapPosterGenerator -c \"Tokyo\" -C \"Japan\" -lat \"35.6762\" -long \"139.6503\"");
        Console.WriteLine();
        Console.WriteLine("  Generate all themes as PDF:");
        Console.WriteLine("    MapPosterGenerator -c \"London\" -C \"UK\" --all-themes -f pdf");
        Console.WriteLine();
        Console.WriteLine("  Using DMS coordinate format:");
        Console.WriteLine("    MapPosterGenerator -c \"Rome\" -C \"Italy\" -lat \"41° 54' 10\" N\" -long \"12° 29' 47\" E\"");
        Console.WriteLine();
    }
}
