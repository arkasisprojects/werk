using System.Xml.Linq;

namespace Werk.Primitives.Serialization.Xml;

/// <summary>
/// Defines a reflection-free, AOT-compatible contract for deserializing a type from an <see cref="XElement"/>.
/// </summary>
/// <typeparam name="TSelf">The implementing type.</typeparam>
public partial interface IXmlDeserializable<TSelf>
    where TSelf : IXmlDeserializable<TSelf>
{
    /// <summary>
    /// Deserializes an instance of <typeparamref name="TSelf"/> from the supplied XML element.
    /// </summary>
    /// <param name="xml">The root XML element to deserialize.</param>
    /// <returns>The deserialized <typeparamref name="TSelf"/> instance.</returns>
    static abstract TSelf FromXml(XElement xml);
}
