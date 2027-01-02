using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkChipGroupPage : ISamplePage
{
    public string PageId => "feedback/wkchipgroup";
    public string Category => "Feedback";
    public string Title => "WkChipGroup";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["singleSelected"] = "Alpha";
        Diagnostics["multiSelected"] = "Draft";

        WkLabel log = new()
        {
            Text = "Single: Alpha | Multi: Draft",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkChipGroup single = new()
        {
            Items = (string[])["Alpha", "Beta", "Gamma", "Delta"],
            SelectedItem = "Alpha",
            AllowMultiple = false,
        };
        WkChipGroup multi = new()
        {
            Items = (string[])["Draft", "Review", "Approved", "Archived"],
            SelectedItems = (string[])["Draft"],
            AllowMultiple = true,
        };
        WkChipGroup disabled = new()
        {
            Items = (string[])["One", "Two", "Three"],
            SelectedItem = "Two",
            IsEnabled = false,
        };

        void UpdateLog()
        {
            string s = single.SelectedItem ?? "-";
            string m = multi.SelectedItems is { Count: > 0 }
                ? string.Join(",", multi.SelectedItems)
                : "-";
            Diagnostics["singleSelected"] = s;
            Diagnostics["multiSelected"] = m;
            log.Text = $"Single: {s} | Multi: {m}";
        }

        single.SelectionChanged += (_, _) => UpdateLog();
        multi.SelectionChanged += (_, _) => UpdateLog();

        Targets["group-single"] = single;
        Targets["group-multi"] = multi;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Single Select", single);
        SamplePageHelpers.AddSection(body, "Multi Select", multi);
        SamplePageHelpers.AddSection(body, "Disabled", disabled);

        return scroll;
    }
}
