using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCheckBoxGroupPage : ISamplePage
{
    public string PageId => "inputs/wkcheckboxgroup";
    public string Category => "Inputs";
    public string Title => "WkCheckBoxGroup";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkOption[] options =
        [
            new WkOption
            {
                Value = "email",
                Label = "Email notifications",
                Subtitle = "Daily digest",
            },
            new WkOption
            {
                Value = "push",
                Label = "Push notifications",
                Subtitle = "Instant alerts",
            },
            new WkOption
            {
                Value = "sms",
                Label = "SMS alerts",
                Subtitle = "Critical only",
            },
        ];

        WkLabel status = new() { Text = "Selected: email", Variant = WkLabelVariant.BodySmall };
        Diagnostics["selectedCount"] = 1;

        WkCheckBoxGroup cardGroup = new()
        {
            Label = "Notification channels (Card + Select All)",
            Items = options,
            SelectedValues = (string[])["email"],
            ShowCard = true,
            ShowSelectAll = true,
            HelperText = "Choose one or more channels.",
        };
        cardGroup.SelectionChanged += (_, vals) =>
        {
            Diagnostics["selectedCount"] = vals.Count;
            status.Text = $"Selected: {string.Join(", ", vals)}";
        };
        Targets["group-card"] = cardGroup;

        WkCheckBoxGroup errorGroup = new()
        {
            Label = "Required consent",
            Items = (WkOption[])[new WkOption { Value = "tos", Label = "Accept terms" }],
            HasError = true,
            ErrorText = "Select at least one option.",
        };

        WkCheckBoxGroup disabledGroup = new()
        {
            Label = "Disabled",
            Items = options,
            SelectedValues = (string[])["push"],
            ShowCard = true,
            IsEnabled = false,
        };

        SamplePageHelpers.AddSection(body, "Interactive", status, cardGroup);
        SamplePageHelpers.AddSection(body, "Error", errorGroup);
        SamplePageHelpers.AddSection(body, "Disabled", disabledGroup);
        return scroll;
    }
}
