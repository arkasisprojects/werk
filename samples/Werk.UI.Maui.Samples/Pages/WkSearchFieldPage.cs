using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSearchFieldPage : ISamplePage
{
    public string PageId => "inputs/wksearchfield";
    public string Category => "Inputs";
    public string Title => "WkSearchField";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int searchCount = 0;
        Diagnostics["text"] = string.Empty;
        Diagnostics["searchCount"] = 0;
        WkLabel log = new()
        {
            Text = "Searches: 0 | Text: ",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkSearchField basic = new() { Placeholder = "Search forms, users, tags..." };
        void UpdateLog()
        {
            log.Text = $"Searches: {searchCount} | Text: {basic.Text}";
        }

        basic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                Diagnostics["text"] = basic.Text;
                UpdateLog();
            }
        };
        basic.SearchCommand = new Command(() =>
        {
            searchCount++;
            Diagnostics["searchCount"] = searchCount;
            UpdateLog();
        });
        basic.Completed += (_, _) =>
        {
            searchCount++;
            Diagnostics["searchCount"] = searchCount;
            UpdateLog();
        };

        WkSearchField prefilled = new() { Text = "Inspection report", Placeholder = "Search..." };
        WkSearchField disabled = new() { Text = "Disabled query", IsEnabled = false };

        Targets["search-basic"] = basic;
        Targets["search-prefilled"] = prefilled;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, prefilled);
        SamplePageHelpers.AddSection(body, "Disabled", disabled);
        return scroll;
    }
}
