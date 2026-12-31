using System.Text.Json;

namespace Werk.Primitives.Serialization.Json;

/// <summary>
/// Defines a reflection-free, AOT-compatible contract for deserializing a type from a <see cref="JsonElement"/>.
/// </summary>
/// <typeparam name="TSelf">The implementing type.</typeparam>
public partial interface IJsonDeserializable<TSelf>
    where TSelf : IJsonDeserializable<TSelf>
{
    /// <summary>
    /// Deserializes an instance of <typeparamref name="TSelf"/> from the supplied JSON element.
    /// </summary>
    /// <param name="json">The root JSON element to deserialize.</param>
    /// <returns>The deserialized <typeparamref name="TSelf"/> instance.</returns>
    static abstract TSelf FromJson(JsonElement json);
}
