using System.Collections.Generic;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Named numeric data series rendered by <see cref="WkLineChart"/> and <see cref="WkBarChart"/>.
/// </summary>
public sealed partial record class WkChartSeries
{
    /// <summary>
    /// Gets the legend and readout display name for the series.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the ordered sequence of numeric values in the series.
    /// </summary>
    public required IReadOnlyList<double> Values { get; init; }

    /// <summary>
    /// Gets the semantic tone used to color the series.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. Specify <see cref="WkTone.Default"/> or <see cref="WkTone.OnPrimary"/> to opt into automatic palette cycling via <see cref="WkChartPalette"/>.
    /// </remarks>
    public WkTone Tone { get; init; } = WkTone.Primary;
}
