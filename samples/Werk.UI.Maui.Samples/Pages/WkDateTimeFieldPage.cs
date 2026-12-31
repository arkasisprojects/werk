using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDateTimeFieldPage : ISamplePage
{
    public string PageId => "inputs/wkdatetimefield";
    public string Category => "Inputs";
    public string Title => "WkDateTimeField";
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
            Text = "Value: 2026-12-31 14:30",
            Variant = WkLabelVariant.BodySmall,
        };
        WkDateTimeField primary = new()
        {
            Label = "Departure",
            Placeholder = "Select date and time",
            SelectedDateTime = new DateTime(2026, 12, 31, 14, 30, 0),
            MinimumDateTime = new DateTime(2026, 1, 1, 0, 0, 0),
            MaximumDateTime = new DateTime(2027, 12, 31, 23, 59, 0),
            MinuteInterval = 15,
            IsClearable = true,
            HelperText = "15-minute steps with clamping.",
        };
        primary.DateTimeChanged += (_, val) =>
        {
            Diagnostics["value"] = val?.ToString("O");
            status.Text =
                $"Value: {val?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "null"}";
        };
        Targets["field-datetime"] = primary;

        WkDateTimeField errorField = new()
        {
            Label = "Deadline",
            Placeholder = "Required",
            HasError = true,
            ErrorText = "Please choose a valid timestamp.",
        };
        WkDateTimeField disabledField = new()
        {
            Label = "Locked",
            SelectedDateTime = new DateTime(2026, 6, 15, 9, 0, 0),
            IsEnabled = false,
        };

        SamplePageHelpers.AddSection(body, "Interactive", status, primary);
        SamplePageHelpers.AddSection(body, "States", errorField, disabledField);
        return scroll;
    }
}
