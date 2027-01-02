using System;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Calendar event entry rendered inside <see cref="WkMonthCalendar"/> day cells and the selected-day agenda list.
/// </summary>
public sealed partial record class WkCalendarEvent
{
    /// <summary>
    /// Gets the unique identifier for this calendar event.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the calendar date on which the event occurs.
    /// </summary>
    public required DateOnly Date { get; init; }

    /// <summary>
    /// Gets the display title of the event.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional formatted time label displayed with the event in the agenda list.
    /// </summary>
    public string? TimeLabel { get; init; }

    /// <summary>
    /// Gets the semantic tone used to style the event indicator.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    public WkTone Tone { get; init; } = WkTone.Primary;
}
