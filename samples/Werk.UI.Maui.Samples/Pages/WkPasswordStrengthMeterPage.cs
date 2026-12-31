using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkPasswordStrengthMeterPage : ISamplePage
{
    public string PageId => "feedback/wkpasswordstrengthmeter";
    public string Category => "Feedback";
    public string Title => "WkPasswordStrengthMeter";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkTextField pwd = new()
        {
            Label = "New password",
            IsPassword = true,
            Text = "Abc123!",
            Placeholder = "Enter password",
        };
        WkPasswordStrengthMeter meter = new() { Password = pwd.Text };
        WkLabel scoreLabel = new()
        {
            Text = $"Score: {meter.Score}/4",
            Variant = WkLabelVariant.BodySmall,
        };
        Diagnostics["score"] = meter.Score;

        pwd.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkTextField.Text))
            {
                meter.Password = pwd.Text;
            }
        };
        meter.ScoreChanged += (_, s) =>
        {
            Diagnostics["score"] = s;
            scoreLabel.Text = $"Score: {s}/4";
        };
        Targets["pwd-meter"] = meter;

        WkPasswordStrengthMeter strong = new() { Password = "Werk!2026Strong", ShowRules = true };
        WkPasswordStrengthMeter weak = new() { Password = "abc", ShowRules = false };

        SamplePageHelpers.AddSection(body, "Interactive", scoreLabel, pwd, meter);
        SamplePageHelpers.AddSection(body, "Strong (4/4)", strong);
        SamplePageHelpers.AddSection(body, "Weak (Compact)", weak);
        return scroll;
    }
}
