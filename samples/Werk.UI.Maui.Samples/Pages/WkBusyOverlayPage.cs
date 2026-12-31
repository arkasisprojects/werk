using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBusyOverlayPage : ISamplePage
{
    public string PageId => "feedback/wkbusyoverlay";
    public string Category => "Feedback";
    public string Title => "WkBusyOverlay";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int underClicks = 0;
        Diagnostics["isBusy"] = false;
        Diagnostics["underClicks"] = 0;

        WkLabel log = new()
        {
            Text = "IsBusy: False | Underlying clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkButton underBtn = new()
        {
            Text = "Click Behind Overlay",
            Variant = WkButtonVariant.Primary,
        };
        WkCard formCard = new()
        {
            Variant = WkCardVariant.Outlined,
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space150,
                Padding = new Thickness(Spacings.Space200),
                Children =
                {
                    new WkLabel { Text = "Inspection Record", Variant = WkLabelVariant.TitleSmall },
                    new WkLabel
                    {
                        Text =
                            "The overlay blocks pointer interaction without tearing down this card.",
                        Variant = WkLabelVariant.BodySmall,
                        Tone = WkTone.Muted,
                    },
                    underBtn,
                },
            },
        };

        WkBusyOverlay overlay = new()
        {
            Message = "Saving changes...",
            CornerRadius = new CornerRadius(CornerRadii.Medium),
            BodyContent = formCard,
        };

        void SyncLog()
        {
            Diagnostics["isBusy"] = overlay.IsBusy;
            Diagnostics["underClicks"] = underClicks;
            log.Text = $"IsBusy: {overlay.IsBusy} | Underlying clicks: {underClicks}";
        }

        underBtn.Clicked += (_, _) =>
        {
            underClicks++;
            SyncLog();
        };

        WkButton toggleBtn = new() { Text = "Toggle Busy", Variant = WkButtonVariant.Outlined };
        toggleBtn.Clicked += (_, _) =>
        {
            overlay.IsBusy = !overlay.IsBusy;
            SyncLog();
        };

        WkBusyOverlay determinateOverlay = new()
        {
            IsBusy = true,
            IsIndeterminate = false,
            Progress = 65,
            Message = "Uploading 65%...",
            CornerRadius = new CornerRadius(CornerRadii.Medium),
            BodyContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space100,
                    Padding = new Thickness(Spacings.Space200),
                    Children =
                    {
                        new WkLabel
                        {
                            Text = "Attachments Bundle",
                            Variant = WkLabelVariant.TitleSmall,
                        },
                        new WkLabel
                        {
                            Text = "12 MB · 4 photos queued for sync.",
                            Variant = WkLabelVariant.BodySmall,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
        };

        Targets["busy-toggle"] = toggleBtn;
        Targets["busy-under-btn"] = underBtn;
        Targets["busy-overlay"] = overlay;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log, toggleBtn);
        SamplePageHelpers.AddSection(body, "Interactive Blocking Overlay", overlay);
        SamplePageHelpers.AddSection(body, "Determinate Progress (65%)", determinateOverlay);
        return scroll;
    }
}
