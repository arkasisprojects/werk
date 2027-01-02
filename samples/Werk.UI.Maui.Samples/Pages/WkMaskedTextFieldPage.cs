using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMaskedTextFieldPage : ISamplePage
{
    public string PageId => "inputs/wkmaskedtextfield";
    public string Category => "Inputs";
    public string Title => "WkMaskedTextField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new()
        {
            Text = "Raw: 12345 (Complete: True)",
            Variant = WkLabelVariant.BodySmall,
        };
        WkMaskedTextField phone = new()
        {
            Label = "Phone",
            Mask = "(000) 000-0000",
            Placeholder = "(555) 123-4567",
            HelperText = "Digits only mask.",
        };
        phone.RawTextChanged += (_, raw) =>
        {
            Diagnostics["phoneRaw"] = raw;
            Diagnostics["phoneComplete"] = phone.IsComplete;
            status.Text = $"Phone Raw: {raw} (Complete: {phone.IsComplete})";
        };
        Targets["mask-phone"] = phone;

        WkMaskedTextField code = new()
        {
            Label = "License Code",
            Mask = "AA-000-**",
            RawText = "AB123X9",
            ShowPrompt = true,
            HelperText = "Letters, digits, alphanumeric with prompt.",
        };
        Targets["mask-code"] = code;

        WkMaskedTextField errorField = new()
        {
            Label = "Postal Code",
            Mask = "00000",
            RawText = "123",
            HasError = true,
            ErrorText = "Enter all 5 digits.",
        };
        WkMaskedTextField disabledField = new()
        {
            Label = "Disabled",
            Mask = "000-000",
            RawText = "424242",
            IsEnabled = false,
        };

        SamplePageHelpers.AddSection(body, "Interactive", status, phone, code);
        SamplePageHelpers.AddSection(body, "States", errorField, disabledField);
        return scroll;
    }
}
