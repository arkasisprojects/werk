using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkPaginationPage : ISamplePage
{
    public string PageId => "layout/wkpagination";
    public string Category => "Layout";
    public string Title => "WkPagination";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int events = 0;
        Diagnostics["page"] = 1;
        Diagnostics["compactPage"] = 3;
        Diagnostics["events"] = 0;

        WkLabel log = new()
        {
            Text = "Page: 1 | Compact: 3 | Events: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkPagination full = new()
        {
            CurrentPage = 1,
            TotalPages = 12,
            SiblingCount = 1,
            ShowEdgeButtons = true,
            ShowSummary = true,
        };
        WkPagination compact = new()
        {
            CurrentPage = 3,
            TotalPages = 5,
            ShowEdgeButtons = false,
            ShowSummary = true,
            SummaryFormat = "{0} / {1}",
        };
        WkPagination disabled = new()
        {
            CurrentPage = 2,
            TotalPages = 8,
            ShowEdgeButtons = true,
            ShowSummary = true,
            IsEnabled = false,
        };

        void SyncLog()
        {
            Diagnostics["page"] = full.CurrentPage;
            Diagnostics["compactPage"] = compact.CurrentPage;
            Diagnostics["events"] = events;
            log.Text =
                $"Page: {full.CurrentPage} | Compact: {compact.CurrentPage} | Events: {events}";
        }

        full.PageChanged += (_, _) =>
        {
            events++;
            SyncLog();
        };
        compact.PageChanged += (_, _) => SyncLog();

        Targets["pagination-full"] = full;
        Targets["pagination-compact"] = compact;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Full (12 Pages, Edge Buttons & Summary)", full);
        SamplePageHelpers.AddSection(body, "Compact (Initializer Order: 3 of 5)", compact);
        SamplePageHelpers.AddSection(body, "Disabled", disabled);
        return scroll;
    }
}
