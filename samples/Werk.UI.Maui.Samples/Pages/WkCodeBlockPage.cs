using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCodeBlockPage : ISamplePage
{
    public string PageId => "layout/wkcodeblock";
    public string Category => "Layout";
    public string Title => "WkCodeBlock";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int copiedCount = 0;
        Diagnostics["copiedCount"] = 0;
        WkLabel log = new()
        {
            Text = "Copied: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkCodeBlock block = new()
        {
            Title = "sync_payload.json",
            Language = "JSON",
            Code =
                "{\n  \"missionId\": \"M-104\",\n  \"status\": \"synced\",\n  \"entries\": 12,\n  \"checksum\": \"a91f3e0c\"\n}",
        };
        block.Copied += (_, _) =>
        {
            copiedCount++;
            Diagnostics["copiedCount"] = copiedCount;
            log.Text = $"Copied: {copiedCount}";
        };

        WkCodeBlock plainBlock = new()
        {
            ShowLineNumbers = false,
            ShowCopyButton = false,
            Code = "dotnet build src/Werk.UI.Maui/Werk.UI.Maui.csproj --no-restore",
        };

        Targets["code-block"] = block;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "With Header & Line Numbers", block);
        SamplePageHelpers.AddSection(body, "Minimal", plainBlock);
        return scroll;
    }
}
