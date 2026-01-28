using MapPosterGenerator.Core.Services;

namespace MapPosterGenerator.Tests.Integration;

/// <summary>
/// Base class for integration tests providing common fixtures and utilities.
/// </summary>
public abstract class IntegrationTestBase : IDisposable
{
    private readonly string _testCacheDirectory;
    private bool _disposed;

    /// <summary>
    /// Gets the test cache service instance.
    /// </summary>
    protected ICacheService CacheService { get; }

    /// <summary>
    /// Gets a value indicating whether network tests should be skipped.
    /// Network tests are skipped when the CI environment variable is set.
    /// </summary>
    protected static bool ShouldSkipNetworkTests =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")) ||
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SKIP_NETWORK_TESTS"));

    /// <summary>
    /// Initializes a new instance of the <see cref="IntegrationTestBase"/> class.
    /// </summary>
    protected IntegrationTestBase()
    {
        // Create a unique temporary cache directory for each test run
        _testCacheDirectory = Path.Combine(Path.GetTempPath(), $"MapPosterTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testCacheDirectory);
        CacheService = new FileCacheService(_testCacheDirectory);
    }

    /// <summary>
    /// Seeds a cached response for testing without network access.
    /// </summary>
    /// <typeparam name="T">The type of the cached value.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    protected Task SeedCacheAsync<T>(string key, T value) =>
        CacheService.SetAsync(key, value);

    /// <summary>
    /// Creates a mock HTTP message handler for testing HTTP services.
    /// </summary>
    /// <param name="responseContent">The response content to return.</param>
    /// <param name="statusCode">The HTTP status code to return.</param>
    /// <returns>A configured HTTP message handler.</returns>
    protected static MockHttpMessageHandler CreateMockHandler(string responseContent, System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.OK)
    {
        return new MockHttpMessageHandler(responseContent, statusCode);
    }

    /// <summary>
    /// Releases the unmanaged resources used by the test base.
    /// </summary>
    /// <param name="disposing">true to release both managed and unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // Clean up test cache directory
                if (Directory.Exists(_testCacheDirectory))
                {
                    try
                    {
                        Directory.Delete(_testCacheDirectory, recursive: true);
                    }
                    catch
                    {
                        // Ignore cleanup errors in tests
                    }
                }
            }
            _disposed = true;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// A mock HTTP message handler for testing HTTP-based services.
/// </summary>
public sealed class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly string _responseContent;
    private readonly System.Net.HttpStatusCode _statusCode;
    private readonly Queue<(string Content, System.Net.HttpStatusCode StatusCode)> _responseQueue = new();

    /// <summary>
    /// Gets the last request made to this handler.
    /// </summary>
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <summary>
    /// Gets all requests made to this handler.
    /// </summary>
    public List<HttpRequestMessage> AllRequests { get; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="MockHttpMessageHandler"/> class.
    /// </summary>
    /// <param name="responseContent">The response content to return.</param>
    /// <param name="statusCode">The HTTP status code to return.</param>
    public MockHttpMessageHandler(string responseContent, System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.OK)
    {
        _responseContent = responseContent;
        _statusCode = statusCode;
    }

    /// <summary>
    /// Queues an additional response for subsequent requests.
    /// </summary>
    /// <param name="responseContent">The response content to return.</param>
    /// <param name="statusCode">The HTTP status code to return.</param>
    public void QueueResponse(string responseContent, System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.OK)
    {
        _responseQueue.Enqueue((responseContent, statusCode));
    }

    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        AllRequests.Add(request);

        string content;
        System.Net.HttpStatusCode statusCode;

        if (_responseQueue.Count > 0)
        {
            var queued = _responseQueue.Dequeue();
            content = queued.Content;
            statusCode = queued.StatusCode;
        }
        else
        {
            content = _responseContent;
            statusCode = _statusCode;
        }

        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
        };

        return Task.FromResult(response);
    }
}
