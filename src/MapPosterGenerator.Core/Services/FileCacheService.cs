using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MapPosterGenerator.Core.Exceptions;

namespace MapPosterGenerator.Core.Services;

/// <summary>
/// A file-based implementation of <see cref="ICacheService"/> that stores cached data on the file system.
/// </summary>
public class FileCacheService : ICacheService
{
    private const string DefaultCacheDirectory = "cache";
    private const string CacheFileExtension = ".cache";
    private const string MetadataFileExtension = ".meta";

    private readonly string _cacheDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileCacheService"/> class.
    /// Uses the <c>CACHE_DIR</c> environment variable if set, otherwise defaults to "cache" directory.
    /// </summary>
    public FileCacheService()
        : this(Environment.GetEnvironmentVariable("CACHE_DIR"))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileCacheService"/> class with a specified cache directory.
    /// </summary>
    /// <param name="cacheDirectory">The directory to use for storing cache files. If null or empty, uses the default.</param>
    public FileCacheService(string? cacheDirectory)
    {
        _cacheDirectory = string.IsNullOrWhiteSpace(cacheDirectory)
            ? DefaultCacheDirectory
            : cacheDirectory;

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        EnsureCacheDirectoryExists();
    }

    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var filePath = GetCacheFilePath(key);
        var metadataPath = GetMetadataFilePath(key);

        if (!File.Exists(filePath))
        {
            return default;
        }

        try
        {
            // Check expiration if metadata exists
            if (File.Exists(metadataPath))
            {
                var metadataJson = await File.ReadAllTextAsync(metadataPath).ConfigureAwait(false);
                var metadata = JsonSerializer.Deserialize<CacheMetadata>(metadataJson, _jsonOptions);

                if (metadata?.ExpiresAtUtc.HasValue == true && DateTime.UtcNow > metadata.ExpiresAtUtc.Value)
                {
                    // Cache has expired, delete the files and return null
                    DeleteCacheEntry(key);
                    return default;
                }
            }

            var json = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }
        catch (JsonException ex)
        {
            throw new CacheException(key, $"Failed to deserialize cached value for key '{key}'.", ex);
        }
        catch (IOException ex)
        {
            throw new CacheException(key, $"Failed to read cache file for key '{key}'.", ex);
        }
    }

    /// <inheritdoc/>
    public Task SetAsync<T>(string key, T value)
    {
        return SetAsyncInternal(key, value, expiration: null);
    }

    /// <inheritdoc/>
    public Task SetAsync<T>(string key, T value, TimeSpan expiration)
    {
        return SetAsyncInternal(key, value, expiration);
    }

    /// <inheritdoc/>
    public bool Exists(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var filePath = GetCacheFilePath(key);
        var metadataPath = GetMetadataFilePath(key);

        if (!File.Exists(filePath))
        {
            return false;
        }

        // Check expiration if metadata exists
        if (File.Exists(metadataPath))
        {
            try
            {
                var metadataJson = File.ReadAllText(metadataPath);
                var metadata = JsonSerializer.Deserialize<CacheMetadata>(metadataJson, _jsonOptions);

                if (metadata?.ExpiresAtUtc.HasValue == true && DateTime.UtcNow > metadata.ExpiresAtUtc.Value)
                {
                    // Cache has expired
                    DeleteCacheEntry(key);
                    return false;
                }
            }
            catch (Exception)
            {
                // If we can't read metadata, assume the cache entry is invalid
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public void Clear()
    {
        try
        {
            if (Directory.Exists(_cacheDirectory))
            {
                var files = Directory.GetFiles(_cacheDirectory, $"*{CacheFileExtension}")
                    .Concat(Directory.GetFiles(_cacheDirectory, $"*{MetadataFileExtension}"));

                foreach (var file in files)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (IOException)
                    {
                        // Ignore individual file deletion failures
                    }
                }
            }
        }
        catch (IOException ex)
        {
            throw new CacheException("Failed to clear cache directory.", ex);
        }
    }

    private async Task SetAsyncInternal<T>(string key, T value, TimeSpan? expiration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        EnsureCacheDirectoryExists();

        var filePath = GetCacheFilePath(key);
        var metadataPath = GetMetadataFilePath(key);

        try
        {
            var json = JsonSerializer.Serialize(value, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json).ConfigureAwait(false);

            // Write metadata with expiration info if specified
            var metadata = new CacheMetadata
            {
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = expiration.HasValue ? DateTime.UtcNow.Add(expiration.Value) : null
            };

            var metadataJson = JsonSerializer.Serialize(metadata, _jsonOptions);
            await File.WriteAllTextAsync(metadataPath, metadataJson).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            throw new CacheException(key, $"Failed to serialize value for key '{key}'.", ex);
        }
        catch (IOException ex)
        {
            throw new CacheException(key, $"Failed to write cache file for key '{key}'.", ex);
        }
    }

    private void EnsureCacheDirectoryExists()
    {
        try
        {
            if (!Directory.Exists(_cacheDirectory))
            {
                Directory.CreateDirectory(_cacheDirectory);
            }
        }
        catch (IOException ex)
        {
            throw new CacheException($"Failed to create cache directory '{_cacheDirectory}'.", ex);
        }
    }

    private string GetCacheFilePath(string key)
    {
        var hash = ComputeSha256Hash(key);
        return Path.Combine(_cacheDirectory, hash + CacheFileExtension);
    }

    private string GetMetadataFilePath(string key)
    {
        var hash = ComputeSha256Hash(key);
        return Path.Combine(_cacheDirectory, hash + MetadataFileExtension);
    }

    private static string ComputeSha256Hash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private void DeleteCacheEntry(string key)
    {
        var filePath = GetCacheFilePath(key);
        var metadataPath = GetMetadataFilePath(key);

        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            if (File.Exists(metadataPath))
            {
                File.Delete(metadataPath);
            }
        }
        catch (IOException)
        {
            // Ignore deletion failures during cleanup
        }
    }

    /// <summary>
    /// Metadata for a cached entry.
    /// </summary>
    private sealed class CacheMetadata
    {
        /// <summary>
        /// Gets or sets the UTC timestamp when the cache entry was created.
        /// </summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>
        /// Gets or sets the UTC timestamp when the cache entry expires. Null means no expiration.
        /// </summary>
        public DateTime? ExpiresAtUtc { get; set; }
    }
}
