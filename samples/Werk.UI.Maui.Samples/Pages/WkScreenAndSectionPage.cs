using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkScreenAndSectionPage : ISamplePage
{
    public string PageId => "layout/wkscreen-tasection";
    public string Category => "Layout";
    public string Title => "WkScreen / WkSection";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkSection outlined = new()
        {
            Title = "Outlined Section (Dividers On)",
            Footer = "Changes apply immediately across this workspace.",
            CardVariant = WkCardVariant.Outlined,
            ShowDividers = true,
        };
        outlined.Rows.Add(
            new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Person,
                Title = "Account",
                ShowChevron = true,
                IsInteractive = true,
            }
        );
        outlined.Rows.Add(
            new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Lock,
                Title = "Security",
                ShowChevron = true,
                IsInteractive = true,
            }
        );
        outlined.Rows.Add(
            new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Notifications,
                Title = "Alerts",
                ShowChevron = true,
                IsInteractive = true,
            }
        );

        WkSection filled = new()
        {
            Title = "Filled Section (Dividers Off)",
            CardVariant = WkCardVariant.Filled,
            ShowDividers = false,
        };
        filled.Rows.Add(new WkListRow { Title = "Row A", Subtitle = "No divider below" });
        filled.Rows.Add(new WkListRow { Title = "Row B", Subtitle = "Filled surface" });

        WkSection elevated = new()
        {
            Title = "Elevated Section",
            CardVariant = WkCardVariant.Elevated,
            ShowDividers = true,
        };
        elevated.Rows.Add(new WkListRow { Title = "Storage", TrailingText = "42 MB" });
        elevated.Rows.Add(new WkListRow { Title = "Cache", TrailingText = "8 MB" });

        WkScreen screen = new()
        {
            IsScrollable = true,
            MaxContentWidth = 640.0,
            UseResponsivePadding = true,
            BodyContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space250,
                Children = { outlined, filled, elevated },
            },
        };
        Targets["screen"] = screen;
        return screen;
    }
}
