namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Base exception class for all Map Poster Generator specific exceptions.
/// </summary>
public class MapPosterException : Exception
{
    /// <summary>
    /// Gets the error code associated with this exception, if any.
    /// </summary>
    public string? ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPosterException"/> class.
    /// </summary>
    public MapPosterException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPosterException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public MapPosterException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPosterException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public MapPosterException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPosterException"/> class with a specified error code,
    /// error message, and inner exception.
    /// </summary>
    /// <param name="errorCode">A unique error code identifying the type of error.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public MapPosterException(string errorCode, string message, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPosterException"/> class with a specified error code
    /// and error message.
    /// </summary>
    /// <param name="errorCode">A unique error code identifying the type of error.</param>
    /// <param name="message">The message that describes the error.</param>
    public MapPosterException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
