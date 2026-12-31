using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkPropertyGridPage : ISamplePage
{
    public string PageId => "layout/wkpropertygrid";
    public string Category => "Layout";
    public string Title => "WkPropertyGrid";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Changes: 0", Variant = WkLabelVariant.BodySmall };
        int changes = 0;

        WkPropertyItem[] items =
        [
            new WkPropertyItem
            {
                Key = "name",
                Label = "Display Name",
                Category = "General",
                Kind = WkPropertyKind.Text,
                Value = "Werk Client",
            },
            new WkPropertyItem
            {
                Key = "retries",
                Label = "Max Retries",
                Category = "General",
                Kind = WkPropertyKind.Number,
                Value = 3.0,
                Minimum = 0.0,
                Maximum = 10.0,
            },
            new WkPropertyItem
            {
                Key = "sync",
                Label = "Background Sync",
                Category = "General",
                Kind = WkPropertyKind.Bool,
                Value = true,
            },
            new WkPropertyItem
            {
                Key = "mode",
                Label = "Theme Mode",
                Category = "Appearance",
                Kind = WkPropertyKind.Choice,
                Value = "auto",
                Options = (WkOption[])
                    [
                        new WkOption { Value = "auto", Label = "System" },
                        new WkOption { Value = "light", Label = "Light" },
                        new WkOption { Value = "dark", Label = "Dark" },
                    ],
            },
            new WkPropertyItem
            {
                Key = "accent",
                Label = "Seed Color",
                Category = "Appearance",
                Kind = WkPropertyKind.Color,
                ColorValue = Color.FromRgb(0x25, 0x64, 0x89),
            },
            new WkPropertyItem
            {
                Key = "build",
                Label = "Runtime",
                Category = "Appearance",
                Kind = WkPropertyKind.ReadOnly,
                Value = ".NET 11 MAUI",
            },
        ];

        WkPropertyGrid grid = new() { Items = items };
        grid.PropertyValueChanged += (_, e) =>
        {
            changes++;
            Diagnostics["changes"] = changes;
            Diagnostics["lastKey"] = e.Item.Key;
            status.Text = $"Changes: {changes} ({e.Item.Key} = {e.NewValue})";
        };
        Targets["property-grid"] = grid;

        SamplePageHelpers.AddSection(body, "Property Inspector", status, grid);
        return scroll;
    }
}
