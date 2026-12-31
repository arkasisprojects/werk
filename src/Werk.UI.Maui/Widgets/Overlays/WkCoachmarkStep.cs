using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Single guided-tour step displayed by <see cref="WkCoachmark"/> pointing at an optional target <see cref="VisualElement"/>.
/// </summary>
public sealed partial class WkCoachmarkStep
{
    /// <summary>
    /// Gets the heading text displayed on the step callout card.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the supporting body text explaining the highlighted step.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Gets the optional UI element to spotlight during this step.
    /// </summary>
    public VisualElement? Target { get; init; }
}
