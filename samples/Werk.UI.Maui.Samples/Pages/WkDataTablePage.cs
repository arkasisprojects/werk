using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDataTablePage : ISamplePage
{
    public string PageId => "layout/wkdatatable";
    public string Category => "Layout";
    public string Title => "WkDataTable";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        RowItem[] rows =
        [
            new("Alpha", "Active", 42),
            new("Beta", "Pending", 15),
            new("Gamma", "Error", 8),
            new("Delta", "Active", 99),
            new("Epsilon", "Pending", 23),
        ];

        WkDataColumn[] cols =
        [
            new(
                Key: "name",
                Header: "Name",
                Width: new GridLength(2, GridUnitType.Star),
                TextSelector: o => ((RowItem)o).Name,
                SortKeySelector: o => ((RowItem)o).Name,
                IsSortable: true
            ),
            new(
                Key: "status",
                Header: "Status",
                Width: new GridLength(1, GridUnitType.Star),
                CellFactory: o =>
                {
                    string s = ((RowItem)o).Status;
                    WkTone tone = s switch
                    {
                        "Active" => WkTone.Success,
                        "Pending" => WkTone.Warning,
                        _ => WkTone.Error,
                    };
                    return new WkBadge
                    {
                        Text = s,
                        Tone = tone,
                        HorizontalOptions = LayoutOptions.Start,
                    };
                },
                SortKeySelector: o => ((RowItem)o).Status,
                IsSortable: true
            ),
            new(
                Key: "count",
                Header: "Count",
                Width: new GridLength(1, GridUnitType.Star),
                TextSelector: o => ((RowItem)o).Count.ToString(CultureInfo.InvariantCulture),
                SortKeySelector: o => ((RowItem)o).Count,
                IsSortable: true,
                Alignment: TextAlignment.End
            ),
        ];

        Diagnostics["lastRow"] = "-";
        Diagnostics["selectedCount"] = 0;
        Diagnostics["sort"] = "none";
        WkLabel log = new()
        {
            Text = "Row: - | Selected: 0 | Sort: none",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void UpdateLog()
        {
            log.Text =
                $"Row: {Diagnostics["lastRow"]} | Selected: {Diagnostics["selectedCount"]} | Sort: {Diagnostics["sort"]}";
        }

        WkDataTable table = new()
        {
            Columns = cols,
            Items = rows,
            AllowSelection = true,
            ShowFilter = true,
            ShowStripedRows = true,
            UseUniformRowHeight = true,
        };
        table.RowClicked += (_, item) =>
        {
            Diagnostics["lastRow"] = ((RowItem)item).Name;
            UpdateLog();
        };
        table.SelectionChanged += (_, selected) =>
        {
            Diagnostics["selectedCount"] = selected.Count;
            UpdateLog();
        };
        table.SortChanged += (_, s) =>
        {
            Diagnostics["sort"] = $"{s.ColumnKey}:{s.Direction}";
            UpdateLog();
        };
        table.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkDataTable.FilterText))
            {
                Diagnostics["filterText"] = table.FilterText;
            }
        };
        Targets["table-main"] = table;

        WkDataTable empty = new()
        {
            Columns = cols,
            Items = (object[])[],
            EmptyText = "No records found",
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Sortable & Selectable", table);
        SamplePageHelpers.AddSection(body, "Empty State", empty);
        return scroll;
    }
}
