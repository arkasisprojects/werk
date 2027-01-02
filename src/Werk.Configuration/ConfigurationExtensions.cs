using System;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace Werk.Configuration;

/// <summary>
/// Provides safe, culture-invariant configuration readers that fall back to <see cref="ConfigOption{T}.Default"/> when entries are missing, malformed, or invalid.
/// </summary>
public static partial class ConfigurationExtensions
{
    extension(IConfiguration @this)
    {
        /// <summary>
        /// Reads a <see cref="bool"/> option, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="bool"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public bool GetSafe(ConfigOption<bool> option)
        {
            string? rawValue = @this[option.Key];
            return bool.TryParse(rawValue, out bool parsed) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads an <see cref="int"/> option using <see cref="NumberStyles.Integer"/> and <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="int"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public int GetSafe(ConfigOption<int> option)
        {
            string? rawValue = @this[option.Key];
            return
                int.TryParse(
                    rawValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int parsed
                ) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="long"/> option using <see cref="NumberStyles.Integer"/> and <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="long"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public long GetSafe(ConfigOption<long> option)
        {
            string? rawValue = @this[option.Key];
            return
                long.TryParse(
                    rawValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out long parsed
                ) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a finite <see cref="float"/> option using <see cref="NumberStyles.Float"/> and <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, non-finite, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed, finite, and validated <see cref="float"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public float GetSafe(ConfigOption<float> option)
        {
            string? rawValue = @this[option.Key];
            return
                float.TryParse(
                    rawValue,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float parsed
                )
                && float.IsFinite(parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a finite <see cref="double"/> option using <see cref="NumberStyles.Float"/> and <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, non-finite, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed, finite, and validated <see cref="double"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public double GetSafe(ConfigOption<double> option)
        {
            string? rawValue = @this[option.Key];
            return
                double.TryParse(
                    rawValue,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double parsed
                )
                && double.IsFinite(parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="decimal"/> option using <see cref="NumberStyles.Float"/> and <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="decimal"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public decimal GetSafe(ConfigOption<decimal> option)
        {
            string? rawValue = @this[option.Key];
            return
                decimal.TryParse(
                    rawValue,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out decimal parsed
                ) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="string"/> option, falling back to <see cref="ConfigOption{T}.Default"/> when missing or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The validated raw string value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public string GetSafe(ConfigOption<string> option)
        {
            string? rawValue = @this[option.Key];
            return rawValue is not null && option.IsValid(rawValue) ? rawValue : option.Default;
        }

        /// <summary>
        /// Reads an absolute <see cref="Uri"/> option, falling back to <see cref="ConfigOption{T}.Default"/> when missing, relative, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated absolute <see cref="Uri"/>, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public Uri GetSafe(ConfigOption<Uri> option)
        {
            string? rawValue = @this[option.Key];
            return
                Uri.TryCreate(rawValue, UriKind.Absolute, out Uri? parsed) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="Guid"/> option, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="Guid"/>, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public Guid GetSafe(ConfigOption<Guid> option)
        {
            string? rawValue = @this[option.Key];
            return Guid.TryParse(rawValue, out Guid parsed) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="DateOnly"/> option using <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="DateOnly"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public DateOnly GetSafe(ConfigOption<DateOnly> option)
        {
            string? rawValue = @this[option.Key];
            return
                DateOnly.TryParse(rawValue, CultureInfo.InvariantCulture, out DateOnly parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="TimeOnly"/> option using <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="TimeOnly"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public TimeOnly GetSafe(ConfigOption<TimeOnly> option)
        {
            string? rawValue = @this[option.Key];
            return
                TimeOnly.TryParse(rawValue, CultureInfo.InvariantCulture, out TimeOnly parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="DateTime"/> option using <see cref="CultureInfo.InvariantCulture"/> and <see cref="DateTimeStyles.RoundtripKind"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="DateTime"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public DateTime GetSafe(ConfigOption<DateTime> option)
        {
            string? rawValue = @this[option.Key];
            return
                DateTime.TryParse(
                    rawValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTime parsed
                ) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="DateTimeOffset"/> option using <see cref="CultureInfo.InvariantCulture"/> and <see cref="DateTimeStyles.AssumeUniversal"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="DateTimeOffset"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public DateTimeOffset GetSafe(ConfigOption<DateTimeOffset> option)
        {
            string? rawValue = @this[option.Key];
            return
                DateTimeOffset.TryParse(
                    rawValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out DateTimeOffset parsed
                ) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a <see cref="TimeSpan"/> option using <see cref="CultureInfo.InvariantCulture"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, or invalid.
        /// </summary>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <see cref="TimeSpan"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public TimeSpan GetSafe(ConfigOption<TimeSpan> option)
        {
            string? rawValue = @this[option.Key];
            return
                TimeSpan.TryParse(rawValue, CultureInfo.InvariantCulture, out TimeSpan parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a defined, single-value enum option case-insensitively, rejecting comma-separated flag combinations and falling back to <see cref="ConfigOption{T}.Default"/> when missing, malformed, undefined, or invalid.
        /// </summary>
        /// <typeparam name="TEnum">The enum value type.</typeparam>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <returns>The parsed and validated <typeparamref name="TEnum"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public TEnum GetSafe<TEnum>(ConfigOption<TEnum> option)
            where TEnum : struct, Enum
        {
            string? rawValue = @this[option.Key];
            return
                rawValue is not null
                && !rawValue.Contains(',', StringComparison.Ordinal)
                && Enum.TryParse(rawValue, ignoreCase: true, out TEnum parsed)
                && Enum.IsDefined(parsed)
                && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }

        /// <summary>
        /// Reads a custom-typed option using <paramref name="parser"/>, falling back to <see cref="ConfigOption{T}.Default"/> when missing, rejected by <paramref name="parser"/>, or invalid.
        /// </summary>
        /// <typeparam name="T">The target configuration value type.</typeparam>
        /// <param name="option">The configuration option descriptor specifying key, default value, and validation rule.</param>
        /// <param name="parser">The delegate used to parse non-null raw configuration strings (compatible with standard <c>TryParse</c> method groups).</param>
        /// <returns>The parsed and validated <typeparamref name="T"/> value, or <see cref="ConfigOption{T}.Default"/>.</returns>
        public T GetSafe<T>(ConfigOption<T> option, ConfigValueParser<T> parser)
        {
            string? rawValue = @this[option.Key];
            return rawValue is not null && parser(rawValue, out T? parsed) && option.IsValid(parsed)
                ? parsed
                : option.Default;
        }
    }
}
