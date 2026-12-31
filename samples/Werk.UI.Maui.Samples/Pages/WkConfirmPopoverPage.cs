using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkConfirmPopoverPage : ISamplePage
{
    public string PageId => "overlays/wkconfirmpopover";
    public string Category => "Overlays";
    public string Title => "WkConfirmPopover";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Action: none", Variant = WkLabelVariant.BodySmall };
        Diagnostics["confirmed"] = 0;
        Diagnostics["cancelled"] = 0;
        int confirmed = 0;
        int cancelled = 0;

        WkButton deleteBtn = new() { Text = "Delete item", Variant = WkButtonVariant.Destructive };
        WkConfirmPopover popover = new()
        {
            Title = "Delete item?",
            Message = "This action cannot be undone.",
            ConfirmText = "Delete",
            IsDestructive = true,
            AnchorView = deleteBtn,
            Placement = WkActionMenuPlacement.Bottom,
        };
        popover.Confirmed += (_, _) =>
        {
            confirmed++;
            Diagnostics["confirmed"] = confirmed;
            status.Text = $"Confirmed: {confirmed}, Cancelled: {cancelled}";
        };
        popover.Cancelled += (_, _) =>
        {
            cancelled++;
            Diagnostics["cancelled"] = cancelled;
            status.Text = $"Confirmed: {confirmed}, Cancelled: {cancelled}";
        };
        deleteBtn.Clicked += (_, _) => popover.IsOpen = true;
        Targets["confirm-trigger"] = deleteBtn;

        WkButton staticBtn = new() { Text = "Static confirm", Variant = WkButtonVariant.Outlined };
        staticBtn.Clicked += (_, _) =>
            WkConfirmPopover.Show(
                staticBtn,
                "Archive record?",
                "It will remain searchable.",
                onConfirm: () => status.Text = "Static confirmed!",
                confirmText: "Archive",
                placement: WkActionMenuPlacement.Bottom
            );
        Targets["confirm-static"] = staticBtn;

        SamplePageHelpers.AddSection(
            body,
            "Inline Confirmation",
            status,
            SamplePageHelpers.Row(deleteBtn, staticBtn),
            popover
        );
        return scroll;
    }
}
