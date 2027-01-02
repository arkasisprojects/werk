namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Tab descriptor (title, optional glyph, and optional badge text) rendered by <see cref="WkTabs"/>.
/// </summary>
public sealed partial record class WkTabItem
{
    /// <summary>Gets the display title for the tab.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional icon glyph displayed before the tab title.</summary>
    public string? Glyph { get; init; }

    /// <summary>Gets the optional badge text displayed after the tab title.</summary>
    public string? BadgeText { get; init; }
}
