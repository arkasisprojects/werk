using System.Diagnostics.CodeAnalysis;

namespace Werk.Configuration;

/// <summary>
/// Parses a raw configuration string into a typed value of <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The target value type.</typeparam>
/// <param name="rawValue">The non-null raw configuration string to parse.</param>
/// <param name="value">When this method returns <see langword="true"/>, contains the parsed value.</param>
/// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
public delegate bool ConfigValueParser<T>(string rawValue, [NotNullWhen(true)] out T? value);
