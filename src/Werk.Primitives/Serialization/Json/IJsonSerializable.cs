using System.Text.Json;

namespace Werk.Primitives.Serialization.Json;

/// <summary>
/// Defines a reflection-free, AOT-compatible contract for serializing a type to a <see cref="Utf8JsonWriter"/>.
/// </summary>
public partial interface IJsonSerializable
{
    /// <summary>
    /// Writes this instance as JSON to <paramref name="writer"/>.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer receiving serialized output.</param>
    void ToJson(Utf8JsonWriter writer);
}
