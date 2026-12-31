using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Werk.Primitives.Errors;

namespace Werk.Primitives.Functional;

/// <summary>
/// Represents a discriminated union of loading (<see cref="Progress"/>), data (<typeparamref name="T"/>), or error (<see cref="Exception"/>) states.
/// </summary>
/// <typeparam name="T">The data payload type.</typeparam>
/// <remarks>
/// A <see langword="default"/> instance represents indeterminate loading.
/// </remarks>
[Union]
public readonly partial struct State<T> : IUnion, IEquatable<State<T>>
{
    private const byte ProgressTag = 0;
    private const byte DataTag = 1;
    private const byte ErrorTag = 2;

    private static readonly Exception _uninitializedError = new InvalidOperationException(
        "State is not initialized."
    );

    private readonly byte _tag;
    private readonly Progress _progress;

    [AllowNull]
    private readonly T _data;
    private readonly Exception? _error;

    /// <summary>
    /// Initializes a new loading <see cref="State{T}"/> with the specified <paramref name="progress"/>.
    /// </summary>
    /// <param name="progress">The loading progress value.</param>
    public State(Progress progress)
    {
        _tag = ProgressTag;
        _progress = progress;
    }

    /// <summary>
    /// Initializes a new loaded <see cref="State{T}"/> containing <paramref name="data"/>.
    /// </summary>
    /// <param name="data">The data payload.</param>
    public State(T data)
    {
        _tag = DataTag;
        _data = data;
    }

    /// <summary>
    /// Initializes a new error <see cref="State{T}"/> containing <paramref name="error"/>.
    /// </summary>
    /// <param name="error">The error exception.</param>
    public State(Exception error)
    {
        _tag = ErrorTag;
        _error = error;
    }

    /// <summary>
    /// Gets a value indicating whether this state represents loading progress.
    /// </summary>
    public bool IsLoading => _tag == ProgressTag;

    /// <summary>
    /// Gets a value indicating whether this state holds a data payload.
    /// </summary>
    public bool HasData => _tag == DataTag;

    /// <summary>
    /// Gets a value indicating whether this state represents an error.
    /// </summary>
    public bool HasError => _tag == ErrorTag;

    /// <inheritdoc />
    public bool HasValue => _tag != DataTag || _data is not null;

    /// <inheritdoc />
    public object? Value =>
        _tag switch
        {
            ProgressTag => _progress,
            DataTag => _data,
            ErrorTag => _error ?? _uninitializedError,
            _ => throw new ImpossibleStateException(),
        };

    /// <summary>
    /// Compares two <see cref="State{T}"/> values for equality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if both states hold the same variant and equal payload; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(State<T> left, State<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Compares two <see cref="State{T}"/> values for inequality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if the states differ; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(State<T> left, State<T> right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Wraps a <see cref="Progress"/> value in a loading <see cref="State{T}"/>.
    /// </summary>
    /// <param name="progress">The loading progress value.</param>
    /// <returns>A loading <see cref="State{T}"/> instance.</returns>
    public static implicit operator State<T>(Progress progress)
    {
        return new(progress);
    }

    /// <summary>
    /// Wraps an <see cref="Progress.Indeterminate"/> value in a loading <see cref="State{T}"/>.
    /// </summary>
    /// <param name="progress">The indeterminate progress marker.</param>
    /// <returns>A loading <see cref="State{T}"/> instance.</returns>
    public static implicit operator State<T>(Progress.Indeterminate progress)
    {
        return new(new Progress(progress));
    }

    /// <summary>
    /// Wraps a <see cref="Progress.Ratio"/> value in a loading <see cref="State{T}"/>.
    /// </summary>
    /// <param name="progress">The ratio progress value.</param>
    /// <returns>A loading <see cref="State{T}"/> instance.</returns>
    public static implicit operator State<T>(Progress.Ratio progress)
    {
        return new(new Progress(progress));
    }

    /// <summary>
    /// Wraps a <see cref="Progress.Steps"/> value in a loading <see cref="State{T}"/>.
    /// </summary>
    /// <param name="progress">The step progress value.</param>
    /// <returns>A loading <see cref="State{T}"/> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Progress.Steps.Total"/> is zero or negative (for example, <see langword="default"/>).</exception>
    public static implicit operator State<T>(Progress.Steps progress)
    {
        return new(new Progress(progress));
    }

    /// <summary>
    /// Wraps a data payload in a <see cref="State{T}"/>.
    /// </summary>
    /// <param name="data">The data payload.</param>
    /// <returns>A loaded <see cref="State{T}"/> containing <paramref name="data"/>.</returns>
    public static implicit operator State<T>(T data)
    {
        return new(data);
    }

    /// <summary>
    /// Wraps an exception in an error <see cref="State{T}"/>.
    /// </summary>
    /// <param name="error">The error exception.</param>
    /// <returns>An error <see cref="State{T}"/> containing <paramref name="error"/>.</returns>
    public static implicit operator State<T>(Exception error)
    {
        return new(error);
    }

    /// <summary>
    /// Attempts to extract the loading <see cref="Progress"/> value.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the loading progress.</param>
    /// <returns><see langword="true"/> if this state is loading; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Progress value)
    {
        if (IsLoading)
        {
            value = _progress;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Attempts to extract the non-null data payload.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the non-null data payload.</param>
    /// <returns><see langword="true"/> if this state holds non-null data; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue([MaybeNullWhen(false), NotNullWhen(true)] out T value)
    {
        if (HasData && _data is not null)
        {
            value = _data;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Attempts to extract the error exception.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the error exception.</param>
    /// <returns><see langword="true"/> if this state represents an error; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue([NotNullWhen(true)] out Exception? value)
    {
        if (HasError)
        {
            value = _error ?? _uninitializedError;
            return true;
        }

        value = null;
        return false;
    }

    /// <inheritdoc />
    public bool Equals(State<T> other)
    {
        return _tag == other._tag
            && _tag switch
            {
                ProgressTag => _progress.Equals(other._progress),
                DataTag => EqualityComparer<T>.Default.Equals(_data, other._data),
                ErrorTag => EqualityComparer<Exception>.Default.Equals(
                    _error ?? _uninitializedError,
                    other._error ?? _uninitializedError
                ),
                _ => throw new ImpossibleStateException(),
            };
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is State<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return _tag switch
        {
            ProgressTag => HashCode.Combine(_tag, _progress),
            DataTag => HashCode.Combine(_tag, _data),
            ErrorTag => HashCode.Combine(_tag, _error ?? _uninitializedError),
            _ => throw new ImpossibleStateException(),
        };
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return _tag switch
        {
            ProgressTag => $"Loading({_progress})",
            DataTag => $"Data({_data})",
            ErrorTag => $"Error({_error ?? _uninitializedError})",
            _ => throw new ImpossibleStateException(),
        };
    }
}
