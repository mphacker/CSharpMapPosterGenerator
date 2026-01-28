using System.CommandLine;
using MapPosterGenerator.Core.DependencyInjection;
using MapPosterGenerator.Core.Exceptions;
using MapPosterGenerator.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using CoreModels = MapPosterGenerator.Core.Models;

namespace MapPosterGenerator.Cli;

/// <summary>
/// Entry point for the Map Poster Generator command-line application.
/// </summary>
internal sealed class Program
{
    /// <summary>
    /// Main entry point for the application.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code indicating success (0) or failure (non-zero).</returns>
    public static async Task<int> Main(string[] args)
    {
        // Ensure required directories exist on startup
        EnsureRequiredDirectoriesExist();

        // Show help with examples when no arguments provided
        if (args.Length == 0)
        {
            CommandLineParser.ShowHelpWithExamples();
            return 0;
        }

        var rootCommand = CommandLineParser.CreateRootCommand(out var optionDefs);

        rootCommand.SetHandler(async (context) =>
        {
            var options = CommandLineParser.GetOptions(context, optionDefs);
            var exitCode = await ExecuteAsync(options);
            context.ExitCode = exitCode;
        });

        return await rootCommand.InvokeAsync(args);
    }

    /// <summary>
    /// Builds the dependency injection service provider.
    /// </summary>
    /// <param name="verbose">Whether to enable verbose logging.</param>
    /// <returns>A configured <see cref="ServiceProvider"/>.</returns>
    private static ServiceProvider BuildServiceProvider(bool verbose = false)
    {
        var services = new ServiceCollection();

        // Add logging infrastructure with verbose mode support
        services.AddMapPosterLogging(verbose);

        // Add all Map Poster Generator services with default directories
        // Enable logging decorators when verbose mode is active
        services.AddMapPosterGenerator(enableLogging: verbose);

        // Add the console progress reporter
        services.AddProgressReporter<ConsoleProgressReporter>();

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Executes the map poster generation with the provided options.
    /// </summary>
    /// <param name="options">The parsed command-line options.</param>
    /// <returns>Exit code indicating success (0) or failure (non-zero).</returns>
    private static async Task<int> ExecuteAsync(CommandLineOptions options)
    {
        // Handle --list-themes flag
        if (options.ListThemes)
        {
            await using var serviceProvider = BuildServiceProvider(options.Verbose);
            var themeService = serviceProvider.GetRequiredService<IThemeService>();

            Console.WriteLine("Available themes:");
            foreach (var themeName in themeService.GetAvailableThemes())
            {
                var suffix = themeName.Equals("terracotta", StringComparison.OrdinalIgnoreCase) ? " (default)" : "";
                Console.WriteLine($"  {themeName}{suffix}");
            }

            return 0;
        }

        // Handle --list-fonts flag
        if (options.ListFonts)
        {
            ListSystemFonts();
            return 0;
        }

        Console.WriteLine("Map Poster Generator");
        Console.WriteLine("====================");
        Console.WriteLine();

        if (options.Verbose)
        {
            Console.WriteLine("Verbose mode enabled - Debug logging active");
            Console.WriteLine();
        }

        try
        {
            await using var serviceProvider = BuildServiceProvider(options.Verbose);

            // Log startup information when verbose
            if (options.Verbose)
            {
                var logger = serviceProvider.GetService<ILoggerFactory>()?.CreateLogger("MapPosterGenerator.Cli");
#pragma warning disable CA1848 // Use the LoggerMessage delegates - acceptable for one-time startup logging
                logger?.LogDebug("Starting poster generation with verbose logging enabled");
                logger?.LogDebug("City: {City}, Country: {Country}", options.City, options.Country);
                logger?.LogDebug("Theme: {Theme}, Format: {Format}", options.Theme, options.Format);
                logger?.LogDebug("Dimensions: {Width}x{Height} inches, Distance: {Distance}m", 
                    options.Width, options.Height, options.Distance);
#pragma warning restore CA1848
            }

            // Create a scope for the generation operation
            using var scope = serviceProvider.CreateScope();
            var posterService = scope.ServiceProvider.GetRequiredService<IPosterGenerationService>();

            // Convert CLI options to poster generation options
            var generationOptions = CreateGenerationOptions(options);

            // Execute the poster generation
            await posterService.GenerateAsync(generationOptions);

            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Operation was cancelled.");
            return 1;
        }
        catch (Exception ex)
        {
            return HandleException(ex, options.Verbose);
        }
    }

    /// <summary>
    /// Global exception handler that processes exceptions and outputs appropriate error messages.
    /// </summary>
    /// <param name="exception">The exception to handle.</param>
    /// <param name="verbose">Whether to include full stack traces.</param>
    /// <returns>Exit code indicating failure.</returns>
    private static int HandleException(Exception exception, bool verbose)
    {
        // Handle specific exception types with appropriate messaging
        var errorMessage = exception switch
        {
            GeocodingException geocodingEx => FormatGeocodingError(geocodingEx),
            DataFetchException dataFetchEx => FormatDataFetchError(dataFetchEx),
            RenderingException renderingEx => FormatRenderingError(renderingEx),
            ThemeNotFoundException themeEx => FormatThemeNotFoundError(themeEx),
            CacheException cacheEx => FormatCacheError(cacheEx),
            MapPosterException mapPosterEx => FormatMapPosterError(mapPosterEx),
            _ => $"Error: {exception.Message}"
        };

        Console.Error.WriteLine(errorMessage);

        // Log stack trace only in verbose mode
        if (verbose)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("Stack trace:");
            Console.Error.WriteLine(exception.ToString());
        }

        // Return appropriate exit codes for different error types
        return exception switch
        {
            GeocodingException => 2,
            DataFetchException => 3,
            RenderingException => 4,
            ThemeNotFoundException => 5,
            CacheException => 6,
            MapPosterException => 10,
            _ => 1
        };
    }

