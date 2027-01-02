using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Werk.Primitives.Functional;

/// <summary>
/// Represents a discriminated union of a success value of type <typeparamref name="T"/> or an <see cref="Exception"/>.
/// </summary>
/// <typeparam name="T">The success value type.</typeparam>
/// <remarks>
/// A <see langword="default"/> instance represents an uninitialized error.
/// </remarks>
[Union]
public readonly partial struct Result<T> : IUnion, IEquatable<Result<T>>
{
    private static readonly Exception _uninitializedError = new InvalidOperationException(
        "Result is not initialized."
    );

    private readonly bool _isSuccess;

    [AllowNull]
    private readonly T _success;
    private readonly Exception? _error;

    /// <summary>
    /// Initializes a new successful <see cref="Result{T}"/> containing <paramref name="success"/>.
    /// </summary>
    /// <param name="success">The success value.</param>
    public Result(T success)
    {
        _isSuccess = true;
        _success = success;
    }

    /// <summary>
    /// Initializes a new failed <see cref="Result{T}"/> containing <paramref name="error"/>.
    /// </summary>
    /// <param name="error">The failure exception.</param>
    public Result(Exception error)
    {
        _error = error;
    }

    /// <inheritdoc />
    public bool HasValue => !_isSuccess || _success is not null;

    /// <inheritdoc />
    public object? Value => _isSuccess ? _success : _error ?? _uninitializedError;

    /// <summary>
    /// Compares two <see cref="Result{T}"/> values for equality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if both results hold the same variant and equal payload; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Result<T> left, Result<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Compares two <see cref="Result{T}"/> values for inequality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if the results differ; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Result<T> left, Result<T> right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Wraps a success value in a <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="success">The success value.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing <paramref name="success"/>.</returns>
    public static implicit operator Result<T>(T success)
    {
        return new(success);
    }

    /// <summary>
    /// Wraps an exception in a failed <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="error">The failure exception.</param>
    /// <returns>A failed <see cref="Result{T}"/> containing <paramref name="error"/>.</returns>
    public static implicit operator Result<T>(Exception error)
    {
        return new(error);
    }

    /// <summary>
    /// Attempts to extract the non-null success value.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the non-null success value.</param>
    /// <returns><see langword="true"/> if this result is successful and holds a non-null value; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue([MaybeNullWhen(false), NotNullWhen(true)] out T value)
    {
        if (_isSuccess && _success is not null)
        {
            value = _success;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Attempts to extract the failure exception (yielding an uninitialized error for <see langword="default"/>).
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the failure exception.</param>
    /// <returns><see langword="true"/> if this result represents a failure; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue([NotNullWhen(true)] out Exception? value)
    {
        if (!_isSuccess)
        {
            value = _error ?? _uninitializedError;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Converts this result to a corresponding data or error <see cref="State{T}"/>.
    /// </summary>
    /// <returns>A data <see cref="State{T}"/> for success, or an error <see cref="State{T}"/> for failure.</returns>
    public State<T> ToState()
    {
        return _isSuccess ? new(_success) : new(_error ?? _uninitializedError);
    }

    /// <inheritdoc />
    public bool Equals(Result<T> other)
    {
        return _isSuccess == other._isSuccess
            && (
                _isSuccess
                    ? EqualityComparer<T>.Default.Equals(_success, other._success)
                    : EqualityComparer<Exception>.Default.Equals(
                        _error ?? _uninitializedError,
                        other._error ?? _uninitializedError
                    )
            );
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is Result<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return _isSuccess
            ? HashCode.Combine(true, _success)
            : HashCode.Combine(false, _error ?? _uninitializedError);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return _isSuccess ? $"Success({_success})" : $"Error({_error ?? _uninitializedError})";
    }
}
