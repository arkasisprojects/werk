using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTimeFieldPage : ISamplePage
{
    public string PageId => "inputs/wktimefield";
    public string Category => "Inputs";
    public string Title => "WkTimeField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["time"] = "-";
        WkLabel log = new()
        {
            Text = "Time: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkTimeField basic = new()
        {
            Label = "Start Time",
            Placeholder = "Pick a time",
            MinuteInterval = 15,
            IsClearable = true,
        };
        basic.TimeChanged += (_, t) =>
        {
            Diagnostics["time"] = t?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "-";
            log.Text = $"Time: {Diagnostics["time"]}";
        };
        Targets["time-basic"] = basic;

        Diagnostics["time12h"] = "-";
        WkTimeField twelveHour = new()
        {
            Label = "12h Time (hh:mm tt)",
            Placeholder = "Pick 12h time",
            Format = "hh:mm tt",
            SelectedTime = new TimeOnly(9, 15),
            MinimumTime = new TimeOnly(8, 0),
            MaximumTime = new TimeOnly(18, 0),
            IsClearable = true,
        };
        twelveHour.TimeChanged += (_, t) =>
            Diagnostics["time12h"] = t?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "-";
        Targets["time-12h"] = twelveHour;

        WkTimeField preselected = new()
        {
            Label = "Preselected (09:30)",
            SelectedTime = new TimeOnly(9, 30),
            IsClearable = true,
        };
        WkTimeField error = new()
        {
            Label = "Error",
            Placeholder = "Required",
            HasError = true,
            ErrorText = "Select a valid time.",
        };
        WkTimeField disabled = new()
        {
            Label = "Disabled",
            SelectedTime = new TimeOnly(14, 0),
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, twelveHour, preselected);
        SamplePageHelpers.AddSection(body, "States", error, disabled);
        return scroll;
    }
}
