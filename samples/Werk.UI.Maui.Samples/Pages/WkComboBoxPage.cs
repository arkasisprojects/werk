using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkComboBoxPage : ISamplePage
{
    public string PageId => "inputs/wkcombobox";
    public string Category => "Inputs";
    public string Title => "WkComboBox";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkOption[] items =
        [
            new()
            {
                Value = "berlin",
                Label = "Berlin",
                Subtitle = "Germany",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "munich",
                Label = "Munich",
                Subtitle = "Germany",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "hamburg",
                Label = "Hamburg",
                Subtitle = "Germany",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "paris",
                Label = "Paris",
                Subtitle = "France",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "vienna",
                Label = "Vienna",
                Subtitle = "Austria",
                Glyph = MaterialGlyphs.Home,
            },
        ];

        Diagnostics["text"] = string.Empty;
        Diagnostics["selected"] = "-";
        Diagnostics["open"] = false;
        WkLabel log = new()
        {
            Text = "Selected: - | Text: ",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkComboBox basic = new()
        {
            Label = "City",
            Placeholder = "Type or pick a city",
            LeadingGlyph = MaterialGlyphs.Search,
            IsClearable = true,
            Items = items,
        };
        void UpdateLog()
        {
            Diagnostics["text"] = basic.Text;
            Diagnostics["selected"] = basic.SelectedOption?.Value ?? "-";
            Diagnostics["open"] = basic.IsDropdownOpen;
            log.Text = $"Selected: {Diagnostics["selected"]} | Text: {basic.Text}";
        }

        basic.SelectionChanged += (_, _) => UpdateLog();
        basic.TextChanged += (_, _) => UpdateLog();
        basic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkComboBox.IsDropdownOpen))
            {
                Diagnostics["open"] = basic.IsDropdownOpen;
            }
        };

        WkComboBox error = new()
        {
            Label = "Error",
            Text = "Unknown",
            Items = items,
            HasError = true,
            ErrorText = "City not found.",
        };
        WkComboBox readOnly = new()
        {
            Label = "Read-Only",
            Text = "Berlin",
            Items = items,
            IsReadOnly = true,
        };
        WkComboBox disabled = new()
        {
            Label = "Disabled",
            Text = "Munich",
            Items = items,
            IsEnabled = false,
        };

        Targets["combo-basic"] = basic;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic);
        SamplePageHelpers.AddSection(body, "States", error, readOnly, disabled);
        return scroll;
    }
}
