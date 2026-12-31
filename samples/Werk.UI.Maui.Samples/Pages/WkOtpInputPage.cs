using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkOtpInputPage : ISamplePage
{
    public string PageId => "inputs/wkotpinput";
    public string Category => "Inputs";
    public string Title => "WkOtpInput";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int completedCount = 0;
        Diagnostics["otp"] = string.Empty;
        Diagnostics["pin"] = string.Empty;
        Diagnostics["completedCount"] = 0;

        WkLabel log = new()
        {
            Text = "OTP:  | PIN:  | Completed: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void UpdateLog(string otpVal, string pinVal)
        {
            Diagnostics["otp"] = otpVal;
            Diagnostics["pin"] = pinVal;
            Diagnostics["completedCount"] = completedCount;
            log.Text = $"OTP: {otpVal} | PIN: {pinVal} | Completed: {completedCount}";
        }

        WkOtpInput otp = new()
        {
            Label = "Verification Code (6 Digits)",
            Length = 6,
            IsNumericOnly = true,
            HelperText = "Enter the 6-digit code sent via SMS.",
        };
        WkOtpInput pin = new()
        {
            Label = "Masked PIN (4 Digits)",
            Length = 4,
            IsNumericOnly = true,
            IsMasked = true,
        };
        otp.ValueChanged += (_, _) => UpdateLog(otp.Value, pin.Value);
        otp.Completed += (_, _) =>
        {
            completedCount++;
            UpdateLog(otp.Value, pin.Value);
        };
        pin.ValueChanged += (_, _) => UpdateLog(otp.Value, pin.Value);

        WkOtpInput alpha = new()
        {
            Label = "Alphanumeric Code (5 Chars)",
            Length = 5,
            IsNumericOnly = false,
            Value = "A9X",
        };
        WkOtpInput error = new()
        {
            Label = "Error State",
            Length = 4,
            Value = "123",
            HasError = true,
            ErrorText = "Code is incomplete or invalid.",
        };
        WkOtpInput readOnly = new()
        {
            Label = "Read-Only",
            Length = 4,
            Value = "4821",
            IsReadOnly = true,
        };
        WkOtpInput disabled = new()
        {
            Label = "Disabled",
            Length = 4,
            Value = "9012",
            IsEnabled = false,
        };

        Targets["otp-basic"] = otp;
        Targets["otp-pin"] = pin;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", otp, pin, alpha);
        SamplePageHelpers.AddSection(body, "States", error, readOnly, disabled);
        return scroll;
    }
}
