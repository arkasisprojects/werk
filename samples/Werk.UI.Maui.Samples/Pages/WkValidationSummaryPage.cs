using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkValidationSummaryPage : ISamplePage
{
    public string PageId => "feedback/wkvalidationsummary";
    public string Category => "Feedback";
    public string Title => "WkValidationSummary";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["lastSelected"] = "-";
        Diagnostics["hasErrors"] = true;
        WkLabel log = new()
        {
            Text = "Last selected: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkTextField siteField = new()
        {
            Label = "Site Code",
            HasError = true,
            ErrorText = "Required.",
        };
        WkTextField dateField = new() { Label = "Inspection Date" };

        WkValidationError[] initialErrors =
        [
            new()
            {
                FieldName = "Site Code",
                Message = "Enter a valid 4-character site code.",
                TargetView = siteField,
            },
            new()
            {
                FieldName = "Inspection Date",
                Message = "Date cannot be in the future.",
                TargetView = dateField,
            },
        ];

        WkValidationSummary summary = new() { Errors = initialErrors };
        summary.ErrorSelected += (_, err) =>
        {
            Diagnostics["lastSelected"] = err.FieldName ?? err.Message;
            log.Text = $"Last selected: {err.FieldName ?? err.Message}";
        };

        WkButton toggleBtn = new()
        {
            Text = "Toggle Errors",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        toggleBtn.Clicked += (_, _) =>
        {
            bool next = summary.Errors is not { Count: > 0 };
            summary.Errors = next ? initialErrors : [];
            Diagnostics["hasErrors"] = next;
        };

        WkValidationSummary warnSummary = new()
        {
            Title = "Warnings before submission:",
            Tone = WkTone.Warning,
            Errors = (WkValidationError[])
                [new() { Message = "No photos attached for section North Wing." }],
        };

        Targets["val-summary"] = summary;
        Targets["val-toggle"] = toggleBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log, toggleBtn);
        SamplePageHelpers.AddSection(
            body,
            "Error Summary (Tap to Focus)",
            summary,
            siteField,
            dateField
        );
        SamplePageHelpers.AddSection(body, "Warning Tone", warnSummary);
        return scroll;
    }
}
