namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Segment descriptor (title and optional glyph) rendered by <see cref="WkSegmentedControl"/>.
/// </summary>
public sealed partial record class WkSegmentItem
{
    /// <summary>Gets the display title for the segment.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional icon glyph displayed before the segment title.</summary>
    public string? Glyph { get; init; }
}
