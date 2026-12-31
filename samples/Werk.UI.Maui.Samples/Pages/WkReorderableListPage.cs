using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkReorderableListPage : ISamplePage
{
    public string PageId => "layout/wkreorderablelist";
    public string Category => "Layout";
    public string Title => "WkReorderableList";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        ObservableCollection<WkReorderItem> items =
        [
            new WkReorderItem
            {
                Id = "1",
                Title = "Gather requirements",
                Subtitle = "Product spec",
                Glyph = MaterialGlyphs.Description,
            },
            new WkReorderItem
            {
                Id = "2",
                Title = "Design tokens",
                Subtitle = "Material Design 3",
                Glyph = MaterialGlyphs.Palette,
            },
            new WkReorderItem
            {
                Id = "3",
                Title = "Build controls",
                Subtitle = "Cross-platform MAUI",
                Glyph = MaterialGlyphs.Code,
            },
            new WkReorderItem
            {
                Id = "4",
                Title = "Verify states",
                Subtitle = "Light & dark themes",
                Glyph = MaterialGlyphs.CheckCircle,
            },
        ];

        WkLabel status = new()
        {
            Text = $"Order: {string.Join(" → ", items.Select(i => i.Id))}",
            Variant = WkLabelVariant.BodySmall,
        };
        WkReorderableList list = new() { Items = items };
        list.ItemReordered += (_, e) =>
        {
            string order = string.Join(",", items.Select(i => i.Id));
            Diagnostics["order"] = order;
            Diagnostics["lastMove"] = $"{e.OldIndex}->{e.NewIndex}";
            status.Text = $"Order: {order} (moved {e.OldIndex} → {e.NewIndex})";
        };
        Targets["reorder-list"] = list;

        SamplePageHelpers.AddSection(body, "Drag Handle or Move Buttons", status, list);
        return scroll;
    }
}
