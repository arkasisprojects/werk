using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.DataViz;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCalendarHeatmapPage : ISamplePage
{
    public string PageId => "dataviz/wkcalendarheatmap";
    public string Category => "DataViz";
    public string Title => "WkCalendarHeatmap";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        DateOnly end = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        List<WkHeatmapCell> cells = [];
        for (int i = 0; i < 112; i++)
        {
            int val = (i * 7 + i % 5 * 3) % 13;
            if (val > 2)
            {
                cells.Add(new WkHeatmapCell { Date = end.AddDays(-i), Value = val });
            }
        }

        WkLabel status = new()
        {
            Text = "Tap a cell to inspect.",
            Variant = WkLabelVariant.BodySmall,
        };
        WkCalendarHeatmap heatmap = new()
        {
            Cells = cells,
            Weeks = 16,
            EndDate = end,
            Tone = WkTone.Success,
        };
        heatmap.CellSelected += (_, cell) =>
        {
            Diagnostics["selectedDate"] = cell.Date.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );
            status.Text = $"Selected: {cell.Date:yyyy-MM-dd} = {cell.Value}";
        };
        Targets["heatmap-main"] = heatmap;

        SamplePageHelpers.AddSection(
            body,
            "16-Week Activity Matrix",
            status,
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = heatmap,
            }
        );
        return scroll;
    }
}
