namespace MapPosterGenerator.Core.Services;

/// <summary>
/// Interface for caching service operations.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Asynchronously retrieves a cached value by key.
    /// </summary>
    /// <typeparam name="T">The type of the cached value.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <returns>The cached value if found; otherwise, <c>null</c>.</returns>
    Task<T?> GetAsync<T>(string key);

    /// <summary>
    /// Asynchronously stores a value in the cache.
    /// </summary>
    /// <typeparam name="T">The type of the value to cache.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SetAsync<T>(string key, T value);

    /// <summary>
    /// Asynchronously stores a value in the cache with an expiration time.
    /// </summary>
    /// <typeparam name="T">The type of the value to cache.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    /// <param name="expiration">The time span after which the cached item expires.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SetAsync<T>(string key, T value, TimeSpan expiration);

    /// <summary>
    /// Checks if a cache entry exists for the specified key.
    /// </summary>
    /// <param name="key">The cache key.</param>
    /// <returns><c>true</c> if the cache entry exists and is not expired; otherwise, <c>false</c>.</returns>
    bool Exists(string key);

    /// <summary>
    /// Clears all cached entries.
    /// </summary>
    void Clear();
}
