using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDurationPickerPage : ISamplePage
{
    public string PageId => "inputs/wkdurationpicker";
    public string Category => "Inputs";
    public string Title => "WkDurationPicker";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Value: 01:15:30", Variant = WkLabelVariant.BodySmall };
        WkDurationPicker hms = new()
        {
            Label = "Timer (Hours / Minutes / Seconds)",
            Value = new TimeSpan(1, 15, 30),
            ShowDays = false,
            ShowSeconds = true,
            HelperText = "Tap arrows or edit numbers directly.",
        };
        hms.DurationChanged += (_, val) =>
        {
            Diagnostics["seconds"] = (int)val.TotalSeconds;
            status.Text = $"Value: {val:c}";
        };
        Targets["duration-hms"] = hms;

        WkDurationPicker dhms = new()
        {
            Label = "SLA Window (with Days)",
            Value = new TimeSpan(2, 4, 30, 0),
            ShowDays = true,
            ShowSeconds = false,
        };

        SamplePageHelpers.AddSection(body, "Duration Pickers", status, hms, dhms);
        return scroll;
    }
}
