using System;
using System.Collections.Immutable;
using System.Text.Json;

namespace Werk.Primitives.Serialization.Json;

/// <summary>
/// Provides concise, strict extraction helpers for reading properties, strings, enums, and dictionaries from <see cref="JsonElement"/>.
/// </summary>
public static partial class JsonSerializationExtensions
{
    extension(JsonElement @this)
    {
        /// <summary>
        /// Reads an optional JSON property, returning <see langword="null"/> when the container or property is missing or <see cref="JsonValueKind.Null"/>.
        /// </summary>
        /// <param name="propertyName">The exact JSON property name to look up.</param>
        /// <returns>The property <see cref="JsonElement"/> if present and non-null; otherwise, <see langword="null"/>.</returns>
        /// <exception cref="FormatException">The container is present but is not a JSON object.</exception>
        public JsonElement? O(string propertyName)
        {
            return JsonExtractionHelpers.GetOptionalProperty(@this, propertyName);
        }

        /// <summary>
        /// Reads a required JSON property, throwing if the container is not an object or the property is missing, undefined, or <see cref="JsonValueKind.Null"/>.
        /// </summary>
        /// <param name="propertyName">The exact JSON property name to look up.</param>
        /// <returns>The non-null property <see cref="JsonElement"/>.</returns>
        /// <exception cref="FormatException">The container is not a JSON object or the property is missing or <see langword="null"/>.</exception>
        public JsonElement R(string propertyName)
        {
            return JsonExtractionHelpers.GetRequiredProperty(@this, propertyName);
        }

        /// <summary>
        /// Reads a non-null JSON string value, throwing <see cref="FormatException"/> for any other <see cref="JsonValueKind"/>.
        /// </summary>
        /// <returns>The non-null string value.</returns>
        /// <exception cref="FormatException">The element is not a non-null JSON string.</exception>
        public string GetText()
        {
            return JsonExtractionHelpers.ReadText(@this);
        }

        /// <summary>
        /// Parses a defined enum value (case-insensitive string or numeric token), rejecting comma-separated values for non-<see cref="FlagsAttribute"/> enums.
        /// </summary>
        /// <typeparam name="T">The enum value type.</typeparam>
        /// <returns>The parsed and defined <typeparamref name="T"/> value.</returns>
        /// <exception cref="FormatException">The element cannot be parsed into a defined value of <typeparamref name="T"/>.</exception>
        public T GetEnum<T>()
            where T : struct, Enum
        {
            return JsonExtractionHelpers.ReadEnum<T>(@this);
        }

        /// <summary>
        /// Reads a JSON object into an <see cref="ImmutableDictionary{TKey, TValue}"/> of non-null string values.
        /// </summary>
        /// <returns>An immutable dictionary mapping each property name to its non-null string value.</returns>
        /// <exception cref="FormatException">The element is not a JSON object or any value is not a non-null string.</exception>
        public ImmutableDictionary<string, string> GetDictionary()
        {
            return JsonExtractionHelpers.ReadDictionary(@this, JsonExtractionHelpers.ReadText);
        }

        /// <summary>
        /// Reads a JSON object into an <see cref="ImmutableDictionary{TKey, TValue}"/> by projecting each property value with <paramref name="valueSelector"/>.
        /// </summary>
        /// <typeparam name="TValue">The projected dictionary value type.</typeparam>
        /// <param name="valueSelector">The selector converting each property <see cref="JsonElement"/> to <typeparamref name="TValue"/>.</param>
        /// <returns>An immutable dictionary mapping each property name to its projected value.</returns>
        /// <exception cref="FormatException">The element is not a JSON object.</exception>
        public ImmutableDictionary<string, TValue> GetDictionary<TValue>(
            Func<JsonElement, TValue> valueSelector
        )
        {
            return JsonExtractionHelpers.ReadDictionary(@this, valueSelector);
        }
    }
}

file static partial class JsonExtractionHelpers
{
    public static JsonElement? GetOptionalProperty(JsonElement container, string propertyName)
    {
        if (IsMissing(container))
        {
            return null;
        }

        EnsureObject(container, propertyName);

        return
            container.TryGetProperty(propertyName, out JsonElement presentValue)
            && !IsMissing(presentValue)
            ? presentValue
            : null;
    }

    public static JsonElement GetRequiredProperty(JsonElement container, string propertyName)
    {
        if (IsMissing(container))
        {
            throw new FormatException(
                $"Required JSON object is missing to read at property '{propertyName}'."
            );
        }

        EnsureObject(container, propertyName);

        return
            !container.TryGetProperty(propertyName, out JsonElement presentValue)
            || IsMissing(presentValue)
            ? throw new FormatException($"Required JSON property '{propertyName}' is missing.")
            : presentValue;
    }

    public static string ReadText(JsonElement element)
    {
        return element.ValueKind != JsonValueKind.String
            ? throw new FormatException($"Expected JSON string, but got '{element.ValueKind}'.")
            : element.GetString()
                ?? throw new FormatException("Expected JSON string, but got null.");
    }

    public static T ReadEnum<T>(JsonElement element)
        where T : struct, Enum
    {
        string raw = element.ValueKind switch
        {
            JsonValueKind.String => ReadText(element),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind kind => throw new FormatException(
                $"Expected JSON string or number for '{typeof(T).Name}', but got '{kind}'."
            ),
        };

        bool isFlags = typeof(T).IsDefined(typeof(FlagsAttribute), inherit: false);
        if ((!isFlags && raw.Contains(',')) || !Enum.TryParse(raw, ignoreCase: true, out T result))
        {
            throw new FormatException($"Value '{raw}' is not a valid '{typeof(T).Name}'.");
        }

        bool isDefined = isFlags
            ? result.ToString("G") is [var first, ..] && !char.IsAsciiDigit(first) && first != '-'
            : Enum.IsDefined(result);

        return isDefined
            ? result
            : throw new FormatException($"Value '{raw}' is not a defined '{typeof(T).Name}'.");
    }

    public static ImmutableDictionary<string, TValue> ReadDictionary<TValue>(
        JsonElement element,
        Func<JsonElement, TValue> valueSelector
    )
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"Expected JSON object, but got '{element.ValueKind}'.");
        }

        ImmutableDictionary<string, TValue>.Builder builder = ImmutableDictionary.CreateBuilder<
            string,
            TValue
        >();
        foreach (JsonProperty property in element.EnumerateObject())
        {
            builder[property.Name] = valueSelector(property.Value);
        }

        return builder.ToImmutable();
    }

    private static bool IsMissing(JsonElement element)
    {
        return element.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null;
    }

    private static void EnsureObject(JsonElement container, string propertyName)
    {
        if (container.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException(
                $"Expected JSON object to read at property '{propertyName}', but got '{container.ValueKind}'."
            );
        }
    }
}
