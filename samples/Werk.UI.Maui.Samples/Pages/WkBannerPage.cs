using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBannerPage : ISamplePage
{
    public string PageId => "feedback/wkbanner";
    public string Category => "Feedback";
    public string Title => "WkBanner";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int actionClicks = 0;
        int dismissCount = 0;
        Diagnostics["actionClicks"] = 0;
        Diagnostics["dismissCount"] = 0;

        WkLabel log = new()
        {
            Text = "Actions: 0 | Dismissed: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void Update()
        {
            log.Text = $"Actions: {actionClicks} | Dismissed: {dismissCount}";
        }

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkBanner actionBanner = new()
        {
            Title = "Info with action",
            Message = "Changes are stored locally until synced.",
            Tone = WkTone.Info,
            ActionText = "Sync now",
            ActionCommand = new Command(() =>
            {
                actionClicks++;
                Diagnostics["actionClicks"] = actionClicks;
                Update();
            }),
        };
        Targets["banner-action"] = actionBanner;

        WkBanner dismissBanner = new()
        {
            Title = "Dismissible warning",
            Message = "Battery optimization may delay background uploads.",
            Tone = WkTone.Warning,
            IsDismissible = true,
        };
        dismissBanner.Dismissed += (_, _) =>
        {
            dismissCount++;
            Diagnostics["dismissCount"] = dismissCount;
            Update();
        };
        Targets["banner-dismiss"] = dismissBanner;

        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Tones & Variants",
            actionBanner,
            dismissBanner,
            new WkBanner
            {
                Title = "Success",
                Message = "All records uploaded successfully.",
                Tone = WkTone.Success,
            },
            new WkBanner
            {
                Title = "Error",
                Message = "Failed to connect to the server.",
                Tone = WkTone.Error,
                ActionText = "Retry",
                IsDismissible = true,
            },
            new WkBanner { Message = "Default tone banner without a title.", Tone = WkTone.Default }
        );

        return scroll;
    }
}
