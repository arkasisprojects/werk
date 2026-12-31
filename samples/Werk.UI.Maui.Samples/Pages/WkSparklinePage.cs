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

public sealed partial class WkSparklinePage : ISamplePage
{
    public string PageId => "dataviz/wksparkline";
    public string Category => "DataViz";
    public string Title => "WkSparkline";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        double[] values = [12, 19, 14, 24, 22, 31, 28, 39, 36, 44];
        double[] down = [42, 38, 40, 31, 29, 25, 21, 18];

        SamplePageHelpers.AddSection(
            body,
            "Variants",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space150,
                    Padding = new Thickness(Spacings.Space200),
                    Children =
                    {
                        new WkLabel
                        {
                            Text = "Line (Primary)",
                            Variant = WkLabelVariant.LabelMedium,
                        },
                        new WkSparkline
                        {
                            Values = values,
                            Variant = WkSparklineVariant.Line,
                            Tone = WkTone.Primary,
                        },
                        new WkLabel
                        {
                            Text = "Area (Success)",
                            Variant = WkLabelVariant.LabelMedium,
                        },
                        new WkSparkline
                        {
                            Values = values,
                            Variant = WkSparklineVariant.Area,
                            Tone = WkTone.Success,
                        },
                        new WkLabel { Text = "Bar (Info)", Variant = WkLabelVariant.LabelMedium },
                        new WkSparkline
                        {
                            Values = values,
                            Variant = WkSparklineVariant.Bar,
                            Tone = WkTone.Info,
                        },
                        new WkLabel
                        {
                            Text = "Downtrend (Error, no dot)",
                            Variant = WkLabelVariant.LabelMedium,
                        },
                        new WkSparkline
                        {
                            Values = down,
                            Variant = WkSparklineVariant.Area,
                            Tone = WkTone.Error,
                            ShowEndpointDot = false,
                        },
                        new WkLabel { Text = "Disabled", Variant = WkLabelVariant.LabelMedium },
                        new WkSparkline
                        {
                            Values = values,
                            Variant = WkSparklineVariant.Line,
                            IsEnabled = false,
                        },
                    },
                },
            }
        );
        return scroll;
    }
}
