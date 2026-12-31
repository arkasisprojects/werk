using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkActionMenuPage : ISamplePage
{
    public string PageId => "overlays/wkactionmenu";
    public string Category => "Overlays";
    public string Title => "WkActionMenu";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["lastAction"] = "-";
        Diagnostics["closedCount"] = 0;
        int closedCount = 0;
        WkLabel log = new()
        {
            Text = "Last: - | Closed: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        void UpdateLog()
        {
            log.Text = $"Last: {Diagnostics["lastAction"]} | Closed: {closedCount}";
        }

        WkActionItem[] CreateItems()
        {
            return
            [
                new()
                {
                    Label = "Edit",
                    Subtitle = "Modify fields",
                    Glyph = MaterialGlyphs.Edit,
                    Action = () =>
                    {
                        Diagnostics["lastAction"] = "edit";
                        UpdateLog();
                    },
                },
                new()
                {
                    Label = "Disabled Action",
                    Glyph = MaterialGlyphs.Lock,
                    IsEnabled = false,
                    Action = () =>
                    {
                        Diagnostics["lastAction"] = "disabled";
                        UpdateLog();
                    },
                },
                new()
                {
                    Label = "Delete",
                    Glyph = MaterialGlyphs.Delete,
                    Tone = WkTone.Error,
                    Action = () =>
                    {
                        Diagnostics["lastAction"] = "delete";
                        UpdateLog();
                    },
                },
            ];
        }

        WkButton bottomBtn = new() { Text = "Open Bottom Menu", Variant = WkButtonVariant.Primary };
        WkActionMenu bottomMenu = new()
        {
            Title = "Bottom Menu",
            AnchorView = bottomBtn,
            Placement = WkActionMenuPlacement.Bottom,
            Items = CreateItems(),
        };
        bottomMenu.Closed += (_, _) =>
        {
            closedCount++;
            Diagnostics["closedCount"] = closedCount;
            UpdateLog();
        };
        bottomBtn.Clicked += (_, _) => bottomMenu.IsOpen = true;

        WkButton topBtn = new() { Text = "Open Top Menu", Variant = WkButtonVariant.Outlined };
        WkActionMenu topMenu = new()
        {
            Title = "Top Menu",
            AnchorView = topBtn,
            Placement = WkActionMenuPlacement.Top,
            Items = CreateItems(),
        };
        topBtn.Clicked += (_, _) => topMenu.IsOpen = true;

        Targets["menu-bottom"] = bottomBtn;
        Targets["menu-top"] = topBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Placements",
            SamplePageHelpers.Row(bottomBtn, topBtn),
            bottomMenu,
            topMenu
        );
        return scroll;
    }
}
