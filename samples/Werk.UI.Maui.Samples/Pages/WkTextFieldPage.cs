using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTextFieldPage : ISamplePage
{
    public string PageId => "inputs/wktextfield";
    public string Category => "Inputs";
    public string Title => "WkTextField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int completed = 0;
        Diagnostics["basicText"] = string.Empty;
        Diagnostics["passwordText"] = string.Empty;
        Diagnostics["completedCount"] = 0;

        WkTextField basic = new()
        {
            Label = "Full Name",
            IsRequired = true,
            LabelTooltip = "Enter your full legal name as shown on your badge.",
            Placeholder = "Enter your name",
            LeadingGlyph = MaterialGlyphs.Person,
            HelperText = "Shown on submitted forms.",
        };
        basic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkTextField.Text))
            {
                Diagnostics["basicText"] = basic.Text;
            }
        };
        basic.Completed += (_, _) =>
        {
            completed++;
            Diagnostics["completedCount"] = completed;
        };

        WkTextField password = new()
        {
            Label = "Password",
            Placeholder = "Secret",
            IsPassword = true,
            LeadingGlyph = MaterialGlyphs.Lock,
        };
        password.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkTextField.Text))
            {
                Diagnostics["passwordText"] = password.Text;
            }
        };

        WkTextField errorField = new()
        {
            Label = "Email",
            Text = "bad-email",
            HasError = true,
            ErrorText = "Please enter a valid email address.",
            LeadingGlyph = MaterialGlyphs.Mail,
        };
        WkTextField maxLen = new()
        {
            Label = "Code (MaxLength 12)",
            Placeholder = "Max 12 chars",
            MaxLength = 12,
        };
        WkTextField readOnly = new()
        {
            Label = "Read-Only",
            Text = "Locked value",
            IsReadOnly = true,
        };
        WkTextField disabled = new()
        {
            Label = "Disabled",
            Text = "Unavailable",
            IsEnabled = false,
        };

        Targets["field-basic"] = basic;
        Targets["field-password"] = password;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Interactive", basic, password, maxLen);
        SamplePageHelpers.AddSection(body, "States", errorField, readOnly, disabled);
        return scroll;
    }
}
