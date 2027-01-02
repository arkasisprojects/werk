using System.Runtime.InteropServices;

namespace Werk.Primitives.Collections;

/// <summary>
/// Provides zero-copy reinterpretation helpers between arrays and <see cref="SafeArray{T}"/> instances.
/// </summary>
public static partial class SafeArrayMarshal
{
    /// <summary>
    /// Wraps <paramref name="array"/> as a <see cref="SafeArray{T}"/> without copying, returning <see cref="SafeArray{T}.Empty"/> when <paramref name="array"/> is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="array">The array to reinterpret as immutable, or <see langword="null"/>.</param>
    /// <returns>A <see cref="SafeArray{T}"/> sharing the same backing array, or <see cref="SafeArray{T}.Empty"/>.</returns>
    /// <remarks>
    /// Callers must not mutate <paramref name="array"/> after wrapping it.
    /// </remarks>
    public static SafeArray<T> AsSafeArray<T>(T[]? array)
    {
        return array is null ? default : ImmutableCollectionsMarshal.AsImmutableArray(array);
    }

    /// <summary>
    /// Returns the backing array of <paramref name="array"/> without copying, or an empty array when <paramref name="array"/> is empty.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="array">The safe array whose backing array should be exposed.</param>
    /// <returns>The underlying array instance, or an empty array when <paramref name="array"/> is empty.</returns>
    /// <remarks>
    /// Callers must not mutate the returned array.
    /// </remarks>
    public static T[] AsArray<T>(SafeArray<T> array)
    {
        return ImmutableCollectionsMarshal.AsArray<T>(array) ?? [];
    }
}
