using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Werk.Primitives.Collections;

namespace Werk.Primitives.Serialization.Xml;

/// <summary>
/// Provides reflection-free, DTD-hardened XML serialization and deserialization entry points for <see cref="IXmlSerializable"/> and <see cref="IXmlDeserializable{TSelf}"/> types.
/// </summary>
public static partial class XmlCodec
{
    private static readonly XmlReaderSettings _readerSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        CloseInput = false,
    };

    private static readonly XmlReaderSettings _asyncReaderSettings = new()
    {
        Async = true,
        DtdProcessing = DtdProcessing.Prohibit,
        CloseInput = false,
    };

    private static readonly XmlWriterSettings _writerSettings = new()
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = false,
        CloseOutput = false,
    };

    private static readonly XmlWriterSettings _indentedWriterSettings = new()
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = true,
        CloseOutput = false,
    };

    /// <summary>
    /// Parses an XML string with DTD processing prohibited and line info enabled, then deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IXmlDeserializable{TSelf}"/>.</typeparam>
    /// <param name="xml">The XML string to parse.</param>
    /// <returns>The deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="XmlException"><paramref name="xml"/> is malformed or contains a disallowed DTD.</exception>
    public static T Deserialize<T>(string xml)
        where T : IXmlDeserializable<T>
    {
        using StringReader stringReader = new(xml);
        using XmlReader reader = XmlReader.Create(stringReader, _readerSettings);
        XElement root = XElement.Load(reader, LoadOptions.SetLineInfo);
        return T.FromXml(root);
    }

    /// <summary>
    /// Parses a UTF-8 XML buffer with DTD processing prohibited and line info enabled, then deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IXmlDeserializable{TSelf}"/>.</typeparam>
    /// <param name="utf8Xml">The UTF-8 encoded XML bytes to parse.</param>
    /// <returns>The deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="XmlException"><paramref name="utf8Xml"/> is malformed or contains a disallowed DTD.</exception>
    public static T Deserialize<T>(ReadOnlyMemory<byte> utf8Xml)
        where T : IXmlDeserializable<T>
    {
        if (
            !MemoryMarshal.TryGetArray(utf8Xml, out ArraySegment<byte> segment)
            || segment.Array is not { } array
        )
        {
            array = utf8Xml.ToArray();
            segment = new(array);
        }

        using MemoryStream stream = new(array, segment.Offset, segment.Count, writable: false);
        using XmlReader reader = XmlReader.Create(stream, _readerSettings);
        XElement root = XElement.Load(reader, LoadOptions.SetLineInfo);
        return T.FromXml(root);
    }

    /// <summary>
    /// Asynchronously parses an XML stream with DTD processing prohibited and line info enabled, then deserializes the root element into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type implementing <see cref="IXmlDeserializable{TSelf}"/>.</typeparam>
    /// <param name="stream">The readable XML input stream (left open after reading).</param>
    /// <param name="cancellationToken">A token to cancel reading or parsing.</param>
    /// <returns>A task producing the deserialized <typeparamref name="T"/> instance.</returns>
    /// <exception cref="XmlException">The stream content is malformed or contains a disallowed DTD.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public static Task<T> DeserializeAsync<T>(
        Stream stream,
        CancellationToken cancellationToken = default
    )
        where T : IXmlDeserializable<T>
    {
        return DeserializeAsync(stream, static xml => T.FromXml(xml), cancellationToken);
    }

    /// <summary>
    /// Serializes <paramref name="value"/> to an XML string with a UTF-8 encoding declaration.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IXmlSerializable"/>.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <param name="indent"><see langword="true"/> to indent the generated XML output.</param>
    /// <returns>The serialized XML string.</returns>
    public static string Serialize<T>(T value, bool indent = false)
        where T : IXmlSerializable
    {
        using MemoryStream buffer = WriteToBuffer(value.ToXml, indent);
        return Encoding.UTF8.GetString(GetWrittenSegment(buffer));
    }

    /// <summary>
    /// Serializes <paramref name="value"/> as UTF-8 XML (without BOM) directly to <paramref name="stream"/> without closing it.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IXmlSerializable"/>.</typeparam>
    /// <param name="stream">The writable output stream (left open).</param>
    /// <param name="value">The value to serialize.</param>
    /// <param name="indent"><see langword="true"/> to indent the generated XML output.</param>
    public static void Serialize<T>(Stream stream, T value, bool indent = false)
        where T : IXmlSerializable
    {
        XmlWriterSettings settings = indent ? _indentedWriterSettings : _writerSettings;
        using XmlWriter writer = XmlWriter.Create(stream, settings);
        value.ToXml(writer);
    }

    /// <summary>
    /// Serializes <paramref name="value"/> to a UTF-8 XML <see cref="SafeArray{T}"/> (without BOM).
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IXmlSerializable"/>.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <param name="indent"><see langword="true"/> to indent the generated XML output.</param>
    /// <returns>A <see cref="SafeArray{T}"/> containing the UTF-8 encoded XML bytes.</returns>
    public static SafeArray<byte> SerializeToUtf8Bytes<T>(T value, bool indent = false)
        where T : IXmlSerializable
    {
        using MemoryStream buffer = WriteToBuffer(value.ToXml, indent);
        return SafeArrayMarshal.AsSafeArray(GetWrittenSegment(buffer).ToArray());
    }

    /// <summary>
    /// Buffers and asynchronously writes <paramref name="value"/> as UTF-8 XML (without BOM) to <paramref name="stream"/>.
    /// </summary>
    /// <typeparam name="T">The source type implementing <see cref="IXmlSerializable"/>.</typeparam>
    /// <param name="stream">The writable output stream.</param>
    /// <param name="value">The value to serialize.</param>
    /// <param name="indent"><see langword="true"/> to indent the generated XML output.</param>
    /// <param name="cancellationToken">A token to cancel writing to <paramref name="stream"/>.</param>
    /// <returns>A task representing the asynchronous serialization operation.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public static Task SerializeAsync<T>(
        Stream stream,
        T value,
        bool indent = false,
        CancellationToken cancellationToken = default
    )
        where T : IXmlSerializable
    {
        return SerializeAsync(stream, value.ToXml, indent, cancellationToken);
    }

    private static async Task<T> DeserializeAsync<T>(
        Stream stream,
        Func<XElement, T> deserialize,
        CancellationToken cancellationToken = default
    )
    {
        using XmlReader reader = XmlReader.Create(stream, _asyncReaderSettings);
        XElement root = await XElement.LoadAsync(
            reader,
            LoadOptions.SetLineInfo,
            cancellationToken
        );
        return deserialize(root);
    }

    private static async Task SerializeAsync(
        Stream stream,
        Action<XmlWriter> serialize,
        bool indent = false,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using MemoryStream buffer = WriteToBuffer(serialize, indent);
        await stream.WriteAsync(GetWrittenSegment(buffer).AsMemory(), cancellationToken);
    }

    private static MemoryStream WriteToBuffer(Action<XmlWriter> serialize, bool indent)
    {
        MemoryStream buffer = new();
        try
        {
            XmlWriterSettings settings = indent ? _indentedWriterSettings : _writerSettings;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                serialize(writer);
            }

            return buffer;
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }

    private static ArraySegment<byte> GetWrittenSegment(MemoryStream buffer)
    {
        return buffer.TryGetBuffer(out ArraySegment<byte> segment)
            ? segment
            : new(buffer.ToArray());
    }
}
