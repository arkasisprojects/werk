using System.Xml;

namespace Werk.Primitives.Serialization.Xml;

/// <summary>
/// Defines a reflection-free, AOT-compatible contract for serializing a type to an <see cref="XmlWriter"/>.
/// </summary>
public partial interface IXmlSerializable
{
    /// <summary>
    /// Writes this instance as XML to <paramref name="writer"/>.
    /// </summary>
    /// <param name="writer">The XML writer receiving serialized output.</param>
    void ToXml(XmlWriter writer);
}