    /// <summary>
    /// Formats a geocoding error message.
    /// </summary>
    private static string FormatGeocodingError(GeocodingException ex)
    {
        var location = !string.IsNullOrEmpty(ex.City) && !string.IsNullOrEmpty(ex.Country)
            ? $" for '{ex.City}, {ex.Country}'"
            : string.Empty;
        return $"Geocoding error{location}: {ex.Message}";
    }

    /// <summary>
    /// Formats a data fetch error message.
    /// </summary>
    private static string FormatDataFetchError(DataFetchException ex)
    {
        var source = !string.IsNullOrEmpty(ex.DataSource) ? $" [{ex.DataSource}]" : string.Empty;
        var status = ex.StatusCode.HasValue ? $" (HTTP {ex.StatusCode})" : string.Empty;
        return $"Data fetch error{source}{status}: {ex.Message}";
    }

    /// <summary>
    /// Formats a rendering error message.
    /// </summary>
    private static string FormatRenderingError(RenderingException ex)
    {
        var phase = !string.IsNullOrEmpty(ex.RenderPhase) ? $" during {ex.RenderPhase}" : string.Empty;
        return $"Rendering error{phase}: {ex.Message}";
    }

    /// <summary>
    /// Formats a theme not found error message.
    /// </summary>
    private static string FormatThemeNotFoundError(ThemeNotFoundException ex)
    {
        var available = ex.AvailableThemes is { Count: > 0 }
            ? $" Available themes: {string.Join(", ", ex.AvailableThemes)}"
            : string.Empty;
        return $"Theme error: {ex.Message}{available}";
    }

    /// <summary>
    /// Formats a cache error message.
    /// </summary>
    private static string FormatCacheError(CacheException ex)
    {
        var key = !string.IsNullOrEmpty(ex.CacheKey) ? $" (key: {ex.CacheKey})" : string.Empty;
        return $"Cache error{key}: {ex.Message}";
    }

