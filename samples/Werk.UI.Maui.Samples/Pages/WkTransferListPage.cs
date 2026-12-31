using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTransferListPage : ISamplePage
{
    public string PageId => "layout/wktransferlist";
    public string Category => "Layout";
    public string Title => "WkTransferList";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new()
        {
            Text = "Available: 4 | Selected: 2",
            Variant = WkLabelVariant.BodySmall,
        };
        WkTransferList transfer = new()
        {
            AvailableItems = (WkOption[])
                [
                    new WkOption
                    {
                        Value = "r",
                        Label = "Read",
                        Subtitle = "View documents",
                    },
                    new WkOption
                    {
                        Value = "w",
                        Label = "Write",
                        Subtitle = "Create & edit",
                    },
                    new WkOption
                    {
                        Value = "d",
                        Label = "Delete",
                        Subtitle = "Remove records",
                    },
                    new WkOption
                    {
                        Value = "a",
                        Label = "Audit",
                        Subtitle = "Export logs",
                    },
                ],
            SelectedItems = (WkOption[])
                [
                    new WkOption
                    {
                        Value = "s",
                        Label = "Share",
                        Subtitle = "Invite users",
                    },
                    new WkOption
                    {
                        Value = "e",
                        Label = "Export",
                        Subtitle = "Download CSV",
                    },
                ],
            AvailableTitle = "Available roles",
            SelectedTitle = "Assigned roles",
            ListHeight = 220.0,
        };
        transfer.ItemsTransferred += (_, _) =>
        {
            int avail = transfer.AvailableItems?.Count ?? 0;
            int sel = transfer.SelectedItems?.Count ?? 0;
            Diagnostics["available"] = avail;
            Diagnostics["selected"] = sel;
            status.Text = $"Available: {avail} | Selected: {sel}";
        };
        Targets["transfer-list"] = transfer;

        SamplePageHelpers.AddSection(body, "Dual-List Shuttle", status, transfer);
        return scroll;
    }
}
