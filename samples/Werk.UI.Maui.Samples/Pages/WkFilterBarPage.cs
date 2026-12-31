using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkFilterBarPage : ISamplePage
{
    public string PageId => "layout/wkfilterbar";
    public string Category => "Layout";
    public string Title => "WkFilterBar";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["search"] = string.Empty;
        Diagnostics["filterCount"] = 0;
        Diagnostics["viewMode"] = 0;

        WkLabel log = new()
        {
            Text = "Search: '' | Filters: 0 | ViewMode: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkFilterBar filterBar = new()
        {
            SearchPlaceholder = "Filter missions...",
            Filters = (WkOption[])
                [
                    new() { Value = "active", Label = "Active" },
                    new() { Value = "pending", Label = "Pending Sync" },
                    new()
                    {
                        Value = "flagged",
                        Label = "Flagged",
                        Glyph = MaterialGlyphs.Warning,
                    },
                ],
            SortOptions = (WkOption[])
                [
                    new() { Value = "newest", Label = "Newest First" },
                    new() { Value = "name", Label = "Name (A–Z)" },
                ],
            ViewModes = (WkSegmentItem[])
                [
                    new() { Title = "List", Glyph = MaterialGlyphs.ViewList },
                    new() { Title = "Grid", Glyph = MaterialGlyphs.GridView },
                ],
        };

        void SyncLog()
        {
            string s = filterBar.SearchText ?? string.Empty;
            int fc = filterBar.ActiveFilters?.Count ?? 0;
            Diagnostics["search"] = s;
            Diagnostics["filterCount"] = fc;
            Diagnostics["viewMode"] = filterBar.SelectedViewModeIndex;
            log.Text =
                $"Search: '{s}' | Filters: {fc} | ViewMode: {filterBar.SelectedViewModeIndex}";
        }

        filterBar.SearchTextChanged += (_, _) => SyncLog();
        filterBar.ActiveFiltersChanged += (_, _) => SyncLog();
        filterBar.ViewModeChanged += (_, _) => SyncLog();
        filterBar.FiltersCleared += (_, _) => SyncLog();

        Targets["filter-bar"] = filterBar;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Full Toolbar", filterBar);
        return scroll;
    }
}
