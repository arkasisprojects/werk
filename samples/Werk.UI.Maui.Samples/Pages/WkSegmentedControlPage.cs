using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSegmentedControlPage : ISamplePage
{
    public string PageId => "layout/wksegmentedcontrol";
    public string Category => "Layout";
    public string Title => "WkSegmentedControl";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["textIndex"] = 0;
        Diagnostics["glyphIndex"] = 1;
        WkLabel log = new()
        {
            Text = "Text: 0 | Glyph: 1",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkSegmentedControl textOnly = new()
        {
            Items = (WkSegmentItem[])
                [new() { Title = "Day" }, new() { Title = "Week" }, new() { Title = "Month" }],
            SelectedIndex = 0,
        };
        WkSegmentedControl withGlyphs = new()
        {
            Items = (WkSegmentItem[])
                [
                    new() { Title = "Home", Glyph = MaterialGlyphs.Home },
                    new() { Title = "Star", Glyph = MaterialGlyphs.Star },
                    new() { Title = "Files", Glyph = MaterialGlyphs.Folder },
                ],
            SelectedIndex = 1,
        };
        void UpdateLog()
        {
            Diagnostics["textIndex"] = textOnly.SelectedIndex;
            Diagnostics["glyphIndex"] = withGlyphs.SelectedIndex;
            log.Text = $"Text: {textOnly.SelectedIndex} | Glyph: {withGlyphs.SelectedIndex}";
        }

        textOnly.SelectedIndexChanged += (_, _) => UpdateLog();
        withGlyphs.SelectedIndexChanged += (_, _) => UpdateLog();

        WkSegmentedControl disabled = new()
        {
            Items = (WkSegmentItem[])
                [new() { Title = "A" }, new() { Title = "B" }, new() { Title = "C" }],
            SelectedIndex = 1,
            IsEnabled = false,
        };

        Targets["seg-text"] = textOnly;
        Targets["seg-glyph"] = withGlyphs;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Text Only", textOnly);
        SamplePageHelpers.AddSection(body, "With Glyphs", withGlyphs);
        SamplePageHelpers.AddSection(body, "Disabled", disabled);
        return scroll;
    }
}
