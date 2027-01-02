using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkListRowPage : ISamplePage
{
    public string PageId => "layout/wklistrow";
    public string Category => "Layout";
    public string Title => "WkListRow";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        Diagnostics["clicks"] = 0;
        WkLabel log = new()
        {
            Text = "Clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkListRow interactive = new()
        {
            LeadingGlyph = MaterialGlyphs.Settings,
            LeadingTone = WkTone.Primary,
            Title = "Application Settings",
            Subtitle = "Theme, sync interval, storage",
            TrailingText = "v2.4",
            ShowChevron = true,
            IsInteractive = true,
        };
        interactive.Clicked += (_, _) =>
        {
            clicks++;
            Diagnostics["clicks"] = clicks;
            log.Text = $"Clicks: {clicks}";
        };
        Targets["row-interactive"] = interactive;

        WkListRow customSlots = new()
        {
            LeadingContent = new WkAvatar
            {
                Initials = "TW",
                Size = WkSize.Small,
                Tone = WkTone.Secondary,
            },
            Title = "Team Workspace",
            Subtitle = "12 active forms",
            TrailingContent = new WkBadge { Text = "3", Tone = WkTone.Error },
            ShowChevron = true,
            IsInteractive = true,
        };
        WkListRow staticRow = new()
        {
            LeadingGlyph = MaterialGlyphs.Info,
            Title = "Static Row",
            Subtitle = "Non-interactive metadata",
            TrailingText = "Read-only",
        };
        WkListRow disabledRow = new()
        {
            LeadingGlyph = MaterialGlyphs.Lock,
            Title = "Disabled Row",
            Subtitle = "Insufficient permissions",
            ShowChevron = true,
            IsInteractive = true,
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Rows",
            new WkCard
            {
                Padding = 0.0,
                Content = new VerticalStackLayout
                {
                    Children =
                    {
                        interactive,
                        new WkDivider(),
                        customSlots,
                        new WkDivider(),
                        staticRow,
                        new WkDivider(),
                        disabledRow,
                    },
                },
            }
        );
        return scroll;
    }
}
