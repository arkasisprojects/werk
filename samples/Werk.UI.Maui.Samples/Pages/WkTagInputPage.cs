using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTagInputPage : ISamplePage
{
    public string PageId => "inputs/wktaginput";
    public string Category => "Inputs";
    public string Title => "WkTagInput";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["tagCount"] = 2;
        Diagnostics["tags"] = "inspection,offline";

        WkLabel log = new()
        {
            Text = "Count: 2 | Tags: inspection,offline",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkTagInput tagInput = new()
        {
            Label = "Labels (max 5)",
            Placeholder = "Type tag and press Enter or comma",
            MaxTags = 5,
            Tags = (string[])["inspection", "offline"],
            HelperText = "Press Enter, type a comma, or tap + to add.",
        };
        tagInput.TagsChanged += (_, tags) =>
        {
            string joined = string.Join(",", tags);
            Diagnostics["tagCount"] = tags.Count;
            Diagnostics["tags"] = joined;
            log.Text = $"Count: {tags.Count} | Tags: {joined}";
        };

        WkTagInput readOnly = new()
        {
            Label = "Read-Only",
            IsReadOnly = true,
            Tags = (string[])["verified", "v4"],
        };

        Targets["tag-input"] = tagInput;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", tagInput);
        SamplePageHelpers.AddSection(body, "Read-Only", readOnly);
        return scroll;
    }
}
