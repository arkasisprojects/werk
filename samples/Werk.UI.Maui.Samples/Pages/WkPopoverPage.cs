using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkPopoverPage : ISamplePage
{
    public string PageId => "overlays/wkpopover";
    public string Category => "Overlays";
    public string Title => "WkPopover";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["actionClicks"] = 0;
        Diagnostics["closedCount"] = 0;
        int actions = 0;
        int closed = 0;
        WkLabel log = new()
        {
            Text = "Actions: 0 | Closed: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        void Update()
        {
            log.Text = $"Actions: {actions} | Closed: {closed}";
        }

        WkButton anchorBtn = new() { Text = "Open Popover", Variant = WkButtonVariant.Primary };
        WkButton insideBtn = new()
        {
            Text = "Click Inside",
            Variant = WkButtonVariant.Secondary,
            Size = WkSize.Small,
        };
        WkPopover popover = new()
        {
            Title = "Popover Details",
            AnchorView = anchorBtn,
            Placement = WkActionMenuPlacement.Bottom,
            BodyContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Arbitrary interactive content anchored to the button.",
                        Variant = WkLabelVariant.BodySmall,
                        Tone = WkTone.Muted,
                    },
                    insideBtn,
                },
            },
        };
        insideBtn.Clicked += (_, _) =>
        {
            actions++;
            Diagnostics["actionClicks"] = actions;
            Update();
        };
        popover.Closed += (_, _) =>
        {
            closed++;
            Diagnostics["closedCount"] = closed;
            Update();
        };
        anchorBtn.Clicked += (_, _) => popover.IsOpen = true;

        WkButton backdropBtn = new()
        {
            Text = "Toggle ShowBackdrop (False)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        backdropBtn.Clicked += (_, _) =>
        {
            popover.ShowBackdrop = !popover.ShowBackdrop;
            backdropBtn.Text = $"Toggle ShowBackdrop ({popover.ShowBackdrop})";
        };

        Targets["popover-open"] = anchorBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Controls",
            SamplePageHelpers.Row(anchorBtn, backdropBtn),
            popover
        );
        return scroll;
    }
}
