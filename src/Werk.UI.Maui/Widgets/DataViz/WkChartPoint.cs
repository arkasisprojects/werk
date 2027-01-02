using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Single labeled datum rendered by <see cref="WkBarChart"/> and <see cref="WkDonutChart"/>.
/// </summary>
public sealed partial record class WkChartPoint
{
    /// <summary>
    /// Gets the display label for the datum.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the numeric magnitude of the datum.
    /// </summary>
    /// <remarks>
    /// Non-finite or negative values are clamped to <c>0</c> during chart rendering.
    /// </remarks>
    public required double Value { get; init; }

    /// <summary>
    /// Gets an optional semantic tone override for this datum.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, <see cref="WkBarChart"/> uses its chart-level tone while <see cref="WkDonutChart"/> cycles through <see cref="WkChartPalette"/>. When set to <see cref="WkTone.Default"/> or <see cref="WkTone.OnPrimary"/>, both charts fall back to the palette cycle.
    /// </remarks>
    public WkTone? Tone { get; init; }

    /// <summary>
    /// Gets an optional custom readout string displayed by <see cref="WkBarChart"/> when this datum is selected.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, <see cref="WkBarChart"/> formats the label and compact value automatically. Not displayed by <see cref="WkDonutChart"/>.
    /// </remarks>
    public string? Tooltip { get; init; }
}
