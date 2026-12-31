using System.Collections.Generic;
using System.Collections.Immutable;

namespace Werk.Primitives.Collections;

/// <summary>
/// Provides conversion extensions for creating <see cref="SafeArray{T}"/> instances.
/// </summary>
public static partial class SafeArrayExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        /// <summary>
        /// Converts the sequence to a <see cref="SafeArray{T}"/>, returning the existing instance unchanged if it is already a <see cref="SafeArray{T}"/>.
        /// </summary>
        /// <returns>A <see cref="SafeArray{T}"/> containing the elements of the sequence.</returns>
        public SafeArray<T> ToSafeArray()
        {
            return source is SafeArray<T> safeArray ? safeArray : source.ToImmutableArray();
        }
    }
}
