using SkiaSharp;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Service for loading and managing Roboto fonts used in poster rendering.
/// Provides font loading with validation and fallback to system monospace fonts.
/// </summary>
public sealed class FontService : IFontService, IDisposable
{
    /// <summary>
    /// Font file name for Roboto Bold.
    /// </summary>
    private const string RobotoBoldFileName = "Roboto-Bold.ttf";

    /// <summary>
    /// Font file name for Roboto Regular.
    /// </summary>
    private const string RobotoRegularFileName = "Roboto-Regular.ttf";

    /// <summary>
    /// Font file name for Roboto Light.
    /// </summary>
    private const string RobotoLightFileName = "Roboto-Light.ttf";

    private readonly string _fontsDirectory;
    private readonly Action<string>? _warningLogger;
    private readonly Dictionary<string, SKTypeface> _loadedFonts = [];
    private readonly object _lock = new();
    private bool _disposed;

    private SKTypeface? _boldTypeface;
    private SKTypeface? _regularTypeface;
    private SKTypeface? _lightTypeface;
    private bool _fontsInitialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="FontService"/> class.
    /// </summary>
    /// <param name="fontsDirectory">
    /// Optional path to the fonts directory. If null or empty, uses "fonts" relative to current directory.
    /// </param>
    /// <param name="warningLogger">Optional callback for logging warning messages.</param>
    public FontService(string? fontsDirectory = null, Action<string>? warningLogger = null)
    {
        _fontsDirectory = string.IsNullOrWhiteSpace(fontsDirectory)
            ? Path.Combine(Directory.GetCurrentDirectory(), "fonts")
            : fontsDirectory;
        _warningLogger = warningLogger;
    }

    /// <inheritdoc />
    public SKTypeface LoadFont(string fontPath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontPath);

        lock (_lock)
        {
            // Check if already loaded
            if (_loadedFonts.TryGetValue(fontPath, out var cachedTypeface))
            {
                return cachedTypeface;
            }

            // Build full path if not absolute
            string fullPath = Path.IsPathRooted(fontPath)
                ? fontPath
                : Path.Combine(_fontsDirectory, fontPath);

            SKTypeface typeface = LoadTypefaceFromPath(fullPath, fontPath);
            _loadedFonts[fontPath] = typeface;
            return typeface;
        }
    }

    /// <inheritdoc />
    public bool AreFontsAvailable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        string[] requiredFonts = [RobotoBoldFileName, RobotoRegularFileName, RobotoLightFileName];
        bool allAvailable = true;

        foreach (string fontFile in requiredFonts)
        {
            string fullPath = Path.Combine(_fontsDirectory, fontFile);
            if (!File.Exists(fullPath))
            {
                LogWarning($"Required font file missing: {fontFile} at {fullPath}");
                allAvailable = false;
            }
        }

        if (!Directory.Exists(_fontsDirectory))
        {
            LogWarning($"Fonts directory does not exist: {_fontsDirectory}");
            allAvailable = false;
        }

        return allAvailable;
    }

    /// <inheritdoc />
    public SKFontManager GetFontCollection()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // SKFontManager.Default provides access to all system fonts and loaded fonts
        return SKFontManager.Default;
    }

    /// <inheritdoc />
    public SKTypeface GetBoldTypeface()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureFontsInitialized();
        return _boldTypeface!;
    }

    /// <inheritdoc />
    public SKTypeface GetRegularTypeface()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureFontsInitialized();
        return _regularTypeface!;
    }

    /// <inheritdoc />
    public SKTypeface GetLightTypeface()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureFontsInitialized();
        return _lightTypeface!;
    }

    /// <summary>
    /// Ensures all standard fonts are loaded and initialized.
    /// </summary>
    private void EnsureFontsInitialized()
    {
        if (_fontsInitialized)
        {
            return;
        }

        lock (_lock)
        {
            if (_fontsInitialized)
            {
                return;
            }

            _boldTypeface = LoadFont(RobotoBoldFileName);
            _regularTypeface = LoadFont(RobotoRegularFileName);
            _lightTypeface = LoadFont(RobotoLightFileName);
            _fontsInitialized = true;
        }
    }

    /// <summary>
    /// Loads a typeface from the specified file path with fallback to system monospace font.
    /// </summary>
    /// <param name="fullPath">The full path to the font file.</param>
    /// <param name="fontName">The original font name for logging purposes.</param>
    /// <returns>The loaded typeface or a fallback monospace typeface.</returns>
    private SKTypeface LoadTypefaceFromPath(string fullPath, string fontName)
    {
        if (File.Exists(fullPath))
        {
            try
            {
                var typeface = SKTypeface.FromFile(fullPath);
                if (typeface != null)
                {
                    return typeface;
                }

                LogWarning($"Failed to load font from file (null returned): {fontName}");
            }
            catch (Exception ex)
            {
                LogWarning($"Exception while loading font: {fontName} from {fullPath}. Error: {ex.Message}");
            }
        }
        else
        {
            LogWarning($"Font file not found: {fontName} at {fullPath}. Using fallback font.");
        }

        // Fallback to system monospace font
        return GetFallbackMonospaceTypeface();
    }

    /// <summary>
    /// Gets a fallback monospace typeface from the system.
    /// </summary>
    /// <returns>A system monospace typeface.</returns>
    private SKTypeface GetFallbackMonospaceTypeface()
    {
        // Try to load a monospace font from the system
        // Try common monospace font names in order of preference
        string[] monospaceFontNames =
        [
            "Consolas",           // Windows
            "Courier New",        // Cross-platform
            "DejaVu Sans Mono",   // Linux
            "Menlo",              // macOS
            "Monaco",             // macOS
            "Liberation Mono"     // Linux
        ];

        foreach (string fontName in monospaceFontNames)
        {
            var typeface = SKTypeface.FromFamilyName(fontName);
            if (typeface != null && typeface.FamilyName.Contains(fontName, StringComparison.OrdinalIgnoreCase))
            {
                return typeface;
            }
            typeface?.Dispose();
        }

        // Ultimate fallback - use default typeface
        LogWarning("No monospace font found. Using system default font.");
        return SKTypeface.Default;
    }

    /// <summary>
    /// Logs a warning message using the configured warning logger.
    /// </summary>
    /// <param name="message">The warning message to log.</param>
    private void LogWarning(string message)
    {
        _warningLogger?.Invoke(message);
    }

    /// <summary>
    /// Releases all resources used by the <see cref="FontService"/>.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            foreach (var typeface in _loadedFonts.Values)
            {
                typeface.Dispose();
            }
            _loadedFonts.Clear();

            _boldTypeface = null;
            _regularTypeface = null;
            _lightTypeface = null;

            _disposed = true;
        }
    }
}
