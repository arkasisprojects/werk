using System;

namespace Werk.Configuration;

/// <summary>
/// Describes a comparable configuration entry constrained to the inclusive range between <see cref="Min"/> and <see cref="Max"/>.
/// </summary>
/// <typeparam name="T">The comparable configuration value type.</typeparam>
public sealed partial record class BoundedConfigOption<T> : ConfigOption<T>
    where T : IComparable<T>
{
    /// <summary>
    /// Initializes a new <see cref="BoundedConfigOption{T}"/> and verifies that bounds and default value are finite and ordered.
    /// </summary>
    /// <param name="key">The non-empty, non-whitespace configuration key.</param>
    /// <param name="defaultValue">The fallback value, which must be finite and between <paramref name="min"/> and <paramref name="max"/>, inclusive.</param>
    /// <param name="min">The inclusive lower bound, which must be finite and less than or equal to <paramref name="max"/>.</param>
    /// <param name="max">The inclusive upper bound, which must be finite.</param>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Any floating-point value is non-finite, <paramref name="min"/> exceeds <paramref name="max"/>, or <paramref name="defaultValue"/> lies outside the range between <paramref name="min"/> and <paramref name="max"/>, inclusive.</exception>
    public BoundedConfigOption(string key, T defaultValue, T min, T max)
        : base(key, defaultValue)
    {
        if (IsNonFinite(min))
        {
            throw new ArgumentOutOfRangeException(nameof(min), "Lower bound must be finite.");
        }

        if (IsNonFinite(max))
        {
            throw new ArgumentOutOfRangeException(nameof(max), "Upper bound must be finite.");
        }

        if (IsNonFinite(defaultValue))
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultValue),
                "Default value must be finite."
            );
        }

        if (min.CompareTo(max) > 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(min),
                $"Lower bound '{min}' must be less than or equal to upper bound '{max}'."
            );
        }

        if (defaultValue.CompareTo(min) < 0 || defaultValue.CompareTo(max) > 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultValue),
                $"Default value '{defaultValue}' must be within [{min}, {max}]."
            );
        }

        Min = min;
        Max = max;
    }

    /// <summary>
    /// Gets the inclusive lower bound.
    /// </summary>
    public T Min { get; }

    /// <summary>
    /// Gets the inclusive upper bound.
    /// </summary>
    public T Max { get; }

    /// <summary>
    /// Determines whether <paramref name="value"/> is finite (for floating-point types) and lies between <see cref="Min"/> and <see cref="Max"/>, inclusive.
    /// </summary>
    /// <param name="value">The parsed configuration value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is finite and within the inclusive bounds; otherwise, <see langword="false"/>.</returns>
    public override bool IsValid(T value)
    {
        return !IsNonFinite(value) && value.CompareTo(Min) >= 0 && value.CompareTo(Max) <= 0;
    }

    private static bool IsNonFinite(T value)
    {
        return value switch
        {
            double d => !double.IsFinite(d),
            float f => !float.IsFinite(f),
            Half h => !Half.IsFinite(h),
            _ => false,
        };
    }
}
