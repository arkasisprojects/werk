using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSplitViewPage : ISamplePage
{
    public string PageId => "layout/wksplitview";
    public string Category => "Layout";
    public string Title => "WkSplitView";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["leadingSize"] = 260.0;
        WkLabel log = new()
        {
            Text = "LeadingSize: 260",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkSplitView splitView = new()
        {
            HeightRequest = 280.0,
            LeadingSize = 260.0,
            MinLeadingSize = 140.0,
            MinTrailingSize = 160.0,
            LeadingContent = new WkCard
            {
                Variant = WkCardVariant.Filled,
                Margin = new Thickness(Spacings.Space100),
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space75,
                    Children =
                    {
                        new WkLabel { Text = "Explorer", Variant = WkLabelVariant.TitleSmall },
                        new WkLabel
                        {
                            Text = "Drag the splitter handle right or left. Double-tap resets.",
                            Variant = WkLabelVariant.BodySmall,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
            TrailingContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Margin = new Thickness(Spacings.Space100),
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space75,
                    Children =
                    {
                        new WkLabel { Text = "Inspector", Variant = WkLabelVariant.TitleSmall },
                        new WkLabel
                        {
                            Text = "Secondary workspace pane resized smoothly.",
                            Variant = WkLabelVariant.BodySmall,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
        };
        splitView.SplitChanged += (_, size) =>
        {
            Diagnostics["leadingSize"] = System.Math.Round(size, 1);
            log.Text = $"LeadingSize: {size:0}";
        };

        Targets["split-view"] = splitView;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Horizontal Split", splitView);
        return scroll;
    }
}
