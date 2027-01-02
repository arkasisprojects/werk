using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkAccordionPage : ISamplePage
{
    public string PageId => "layout/wkaccordion";
    public string Category => "Layout";
    public string Title => "WkAccordion";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["expandedIndex"] = 0;
        WkLabel log = new()
        {
            Text = "ExpandedIndex: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkExpander item0 = new()
        {
            Title = "General Settings",
            Subtitle = "Sync interval and locale",
            LeadingGlyph = MaterialGlyphs.Settings,
            BodyContent = new WkLabel
            {
                Text = "Automatic background sync runs every 15 minutes when online.",
                Variant = WkLabelVariant.BodySmall,
            },
        };
        WkExpander item1 = new()
        {
            Title = "Security & Access",
            Subtitle = "PIN lock and encryption",
            LeadingGlyph = MaterialGlyphs.Info,
            BodyContent = new WkLabel
            {
                Text = "Local storage is encrypted using platform keystore credentials.",
                Variant = WkLabelVariant.BodySmall,
            },
        };
        WkExpander item2 = new()
        {
            Title = "Diagnostics",
            Subtitle = "Log retention and export",
            LeadingGlyph = MaterialGlyphs.Description,
            BodyContent = new WkLabel
            {
                Text = "Logs are rotated automatically after 7 days.",
                Variant = WkLabelVariant.BodySmall,
            },
        };

        WkAccordion accordion = new()
        {
            ExpandedIndex = 0,
            AllowMultipleExpanded = false,
            Items = (WkExpander[])[item0, item1, item2],
        };
        accordion.ExpandedIndexChanged += (_, index) =>
        {
            Diagnostics["expandedIndex"] = index;
            log.Text = $"ExpandedIndex: {index}";
        };

        Targets["accordion-item1"] = item1;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Single-Open Accordion", accordion);
        return scroll;
    }
}
