using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkNumericFieldPage : ISamplePage
{
    public string PageId => "inputs/wknumericfield";
    public string Category => "Inputs";
    public string Title => "WkNumericField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["value"] = 20.0;
        WkLabel log = new()
        {
            Text = "Value: 20",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkNumericField stepper = new()
        {
            Label = "Quantity (Step 5)",
            Minimum = 0,
            Maximum = 100,
            Step = 5,
            Value = 20,
            HelperText = "Between 0 and 100.",
        };
        stepper.ValueChanged += (_, v) =>
        {
            Diagnostics["value"] = v;
            log.Text = $"Value: {v?.ToString(CultureInfo.InvariantCulture) ?? "null"}";
        };
        Targets["numeric-stepper"] = stepper;

        Diagnostics["currencyValue"] = 85.5;
        WkNumericField currency = new()
        {
            Label = "Hourly Rate",
            Value = 85.5,
            Minimum = 0,
            DecimalPlaces = 2,
            Prefix = "€",
            Suffix = "/h",
            Step = 0.5,
        };
        currency.ValueChanged += (_, v) => Diagnostics["currencyValue"] = v;
        Targets["numeric-currency"] = currency;
        WkNumericField noStepper = new()
        {
            Label = "Plain (No Stepper)",
            Value = 42,
            ShowStepper = false,
        };
        WkNumericField error = new()
        {
            Label = "Invalid",
            Value = -5,
            HasError = true,
            ErrorText = "Must be non-negative.",
        };
        WkNumericField readOnly = new()
        {
            Label = "Read-Only",
            Value = 12,
            IsReadOnly = true,
        };
        WkNumericField disabled = new()
        {
            Label = "Disabled",
            Value = 99,
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", stepper, currency, noStepper);
        SamplePageHelpers.AddSection(body, "States", error, readOnly, disabled);
        return scroll;
    }
}
