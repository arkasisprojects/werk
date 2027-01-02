using System;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Event payload emitted by <see cref="WkKanbanBoard.CardMoved"/> when a card moves between columns.
/// </summary>
public sealed partial class WkKanbanMoveEventArgs : EventArgs
{
    /// <summary>
    /// Gets the card that was moved.
    /// </summary>
    public required WkKanbanCard Card { get; init; }

    /// <summary>
    /// Gets the column from which <see cref="Card"/> was removed.
    /// </summary>
    public required WkKanbanColumn FromColumn { get; init; }

    /// <summary>
    /// Gets the column to which <see cref="Card"/> was added.
    /// </summary>
    public required WkKanbanColumn ToColumn { get; init; }
}
