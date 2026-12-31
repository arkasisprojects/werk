using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDividerPage : ISamplePage
{
    public string PageId => "layout/wkdivider";
    public string Category => "Layout";
    public string Title => "WkDivider";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(
            body,
            "Horizontal",
            new WkLabel { Text = "Above thin divider", Variant = WkLabelVariant.BodyMedium },
            new WkDivider(),
            new WkLabel
            {
                Text = "Between thin and thick (3.0)",
                Variant = WkLabelVariant.BodyMedium,
            },
            new WkDivider { LineThickness = 3.0 },
            new WkLabel { Text = "Below thick divider", Variant = WkLabelVariant.BodyMedium }
        );

        SamplePageHelpers.AddSection(
            body,
            "Vertical",
            new HorizontalStackLayout
            {
                Spacing = Spacings.Space200,
                HeightRequest = 40.0,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Left",
                        Variant = WkLabelVariant.BodyMedium,
                        VerticalOptions = LayoutOptions.Center,
                    },
                    new WkDivider { Orientation = WkDividerOrientation.Vertical },
                    new WkLabel
                    {
                        Text = "Middle",
                        Variant = WkLabelVariant.BodyMedium,
                        VerticalOptions = LayoutOptions.Center,
                    },
                    new WkDivider
                    {
                        Orientation = WkDividerOrientation.Vertical,
                        LineThickness = 3.0,
                    },
                    new WkLabel
                    {
                        Text = "Right",
                        Variant = WkLabelVariant.BodyMedium,
                        VerticalOptions = LayoutOptions.Center,
                    },
                },
            }
        );

        return scroll;
    }
}
