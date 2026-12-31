using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Event entry descriptor (title, optional description, timestamp, glyph, tone, and active flag) rendered by <see cref="WkTimeline"/>.
/// </summary>
public sealed partial record class WkTimelineItem
{
    /// <summary>
    /// Gets the primary heading displayed for the timeline entry.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional body text displayed beneath <see cref="Title"/>.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the optional timestamp label aligned to the trailing edge of the header row.
    /// </summary>
    public string? Timestamp { get; init; }

    /// <summary>
    /// Gets the optional icon glyph rendered inside the timeline rail node.
    /// </summary>
    /// <remarks>
    /// Providing a glyph expands the rail node from a 12 DIP dot to a 28 DIP circle.
    /// </remarks>
    public string? Glyph { get; init; }

    /// <summary>
    /// Gets the semantic tone applied to the timeline rail node.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. <see cref="WkTone.Default"/> and <see cref="WkTone.Muted"/> use neutral surface colors, and <see cref="WkTone.OnPrimary"/> is mapped to <see cref="WkTone.Primary"/>.
    /// </remarks>
    public WkTone Tone { get; init; } = WkTone.Primary;

    /// <summary>
    /// Gets a value indicating whether the entry is styled as the active milestone with a filled 28 DIP node and emphasized title.
    /// </summary>
    public bool IsActive { get; init; }
}
