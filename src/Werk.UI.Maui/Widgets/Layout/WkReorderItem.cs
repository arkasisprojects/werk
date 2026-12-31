namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Data record displayed and reordered inside <see cref="WkReorderableList"/>.
/// </summary>
public sealed partial record class WkReorderItem
{
    /// <summary>Gets the unique identifier for the item.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the primary display title for the item.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional secondary subtitle displayed beneath the title.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Gets the optional icon glyph displayed with the item.</summary>
    public string? Glyph { get; init; }
}