    /// <summary>
    /// Formats a generic map poster error message.
    /// </summary>
    private static string FormatMapPosterError(MapPosterException ex)
    {
        var code = !string.IsNullOrEmpty(ex.ErrorCode) ? $" [{ex.ErrorCode}]" : string.Empty;
        return $"Error{code}: {ex.Message}";
    }

    /// <summary>
    /// Converts command-line options to poster generation options.
    /// </summary>
    /// <param name="cliOptions">The parsed command-line options.</param>
    /// <returns>A <see cref="CoreModels.PosterGenerationOptions"/> instance.</returns>
    private static CoreModels.PosterGenerationOptions CreateGenerationOptions(CommandLineOptions cliOptions)
    {
        return new CoreModels.PosterGenerationOptions
        {
            City = cliOptions.City,
            Country = cliOptions.Country,
            Latitude = cliOptions.Latitude,
            Longitude = cliOptions.Longitude,
            DisplayName = cliOptions.Name,
            CountryLabel = cliOptions.CountryLabel,
            Theme = cliOptions.Theme,
            AllThemes = cliOptions.AllThemes,
            DistanceMeters = cliOptions.Distance,
            WidthInches = cliOptions.Width,
            HeightInches = cliOptions.Height,
            Format = ConvertOutputFormat(cliOptions.Format),
            HighwaysOnly = cliOptions.HighwaysOnly,
            FontCity = cliOptions.FontCity,
            FontCountry = cliOptions.FontCountry,
            FontCoordinates = cliOptions.FontCoordinates,
            FontAttribution = cliOptions.FontAttribution
        };
    }

    /// <summary>
    /// Converts CLI OutputFormat to Core OutputFormat.
    /// </summary>
    /// <param name="cliFormat">The CLI output format.</param>
    /// <returns>The corresponding Core output format.</returns>
    private static CoreModels.OutputFormat ConvertOutputFormat(OutputFormat cliFormat)
    {
        return cliFormat switch
        {
            OutputFormat.Png => CoreModels.OutputFormat.Png,
            OutputFormat.Svg => CoreModels.OutputFormat.Svg,
            OutputFormat.Pdf => CoreModels.OutputFormat.Pdf,
            _ => CoreModels.OutputFormat.Png
        };
    }

    /// <summary>
    /// Ensures that required directories (posters, cache) exist on application startup.
    /// </summary>
    private static void EnsureRequiredDirectoriesExist()
    {
        var baseDirectory = Environment.CurrentDirectory;

        var postersDirectory = Path.Combine(baseDirectory, "posters");
        if (!Directory.Exists(postersDirectory))
        {
            Directory.CreateDirectory(postersDirectory);
        }

        var cacheDirectory = Path.Combine(baseDirectory, "cache");
        if (!Directory.Exists(cacheDirectory))
        {
            Directory.CreateDirectory(cacheDirectory);
        }
    }

    /// <summary>
    /// Lists all installed system fonts.
    /// </summary>
    private static void ListSystemFonts()
    {
        Console.WriteLine("Installed System Fonts");
        Console.WriteLine("======================");
        Console.WriteLine();
        Console.WriteLine("Use these font names with --font-city, --font-country, etc.");
        Console.WriteLine("Add style keywords like 'Bold', 'Light', 'Italic' (e.g., 'Arial Bold')");
        Console.WriteLine();

        var fontManager = SKFontManager.Default;
        var fontFamilies = fontManager.FontFamilies
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Console.WriteLine($"Found {fontFamilies.Count} font families:");
        Console.WriteLine();

        foreach (var family in fontFamilies)
        {
            Console.WriteLine($"  {family}");
        }

        Console.WriteLine();
        Console.WriteLine("Tip: Combine font name with style keywords:");
        Console.WriteLine("  --font-city \"Arial Bold\"");
        Console.WriteLine("  --font-country \"Georgia Italic\"");
        Console.WriteLine("  --font-coordinates \"Consolas\"");
    }
}
