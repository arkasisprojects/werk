using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTextAreaPage : ISamplePage
{
    public string PageId => "inputs/wktextarea";
    public string Category => "Inputs";
    public string Title => "WkTextArea";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["text"] = string.Empty;
        WkTextArea basic = new()
        {
            Label = "Notes",
            Placeholder = "Type multi-line notes here...",
            HelperText = "Auto-sizes as content grows.",
            AutoSize = EditorAutoSizeOption.TextChanges,
            MaxLength = 120,
        };
        basic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkTextArea.Text))
            {
                Diagnostics["text"] = basic.Text;
            }
        };
        Targets["area-basic"] = basic;

        WkTextArea errorArea = new()
        {
            Label = "Description (Error)",
            Text = "Too short",
            HasError = true,
            ErrorText = "Minimum 20 characters required.",
        };
        WkTextArea readOnly = new()
        {
            Label = "Read-Only",
            Text = "Read-only multi-line content\nLine 2.",
            IsReadOnly = true,
        };
        WkTextArea disabled = new()
        {
            Label = "Disabled",
            Text = "Disabled text area.",
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Interactive", basic);
        SamplePageHelpers.AddSection(body, "States", errorArea, readOnly, disabled);
        return scroll;
    }
}
