using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRichTooltipPage : ISamplePage
{
    public string PageId => "overlays/wkrichtooltip";
    public string Category => "Overlays";
    public string Title => "WkRichTooltip";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["actionClicks"] = 0;
        int clicks = 0;
        WkLabel log = new()
        {
            Text = "Action clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkButton anchor = new()
        {
            Text = "Show Rich Tooltip",
            Variant = WkButtonVariant.Primary,
            Margin = new Thickness(0.0, 140.0, 0.0, 0.0),
            HorizontalOptions = LayoutOptions.Start,
        };
        WkRichTooltip tooltip = new()
        {
            Title = "Offline Sync",
            Message =
                "Submissions saved locally will upload automatically once connectivity returns.",
            ActionText = "Got it",
            ActionCommand = new Command(() =>
            {
                clicks++;
                Diagnostics["actionClicks"] = clicks;
                log.Text = $"Action clicks: {clicks}";
            }),
            AnchorView = anchor,
            Placement = WkActionMenuPlacement.Top,
        };
        anchor.Clicked += (_, _) => tooltip.IsOpen = true;
        Targets["tooltip-open"] = anchor;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Anchor", anchor, tooltip);
        return scroll;
    }
}
