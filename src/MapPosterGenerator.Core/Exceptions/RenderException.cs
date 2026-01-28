namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when poster rendering fails.
/// </summary>
public class RenderException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RenderException"/> class.
    /// </summary>
    public RenderException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderException"/> class with a message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public RenderException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderException"/> class with a message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public RenderException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
