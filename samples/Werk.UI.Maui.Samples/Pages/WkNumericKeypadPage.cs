using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkNumericKeypadPage : ISamplePage
{
    public string PageId => "inputs/wknumerickeypad";
    public string Category => "Inputs";
    public string Title => "WkNumericKeypad";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Confirmed: -", Variant = WkLabelVariant.BodySmall };
        WkNumericKeypad decimalPad = new()
        {
            MaximumWidthRequest = 320.0,
            AllowDecimal = true,
            Value = "12",
            ConfirmText = "Apply Quantity",
        };
        decimalPad.ValueChanged += (_, v) => Diagnostics["value"] = v;
        decimalPad.Confirmed += (_, v) =>
        {
            Diagnostics["confirmed"] = v;
            status.Text = $"Confirmed: {v}";
        };
        Targets["keypad-decimal"] = decimalPad;

        WkNumericKeypad pinPad = new()
        {
            MaximumWidthRequest = 320.0,
            AllowDecimal = false,
            IsMasked = true,
            MaxLength = 6,
            Value = "1234",
            ConfirmText = "Unlock",
        };

        SamplePageHelpers.AddSection(body, "Decimal Entry", status, decimalPad);
        SamplePageHelpers.AddSection(body, "Masked PIN Entry", pinPad);
        return scroll;
    }
}
