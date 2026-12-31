using System;
using System.Xml;
using System.Xml.Linq;

namespace Werk.Primitives.Serialization.Xml;

/// <summary>
/// Provides concise, strict extraction helpers for reading attributes and enums from <see cref="XElement"/> and <see cref="XAttribute"/>.
/// </summary>
public static partial class XmlSerializationExtensions
{
    extension(XElement @this)
    {
        /// <summary>
        /// Reads an optional XML attribute, returning <see langword="null"/> when absent.
        /// </summary>
        /// <param name="attributeName">The qualified XML attribute name.</param>
        /// <returns>The matching <see cref="XAttribute"/>, or <see langword="null"/> if absent.</returns>
        public XAttribute? O(XName attributeName)
        {
            return @this.Attribute(attributeName);
        }

        /// <summary>
        /// Reads a required XML attribute, throwing <see cref="FormatException"/> with line/position context when absent.
        /// </summary>
        /// <param name="attributeName">The qualified XML attribute name.</param>
        /// <returns>The matching <see cref="XAttribute"/>.</returns>
        /// <exception cref="FormatException">The requested attribute is missing.</exception>
        public XAttribute R(XName attributeName)
        {
            return XmlExtractionHelpers.GetRequiredAttribute(@this, attributeName);
        }

        /// <summary>
        /// Parses a defined enum value from a leaf element's text (case-insensitive), rejecting elements with child elements and comma-separated values for non-<see cref="FlagsAttribute"/> enums.
        /// </summary>
        /// <typeparam name="T">The enum value type.</typeparam>
        /// <returns>The parsed and defined <typeparamref name="T"/> value.</returns>
        /// <exception cref="FormatException">The element has child elements or its value is not a defined <typeparamref name="T"/>.</exception>
        public T GetEnum<T>()
            where T : struct, Enum
        {
            return XmlExtractionHelpers.ReadEnum<T>(@this);
        }
    }

    extension(XAttribute @this)
    {
        /// <summary>
        /// Parses a defined enum value from the attribute value (case-insensitive), rejecting comma-separated values for non-<see cref="FlagsAttribute"/> enums.
        /// </summary>
        /// <typeparam name="T">The enum value type.</typeparam>
        /// <returns>The parsed and defined <typeparamref name="T"/> value.</returns>
        /// <exception cref="FormatException">The attribute value is not a defined <typeparamref name="T"/>.</exception>
        public T GetEnum<T>()
            where T : struct, Enum
        {
            return XmlExtractionHelpers.ReadEnum<T>(@this);
        }
    }
}

file static partial class XmlExtractionHelpers
{
    public static XAttribute GetRequiredAttribute(XElement element, XName attributeName)
    {
        return element.Attribute(attributeName)
            ?? throw new FormatException(
                $"Required XML attribute '{attributeName}' is missing{FormatContext(element)}."
            );
    }

    public static T ReadEnum<T>(XElement element)
        where T : struct, Enum
    {
        return element.HasElements
            ? throw new FormatException(
                $"Expected leaf XML element{FormatContext(element)}, but found child elements."
            )
            : ParseEnum<T>(element.Value, element);
    }

    public static T ReadEnum<T>(XAttribute attribute)
        where T : struct, Enum
    {
        return ParseEnum<T>(attribute.Value, attribute);
    }

    private static T ParseEnum<T>(string raw, XObject node)
        where T : struct, Enum
    {
        bool isFlags = typeof(T).IsDefined(typeof(FlagsAttribute), inherit: false);
        if ((!isFlags && raw.Contains(',')) || !Enum.TryParse(raw, ignoreCase: true, out T result))
        {
            throw new FormatException(
                $"Value '{raw}' is not a valid '{typeof(T).Name}'{FormatContext(node)}."
            );
        }

        bool isDefined = isFlags
            ? result.ToString("G") is [var first, ..] && !char.IsAsciiDigit(first) && first != '-'
            : Enum.IsDefined(result);

        return isDefined
            ? result
            : throw new FormatException(
                $"Value '{raw}' is not a defined '{typeof(T).Name}'{FormatContext(node)}."
            );
    }

    private static string FormatContext(XObject node)
    {
        IXmlLineInfo lineInfo = node;
        string locationSuffix = lineInfo.HasLineInfo()
            ? $" (line {lineInfo.LineNumber}, pos {lineInfo.LinePosition})"
            : string.Empty;

        return node switch
        {
            XElement element => $" on element <{element.Name}>{locationSuffix}",
            XAttribute { Parent: { } parent } attribute =>
                $" on attribute '{attribute.Name}' of element <{parent.Name}>{locationSuffix}",
            XAttribute attribute => $" on attribute '{attribute.Name}'{locationSuffix}",
            _ when node.Parent is { } parent => $" on element <{parent.Name}>{locationSuffix}",
            _ => locationSuffix,
        };
    }
}
