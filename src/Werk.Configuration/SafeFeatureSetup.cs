using Microsoft.Extensions.Configuration;

namespace Werk.Configuration;

/// <summary>
/// Provides a base class for configuring a named <see cref="Feature"/> toggle without a configuration payload.
/// </summary>
/// <param name="configuration">The application configuration root.</param>
/// <param name="defaultIsEnabled">The fallback enabled state when <see cref="IsEnabledOption"/> is missing or invalid.</param>
public abstract partial class SafeFeatureSetup(
    IConfiguration configuration,
    bool defaultIsEnabled = false
) : SafeOptionsSetup<Feature>(configuration)
{
    /// <summary>
    /// Gets the feature name, used as both the named options key and the leaf configuration section name.
    /// </summary>
    public abstract override string Name { get; }

    /// <summary>
    /// Gets the parent configuration section holding feature entries (defaults to <c>"Features"</c>).
    /// </summary>
    public virtual string RootSectionName => "Features";

    /// <summary>
    /// Gets the configuration section path formatted as <c>"{RootSectionName}:{Name}"</c>, or <see cref="Name"/> when <see cref="RootSectionName"/> is empty.
    /// </summary>
    public override string SectionName =>
        string.IsNullOrEmpty(RootSectionName) ? Name : $"{RootSectionName}:{Name}";

    /// <summary>
    /// Gets the option descriptor for the feature's enabled flag relative to <see cref="SafeOptionsSetup{TOptions}.Section"/>.
    /// </summary>
    protected virtual ConfigOption<bool> IsEnabledOption { get; } =
        new(key: "IsEnabled", defaultValue: defaultIsEnabled);

    /// <summary>
    /// Creates a <see cref="Feature"/> instance by reading <see cref="IsEnabledOption"/> from <see cref="SafeOptionsSetup{TOptions}.Section"/>.
    /// </summary>
    /// <returns>A <see cref="Feature"/> populated with the safely read enabled flag.</returns>
    public override Feature Create()
    {
        return new() { IsEnabled = Section.GetSafe(IsEnabledOption) };
    }
}

/// <summary>
/// Provides a base class for configuring a named <see cref="Feature{TConfig}"/> toggle paired with a strongly typed configuration payload.
/// </summary>
/// <typeparam name="TConfig">The feature configuration payload type.</typeparam>
/// <param name="configuration">The application configuration root.</param>
/// <param name="defaultIsEnabled">The fallback enabled state when <see cref="IsEnabledOption"/> is missing or invalid.</param>
public abstract partial class SafeFeatureSetup<TConfig>(
    IConfiguration configuration,
    bool defaultIsEnabled = false
) : SafeOptionsSetup<Feature<TConfig>>(configuration)
    where TConfig : class
{
    /// <summary>
    /// Gets the feature name, used as both the named options key and the leaf configuration section name.
    /// </summary>
    public abstract override string Name { get; }

    /// <summary>
    /// Gets the parent configuration section holding feature entries (defaults to <c>"Features"</c>).
    /// </summary>
    public virtual string RootSectionName => "Features";

    /// <summary>
    /// Gets the configuration section path formatted as <c>"{RootSectionName}:{Name}"</c>, or <see cref="Name"/> when <see cref="RootSectionName"/> is empty.
    /// </summary>
    public override string SectionName =>
        string.IsNullOrEmpty(RootSectionName) ? Name : $"{RootSectionName}:{Name}";

    /// <summary>
    /// Gets the subsection name under <see cref="SafeOptionsSetup{TOptions}.Section"/> containing <typeparamref name="TConfig"/> settings (defaults to <c>"Configuration"</c>).
    /// </summary>
    public virtual string ConfigurationSectionName => "Configuration";

    /// <summary>
    /// Gets the configuration subsection selected by <see cref="ConfigurationSectionName"/>, or <see cref="SafeOptionsSetup{TOptions}.Section"/> when empty.
    /// </summary>
    protected IConfiguration ConfigurationSection =>
        string.IsNullOrEmpty(ConfigurationSectionName)
            ? Section
            : Section.GetSection(ConfigurationSectionName);

    /// <summary>
    /// Gets the option descriptor for the feature's enabled flag relative to <see cref="SafeOptionsSetup{TOptions}.Section"/>.
    /// </summary>
    protected virtual ConfigOption<bool> IsEnabledOption { get; } =
        new(key: "IsEnabled", defaultValue: defaultIsEnabled);

    /// <summary>
    /// Creates a <see cref="Feature{TConfig}"/> instance by reading <see cref="IsEnabledOption"/> from <see cref="SafeOptionsSetup{TOptions}.Section"/> and invoking <see cref="CreateConfiguration"/>.
    /// </summary>
    /// <returns>A <see cref="Feature{TConfig}"/> populated with the enabled flag and configuration payload.</returns>
    public override Feature<TConfig> Create()
    {
        return new()
        {
            IsEnabled = Section.GetSafe(IsEnabledOption),
            Configuration = CreateConfiguration(),
        };
    }

    /// <summary>
    /// Creates the <typeparamref name="TConfig"/> payload from <see cref="ConfigurationSection"/>.
    /// </summary>
    /// <returns>The constructed <typeparamref name="TConfig"/> payload.</returns>
    protected abstract TConfig CreateConfiguration();
}
