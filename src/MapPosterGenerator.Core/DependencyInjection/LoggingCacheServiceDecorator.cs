using MapPosterGenerator.Core.Services;
using Microsoft.Extensions.Logging;

namespace MapPosterGenerator.Core.DependencyInjection;

/// <summary>
/// A decorator for <see cref="ICacheService"/> that logs cache operations including hits and misses.
/// </summary>
#pragma warning disable CA1848 // Use the LoggerMessage delegates for performance - acceptable for decorator pattern
public sealed class LoggingCacheServiceDecorator : ICacheService
{
    private readonly ICacheService _innerCacheService;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingCacheServiceDecorator"/> class.
    /// </summary>
    /// <param name="innerCacheService">The underlying cache service to decorate.</param>
    /// <param name="logger">The logger for cache operations.</param>
    public LoggingCacheServiceDecorator(ICacheService innerCacheService, ILogger logger)
    {
        _innerCacheService = innerCacheService ?? throw new ArgumentNullException(nameof(innerCacheService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(string key)
    {
        var result = await _innerCacheService.GetAsync<T>(key).ConfigureAwait(false);
        
        if (result is not null)
        {
            _logger.LogDebug("Cache HIT for key: {CacheKey}", TruncateKey(key));
        }
        else
        {
            _logger.LogDebug("Cache MISS for key: {CacheKey}", TruncateKey(key));
        }

        return result;
    }

    /// <inheritdoc/>
    public Task SetAsync<T>(string key, T value)
    {
        _logger.LogDebug("Cache SET for key: {CacheKey}", TruncateKey(key));
        return _innerCacheService.SetAsync(key, value);
    }

    /// <inheritdoc/>
    public Task SetAsync<T>(string key, T value, TimeSpan expiration)
    {
        _logger.LogDebug("Cache SET with expiration ({Expiration}) for key: {CacheKey}", expiration, TruncateKey(key));
        return _innerCacheService.SetAsync(key, value, expiration);
    }

    /// <inheritdoc/>
    public bool Exists(string key)
    {
        var exists = _innerCacheService.Exists(key);
        _logger.LogDebug("Cache EXISTS check for key: {CacheKey} = {Exists}", TruncateKey(key), exists);
        return exists;
    }

    /// <inheritdoc/>
    public void Clear()
    {
        _logger.LogInformation("Cache CLEAR requested");
        _innerCacheService.Clear();
    }

    /// <summary>
    /// Truncates the cache key for logging to avoid excessively long log messages.
    /// </summary>
    private static string TruncateKey(string key)
    {
        const int MaxKeyLength = 80;
        return key.Length <= MaxKeyLength ? key : key[..MaxKeyLength] + "...";
    }
}
#pragma warning restore CA1848
