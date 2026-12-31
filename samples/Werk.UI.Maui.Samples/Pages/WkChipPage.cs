using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkChipPage : ISamplePage
{
    public string PageId => "feedback/wkchip";
    public string Category => "Feedback";
    public string Title => "WkChip";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        int dismisses = 0;
        Diagnostics["clicks"] = 0;
        Diagnostics["dismisses"] = 0;
        Diagnostics["toggleSelected"] = false;

        WkLabel log = new()
        {
            Text = "Clicks: 0 | Dismisses: 0 | Selected: False",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkChip toggleChip = new() { Text = "Toggle Filter", LeadingGlyph = MaterialGlyphs.Star };
        void UpdateLog()
        {
            Diagnostics["clicks"] = clicks;
            Diagnostics["dismisses"] = dismisses;
            Diagnostics["toggleSelected"] = toggleChip.IsSelected;
            log.Text =
                $"Clicks: {clicks} | Dismisses: {dismisses} | Selected: {toggleChip.IsSelected}";
        }

        toggleChip.Clicked += (_, _) =>
        {
            clicks++;
            toggleChip.IsSelected = !toggleChip.IsSelected;
            UpdateLog();
        };

        WkChip dismissChip = new()
        {
            Text = "Dismissible Tag",
            LeadingGlyph = MaterialGlyphs.Folder,
            IsDismissible = true,
        };
        dismissChip.Clicked += (_, _) =>
        {
            clicks++;
            dismissChip.IsSelected = !dismissChip.IsSelected;
            UpdateLog();
        };
        dismissChip.Dismissed += (_, _) =>
        {
            dismisses++;
            UpdateLog();
        };

        WkChip selectedChip = new()
        {
            Text = "Selected",
            LeadingGlyph = MaterialGlyphs.Check,
            IsSelected = true,
        };
        WkChip selectedDismissChip = new()
        {
            Text = "Selected + X",
            IsSelected = true,
            IsDismissible = true,
        };
        WkChip disabledChip = new() { Text = "Disabled", IsEnabled = false };
        WkChip disabledSelectedChip = new()
        {
            Text = "Disabled Selected",
            IsSelected = true,
            IsEnabled = false,
        };

        Targets["chip-toggle"] = toggleChip;
        Targets["chip-dismissible"] = dismissChip;
        Targets["chip-disabled"] = disabledChip;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Interactive Chips",
            SamplePageHelpers.WrapRow(toggleChip, dismissChip, selectedChip, selectedDismissChip)
        );
        SamplePageHelpers.AddSection(
            body,
            "Disabled Chips",
            SamplePageHelpers.WrapRow(disabledChip, disabledSelectedChip)
        );

        return scroll;
    }
}
