using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkToggleButtonGroupPage : ISamplePage
{
    public string PageId => "inputs/wktogglebuttongroup";
    public string Category => "Inputs";
    public string Title => "WkToggleButtonGroup";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkToggleButtonItem[] sizes =
        [
            new WkToggleButtonItem { Value = "s", Label = "Small" },
            new WkToggleButtonItem { Value = "m", Label = "Medium" },
            new WkToggleButtonItem { Value = "l", Label = "Large" },
            new WkToggleButtonItem
            {
                Value = "xl",
                Label = "XL",
                IsEnabled = false,
            },
        ];

        WkLabel status = new()
        {
            Text = "Single: m | Multi: bold",
            Variant = WkLabelVariant.BodySmall,
        };
        WkToggleButtonGroup single = new()
        {
            Label = "Size (single, required)",
            Items = sizes,
            SelectedValues = (string[])["m"],
            AllowMultiple = false,
            AllowEmptySelection = false,
        };
        single.SelectionChanged += (_, vals) =>
        {
            Diagnostics["single"] = string.Join(",", vals);
            status.Text = $"Single: {string.Join(",", vals)}";
        };
        Targets["toggle-single"] = single;

        WkToggleButtonGroup multi = new()
        {
            Label = "Formatting (multi)",
            Items = (WkToggleButtonItem[])
                [
                    new WkToggleButtonItem
                    {
                        Value = "bold",
                        Label = "Bold",
                        Glyph = MaterialGlyphs.FormatBold,
                    },
                    new WkToggleButtonItem
                    {
                        Value = "italic",
                        Label = "Italic",
                        Glyph = MaterialGlyphs.FormatItalic,
                    },
                    new WkToggleButtonItem
                    {
                        Value = "under",
                        Label = "Underline",
                        Glyph = MaterialGlyphs.FormatUnderlined,
                    },
                ],
            SelectedValues = (string[])["bold"],
            AllowMultiple = true,
            HelperText = "Tap pills to toggle multiple flags.",
        };
        multi.SelectionChanged += (_, vals) => Diagnostics["multi"] = string.Join(",", vals);
        Targets["toggle-multi"] = multi;

        SamplePageHelpers.AddSection(body, "Variants", status, single, multi);
        return scroll;
    }
}
