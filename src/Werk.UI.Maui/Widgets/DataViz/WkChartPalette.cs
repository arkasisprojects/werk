using System;
using System.Globalization;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Theme-aware color and compact numeric formatting helpers shared across Werk.UI.Maui DataViz charts.
/// </summary>
public static partial class WkChartPalette
{
    private static readonly WkTone[] _cycle =
    [
        WkTone.Primary,
        WkTone.Tertiary,
        WkTone.Info,
        WkTone.Success,
        WkTone.Warning,
        WkTone.Secondary,
        WkTone.Error,
    ];

    /// <summary>
    /// Resolves the semantic tone for a chart item or series at the given index.
    /// </summary>
    /// <param name="index">The zero-based series or datum index used to pick from the rotating palette cycle; negative values wrap cleanly.</param>
    /// <param name="explicitTone">An optional explicit tone override.</param>
    /// <returns>
    /// <paramref name="explicitTone"/> when specified and neither <see cref="WkTone.Default"/> nor <see cref="WkTone.OnPrimary"/>; otherwise the tone at the wrapped <paramref name="index"/> in the default palette cycle.
    /// </returns>
    public static WkTone ResolveTone(int index, WkTone? explicitTone = null)
    {
        return explicitTone is { } tone && tone != WkTone.Default && tone != WkTone.OnPrimary
            ? tone
            : _cycle[((index % _cycle.Length) + _cycle.Length) % _cycle.Length];
    }

    /// <summary>
    /// Resolves the current theme foreground color for the specified <see cref="WkTone"/>.
    /// </summary>
    /// <param name="tone">The semantic tone to resolve.</param>
    /// <returns>
    /// The resolved theme <see cref="Color"/>, mapping <see cref="WkTone.OnPrimary"/> to the primary theme color key, or <see cref="Colors.Transparent"/> if the resource key cannot be resolved.
    /// </returns>
    public static Color ResolveColor(WkTone tone)
    {
        string key =
            tone == WkTone.OnPrimary
                ? ColorKeys.Primary
                : WkToneResources.Resolve(tone).ForegroundKey;
        return WkToneResources.ResolveColor(key, Colors.Transparent);
    }

    /// <summary>
    /// Resolves the current theme color for a chart item or series at the given index.
    /// </summary>
    /// <param name="index">The zero-based series or datum index used when cycling the default palette.</param>
    /// <param name="explicitTone">An optional explicit tone override.</param>
    /// <returns>The resolved theme <see cref="Color"/> for the computed tone, or <see cref="Colors.Transparent"/> if unresolved.</returns>
    public static Color ResolveSeriesColor(int index, WkTone? explicitTone = null)
    {
        return ResolveColor(ResolveTone(index, explicitTone));
    }

    /// <summary>
    /// Formats a numeric value into a compact culture-aware label for chart axes, readouts, and legends.
    /// </summary>
    /// <param name="value">The numeric value to format.</param>
    /// <returns>
    /// An em dash (<c>—</c>) for non-finite values; <c>0.#M</c> for magnitudes at least <c>1,000,000</c>; <c>0.#K</c> for magnitudes at least <c>10,000</c>; an integer string when within <c>0.001</c> of a whole number; or <c>0.#</c> otherwise, formatted with <see cref="CultureInfo.CurrentCulture"/>.
    /// </returns>
    public static string FormatCompactNumber(double value)
    {
        if (!double.IsFinite(value))
        {
            return "—";
        }

        double abs = Math.Abs(value);
        return abs >= 1_000_000.0
                ? $"{(value / 1_000_000.0).ToString("0.#", CultureInfo.CurrentCulture)}M"
            : abs >= 10_000.0 ? $"{(value / 1_000.0).ToString("0.#", CultureInfo.CurrentCulture)}K"
            : Math.Abs(value - Math.Round(value)) < 0.001
                ? value.ToString("0", CultureInfo.CurrentCulture)
            : value.ToString("0.#", CultureInfo.CurrentCulture);
    }
}
