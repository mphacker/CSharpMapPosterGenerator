namespace MapPosterGenerator.Core.Performance;

/// <summary>
/// Configuration options for parallel rendering operations.
/// </summary>
public sealed class ParallelRenderingOptions
{
    /// <summary>
    /// Gets or sets the maximum degree of parallelism for rendering operations.
    /// Default is -1 (use all available processors).
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = -1;

    /// <summary>
    /// Gets or sets the minimum number of items required to trigger parallel processing.
    /// Below this threshold, sequential processing is used.
    /// Default is 100.
    /// </summary>
    public int ParallelThreshold { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to use parallel processing for polygon rendering.
    /// Default is true.
    /// </summary>
    public bool EnableParallelPolygons { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use parallel processing for road rendering.
    /// Default is true.
    /// </summary>
    public bool EnableParallelRoads { get; set; } = true;

    /// <summary>
    /// Gets or sets the batch size for parallel operations.
    /// Smaller batches provide better load balancing but higher overhead.
    /// Default is 50.
    /// </summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Gets the default parallel rendering options.
    /// </summary>
    public static ParallelRenderingOptions Default { get; } = new();

    /// <summary>
    /// Creates options optimized for single-threaded execution.
    /// </summary>
    public static ParallelRenderingOptions Sequential { get; } = new()
    {
        MaxDegreeOfParallelism = 1,
        EnableParallelPolygons = false,
        EnableParallelRoads = false
    };

    /// <summary>
    /// Gets the effective maximum degree of parallelism.
    /// </summary>
    public int EffectiveParallelism => MaxDegreeOfParallelism <= 0
        ? Environment.ProcessorCount
        : MaxDegreeOfParallelism;

    /// <summary>
    /// Gets the ParallelOptions configured based on these settings.
    /// </summary>
    public ParallelOptions ToParallelOptions(CancellationToken cancellationToken = default)
    {
        return new ParallelOptions
        {
            MaxDegreeOfParallelism = EffectiveParallelism,
            CancellationToken = cancellationToken
        };
    }
}
