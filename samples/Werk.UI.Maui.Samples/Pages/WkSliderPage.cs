using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSliderPage : ISamplePage
{
    public string PageId => "inputs/wkslider";
    public string Category => "Inputs";
    public string Title => "WkSlider";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["continuous"] = 25.0;
        Diagnostics["stepped"] = 40.0;

        WkLabel log = new()
        {
            Text = "Continuous: 25 | Stepped: 40",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkSlider continuous = new()
        {
            Label = "Volume (Continuous)",
            Minimum = 0,
            Maximum = 100,
            Value = 25,
            HelperText = "Drag across the track.",
        };
        WkSlider stepped = new()
        {
            Label = "Quality (Step 10)",
            Minimum = 0,
            Maximum = 100,
            Step = 10,
            Value = 40,
        };
        void UpdateLog()
        {
            Diagnostics["continuous"] = continuous.Value;
            Diagnostics["stepped"] = stepped.Value;
            log.Text = $"Continuous: {continuous.Value:0.#} | Stepped: {stepped.Value:0.#}";
        }

        continuous.ValueChanged += (_, _) => UpdateLog();
        stepped.ValueChanged += (_, _) => UpdateLog();

        WkSlider withBounds = new()
        {
            Label = "Progress (Bounds & Unit)",
            Minimum = 0,
            Maximum = 100,
            Step = 5,
            Value = 65,
            ShowBounds = true,
            UnitSuffix = "%",
        };
        WkSlider hiddenValue = new()
        {
            Label = "Hidden Value Readout",
            Value = 60,
            ShowValue = false,
        };
        WkSlider disabled = new()
        {
            Label = "Disabled",
            Value = 50,
            IsEnabled = false,
        };

        Targets["slider-continuous"] = continuous;
        Targets["slider-stepped"] = stepped;
        Targets["slider-bounds"] = withBounds;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Interactive",
            continuous,
            stepped,
            withBounds,
            hiddenValue
        );
        SamplePageHelpers.AddSection(body, "Disabled", disabled);
        return scroll;
    }
}
