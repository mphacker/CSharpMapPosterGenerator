using System.Buffers;
using System.Runtime.CompilerServices;

namespace MapPosterGenerator.Core.Performance;

/// <summary>
/// A high-performance coordinate buffer using Span&lt;T&gt; and Memory&lt;T&gt; for 
/// efficient coordinate transformations with minimal allocations.
/// </summary>
public ref struct CoordinateBuffer
{
    private Span<float> _xCoords;
    private Span<float> _yCoords;
    private int _count;
    private readonly int _capacity;

    /// <summary>
    /// Initializes a new coordinate buffer backed by the provided spans.
    /// </summary>
    /// <param name="xBuffer">Buffer for X coordinates.</param>
    /// <param name="yBuffer">Buffer for Y coordinates.</param>
    public CoordinateBuffer(Span<float> xBuffer, Span<float> yBuffer)
    {
        if (xBuffer.Length != yBuffer.Length)
        {
            throw new ArgumentException("X and Y buffers must have the same length.");
        }

        _xCoords = xBuffer;
        _yCoords = yBuffer;
        _count = 0;
        _capacity = xBuffer.Length;
    }

    /// <summary>
    /// Gets the number of coordinates in the buffer.
    /// </summary>
    public readonly int Count => _count;

    /// <summary>
    /// Gets the capacity of the buffer.
    /// </summary>
    public readonly int Capacity => _capacity;

    /// <summary>
    /// Gets a read-only span of X coordinates.
    /// </summary>
    public readonly ReadOnlySpan<float> XCoordinates => _xCoords[.._count];

    /// <summary>
    /// Gets a read-only span of Y coordinates.
    /// </summary>
    public readonly ReadOnlySpan<float> YCoordinates => _yCoords[.._count];

    /// <summary>
    /// Adds a coordinate pair to the buffer.
    /// </summary>
    /// <param name="x">The X coordinate.</param>
    /// <param name="y">The Y coordinate.</param>
    /// <returns>True if the coordinate was added; false if the buffer is full.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Add(float x, float y)
    {
        if (_count >= _capacity)
        {
            return false;
        }

        _xCoords[_count] = x;
        _yCoords[_count] = y;
        _count++;
        return true;
    }

    /// <summary>
    /// Clears all coordinates from the buffer.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        _count = 0;
    }

    /// <summary>
    /// Gets the coordinate at the specified index.
    /// </summary>
    /// <param name="index">The index of the coordinate.</param>
    /// <returns>A tuple of (x, y) coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly (float x, float y) GetCoordinate(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);

        return (_xCoords[index], _yCoords[index]);
    }
}

/// <summary>
/// A pooled coordinate buffer that rents arrays from ArrayPool for reduced allocations.
/// </summary>
public sealed class PooledCoordinateBuffer : IDisposable
{
    private float[]? _xArray;
    private float[]? _yArray;
    private int _count;
    private readonly int _capacity;
    private bool _disposed;

    /// <summary>
    /// Initializes a new pooled coordinate buffer with the specified capacity.
    /// </summary>
    /// <param name="minimumCapacity">The minimum capacity of the buffer.</param>
    public PooledCoordinateBuffer(int minimumCapacity = 1024)
    {
        _xArray = ArrayPool<float>.Shared.Rent(minimumCapacity);
        _yArray = ArrayPool<float>.Shared.Rent(minimumCapacity);
        _capacity = Math.Min(_xArray.Length, _yArray.Length);
        _count = 0;
    }

    /// <summary>
    /// Gets the number of coordinates in the buffer.
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// Gets the capacity of the buffer.
    /// </summary>
    public int Capacity => _capacity;

    /// <summary>
    /// Gets a read-only span of X coordinates.
    /// </summary>
    public ReadOnlySpan<float> XCoordinates => _xArray.AsSpan(0, _count);

    /// <summary>
    /// Gets a read-only span of Y coordinates.
    /// </summary>
    public ReadOnlySpan<float> YCoordinates => _yArray.AsSpan(0, _count);

