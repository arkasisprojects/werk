using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkKeyValueListPage : ISamplePage
{
    public string PageId => "layout/wkkeyvaluelist";
    public string Category => "Layout";
    public string Title => "WkKeyValueList";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int copiedCount = 0;
        Diagnostics["copiedCount"] = 0;
        Diagnostics["lastCopied"] = "-";
        WkLabel log = new()
        {
            Text = "Copied: 0 | Last: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkKeyValueList cardList = new()
        {
            Title = "Sync Diagnostics",
            ShowCard = true,
            Items = (WkKeyValueItem[])
                [
                    new()
                    {
                        Label = "Status",
                        Value = "Connected",
                        Glyph = MaterialGlyphs.Sync,
                        BadgeText = "OK",
                        BadgeTone = WkTone.Success,
                    },
                    new()
                    {
                        Label = "Device ID",
                        Value = "TKW-8841-DE",
                        Glyph = MaterialGlyphs.Info,
                        IsMonospace = true,
                        IsCopyable = true,
                    },
                    new()
                    {
                        Label = "Endpoint",
                        Value = "api.werk.local/v2",
                        IsMonospace = true,
                        IsCopyable = true,
                    },
                    new()
                    {
                        Label = "Pending Queue",
                        Value = "3 records",
                        BadgeText = "Syncing",
                        BadgeTone = WkTone.Warning,
                    },
                ],
        };
        cardList.ItemCopied += (_, item) =>
        {
            copiedCount++;
            Diagnostics["copiedCount"] = copiedCount;
            Diagnostics["lastCopied"] = item.Value;
            log.Text = $"Copied: {copiedCount} | Last: {item.Value}";
        };

        WkKeyValueList plainList = new()
        {
            Title = "Plain Variant",
            ShowCard = false,
            Items = (WkKeyValueItem[])
                [
                    new() { Label = "Schema", Value = "v4.2.0" },
                    new() { Label = "Region", Value = "eu-central-1" },
                ],
        };

        Targets["kv-card"] = cardList;
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Card Style", cardList);
        SamplePageHelpers.AddSection(body, "Plain Style", plainList);
        return scroll;
    }
}
