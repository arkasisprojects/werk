using System;

namespace Werk.Configuration;

/// <summary>
/// Describes a typed configuration entry with its key, fallback default value, and value validation rule.
/// </summary>
/// <typeparam name="T">The configuration value type.</typeparam>
public partial record class ConfigOption<T>
{
    /// <summary>
    /// Initializes a new <see cref="ConfigOption{T}"/> with the specified configuration key and default value.
    /// </summary>
    /// <param name="key">The non-empty, non-whitespace configuration key.</param>
    /// <param name="defaultValue">The fallback value returned when the entry is missing, malformed, or invalid.</param>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or whitespace.</exception>
    public ConfigOption(string key, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
        Default = defaultValue;
    }

    /// <summary>
    /// Gets the configuration key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the fallback default value.
    /// </summary>
    public T Default { get; }

    /// <summary>
    /// Determines whether a parsed configuration value satisfies this option's validation rules.
    /// </summary>
    /// <param name="value">The parsed configuration value to validate.</param>
    /// <returns><see langword="true"/> by default unless overridden by a derived option.</returns>
    public virtual bool IsValid(T value)
    {
        return true;
    }
}
