using System;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Single task bar or milestone rendered on a <see cref="WkGanttChart"/> timeline.
/// </summary>
public sealed partial record class WkGanttTask
{
    /// <summary>
    /// Gets the unique identifier used to track selection via <see cref="WkGanttChart.SelectedTaskId"/>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the display title rendered in the task column and selection readout.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets an optional group name for the task.
    /// </summary>
    /// <remarks>
    /// Stored for metadata and grouping callers; <see cref="WkGanttChart"/> does not currently render group headers.
    /// </remarks>
    public string? Group { get; init; }

    /// <summary>
    /// Gets the inclusive start date of the task or milestone date.
    /// </summary>
    public required DateOnly Start { get; init; }

    /// <summary>
    /// Gets the inclusive end date of the task.
    /// </summary>
    /// <remarks>
    /// Values earlier than <see cref="Start"/> are treated as <see cref="Start"/> when drawing bars and calculating the chart range.
    /// </remarks>
    public required DateOnly End { get; init; }

    /// <summary>
    /// Gets the completion fraction from <c>0.0</c> to <c>1.0</c>.
    /// </summary>
    /// <remarks>
    /// Clamped to <c>[0.0, 1.0]</c> when drawing the completion fill; non-finite values draw as <c>0%</c> fill.
    /// </remarks>
    public double Progress { get; init; }

    /// <summary>
    /// Gets the semantic tone used to color the bar or milestone marker.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    public WkTone Tone { get; init; } = WkTone.Primary;

    /// <summary>
    /// Gets a value indicating whether the item renders as a diamond milestone marker at <see cref="Start"/> instead of a duration bar.
    /// </summary>
    public bool IsMilestone { get; init; }
}
