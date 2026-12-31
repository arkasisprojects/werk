using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkAvatarGroupPage : ISamplePage
{
    public string PageId => "typography/wkavatargroup";
    public string Category => "Typography";
    public string Title => "WkAvatarGroup";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkAvatarItem[] team =
        [
            new WkAvatarItem
            {
                Initials = "AL",
                Name = "Alice",
                Tone = WkTone.Primary,
            },
            new WkAvatarItem
            {
                Initials = "BO",
                Name = "Bob",
                Tone = WkTone.Secondary,
            },
            new WkAvatarItem
            {
                Initials = "CA",
                Name = "Carol",
                Tone = WkTone.Tertiary,
            },
            new WkAvatarItem
            {
                Initials = "DA",
                Name = "David",
                Tone = WkTone.Success,
            },
            new WkAvatarItem
            {
                Initials = "EV",
                Name = "Eve",
                Tone = WkTone.Warning,
            },
            new WkAvatarItem
            {
                Initials = "FR",
                Name = "Frank",
                Tone = WkTone.Info,
            },
        ];

        WkLabel status = new() { Text = "Overflow clicks: 0", Variant = WkLabelVariant.BodySmall };
        int clicks = 0;

        WkAvatarGroup small = new()
        {
            Items = team,
            MaxVisible = 3,
            Size = WkSize.Small,
        };
        WkAvatarGroup medium = new()
        {
            Items = team,
            MaxVisible = 4,
            Size = WkSize.Medium,
        };
        WkAvatarGroup large = new()
        {
            Items = team,
            MaxVisible = 3,
            Size = WkSize.Large,
        };
        medium.OverflowClicked += (_, remaining) =>
        {
            clicks++;
            Diagnostics["overflowClicks"] = clicks;
            Diagnostics["overflowCount"] = remaining;
            status.Text = $"Overflow clicks: {clicks} (+{remaining})";
        };
        Targets["group-medium"] = medium;

        SamplePageHelpers.AddSection(body, "Sizes & Overflow", status, small, medium, large);
        return scroll;
    }
}
