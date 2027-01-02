using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDateRangeFieldPage : ISamplePage
{
    public string PageId => "inputs/wkdaterangefield";
    public string Category => "Inputs";
    public string Title => "WkDateRangeField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["range"] = "-";
        WkLabel log = new()
        {
            Text = "Range: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkDateRangeField basic = new()
        {
            Label = "Booking Period",
            Placeholder = "Select start and end date",
            IsClearable = true,
        };
        basic.RangeChanged += (_, r) =>
        {
            Diagnostics["range"] =
                $"{r.Start?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-"}..{r.End?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-"}";
            log.Text = $"Range: {Diagnostics["range"]}";
        };
        Targets["daterange-basic"] = basic;

        WkDateRangeField preselected = new()
        {
            Label = "Preselected Range",
            StartDate = new DateOnly(2026, 6, 10),
            EndDate = new DateOnly(2026, 6, 20),
            IsClearable = true,
        };
        WkDateRangeField error = new()
        {
            Label = "Error",
            Placeholder = "Required",
            HasError = true,
            ErrorText = "Select both start and end dates.",
        };
        WkDateRangeField disabled = new()
        {
            Label = "Disabled",
            StartDate = new DateOnly(2026, 4, 1),
            EndDate = new DateOnly(2026, 4, 5),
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
