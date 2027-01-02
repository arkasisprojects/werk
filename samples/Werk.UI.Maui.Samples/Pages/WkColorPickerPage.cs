using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkColorPickerPage : ISamplePage
{
    public string PageId => "inputs/wkcolorpicker";
    public string Category => "Inputs";
    public string Title => "WkColorPicker";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["color"] = "#1E6091";
        WkLabel log = new()
        {
            Text = "Color: #1E6091",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkColorPicker basic = new()
        {
            Label = "Brand Color",
            SelectedColor = Color.FromArgb("#1E6091"),
            AllowCustomHex = true,
            HelperText = "Select swatch or enter custom hex.",
        };
        basic.ColorChanged += (_, c) =>
        {
            Diagnostics["color"] = c.ToHex();
            log.Text = $"Color: {c.ToHex()}";
        };
        Targets["color-basic"] = basic;

        WkColorPicker error = new()
        {
            Label = "Error",
            SelectedColor = Color.FromArgb("#C1121F"),
            HasError = true,
            ErrorText = "Contrast too low.",
        };
        WkColorPicker disabled = new()
        {
            Label = "Disabled",
            SelectedColor = Color.FromArgb("#2A9D8F"),
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic);
        SamplePageHelpers.AddSection(body, "States", error, disabled);
        return scroll;
    }
}
