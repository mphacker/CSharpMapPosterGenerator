namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when rendering operations fail during poster generation.
/// </summary>
public class RenderingException : MapPosterException
{
    /// <summary>
    /// Gets the rendering phase where the error occurred (e.g., "Roads", "Water", "Typography").
    /// </summary>
    public string? RenderPhase { get; }

    /// <summary>
    /// Gets the output format being rendered when the error occurred.
    /// </summary>
    public string? OutputFormat { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class.
    /// </summary>
    public RenderingException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public RenderingException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public RenderingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class with render phase details.
    /// </summary>
    /// <param name="renderPhase">The rendering phase where the error occurred.</param>
    /// <param name="message">The message that describes the error.</param>
    public RenderingException(string renderPhase, string message)
        : base(message)
    {
        RenderPhase = renderPhase;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class with render phase details
    /// and a reference to the inner exception.
    /// </summary>
    /// <param name="renderPhase">The rendering phase where the error occurred.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public RenderingException(string renderPhase, string message, Exception innerException)
        : base(message, innerException)
    {
        RenderPhase = renderPhase;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RenderingException"/> class with full render details.
    /// </summary>
    /// <param name="renderPhase">The rendering phase where the error occurred.</param>
    /// <param name="outputFormat">The output format being rendered.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public RenderingException(string renderPhase, string outputFormat, string message, Exception innerException)
        : base(message, innerException)
    {
        RenderPhase = renderPhase;
        OutputFormat = outputFormat;
    }
}
