namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when geocoding operations fail.
/// </summary>
public class GeocodingException : MapPosterException
{
    /// <summary>
    /// Gets the city that was being geocoded when the error occurred.
    /// </summary>
    public string? City { get; }

    /// <summary>
    /// Gets the country that was being geocoded when the error occurred.
    /// </summary>
    public string? Country { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeocodingException"/> class.
    /// </summary>
    public GeocodingException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeocodingException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public GeocodingException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeocodingException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public GeocodingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeocodingException"/> class with location details.
    /// </summary>
    /// <param name="city">The city that was being geocoded.</param>
    /// <param name="country">The country that was being geocoded.</param>
    /// <param name="message">The message that describes the error.</param>
    public GeocodingException(string city, string country, string message)
        : base(message)
    {
        City = city;
        Country = country;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GeocodingException"/> class with location details
    /// and a reference to the inner exception.
    /// </summary>
    /// <param name="city">The city that was being geocoded.</param>
    /// <param name="country">The country that was being geocoded.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public GeocodingException(string city, string country, string message, Exception innerException)
        : base(message, innerException)
    {
        City = city;
        Country = country;
    }
}
