using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkKanbanBoardPage : ISamplePage
{
    public string PageId => "layout/wkkanbanboard";
    public string Category => "Layout";
    public string Title => "WkKanbanBoard";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Moves: 0", Variant = WkLabelVariant.BodySmall };
        int moves = 0;

        WkKanbanColumn[] cols =
        [
            new WkKanbanColumn
            {
                Id = "todo",
                Title = "To Do",
                WipLimit = 3,
                Cards =
                [
                    new WkKanbanCard
                    {
                        Id = "c1",
                        Title = "Audit M3 color contrast",
                        Subtitle = "Verify Dark mode tokens",
                        Tag = "Design",
                        TagTone = WkTone.Info,
                        AssigneeInitials = "AL",
                    },
                    new WkKanbanCard
                    {
                        Id = "c2",
                        Title = "Add swipe actions",
                        Tag = "Mobile",
                        TagTone = WkTone.Primary,
                        AssigneeInitials = "BO",
                    },
                ],
            },
            new WkKanbanColumn
            {
                Id = "doing",
                Title = "In Progress",
                WipLimit = 1,
                Cards =
                [
                    new WkKanbanCard
                    {
                        Id = "c3",
                        Title = "Build DataViz charts",
                        Tag = "UI",
                        TagTone = WkTone.Tertiary,
                        AssigneeInitials = "CA",
                    },
                    new WkKanbanCard
                    {
                        Id = "c4",
                        Title = "Verify Wave 3",
                        Tag = "QA",
                        TagTone = WkTone.Warning,
                        AssigneeInitials = "DA",
                    },
                ],
            },
            new WkKanbanColumn
            {
                Id = "done",
                Title = "Done",
                Cards =
                [
                    new WkKanbanCard
                    {
                        Id = "c5",
                        Title = "M3 Typography scale",
                        Tag = "Shipped",
                        TagTone = WkTone.Success,
                        AssigneeInitials = "EV",
                    },
                ],
            },
        ];

        WkKanbanBoard board = new() { Columns = cols, ColumnWidth = 280.0 };
        board.CardMoved += (_, e) =>
        {
            moves++;
            Diagnostics["moves"] = moves;
            Diagnostics["lastMove"] = $"{e.FromColumn.Id}->{e.ToColumn.Id}";
            status.Text =
                $"Moves: {moves} ({e.Card.Title}: {e.FromColumn.Title} → {e.ToColumn.Title})";
        };
        board.CardClicked += (_, card) => status.Text = $"Clicked: {card.Title}";
        Targets["kanban-board"] = board;

        SamplePageHelpers.AddSection(body, "Kanban Board (WIP + Move Menu)", status, board);
        return scroll;
    }
}
