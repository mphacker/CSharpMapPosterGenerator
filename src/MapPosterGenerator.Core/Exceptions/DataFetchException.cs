namespace MapPosterGenerator.Core.Exceptions;

/// <summary>
/// Exception thrown when data fetching operations (e.g., from OpenStreetMap) fail.
/// </summary>
public class DataFetchException : MapPosterException
{
    /// <summary>
    /// Gets the URL that was being fetched when the error occurred.
    /// </summary>
    public string? RequestUrl { get; }

    /// <summary>
    /// Gets the HTTP status code returned, if applicable.
    /// </summary>
    public int? StatusCode { get; }

    /// <summary>
    /// Gets the data source that was being accessed (e.g., "Overpass", "Nominatim").
    /// </summary>
    public string? DataSource { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class.
    /// </summary>
    public DataFetchException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public DataFetchException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public DataFetchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with data source details.
    /// </summary>
    /// <param name="dataSource">The data source being accessed (e.g., "Overpass", "Nominatim").</param>
    /// <param name="message">The message that describes the error.</param>
    public DataFetchException(string dataSource, string message)
        : base(message)
    {
        DataSource = dataSource;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with full request details.
    /// </summary>
    /// <param name="dataSource">The data source being accessed (e.g., "Overpass", "Nominatim").</param>
    /// <param name="requestUrl">The URL that was being fetched.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public DataFetchException(string dataSource, string requestUrl, string message, Exception innerException)
        : base(message, innerException)
    {
        DataSource = dataSource;
        RequestUrl = requestUrl;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with HTTP status details.
    /// </summary>
    /// <param name="dataSource">The data source being accessed (e.g., "Overpass", "Nominatim").</param>
    /// <param name="requestUrl">The URL that was being fetched.</param>
    /// <param name="statusCode">The HTTP status code returned.</param>
    /// <param name="message">The message that describes the error.</param>
    public DataFetchException(string dataSource, string requestUrl, int statusCode, string message)
        : base(message)
    {
        DataSource = dataSource;
        RequestUrl = requestUrl;
        StatusCode = statusCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFetchException"/> class with all details.
    /// </summary>
    /// <param name="dataSource">The data source being accessed (e.g., "Overpass", "Nominatim").</param>
    /// <param name="requestUrl">The URL that was being fetched.</param>
    /// <param name="statusCode">The HTTP status code returned.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public DataFetchException(string dataSource, string requestUrl, int statusCode, string message, Exception innerException)
        : base(message, innerException)
    {
        DataSource = dataSource;
        RequestUrl = requestUrl;
        StatusCode = statusCode;
    }
}
