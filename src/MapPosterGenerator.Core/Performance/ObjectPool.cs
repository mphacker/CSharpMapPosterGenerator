using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace MapPosterGenerator.Core.Performance;

/// <summary>
/// A high-performance object pool that reduces GC pressure by reusing objects.
/// Thread-safe implementation using lock-free concurrent collections.
/// </summary>
/// <typeparam name="T">The type of objects to pool. Must be a reference type.</typeparam>
public sealed class ObjectPool<T> where T : class
{
    private readonly ConcurrentBag<T> _pool;
    private readonly Func<T> _factory;
    private readonly Action<T>? _reset;
    private readonly int _maxSize;
    private int _currentCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectPool{T}"/> class.
    /// </summary>
    /// <param name="factory">Factory function to create new instances.</param>
    /// <param name="reset">Optional action to reset an object before returning to pool.</param>
    /// <param name="maxSize">Maximum number of objects to keep in the pool.</param>
    public ObjectPool(Func<T> factory, Action<T>? reset = null, int maxSize = 64)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (maxSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSize), "Max size must be positive.");
        }

        _pool = new ConcurrentBag<T>();
        _factory = factory;
        _reset = reset;
        _maxSize = maxSize;
        _currentCount = 0;
    }

    /// <summary>
    /// Gets the current number of objects in the pool.
    /// </summary>
    public int Count => _pool.Count;

    /// <summary>
    /// Rents an object from the pool, creating a new one if necessary.
    /// </summary>
    /// <returns>An object from the pool or a newly created instance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T Rent()
    {
        if (_pool.TryTake(out var item))
        {
            Interlocked.Decrement(ref _currentCount);
            return item;
        }

        return _factory();
    }

    /// <summary>
    /// Returns an object to the pool for reuse.
    /// </summary>
    /// <param name="item">The object to return.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Return(T item)
    {
        if (item is null)
        {
            return;
        }

        // Reset the object before returning
        _reset?.Invoke(item);

        // Only add to pool if below max size
        if (Interlocked.Increment(ref _currentCount) <= _maxSize)
        {
            _pool.Add(item);
        }
        else
        {
            Interlocked.Decrement(ref _currentCount);
            // Let the object be garbage collected
        }
    }

    /// <summary>
    /// Clears all objects from the pool.
    /// </summary>
    public void Clear()
    {
        while (_pool.TryTake(out _))
        {
            Interlocked.Decrement(ref _currentCount);
        }
    }
}

/// <summary>
/// A pooled object wrapper that automatically returns to the pool when disposed.
/// Use with 'using' statement for automatic cleanup.
/// </summary>
/// <typeparam name="T">The type of the pooled object.</typeparam>
public readonly struct PooledObject<T> : IDisposable where T : class
{
    private readonly ObjectPool<T> _pool;

    /// <summary>
    /// Gets the pooled value.
    /// </summary>
    public T Value { get; }

    internal PooledObject(ObjectPool<T> pool, T value)
    {
        _pool = pool;
        Value = value;
    }

    /// <summary>
    /// Returns the object to the pool.
    /// </summary>
    public void Dispose()
    {
        _pool.Return(Value);
    }
}

/// <summary>
/// Extension methods for <see cref="ObjectPool{T}"/>.
/// </summary>
public static class ObjectPoolExtensions
{
    /// <summary>
    /// Rents an object from the pool wrapped in a disposable that automatically returns it.
    /// </summary>
    /// <typeparam name="T">The type of object to rent.</typeparam>
    /// <param name="pool">The pool to rent from.</param>
    /// <returns>A disposable wrapper containing the pooled object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PooledObject<T> RentDisposable<T>(this ObjectPool<T> pool) where T : class
    {
        return new PooledObject<T>(pool, pool.Rent());
    }
}