    /// <summary>
    /// Gets a span for writing X coordinates.
    /// </summary>
    public Span<float> XSpan => _xArray.AsSpan(0, _capacity);

    /// <summary>
    /// Gets a span for writing Y coordinates.
    /// </summary>
    public Span<float> YSpan => _yArray.AsSpan(0, _capacity);

    /// <summary>
    /// Adds a coordinate pair to the buffer.
    /// </summary>
    /// <param name="x">The X coordinate.</param>
    /// <param name="y">The Y coordinate.</param>
    /// <returns>True if the coordinate was added; false if the buffer is full.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Add(float x, float y)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        
        if (_count >= _capacity)
        {
            return false;
        }

        _xArray![_count] = x;
        _yArray![_count] = y;
        _count++;
        return true;
    }

    /// <summary>
    /// Sets the count of coordinates after batch operations.
    /// </summary>
    /// <param name="count">The new count.</param>
    public void SetCount(int count)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        
        if (count < 0 || count > _capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        _count = count;
    }

    /// <summary>
    /// Clears all coordinates from the buffer.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        _count = 0;
    }

    /// <summary>
    /// Gets the coordinate at the specified index.
    /// </summary>
    /// <param name="index">The index of the coordinate.</param>
    /// <returns>A tuple of (x, y) coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (float x, float y) GetCoordinate(int index)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);

        return (_xArray![index], _yArray![index]);
    }

    /// <summary>
    /// Returns the rented arrays to the pool.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_xArray is not null)
        {
            ArrayPool<float>.Shared.Return(_xArray);
            _xArray = null;
        }

        if (_yArray is not null)
        {
            ArrayPool<float>.Shared.Return(_yArray);
            _yArray = null;
        }

        _disposed = true;
    }
}

/// <summary>
/// Static helper methods for coordinate processing using spans.
/// </summary>
public static class CoordinateSpanHelpers
{
    /// <summary>
    /// Transforms geographic coordinates to canvas coordinates using SIMD-friendly operations.
    /// </summary>
    /// <param name="latitudes">Input latitude span.</param>
    /// <param name="longitudes">Input longitude span.</param>
    /// <param name="canvasX">Output canvas X coordinates.</param>
    /// <param name="canvasY">Output canvas Y coordinates.</param>
    /// <param name="viewportMinX">Viewport minimum X in projected coordinates.</param>
    /// <param name="viewportMaxY">Viewport maximum Y in projected coordinates.</param>
    /// <param name="scaleX">X scale factor (pixels per unit).</param>
    /// <param name="scaleY">Y scale factor (pixels per unit).</param>
    /// <param name="projector">Function to project lat/lon to metric coordinates.</param>
    public static void TransformBatch(
        ReadOnlySpan<double> latitudes,
        ReadOnlySpan<double> longitudes,
        Span<float> canvasX,
        Span<float> canvasY,
        double viewportMinX,
        double viewportMaxY,
        double scaleX,
        double scaleY,
        Func<double, double, (double X, double Y)> projector)
    {
        var count = Math.Min(latitudes.Length, longitudes.Length);
        count = Math.Min(count, Math.Min(canvasX.Length, canvasY.Length));

        for (int i = 0; i < count; i++)
        {
            var (projectedX, projectedY) = projector(latitudes[i], longitudes[i]);
            canvasX[i] = (float)((projectedX - viewportMinX) * scaleX);
            canvasY[i] = (float)((viewportMaxY - projectedY) * scaleY);
        }
    }

    /// <summary>
    /// Copies coordinates from Memory to a span for processing.
    /// </summary>
    /// <param name="source">The source memory.</param>
    /// <param name="destination">The destination span.</param>
    /// <returns>The number of elements copied.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int CopyToSpan(ReadOnlyMemory<float> source, Span<float> destination)
    {
        var count = Math.Min(source.Length, destination.Length);
        source.Span[..count].CopyTo(destination);
        return count;
    }
}
