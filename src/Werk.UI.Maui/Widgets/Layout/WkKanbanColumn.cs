using System.Collections.Generic;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Column definition rendered by <see cref="WkKanbanBoard"/> with an optional WIP limit.
/// </summary>
public sealed partial class WkKanbanColumn
{
    /// <summary>
    /// Gets the unique identifier used to target the column during moves.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the heading text displayed at the top of the column.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional work-in-progress card count limit highlighted when exceeded.
    /// </summary>
    public int? WipLimit { get; init; }

    /// <summary>
    /// Gets the mutable list of cards contained in this column.
    /// </summary>
    public List<WkKanbanCard> Cards { get; init; } = [];
}
