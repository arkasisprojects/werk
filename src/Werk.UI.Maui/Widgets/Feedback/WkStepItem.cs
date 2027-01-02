namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Step descriptor (title, optional subtitle, and glyph) rendered by <see cref="WkStepIndicator"/>.
/// </summary>
public sealed partial record class WkStepItem
{
    /// <summary>
    /// Gets the primary label displayed beneath the step circle.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional secondary label displayed beneath <see cref="Title"/>.
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// Gets the optional icon glyph displayed inside the step circle when the step is not yet completed.
    /// </summary>
    /// <remarks>
    /// When null or empty, displays the 1-based step number. Completed steps always display a check glyph.
    /// </remarks>
    public string? Glyph { get; init; }
}
