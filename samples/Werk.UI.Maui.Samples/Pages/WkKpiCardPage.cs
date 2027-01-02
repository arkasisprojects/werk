using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkKpiCardPage : ISamplePage
{
    public string PageId => "feedback/wkkpicard";
    public string Category => "Feedback";
    public string Title => "WkKpiCard";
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

        WkKpiCard syncedCard = new()
        {
            Title = "Synced Records",
            Value = "1,284",
            Glyph = MaterialGlyphs.Check,
            GlyphTone = WkTone.Success,
            DeltaText = "+12.4%",
            DeltaTone = WkTone.Success,
            Subtitle = "vs last 7 days",
            IsInteractive = true,
            WidthRequest = 260.0,
        };
        syncedCard.Clicked += (_, _) =>
        {
            clicks++;
            Diagnostics["clicks"] = clicks;
            log.Text = $"Clicks: {clicks}";
        };

        WkKpiCard errorsCard = new()
        {
            Title = "Pending Conflicts",
            Value = "3",
            Glyph = MaterialGlyphs.Warning,
            GlyphTone = WkTone.Warning,
            DeltaText = "-2",
            DeltaTone = WkTone.Error,
            Subtitle = "needs review",
            WidthRequest = 260.0,
        };

        WkKpiCard offlineCard = new()
        {
            Title = "Offline Queue",
            Value = "42 MB",
            Glyph = MaterialGlyphs.Info,
            GlyphTone = WkTone.Info,
            DeltaText = "Steady",
            DeltaTone = WkTone.Muted,
            CardVariant = WkCardVariant.Filled,
            WidthRequest = 260.0,
        };

        WkWrapLayout grid = new()
        {
            HorizontalSpacing = Spacings.Space150,
            VerticalSpacing = Spacings.Space150,
            Children = { syncedCard, errorsCard, offlineCard },
        };

        Targets["kpi-synced"] = syncedCard;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Metrics", grid);
        return scroll;
    }
}
