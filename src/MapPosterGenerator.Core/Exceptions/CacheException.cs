namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when a cache operation fails.
/// </summary>
public class CacheException : MapPosterException
{
    /// <summary>
    /// Gets the cache key associated with the failed operation.
    /// </summary>
    public string? CacheKey { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheException"/> class.
    /// </summary>
    public CacheException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public CacheException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public CacheException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheException"/> class with a specified cache key,
    /// error message, and inner exception.
    /// </summary>
    /// <param name="cacheKey">The cache key associated with the failed operation.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public CacheException(string cacheKey, string message, Exception innerException)
        : base(message, innerException)
    {
        CacheKey = cacheKey;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheException"/> class with a specified cache key
    /// and error message.
    /// </summary>
    /// <param name="cacheKey">The cache key associated with the failed operation.</param>
    /// <param name="message">The message that describes the error.</param>
    public CacheException(string cacheKey, string message)
        : base(message)
    {
        CacheKey = cacheKey;
    }
}
