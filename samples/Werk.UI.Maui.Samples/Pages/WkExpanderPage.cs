using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkExpanderPage : ISamplePage
{
    public string PageId => "layout/wkexpander";
    public string Category => "Layout";
    public string Title => "WkExpander";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["expanded"] = false;
        WkLabel log = new()
        {
            Text = "Basic expanded: False",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkExpander basic = new()
        {
            Title = "Advanced Options",
            Subtitle = "Tap to expand or collapse",
            LeadingGlyph = MaterialGlyphs.Settings,
            LeadingTone = WkTone.Primary,
            TrailingContent = new WkBadge { Text = "New", Tone = WkTone.Info },
            BodyContent = new WkLabel
            {
                Text = "Expanded content inside Outlined WkExpander.",
                Variant = WkLabelVariant.BodyMedium,
            },
        };
        basic.ExpandedChanged += (_, expanded) =>
        {
            Diagnostics["expanded"] = expanded;
            log.Text = $"Basic expanded: {expanded}";
        };
        Targets["expander-basic"] = basic;

        WkExpander filledOpen = new()
        {
            Title = "Filled (Initially Open)",
            CardVariant = WkCardVariant.Filled,
            IsExpanded = true,
            BodyContent = new WkLabel
            {
                Text = "Visible by default.",
                Variant = WkLabelVariant.BodyMedium,
            },
        };
        WkExpander elevated = new()
        {
            Title = "Elevated Expander",
            CardVariant = WkCardVariant.Elevated,
            BodyContent = new WkLabel
            {
                Text = "Elevated body.",
                Variant = WkLabelVariant.BodyMedium,
            },
        };
        WkExpander disabled = new()
        {
            Title = "Disabled Expander",
            IsEnabled = false,
            BodyContent = new WkLabel { Text = "Hidden.", Variant = WkLabelVariant.BodyMedium },
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Variants", basic, filledOpen, elevated, disabled);
        return scroll;
    }
}
