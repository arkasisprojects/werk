using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Werk.Primitives.Collections;

namespace Werk.Primitives.IO;

/// <summary>
/// Represents a validated, normalized, cross-platform relative path.
/// </summary>
/// <remarks>
/// Paths use forward slashes (<c>'/'</c>), lowercase canonical Unicode NFC text, no dot segments, no trailing dots or spaces, at most 255 characters and UTF-8 bytes per segment, and no Windows-reserved device names.
/// </remarks>
public readonly partial record struct RelativePath : ISpanParsable<RelativePath>
{
    /// <summary>
    /// Represents the empty relative path.
    /// </summary>
    public static readonly RelativePath Empty;

    private static readonly SearchValues<char> _invalidChars = SearchValues.Create(
        "\u0000\u0001\u0002\u0003\u0004\u0005\u0006\u0007\u0008\u0009\u000A\u000B\u000C\u000D\u000E\u000F"
            + "\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001A\u001B\u001C\u001D\u001E\u001F"
            + "\u007F<>:\"|?*"
    );
    private static readonly SearchValues<char> _separators = SearchValues.Create("/\\");

    /// <summary>
    /// Initializes a new <see cref="RelativePath"/> from individual non-empty path segments containing no directory separators.
    /// </summary>
    /// <param name="segments">Ordered raw path segments containing no directory separators.</param>
    /// <exception cref="ArgumentException">Any segment is empty, contains separators, is <c>"."</c>/<c>".."</c>, exceeds 255 characters or UTF-8 bytes, ends with a dot or space, uses invalid characters, or matches a Windows reserved name.</exception>
    public RelativePath(params ReadOnlySpan<string> segments)
    {
        if (segments.IsEmpty)
        {
            return;
        }

        if (segments.Length == 1)
        {
            Value = NormalizeSegmentOrThrow(segments[0], nameof(segments));
            return;
        }

        StringBuilder builder = new();
        for (int i = 0; i < segments.Length; i++)
        {
            if (i > 0)
            {
                _ = builder.Append('/');
            }

            _ = builder.Append(NormalizeSegmentOrThrow(segments[i], nameof(segments)));
        }

        Value = builder.ToString();
    }

    /// <summary>
    /// Gets the normalized path text, or <see cref="string.Empty"/> when empty.
    /// </summary>
    public string Value
    {
        get => field ?? string.Empty;
        private init;
    }

    /// <summary>
    /// Gets a value indicating whether this path is empty.
    /// </summary>
    public bool IsEmpty => Value.Length == 0;

    /// <summary>
    /// Gets the parent directory path, <see cref="Empty"/> for a single-segment path, or <see langword="null"/> when empty.
    /// </summary>
    public RelativePath? Parent
    {
        get
        {
            if (IsEmpty)
            {
                return null;
            }

            int lastSlash = Value.LastIndexOf('/');
            return lastSlash < 0 ? Empty : new() { Value = Value[..lastSlash] };
        }
    }

    /// <summary>
    /// Gets the final path segment (file or directory name), or <see cref="string.Empty"/> when empty.
    /// </summary>
    public string Name
    {
        get
        {
            int lastSlash = Value.LastIndexOf('/');
            return lastSlash < 0 ? Value : Value[(lastSlash + 1)..];
        }
    }

    /// <summary>
    /// Gets <see cref="Name"/> without its trailing extension (leading dots are preserved as part of the name).
    /// </summary>
    public string NameWithoutExtension
    {
        get
        {
            string name = Name;
            int lastDot = name.LastIndexOf('.');
            return lastDot > 0 ? name[..lastDot] : name;
        }
    }

    /// <summary>
    /// Gets the trailing extension including its leading dot, or <see cref="string.Empty"/> when none is present.
    /// </summary>
    public string Extension
    {
        get
        {
            string name = Name;
            int lastDot = name.LastIndexOf('.');
            return lastDot > 0 ? name[lastDot..] : string.Empty;
        }
    }

    /// <summary>
    /// Combines two relative paths with <c>'/'</c>, returning the other operand if either path is empty.
    /// </summary>
    /// <param name="left">The prefix relative path.</param>
    /// <param name="right">The suffix relative path.</param>
    /// <returns>The combined normalized <see cref="RelativePath"/>.</returns>
    public static RelativePath operator /(RelativePath left, RelativePath right)
    {
        return left.IsEmpty ? right
            : right.IsEmpty ? left
            : new() { Value = $"{left.Value}/{right.Value}" };
    }

    /// <summary>
    /// Appends a single validated and normalized segment to <paramref name="left"/>.
    /// </summary>
    /// <param name="left">The base relative path.</param>
    /// <param name="segment">The single path segment to normalize and append.</param>
    /// <returns>The combined normalized <see cref="RelativePath"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="segment"/> is invalid or contains directory separators.</exception>
    public static RelativePath operator /(RelativePath left, string segment)
    {
        return left.IsEmpty
            ? new() { Value = NormalizeSegmentOrThrow(segment, nameof(segment)) }
            : new() { Value = $"{left.Value}/{NormalizeSegmentOrThrow(segment, nameof(segment))}" };
    }

    /// <summary>
    /// Parses and normalizes a relative path string, collapsing duplicate separators and rejecting rooted or invalid paths.
    /// </summary>
    /// <param name="value">The relative path string to parse.</param>
    /// <returns>The parsed and normalized <see cref="RelativePath"/>.</returns>
    /// <remarks>
    /// Empty input parses to <see cref="Empty"/>, unlike <see cref="RelativePath(ReadOnlySpan{string})"/>, which rejects empty segments.
    /// </remarks>
    /// <exception cref="FormatException"><paramref name="value"/> is rooted or violates path validation rules.</exception>
    public static RelativePath Parse(string value)
    {
        return Parse(value.AsSpan());
    }

    /// <summary>
    /// Parses and normalizes a relative path span, collapsing duplicate separators and rejecting rooted or invalid paths.
    /// </summary>
    /// <param name="value">The relative path character span to parse.</param>
    /// <returns>The parsed and normalized <see cref="RelativePath"/>.</returns>
    /// <remarks>
    /// Empty input parses to <see cref="Empty"/>, unlike <see cref="RelativePath(ReadOnlySpan{string})"/>, which rejects empty segments.
    /// </remarks>
    /// <exception cref="FormatException"><paramref name="value"/> is rooted or violates path validation rules.</exception>
    public static RelativePath Parse(ReadOnlySpan<char> value)
    {
        return TryParseCore(value, out RelativePath result, out string? errorMessage)
            ? result
            : throw new FormatException(errorMessage);
    }

    /// <summary>
    /// Attempts to parse and normalize a relative path string without throwing.
    /// </summary>
    /// <param name="value">The candidate relative path string, or <see langword="null"/>.</param>
    /// <param name="result">When this method returns <see langword="true"/>, contains the normalized path; otherwise, <see cref="Empty"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> was valid and parsed; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Empty input parses to <see cref="Empty"/>, unlike <see cref="RelativePath(ReadOnlySpan{string})"/>, which rejects empty segments.
    /// </remarks>
    public static bool TryParse([NotNullWhen(true)] string? value, out RelativePath result)
    {
        if (value is null)
        {
            result = Empty;
            return false;
        }

        return TryParse(value.AsSpan(), out result);
    }

    /// <summary>
    /// Attempts to parse and normalize a relative path span without throwing.
    /// </summary>
    /// <param name="value">The candidate relative path span.</param>
    /// <param name="result">When this method returns <see langword="true"/>, contains the normalized path; otherwise, <see cref="Empty"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> was valid and parsed; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Empty input parses to <see cref="Empty"/>, unlike <see cref="RelativePath(ReadOnlySpan{string})"/>, which rejects empty segments.
    /// </remarks>
    public static bool TryParse(ReadOnlySpan<char> value, out RelativePath result)
    {
        return TryParseCore(value, out result, out _);
    }

    /// <summary>
    /// Returns the individual normalized path segments, or <see cref="SafeArray{T}.Empty"/> when empty.
    /// </summary>
    /// <returns>A <see cref="SafeArray{T}"/> containing each segment in order.</returns>
    public SafeArray<string> GetSegments()
    {
        return IsEmpty ? [] : SafeArrayMarshal.AsSafeArray(Value.Split('/'));
    }

    /// <summary>
    /// Determines whether this path starts with <paramref name="prefix"/> on a segment boundary.
    /// </summary>
    /// <param name="prefix">The candidate prefix path (an empty prefix always matches).</param>
    /// <returns><see langword="true"/> if this path equals <paramref name="prefix"/> or starts with it followed by <c>'/'</c>; otherwise, <see langword="false"/>.</returns>
    public bool StartsWith(RelativePath prefix)
    {
        return prefix.IsEmpty
            || Value.StartsWith(prefix.Value, StringComparison.Ordinal)
                && (Value.Length == prefix.Value.Length || Value[prefix.Value.Length] == '/');
    }

    /// <inheritdoc />
    public bool Equals(RelativePath other)
    {
        return string.Equals(Value, other.Value, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return string.GetHashCode(Value, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value;
    }

    private static bool TryParseCore(
        ReadOnlySpan<char> input,
        out RelativePath result,
        [NotNullWhen(false)] out string? errorMessage
    )
    {
        result = Empty;

        if (input.IsEmpty)
        {
            errorMessage = null;
            return true;
        }

        if (input[0] is '/' or '\\')
        {
            errorMessage = "Path must be relative, but started with a directory separator.";
            return false;
        }

        if (!TryValidateCharacters(input, out errorMessage))
        {
            return false;
        }

        string normalized = NormalizeText(input);
        ReadOnlySpan<char> normalizedSpan = normalized.AsSpan();
        bool needsRejoin = normalizedSpan.Contains('\\');

        foreach (Range range in normalizedSpan.SplitAny(_separators))
        {
            ReadOnlySpan<char> segment = normalizedSpan[range];
            if (segment.IsEmpty)
            {
                needsRejoin = true;
                continue;
            }

            if (segment is "." or "..")
            {
                errorMessage = "Relative path must not contain '.' or '..' segments.";
                return false;
            }

            if (!TryValidateSegment(segment, out errorMessage))
            {
                return false;
            }
        }

        result = new() { Value = needsRejoin ? JoinSegments(normalizedSpan) : normalized };

        errorMessage = null;
        return true;
    }

    private static string JoinSegments(ReadOnlySpan<char> input)
    {
        StringBuilder builder = new(input.Length);
        foreach (Range range in input.SplitAny(_separators))
        {
            ReadOnlySpan<char> segment = input[range];
            if (segment.IsEmpty)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                _ = builder.Append('/');
            }

            _ = builder.Append(segment);
        }

        return builder.ToString();
    }

    private static string NormalizeSegmentOrThrow(string raw, string paramName)
    {
        if (raw.Length == 0)
        {
            throw new ArgumentException("Path segment must not be empty.", paramName);
        }

        ReadOnlySpan<char> span = raw.AsSpan();
        if (span.IndexOfAny(_separators) >= 0)
        {
            throw new ArgumentException(
                "Path segment must not contain directory separators. Use RelativePath.Parse for multi-segment paths.",
                paramName
            );
        }

        if (raw is "." or "..")
        {
            throw new ArgumentException("Path segment must not be '.' or '..'.", paramName);
        }

        if (!TryValidateCharacters(span, out string? errorMessage))
        {
            throw new ArgumentException(errorMessage, paramName);
        }

        string normalized = NormalizeText(span);
        return TryValidateSegment(normalized.AsSpan(), out errorMessage)
            ? normalized
            : throw new ArgumentException(errorMessage, paramName);
    }

    private static string NormalizeText(ReadOnlySpan<char> input)
    {
        string text = input.ToString();
        if (Ascii.IsValid(input))
        {
            return text.ToLowerInvariant();
        }

        string nfc = text.IsNormalized(NormalizationForm.FormC)
            ? text
            : text.Normalize(NormalizationForm.FormC);
        string canonical = nfc.ToUpperInvariant().ToLowerInvariant();
        return canonical.IsNormalized(NormalizationForm.FormC)
            ? canonical
            : canonical.Normalize(NormalizationForm.FormC);
    }

    private static bool TryValidateCharacters(
        ReadOnlySpan<char> path,
        [NotNullWhen(false)] out string? errorMessage
    )
    {
        if (path.IndexOfAny(_invalidChars) >= 0)
        {
            errorMessage = "Path contains invalid characters for cross-platform compatibility.";
            return false;
        }

        if (!Ascii.IsValid(path))
        {
            return TryValidateUnicode(path, out errorMessage);
        }

        errorMessage = null;
        return true;
    }

    private static bool TryValidateUnicode(
        ReadOnlySpan<char> path,
        [NotNullWhen(false)] out string? errorMessage
    )
    {
        while (!path.IsEmpty)
        {
            OperationStatus status = Rune.DecodeFromUtf16(
                path,
                out Rune rune,
                out int charsConsumed
            );
            if (status != OperationStatus.Done)
            {
                errorMessage = "Path contains unpaired UTF-16 surrogate characters.";
                return false;
            }

            if (IsUnicodeNonCharacter(rune))
            {
                errorMessage = "Path contains invalid Unicode code points.";
                return false;
            }

            path = path[charsConsumed..];
        }

        errorMessage = null;
        return true;
    }

    private static bool IsUnicodeNonCharacter(Rune rune)
    {
        return rune.Value is >= 0xFDD0 and <= 0xFDEF || (rune.Value & 0xFFFF) is 0xFFFE or 0xFFFF;
    }

    private static bool TryValidateSegment(
        ReadOnlySpan<char> segment,
        [NotNullWhen(false)] out string? errorMessage
    )
    {
        if (segment.Length > 255 || Encoding.UTF8.GetByteCount(segment) > 255)
        {
            errorMessage = "Path segment exceeds maximum length of 255 characters or UTF-8 bytes.";
            return false;
        }

        if (segment[^1] is '.' or ' ')
        {
            errorMessage = "Path segment must not end with a dot or space (Windows incompatible).";
            return false;
        }

        if (IsWindowsReservedName(segment))
        {
            errorMessage = "Path segment uses a reserved Windows device name.";
            return false;
        }

        errorMessage = null;
        return true;
    }

    private static bool IsWindowsReservedName(ReadOnlySpan<char> segment)
    {
        if (segment.Length < 3 || segment[0] is not ('c' or 'p' or 'a' or 'n' or 'l'))
        {
            return false;
        }

        int dotIndex = segment.IndexOf('.');
        ReadOnlySpan<char> baseName = (dotIndex < 0 ? segment : segment[..dotIndex]).TrimEnd(' ');

        return baseName switch
        {
            "con" or "prn" or "aux" or "nul" or "conin$" or "conout$" => true,
            _ => baseName.Length == 4
                && baseName[..3] is "com" or "lpt"
                && baseName[3] is >= '0' and <= '9' or '\u00B9' or '\u00B2' or '\u00B3',
        };
    }

    static RelativePath IParsable<RelativePath>.Parse(string s, IFormatProvider? provider)
    {
        return Parse(s);
    }

    static bool IParsable<RelativePath>.TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out RelativePath result
    )
    {
        return TryParse(s, out result);
    }

    static RelativePath ISpanParsable<RelativePath>.Parse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider
    )
    {
        return Parse(s);
    }

    static bool ISpanParsable<RelativePath>.TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out RelativePath result
    )
    {
        return TryParse(s, out result);
    }
}
