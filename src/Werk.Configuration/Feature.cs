namespace Werk.Configuration;

/// <summary>
/// Represents a feature toggle state without associated configuration payload.
/// </summary>
public partial record class Feature
{
    /// <summary>
    /// Gets a value indicating whether the feature is enabled.
    /// </summary>
    public required bool IsEnabled { get; init; }
}

/// <summary>
/// Represents a feature toggle state paired with its strongly typed configuration payload.
/// </summary>
/// <typeparam name="TConfig">The feature configuration type.</typeparam>
public sealed partial record class Feature<TConfig> : Feature
{
    /// <summary>
    /// Gets the feature configuration payload.
    /// </summary>
    public required TConfig Configuration { get; init; }
}
