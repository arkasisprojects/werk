namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Option item rendered by <see cref="WkToggleButtonGroup"/> with a stable value, display label, optional icon glyph, and enabled flag.
/// </summary>
public sealed partial record class WkToggleButtonItem
{
    /// <summary>
    /// Gets the stable identifier tracked in <see cref="WkToggleButtonGroup.SelectedValues"/>.
    /// </summary>
    public required string Value { get; init; }

    /// <summary>
    /// Gets the text displayed inside the toggle button.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the optional leading icon glyph displayed beside <see cref="Label"/>.
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// Gets a value indicating whether the toggle button can be interacted with when its parent group is enabled.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    public bool IsEnabled { get; init; } = true;
}
