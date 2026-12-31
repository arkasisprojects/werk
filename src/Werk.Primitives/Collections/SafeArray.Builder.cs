using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Werk.Primitives.Collections;

public readonly partial struct SafeArray<T>
{
    /// <summary>
    /// Provides a mutable builder for constructing a <see cref="SafeArray{T}"/> incrementally.
    /// </summary>
    public sealed partial class Builder : IList<T>, IReadOnlyList<T>
    {
        private readonly ImmutableArray<T>.Builder _builder;

        /// <summary>
        /// Initializes a new empty <see cref="Builder"/>.
        /// </summary>
        public Builder()
        {
            _builder = ImmutableArray.CreateBuilder<T>();
        }

        /// <summary>
        /// Initializes a new <see cref="Builder"/> with the specified initial capacity.
        /// </summary>
        /// <param name="capacity">The initial backing array capacity.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is negative.</exception>
        public Builder(int capacity)
        {
            _builder = ImmutableArray.CreateBuilder<T>(capacity);
        }

        /// <summary>
        /// Gets or sets the internal buffer capacity.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The assigned value is less than <see cref="Count"/>.</exception>
        public int Capacity
        {
            get => _builder.Capacity;
            set => _builder.Capacity = value;
        }

        /// <inheritdoc cref="ICollection{T}.Count" />
        public int Count => _builder.Count;

        /// <inheritdoc cref="IList{T}.this[int]" />
        public T this[int index]
        {
            get => _builder[index];
            set => _builder[index] = value;
        }

        bool ICollection<T>.IsReadOnly => false;

        /// <inheritdoc />
        public void Add(T item)
        {
            _builder.Add(item);
        }

        /// <summary>
        /// Appends all elements from <paramref name="items"/> to the builder.
        /// </summary>
        /// <param name="items">The sequence of elements to append.</param>
        public void AddRange(IEnumerable<T> items)
        {
            _builder.AddRange(items);
        }

        /// <summary>
        /// Appends all elements from <paramref name="items"/> to the builder.
        /// </summary>
        /// <param name="items">The span of elements to append.</param>
        public void AddRange(ReadOnlySpan<T> items)
        {
            _builder.AddRange(items);
        }

        /// <summary>
        /// Appends all elements from <paramref name="items"/> to the builder.
        /// </summary>
        /// <param name="items">The safe array of elements to append.</param>
        public void AddRange(SafeArray<T> items)
        {
            _builder.AddRange(items.Items);
        }

        /// <inheritdoc />
        public void Insert(int index, T item)
        {
            _builder.Insert(index, item);
        }

        /// <inheritdoc />
        public bool Remove(T item)
        {
            return _builder.Remove(item);
        }

        /// <inheritdoc />
        public void RemoveAt(int index)
        {
            _builder.RemoveAt(index);
        }

        /// <inheritdoc />
        public void Clear()
        {
            _builder.Clear();
        }

        /// <inheritdoc />
        public bool Contains(T item)
        {
            return _builder.Contains(item);
        }

        /// <inheritdoc />
        public int IndexOf(T item)
        {
            return _builder.IndexOf(item);
        }

        /// <inheritdoc />
        public void CopyTo(T[] array, int arrayIndex)
        {
            _builder.CopyTo(array, arrayIndex);
        }

        /// <summary>
        /// Reverses the order of elements in the builder in place.
        /// </summary>
        public void Reverse()
        {
            _builder.Reverse();
        }

        /// <summary>
        /// Sorts the elements in the builder using the specified or default comparer.
        /// </summary>
        /// <param name="comparer">An optional comparer; defaults to <see cref="Comparer{T}.Default"/>.</param>
        public void Sort(IComparer<T>? comparer = null)
        {
            _builder.Sort(comparer);
        }

        /// <summary>
        /// Sorts the elements in the builder using the specified <paramref name="comparison"/> delegate.
        /// </summary>
        /// <param name="comparison">The comparison delegate used to order elements.</param>
        public void Sort(Comparison<T> comparison)
        {
            _builder.Sort(comparison);
        }

        /// <summary>
        /// Extracts the accumulated elements into a <see cref="SafeArray{T}"/> and resets this builder to empty.
        /// </summary>
        /// <returns>A <see cref="SafeArray{T}"/> owning the drained elements.</returns>
        /// <remarks>
        /// Avoids copying the backing array when <see cref="Count"/> equals <see cref="Capacity"/>.
        /// </remarks>
        public SafeArray<T> DrainToSafeArray()
        {
            return _builder.DrainToImmutable();
        }

        /// <inheritdoc />
        public IEnumerator<T> GetEnumerator()
        {
            return _builder.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable)_builder).GetEnumerator();
        }
    }
}
