using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Werk.Primitives.Collections;

/// <summary>
/// Provides a default-safe immutable array wrapper whose <see langword="default"/> value behaves as an empty array instead of throwing.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
[CollectionBuilder(typeof(SafeArray), nameof(SafeArray.Create))]
public readonly partial struct SafeArray<T> : IReadOnlyList<T>, IEquatable<SafeArray<T>>
{
    /// <summary>
    /// Represents an empty <see cref="SafeArray{T}"/> instance.
    /// </summary>
    public static readonly SafeArray<T> Empty;

    /// <inheritdoc />
    public int Count => Items.Length;

    /// <summary>
    /// Gets a value indicating whether this array contains no elements.
    /// </summary>
    public bool IsEmpty => Items.IsEmpty;

    /// <inheritdoc />
    public T this[int index] => Items[index];

    private ImmutableArray<T> Items
    {
        get => field.IsDefault ? [] : field;
        init => field = value.IsDefault ? [] : value;
    }

    /// <summary>
    /// Compares two <see cref="SafeArray{T}"/> instances for element-wise equality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if both arrays contain equal elements in the same order; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(SafeArray<T> left, SafeArray<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Compares two <see cref="SafeArray{T}"/> instances for element-wise inequality.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> if the arrays differ in length or any element; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(SafeArray<T> left, SafeArray<T> right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Wraps an <see cref="ImmutableArray{T}"/> in a <see cref="SafeArray{T}"/>, normalizing <see langword="default"/> to empty.
    /// </summary>
    /// <param name="array">The immutable array to wrap.</param>
    /// <returns>A <see cref="SafeArray{T}"/> wrapping <paramref name="array"/>, or <see cref="Empty"/> when <paramref name="array"/> is uninitialized.</returns>
    public static implicit operator SafeArray<T>(ImmutableArray<T> array)
    {
        return new() { Items = array };
    }

    /// <summary>
    /// Unwraps a <see cref="SafeArray{T}"/> to its underlying initialized <see cref="ImmutableArray{T}"/>.
    /// </summary>
    /// <param name="array">The safe array to unwrap.</param>
    /// <returns>An initialized <see cref="ImmutableArray{T}"/> containing the same elements.</returns>
    public static implicit operator ImmutableArray<T>(SafeArray<T> array)
    {
        return array.Items;
    }

    /// <summary>
    /// Creates a <see cref="ReadOnlyMemory{T}"/> view over the array elements.
    /// </summary>
    /// <returns>A read-only memory slice covering all elements.</returns>
    public ReadOnlyMemory<T> AsMemory()
    {
        return Items.AsMemory();
    }

    /// <summary>
    /// Creates a <see cref="ReadOnlySpan{T}"/> view over the array elements.
    /// </summary>
    /// <returns>A read-only span covering all elements.</returns>
    public ReadOnlySpan<T> AsSpan()
    {
        return Items.AsSpan();
    }

    /// <summary>
    /// Returns a read-only reference to the element at <paramref name="index"/>.
    /// </summary>
    /// <param name="index">The zero-based element index.</param>
    /// <returns>A read-only reference to the element at <paramref name="index"/>.</returns>
    /// <exception cref="IndexOutOfRangeException"><paramref name="index"/> is outside the bounds of the array.</exception>
    public ref readonly T ItemRef(int index)
    {
        return ref Items.ItemRef(index);
    }

    /// <summary>
    /// Determines whether the array contains <paramref name="item"/> using the specified or default equality comparer.
    /// </summary>
    /// <param name="item">The element to search for.</param>
    /// <param name="equalityComparer">An optional equality comparer; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> is found; otherwise, <see langword="false"/>.</returns>
    public bool Contains(T item, IEqualityComparer<T>? equalityComparer = null)
    {
        return Items.Contains(item, equalityComparer);
    }

    /// <summary>
    /// Returns the zero-based index of the first occurrence of <paramref name="item"/>, or <c>-1</c> if not found.
    /// </summary>
    /// <param name="item">The element to locate.</param>
    /// <param name="equalityComparer">An optional equality comparer; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <returns>The zero-based index of the first match, or <c>-1</c>.</returns>
    public int IndexOf(T item, IEqualityComparer<T>? equalityComparer = null)
    {
        return Items.IndexOf(item, equalityComparer);
    }

    /// <summary>
    /// Returns the zero-based index of the last occurrence of <paramref name="item"/>, or <c>-1</c> if not found.
    /// </summary>
    /// <param name="item">The element to locate.</param>
    /// <param name="equalityComparer">An optional equality comparer; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    /// <returns>The zero-based index of the last match, or <c>-1</c>.</returns>
    public int LastIndexOf(T item, IEqualityComparer<T>? equalityComparer = null)
    {
        ImmutableArray<T> items = Items;
        return items.IsEmpty
            ? -1
            : items.LastIndexOf(item, items.Length - 1, items.Length, equalityComparer);
    }

    /// <summary>
    /// Copies the elements of this array into <paramref name="destination"/>.
    /// </summary>
    /// <param name="destination">The target span, which must be at least <see cref="Count"/> elements long.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is shorter than <see cref="Count"/>.</exception>
    public void CopyTo(Span<T> destination)
    {
        Items.CopyTo(destination);
    }

    /// <summary>
    /// Returns a <see cref="SafeArray{T}"/> containing the specified slice, returning <see langword="this"/> when the slice spans the entire array.
    /// </summary>
    /// <param name="start">The zero-based starting element index.</param>
    /// <param name="length">The number of elements to include.</param>
    /// <returns>A <see cref="SafeArray{T}"/> representing the requested slice.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="start"/> or <paramref name="length"/> falls outside the bounds of the array.</exception>
    public SafeArray<T> Slice(int start, int length)
    {
        ImmutableArray<T> items = Items;
        return start == 0 && length == items.Length
            ? this
            : ImmutableArray.Create(items.AsSpan().Slice(start, length));
    }

    /// <summary>
    /// Determines element-wise equality between this array and <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The array to compare with.</param>
    /// <returns><see langword="true"/> if both arrays contain equal elements in order; otherwise, <see langword="false"/>.</returns>
    public bool Equals(SafeArray<T> other)
    {
        ImmutableArray<T> self = Items;
        ImmutableArray<T> target = other.Items;
        return self == target || self.AsSpan().SequenceEqual(target.AsSpan());
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is SafeArray<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = new();
        foreach (T item in Items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"SafeArray<{typeof(T).Name}>[{Count}]";
    }

    /// <summary>
    /// Returns an allocation-free struct enumerator over the elements of this array.
    /// </summary>
    /// <returns>An <see cref="ImmutableArray{T}.Enumerator"/> iterating in index order.</returns>
    public ImmutableArray<T>.Enumerator GetEnumerator()
    {
        return Items.GetEnumerator();
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return ((IEnumerable<T>)Items).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)Items).GetEnumerator();
    }
}

/// <summary>
/// Provides factory methods for constructing <see cref="SafeArray{T}"/> instances, primarily for C# collection expressions.
/// </summary>
public static partial class SafeArray
{
    /// <summary>
    /// Creates a <see cref="SafeArray{T}"/> containing a copy of <paramref name="items"/>.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="items">The elements to copy into the new array.</param>
    /// <returns>A new <see cref="SafeArray{T}"/> containing <paramref name="items"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static SafeArray<T> Create<T>(ReadOnlySpan<T> items)
    {
        return ImmutableArray.Create(items);
    }
}
