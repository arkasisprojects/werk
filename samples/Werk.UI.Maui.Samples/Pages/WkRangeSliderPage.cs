using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRangeSliderPage : ISamplePage
{
    public string PageId => "inputs/wkrangeslider";
    public string Category => "Inputs";
    public string Title => "WkRangeSlider";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["lower"] = 20.0;
        Diagnostics["upper"] = 75.0;
        WkLabel log = new()
        {
            Text = "Range: 20 - 75",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkRangeSlider basic = new()
        {
            Label = "Price Range",
            Minimum = 0,
            Maximum = 100,
            LowerValue = 20,
            UpperValue = 75,
            UnitSuffix = "€",
            HelperText = "Drag lower or upper thumb.",
        };
        basic.RangeChanged += (_, r) =>
        {
            Diagnostics["lower"] = r.Lower;
            Diagnostics["upper"] = r.Upper;
            log.Text = $"Range: {r.Lower:0.#} - {r.Upper:0.#}";
        };
        Targets["range-basic"] = basic;

        WkRangeSlider stepped = new()
        {
            Label = "Age Band (Step 5)",
            Minimum = 18,
            Maximum = 80,
            LowerValue = 25,
            UpperValue = 60,
            Step = 5,
            ShowBounds = false,
        };
        WkRangeSlider disabled = new()
        {
            Label = "Disabled",
            LowerValue = 30,
            UpperValue = 70,
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, stepped);
        SamplePageHelpers.AddSection(body, "Disabled", disabled);
        return scroll;
    }
}
