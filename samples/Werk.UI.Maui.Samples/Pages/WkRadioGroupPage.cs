using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRadioGroupPage : ISamplePage
{
    public string PageId => "inputs/wkradiogroup";
    public string Category => "Inputs";
    public string Title => "WkRadioGroup";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkOption[] options =
        [
            new()
            {
                Value = "email",
                Label = "Email",
                Subtitle = "Daily summary",
                Glyph = MaterialGlyphs.Mail,
            },
            new()
            {
                Value = "push",
                Label = "Push",
                Subtitle = "Instant alerts",
                Glyph = MaterialGlyphs.Notifications,
            },
            new()
            {
                Value = "none",
                Label = "None",
                Subtitle = "Mute notifications",
                Glyph = MaterialGlyphs.Close,
            },
        ];

        Diagnostics["plain"] = "email";
        Diagnostics["card"] = "push";
        WkLabel log = new()
        {
            Text = "Plain: email | Card: push",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkRadioGroup plain = new()
        {
            Label = "Notification Channel",
            Items = options,
            SelectedOption = options[0],
            HelperText = "Choose one option.",
        };
        WkRadioGroup card = new()
        {
            Label = "Card Style",
            Items = options,
            SelectedOption = options[1],
            ShowCard = true,
        };
        void UpdateLog()
        {
            Diagnostics["plain"] = plain.SelectedOption?.Value ?? "-";
            Diagnostics["card"] = card.SelectedOption?.Value ?? "-";
            log.Text = $"Plain: {Diagnostics["plain"]} | Card: {Diagnostics["card"]}";
        }

        plain.SelectionChanged += (_, _) => UpdateLog();
        card.SelectionChanged += (_, _) => UpdateLog();

        WkRadioGroup error = new()
        {
            Label = "With Error",
            Items = options,
            HasError = true,
            ErrorText = "Selection is required.",
        };
        WkRadioGroup disabled = new()
        {
            Label = "Disabled",
            Items = options,
            SelectedOption = options[0],
            IsEnabled = false,
        };

        Targets["radiogroup-plain"] = plain;
        Targets["radiogroup-card"] = card;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Plain & Card", plain, card);
        SamplePageHelpers.AddSection(body, "States", error, disabled);
        return scroll;
    }
}
