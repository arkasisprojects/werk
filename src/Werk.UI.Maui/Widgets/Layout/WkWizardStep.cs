using System;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Step descriptor (title, optional subtitle, glyph, body view, and validation predicate) rendered by <see cref="WkWizard"/>.
/// </summary>
public sealed partial record class WkWizardStep
{
    /// <summary>Gets the step title displayed in <see cref="Feedback.WkStepIndicator"/>.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional subtitle displayed with the step header.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Gets the optional icon glyph displayed for the step.</summary>
    public string? Glyph { get; init; }

    /// <summary>Gets the body view displayed when this step is active.</summary>
    public required View Content { get; init; }

    /// <summary>Gets the optional validation predicate invoked before advancing past this step; returning <see langword="false"/> blocks forward navigation.</summary>
    public Func<bool>? Validate { get; init; }
}
