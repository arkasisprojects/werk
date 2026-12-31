using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.DataViz;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDonutChartPage : ISamplePage
{
    public string PageId => "dataviz/wkdonutchart";
    public string Category => "DataViz";
    public string Title => "WkDonutChart";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkChartPoint[] points =
        [
            new WkChartPoint
            {
                Label = "Desktop",
                Value = 52,
                Tone = WkTone.Primary,
            },
            new WkChartPoint
            {
                Label = "Android",
                Value = 28,
                Tone = WkTone.Success,
            },
            new WkChartPoint
            {
                Label = "iOS",
                Value = 20,
                Tone = WkTone.Tertiary,
            },
        ];

        WkLabel status = new() { Text = "Selected: none", Variant = WkLabelVariant.BodySmall };
        Diagnostics["selectedIndex"] = -1;

        WkDonutChart donut = new()
        {
            Points = points,
            CenterSubtitle = "Total",
            Diameter = 200.0,
        };
        donut.PointSelected += (_, pt) =>
        {
            Diagnostics["selectedIndex"] = donut.SelectedIndex;
            status.Text = pt is null ? "Selected: none" : $"Selected: {pt.Label} ({pt.Value})";
        };
        Targets["donut-chart"] = donut;

        WkDonutChart singleSlice = new()
        {
            Points = (WkChartPoint[])
                [
                    new WkChartPoint
                    {
                        Label = "Full",
                        Value = 100,
                        Tone = WkTone.Info,
                    },
                ],
            CenterSubtitle = "Single",
            Diameter = 150.0,
        };

        SamplePageHelpers.AddSection(
            body,
            "Interactive Donut & Single-Slice",
            status,
            SamplePageHelpers.WrapRow(donut, singleSlice)
        );
        return scroll;
    }
}
