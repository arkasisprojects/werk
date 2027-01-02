using System.Collections.Generic;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Card entry displayed inside a <see cref="WkKanbanColumn"/> on <see cref="WkKanbanBoard"/>.
/// </summary>
public sealed partial record class WkKanbanCard
{
    /// <summary>
    /// Gets the unique identifier used to locate and move the card across columns.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the primary title displayed on the card.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional secondary description displayed below <see cref="Title"/>.
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// Gets the optional badge label displayed in the card footer.
    /// </summary>
    public string? Tag { get; init; }

    /// <summary>
    /// Gets the visual tone applied to the <see cref="Tag"/> badge. Defaults to <see cref="WkTone.Primary"/>.
    /// </summary>
    public WkTone TagTone { get; init; } = WkTone.Primary;

    /// <summary>
    /// Gets the optional initials displayed in the card footer avatar.
    /// </summary>
    public string? AssigneeInitials { get; init; }

    /// <summary>
    /// Gets optional supplemental metadata strings associated with the card.
    /// </summary>
    /// <remarks><see cref="WkKanbanBoard"/> does not currently render this property.</remarks>
    public IReadOnlyList<string>? Metadata { get; init; }
}
