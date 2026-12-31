using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkActionBarPage : ISamplePage
{
    public string PageId => "layout/wkactionbar";
    public string Category => "Layout";
    public string Title => "WkActionBar";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        Diagnostics["lastAction"] = "-";
        Diagnostics["clicks"] = 0;
        Diagnostics["isDesktopStacked"] = false;
        Diagnostics["isCompactStacked"] = false;

        WkLabel log = new()
        {
            Text = "Last: - | Clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void Hit(string name)
        {
            clicks++;
            Diagnostics["lastAction"] = name;
            Diagnostics["clicks"] = clicks;
            log.Text = $"Last: {name} | Clicks: {clicks}";
        }

        WkButton dDelete = new()
        {
            Text = "Delete Draft",
            Variant = WkButtonVariant.Ghost,
            Glyph = MaterialGlyphs.Delete,
        };
        WkButton dCancel = new() { Text = "Cancel", Variant = WkButtonVariant.Outlined };
        WkButton dSave = new()
        {
            Text = "Save Form",
            Variant = WkButtonVariant.Primary,
            Glyph = MaterialGlyphs.Check,
        };
        dDelete.Clicked += (_, _) => Hit("desktop-delete");
        dCancel.Clicked += (_, _) => Hit("desktop-cancel");
        dSave.Clicked += (_, _) => Hit("desktop-save");

        WkActionBar desktopBar = new()
        {
            ShowTopDivider = true,
            LeadingAction = dDelete,
            SecondaryAction = dCancel,
            PrimaryAction = dSave,
        };
        desktopBar.LayoutModeChanged += (_, stacked) => Diagnostics["isDesktopStacked"] = stacked;

        WkButton cDelete = new()
        {
            Text = "Delete Draft",
            Variant = WkButtonVariant.Ghost,
            Glyph = MaterialGlyphs.Delete,
        };
        WkButton cCancel = new() { Text = "Cancel", Variant = WkButtonVariant.Outlined };
        WkButton cSave = new()
        {
            Text = "Save Form",
            Variant = WkButtonVariant.Primary,
            Glyph = MaterialGlyphs.Check,
        };
        cDelete.Clicked += (_, _) => Hit("compact-delete");
        cCancel.Clicked += (_, _) => Hit("compact-cancel");
        cSave.Clicked += (_, _) => Hit("compact-save");

        WkActionBar compactBar = new()
        {
            ShowTopDivider = true,
            LeadingAction = cDelete,
            SecondaryAction = cCancel,
            PrimaryAction = cSave,
        };
        compactBar.LayoutModeChanged += (_, stacked) => Diagnostics["isCompactStacked"] = stacked;

        Targets["actionbar-desktop-save"] = dSave;
        Targets["actionbar-compact-save"] = cSave;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Desktop (Wide >= 600dp)",
            new WkCard { Variant = WkCardVariant.Outlined, Content = desktopBar }
        );
        SamplePageHelpers.AddSection(
            body,
            "Mobile Preview (340dp Stacked < 600dp)",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                WidthRequest = 340.0,
                HorizontalOptions = LayoutOptions.Start,
                Content = compactBar,
            }
        );
        return scroll;
    }
}
