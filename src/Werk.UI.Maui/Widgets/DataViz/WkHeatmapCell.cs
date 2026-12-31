using System;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Single calendar day value displayed inside <see cref="WkCalendarHeatmap"/>.
/// </summary>
public sealed partial record class WkHeatmapCell
{
    /// <summary>
    /// Gets the calendar day represented by this cell.
    /// </summary>
    public required DateOnly Date { get; init; }

    /// <summary>
    /// Gets the activity intensity value mapped onto the heatmap's 5-level color ramp.
    /// </summary>
    /// <remarks>
    /// Non-finite or negative values are clamped to <c>0</c>.
    /// </remarks>
    public required double Value { get; init; }

    /// <summary>
    /// Gets an optional custom readout string shown when the cell is selected.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, <see cref="WkCalendarHeatmap"/> formats the localized date and compact value automatically.
    /// </remarks>
    public string? Tooltip { get; init; }
}
