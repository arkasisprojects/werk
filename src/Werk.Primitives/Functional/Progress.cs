using System;
using System.Runtime.CompilerServices;
using Werk.Primitives.Errors;

namespace Werk.Primitives.Functional;

/// <summary>
/// Represents a discriminated union of indeterminate, ratio-based, or step-based progress.
/// </summary>
[Union]
public readonly partial struct Progress : IUnion, IEquatable<Progress>
{
    private const byte IndeterminateTag = 0;
    private const byte RatioTag = 1;
    private const byte StepsTag = 2;

    private readonly byte _tag;
    private readonly Ratio _ratio;
    private readonly Steps _steps;

    /// <summary>
    /// Initializes a new indeterminate <see cref="Progress"/> value.
    /// </summary>
    /// <param name="_">The indeterminate marker value.</param>
    public Progress(Indeterminate _)
    {
        _tag = IndeterminateTag;
    }

    /// <summary>
    /// Initializes a new ratio-based <see cref="Progress"/> value.
    /// </summary>
    /// <param name="value">The ratio progress value.</param>
    public Progress(Ratio value)
    {
        _tag = RatioTag;
        _ratio = value;
    }

    /// <summary>
    /// Initializes a new step-based <see cref="Progress"/> value.
    /// </summary>
    /// <param name="value">The step progress value with a positive <see cref="Steps.Total"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Steps.Total"/> is zero or negative.</exception>
    public Progress(Steps value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.Total);

        _tag = StepsTag;
        _steps = value;
    }

    /// <summary>
    /// Gets a value indicating whether this progress is indeterminate.
    /// </summary>
    public bool IsIndeterminate => _tag == IndeterminateTag;

    /// <summary>
    /// Gets a value indicating whether this progress holds a <see cref="Ratio"/> or <see cref="Steps"/> value.
    /// </summary>
    public bool IsDeterminate => _tag is RatioTag or StepsTag;

    /// <inheritdoc />
    public bool HasValue => _tag <= StepsTag;

    /// <inheritdoc />
    public object? Value =>
        _tag switch
        {
            IndeterminateTag => default(Indeterminate),
            RatioTag => _ratio,
            StepsTag => _steps,
            _ => throw new ImpossibleStateException(),
        };

    /// <summary>
    /// Compares two <see cref="Progress"/> values for equality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if both values represent the same progress variant and payload; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Progress left, Progress right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Compares two <see cref="Progress"/> values for inequality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if the progress values differ; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Progress left, Progress right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Converts an <see cref="Indeterminate"/> marker to <see cref="Progress"/>.
    /// </summary>
    /// <param name="value">The indeterminate marker.</param>
    /// <returns>An indeterminate <see cref="Progress"/> instance.</returns>
    public static implicit operator Progress(Indeterminate value)
    {
        return new(value);
    }

    /// <summary>
    /// Converts a <see cref="Ratio"/> value to <see cref="Progress"/>.
    /// </summary>
    /// <param name="value">The ratio progress value.</param>
    /// <returns>A ratio-based <see cref="Progress"/> instance.</returns>
    public static implicit operator Progress(Ratio value)
    {
        return new(value);
    }

    /// <summary>
    /// Converts a <see cref="Steps"/> value to <see cref="Progress"/>.
    /// </summary>
    /// <param name="value">The step progress value.</param>
    /// <returns>A step-based <see cref="Progress"/> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Steps.Total"/> is zero or negative (for example, <see langword="default"/>).</exception>
    public static implicit operator Progress(Steps value)
    {
        return new(value);
    }

    /// <summary>
    /// Attempts to extract an <see cref="Indeterminate"/> state.
    /// </summary>
    /// <param name="value">Always set to <see langword="default"/>.</param>
    /// <returns><see langword="true"/> if this instance is indeterminate; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Indeterminate value)
    {
        value = default;
        return _tag == IndeterminateTag;
    }

    /// <summary>
    /// Attempts to extract the <see cref="Ratio"/> value.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the ratio value.</param>
    /// <returns><see langword="true"/> if this instance holds a <see cref="Ratio"/>; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Ratio value)
    {
        if (_tag == RatioTag)
        {
            value = _ratio;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Attempts to extract the <see cref="Steps"/> value.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the steps value.</param>
    /// <returns><see langword="true"/> if this instance holds a <see cref="Steps"/> value; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Steps value)
    {
        if (_tag == StepsTag)
        {
            value = _steps;
            return true;
        }

        value = default;
        return false;
    }

    /// <inheritdoc />
    public bool Equals(Progress other)
    {
        return _tag == other._tag
            && _tag switch
            {
                IndeterminateTag => true,
                RatioTag => _ratio.Equals(other._ratio),
                StepsTag => _steps.Equals(other._steps),
                _ => throw new ImpossibleStateException(),
            };
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is Progress other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return _tag switch
        {
            IndeterminateTag => HashCode.Combine(_tag),
            RatioTag => HashCode.Combine(_tag, _ratio),
            StepsTag => HashCode.Combine(_tag, _steps),
            _ => throw new ImpossibleStateException(),
        };
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return _tag switch
        {
            IndeterminateTag => nameof(Indeterminate),
            RatioTag => _ratio.ToString(),
            StepsTag => _steps.ToString(),
            _ => throw new ImpossibleStateException(),
        };
    }
}
