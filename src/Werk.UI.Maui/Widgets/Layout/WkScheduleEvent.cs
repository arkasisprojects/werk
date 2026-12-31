using System;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Timed calendar entry displayed inside <see cref="WkDayWeekSchedule"/>.
/// </summary>
public sealed partial record class WkScheduleEvent
{
    /// <summary>Gets the unique identifier for the event.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the start date and time of the event.</summary>
    public required DateTime Start { get; init; }

    /// <summary>Gets the end date and time of the event.</summary>
    public required DateTime End { get; init; }

    /// <summary>Gets the display title for the event.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional location text displayed with the event.</summary>
    public string? Location { get; init; }

    /// <summary>Gets the semantic visual tone applied to the event block. Defaults to <see cref="WkTone.Primary"/>.</summary>
    public WkTone Tone { get; init; } = WkTone.Primary;
}
