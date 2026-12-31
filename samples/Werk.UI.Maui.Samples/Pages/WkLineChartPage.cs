using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.DataViz;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkLineChartPage : ISamplePage
{
    public string PageId => "dataviz/wklinechart";
    public string Category => "DataViz";
    public string Title => "WkLineChart";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        string[] labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];
        WkChartSeries[] series =
        [
            new WkChartSeries
            {
                Name = "Orders",
                Values = (double[])[120, 145, 132, 180, 195, 224],
                Tone = WkTone.Primary,
            },
            new WkChartSeries
            {
                Name = "Completed",
                Values = (double[])[100, 130, 125, 162, 178, 210],
                Tone = WkTone.Success,
            },
        ];

        WkLabel status = new() { Text = "Selected index: -1", Variant = WkLabelVariant.BodySmall };
        Diagnostics["selectedIndex"] = -1;

        WkLineChart chart = new()
        {
            Labels = labels,
            Series = series,
            ShowAreaFill = true,
            ShowPoints = true,
            ChartHeight = 240.0,
        };
        chart.PointSelected += (_, idx) =>
        {
            Diagnostics["selectedIndex"] = idx;
            status.Text = $"Selected index: {idx}";
        };
        Targets["line-chart"] = chart;

        SamplePageHelpers.AddSection(
            body,
            "Multi-Series Area Line",
            status,
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = chart,
            }
        );
        return scroll;
    }
}
