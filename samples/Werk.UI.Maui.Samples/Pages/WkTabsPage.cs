using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTabsPage : ISamplePage
{
    public string PageId => "layout/wktabs";
    public string Category => "Layout";
    public string Title => "WkTabs";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["index"] = 0;
        WkLabel preview = new()
        {
            Text = "Active tab content: Overview (index 0)",
            Variant = WkLabelVariant.BodyMedium,
        };

        WkTabs tabs = new()
        {
            Items = (WkTabItem[])
                [
                    new() { Title = "Overview", Glyph = MaterialGlyphs.Home },
                    new()
                    {
                        Title = "Submissions",
                        Glyph = MaterialGlyphs.Description,
                        BadgeText = "12",
                    },
                    new() { Title = "Settings", Glyph = MaterialGlyphs.Settings },
                ],
            SelectedIndex = 0,
        };
        tabs.SelectedIndexChanged += (_, index) =>
        {
            Diagnostics["index"] = index;
            string name = tabs.Items?[index].Title ?? "-";
            preview.Text = $"Active tab content: {name} (index {index})";
        };
        Targets["tabs-basic"] = tabs;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "WkTabs", tabs, new WkCard { Content = preview });
        return scroll;
    }
}
