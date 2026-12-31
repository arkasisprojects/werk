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

public sealed partial class WkBarChartPage : ISamplePage
{
    public string PageId => "dataviz/wkbarchart";
    public string Category => "DataViz";
    public string Title => "WkBarChart";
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
            new WkChartPoint { Label = "Mon", Value = 42 },
            new WkChartPoint
            {
                Label = "Tue",
                Value = 68,
                Tone = WkTone.Tertiary,
            },
            new WkChartPoint { Label = "Wed", Value = 51 },
            new WkChartPoint
            {
                Label = "Thu",
                Value = 94,
                Tone = WkTone.Success,
            },
            new WkChartPoint { Label = "Fri", Value = 76 },
        ];

        WkLabel status = new() { Text = "Selected: none", Variant = WkLabelVariant.BodySmall };
        Diagnostics["selectedIndex"] = -1;

        WkBarChart vertical = new()
        {
            Points = points,
            Orientation = WkBarOrientation.Vertical,
            ChartHeight = 220.0,
        };
        vertical.PointSelected += (_, pt) =>
        {
            Diagnostics["selectedIndex"] = vertical.SelectedIndex;
            Diagnostics["selectedLabel"] = pt?.Label;
            status.Text = pt is null ? "Selected: none" : $"Selected: {pt.Label} = {pt.Value}";
        };
        Targets["bar-vertical"] = vertical;

        WkBarChart horizontal = new()
        {
            Points = points,
            Orientation = WkBarOrientation.Horizontal,
            Tone = WkTone.Info,
            ChartHeight = 200.0,
        };

        WkBarChart stacked = new()
        {
            Labels = (string[])["Q1", "Q2", "Q3", "Q4"],
            Series = (WkChartSeries[])
                [
                    new WkChartSeries
                    {
                        Name = "Desktop",
                        Values = (double[])[45, 52, 60, 74],
                        Tone = WkTone.Primary,
                    },
                    new WkChartSeries
                    {
                        Name = "Mobile",
                        Values = (double[])[30, 42, 51, 63],
                        Tone = WkTone.Success,
                    },
                    new WkChartSeries
                    {
                        Name = "Tablet",
                        Values = (double[])[12, 15, 19, 24],
                        Tone = WkTone.Tertiary,
                    },
                ],
            IsStacked = true,
            ChartHeight = 220.0,
        };
        Targets["bar-stacked"] = stacked;

        SamplePageHelpers.AddSection(
            body,
            "Vertical (Interactive)",
            status,
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = vertical,
            }
        );
        SamplePageHelpers.AddSection(
            body,
            "Horizontal",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = horizontal,
            }
        );
        SamplePageHelpers.AddSection(
            body,
            "Stacked Multi-Series",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = stacked,
            }
        );
        return scroll;
    }
}
