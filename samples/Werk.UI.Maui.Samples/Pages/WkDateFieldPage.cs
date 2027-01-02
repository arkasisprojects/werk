using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDateFieldPage : ISamplePage
{
    public string PageId => "inputs/wkdatefield";
    public string Category => "Inputs";
    public string Title => "WkDateField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["date"] = "-";
        WkLabel log = new()
        {
            Text = "Date: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkDateField basic = new()
        {
            Label = "Due Date",
            Placeholder = "Select a date",
            IsClearable = true,
            HelperText = "Opens calendar popup.",
        };
        basic.DateChanged += (_, d) =>
        {
            Diagnostics["date"] = d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-";
            log.Text = $"Date: {Diagnostics["date"]}";
        };
        Targets["date-basic"] = basic;

        WkDateField preselected = new()
        {
            Label = "Bounded Date",
            SelectedDate = new DateOnly(2026, 6, 15),
            MinimumDate = new DateOnly(2026, 1, 1),
            MaximumDate = new DateOnly(2026, 12, 31),
            IsClearable = true,
        };
        WkDateField error = new()
        {
            Label = "Error",
            Placeholder = "Required",
            HasError = true,
            ErrorText = "Please choose a valid date.",
        };
        WkDateField disabled = new()
        {
            Label = "Disabled",
            SelectedDate = new DateOnly(2026, 5, 1),
            IsEnabled = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, preselected);
        SamplePageHelpers.AddSection(body, "States", error, disabled);
        return scroll;
    }
}
