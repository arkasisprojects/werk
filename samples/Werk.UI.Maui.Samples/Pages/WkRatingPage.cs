using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRatingPage : ISamplePage
{
    public string PageId => "inputs/wkrating";
    public string Category => "Inputs";
    public string Title => "WkRating";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["basic"] = 2.0;
        Diagnostics["half"] = 0.0;
        WkLabel log = new()
        {
            Text = "Basic: 2 | Half: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkRating basic = new()
        {
            Label = "Overall Rating",
            Value = 2.0,
            ShowValue = true,
            HelperText = "Tap a star to rate.",
        };
        WkRating half = new()
        {
            Label = "Half-Steps & Clearable",
            Value = 0.0,
            AllowHalfSteps = true,
            AllowClear = true,
            ShowValue = true,
            HelperText = "Tap left/right half of a star; tap again to clear.",
        };

        void UpdateLog()
        {
            Diagnostics["basic"] = basic.Value;
            Diagnostics["half"] = half.Value;
            log.Text = $"Basic: {basic.Value:0.#} | Half: {half.Value:0.#}";
        }

        basic.ValueChanged += (_, _) => UpdateLog();
        half.ValueChanged += (_, _) => UpdateLog();

        WkRating small = new()
        {
            Label = "Small",
            Value = 3.0,
            Size = WkSize.Small,
            Tone = WkTone.Primary,
        };
        WkRating large = new()
        {
            Label = "Large",
            Value = 4.0,
            Size = WkSize.Large,
            Tone = WkTone.Success,
        };
        WkRating readOnly = new()
        {
            Label = "Read-Only Display",
            Value = 3.5,
            AllowHalfSteps = true,
            IsReadOnly = true,
            ShowValue = true,
        };
        WkRating error = new()
        {
            Label = "Required Rating",
            Value = 0.0,
            HasError = true,
            ErrorText = "Please select a rating.",
        };
        WkRating disabled = new()
        {
            Label = "Disabled",
            Value = 3.0,
            IsEnabled = false,
            ShowValue = true,
        };

        Targets["rating-basic"] = basic;
        Targets["rating-half"] = half;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, half);
        SamplePageHelpers.AddSection(body, "Sizes", small, large);
        SamplePageHelpers.AddSection(body, "States", readOnly, error, disabled);
        return scroll;
    }
}
