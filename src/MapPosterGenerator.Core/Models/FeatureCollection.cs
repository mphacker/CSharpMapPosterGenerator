using System.Diagnostics.CodeAnalysis;

namespace MapPosterGenerator.Core.Models;

/// <summary>
/// Represents a collection of geographic features of a specific type.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "FeatureCollection is the domain-specific name per spec.")]
public sealed class FeatureCollection
{
    private readonly List<Feature> _features;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureCollection"/> class.
    /// </summary>
    /// <param name="featureType">The type of features in this collection.</param>
    /// <param name="center">The center coordinates of the query area.</param>
    /// <param name="radiusMeters">The radius in meters of the query area.</param>
    public FeatureCollection(FeatureType featureType, Coordinates center, double radiusMeters)
        : this(featureType, center, radiusMeters, [])
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureCollection"/> class with initial features.
    /// </summary>
    /// <param name="featureType">The type of features in this collection.</param>
    /// <param name="center">The center coordinates of the query area.</param>
    /// <param name="radiusMeters">The radius in meters of the query area.</param>
    /// <param name="features">The initial collection of features.</param>
    public FeatureCollection(FeatureType featureType, Coordinates center, double radiusMeters, IEnumerable<Feature> features)
    {
        ArgumentNullException.ThrowIfNull(center);
        ArgumentNullException.ThrowIfNull(features);

        if (radiusMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radiusMeters), "Radius must be positive.");
        }

        FeatureType = featureType;
        Center = center;
        RadiusMeters = radiusMeters;
        _features = features.ToList();
    }

    /// <summary>
    /// Gets the type of features in this collection.
    /// </summary>
    public FeatureType FeatureType { get; }

    /// <summary>
    /// Gets the center coordinates of the query area.
    /// </summary>
    public Coordinates Center { get; }

    /// <summary>
    /// Gets the radius in meters of the query area.
    /// </summary>
    public double RadiusMeters { get; }

    /// <summary>
    /// Gets the features in this collection.
    /// </summary>
    public IReadOnlyList<Feature> Features => _features.AsReadOnly();

    /// <summary>
    /// Gets the number of features in this collection.
    /// </summary>
    public int Count => _features.Count;

    /// <summary>
    /// Gets a value indicating whether this collection contains any features.
    /// </summary>
    public bool HasFeatures => _features.Count > 0;

    /// <summary>
    /// Adds a feature to this collection.
    /// </summary>
    /// <param name="feature">The feature to add.</param>
    /// <exception cref="ArgumentException">Thrown when the feature type does not match the collection type.</exception>
    public void Add(Feature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        if (feature.FeatureType != FeatureType)
        {
            throw new ArgumentException(
                $"Feature type '{feature.FeatureType}' does not match collection type '{FeatureType}'.",
                nameof(feature));
        }

        _features.Add(feature);
    }

    /// <summary>
    /// Adds multiple features to this collection.
    /// </summary>
    /// <param name="features">The features to add.</param>
    public void AddRange(IEnumerable<Feature> features)
    {
        ArgumentNullException.ThrowIfNull(features);

        foreach (var feature in features)
        {
            Add(feature);
        }
    }
}
