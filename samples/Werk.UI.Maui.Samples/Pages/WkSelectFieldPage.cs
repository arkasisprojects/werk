using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSelectFieldPage : ISamplePage
{
    public string PageId => "inputs/wkselectfield";
    public string Category => "Inputs";
    public string Title => "WkSelectField";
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
                Value = "de",
                Label = "Germany",
                Subtitle = "EU Central",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "fr",
                Label = "France",
                Subtitle = "EU West",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "nl",
                Label = "Netherlands",
                Subtitle = "EU North",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "at",
                Label = "Austria",
                Subtitle = "EU Central",
                Glyph = MaterialGlyphs.Home,
            },
            new()
            {
                Value = "ch",
                Label = "Switzerland",
                Subtitle = "Non-EU",
                Glyph = MaterialGlyphs.Home,
            },
        ];

        Diagnostics["single"] = "-";
        Diagnostics["multi"] = "-";
        Diagnostics["search"] = "-";
        WkLabel log = new()
        {
            Text = "Single: - | Multi: - | Search: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkSelectField single = new()
        {
            Label = "Country (Single)",
            Placeholder = "Choose country",
            Items = items,
        };
        WkSelectField multi = new()
        {
            Label = "Countries (Multi)",
            Placeholder = "Choose one or more",
            Items = items,
            AllowMultiple = true,
        };
        WkSelectField searchable = new()
        {
            Label = "Country (Searchable)",
            Placeholder = "Search and pick",
            SearchPlaceholder = "Filter countries...",
            Items = items,
            IsSearchable = true,
        };

        void UpdateLog()
        {
            Diagnostics["single"] = single.SelectedOption?.Value ?? "-";
            Diagnostics["multi"] = multi.SelectedOptions is { Count: > 0 }
                ? string.Join(",", multi.SelectedOptions.Select(o => o.Value))
                : "-";
            Diagnostics["search"] = searchable.SelectedOption?.Value ?? "-";
            Diagnostics["singleOpen"] = single.IsPickerOpen;
            log.Text =
                $"Single: {Diagnostics["single"]} | Multi: {Diagnostics["multi"]} | Search: {Diagnostics["search"]}";
        }

        single.SelectionChanged += (_, _) => UpdateLog();
        single.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSelectField.IsPickerOpen))
            {
                Diagnostics["singleOpen"] = single.IsPickerOpen;
            }
        };
        multi.SelectedOptionsChanged += (_, _) => UpdateLog();
        searchable.SelectionChanged += (_, _) => UpdateLog();

        WkSelectField empty = new()
        {
            Label = "Empty Options",
            Placeholder = "No options available",
            Items = (WkOption[])[],
        };
        Targets["select-empty"] = empty;

        WkSelectField error = new()
        {
            Label = "Error State",
            Placeholder = "Required field",
            Items = items,
            HasError = true,
            ErrorText = "Please choose a country.",
        };
        WkSelectField disabled = new()
        {
            Label = "Disabled",
            Items = items,
            SelectedOption = items[0],
            IsEnabled = false,
        };

        Targets["select-single"] = single;
        Targets["select-multi"] = multi;
        Targets["select-search"] = searchable;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", single, multi, searchable);
        SamplePageHelpers.AddSection(body, "States", empty, error, disabled);
        return scroll;
    }
}
