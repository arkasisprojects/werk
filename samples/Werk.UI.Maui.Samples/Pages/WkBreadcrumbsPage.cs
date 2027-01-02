using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBreadcrumbsPage : ISamplePage
{
    public string PageId => "layout/wkbreadcrumbs";
    public string Category => "Layout";
    public string Title => "WkBreadcrumbs";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["selected"] = "-";
        WkLabel log = new()
        {
            Text = "Selected: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkBreadcrumbs full = new()
        {
            Items = (WkBreadcrumbItem[])
                [
                    new("Home", MaterialGlyphs.Home),
                    new("Projects", MaterialGlyphs.Folder),
                    new("Werk", MaterialGlyphs.Description),
                    new("Details"),
                ],
        };
        full.ItemSelected += (_, item) =>
        {
            Diagnostics["selected"] = item.Text;
            log.Text = $"Selected: {item.Text}";
        };

        WkBreadcrumbs truncated = new()
        {
            MaxVisibleItems = 3,
            Items = (WkBreadcrumbItem[])
                [
                    new("Root", MaterialGlyphs.Home),
                    new("Level 1"),
                    new("Level 2"),
                    new("Level 3"),
                    new("Level 4"),
                    new("Current"),
                ],
        };
        truncated.ItemSelected += (_, item) =>
        {
            Diagnostics["selected"] = item.Text;
            log.Text = $"Selected: {item.Text}";
        };

        Targets["crumbs-full"] = full;
        Targets["crumbs-trunc"] = truncated;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Full Trail", full);
        SamplePageHelpers.AddSection(body, "Truncated (MaxVisibleItems = 3)", truncated);
        return scroll;
    }
}
