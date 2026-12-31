using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Form validation error descriptor (message, optional field name, and target view to focus) rendered by <see cref="WkValidationSummary"/>.
/// </summary>
public sealed partial record class WkValidationError
{
    /// <summary>
    /// Gets the validation failure message displayed in the summary row.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Gets the optional field label prepended to <see cref="Message"/> as <c>{FieldName}: {Message}</c>.
    /// </summary>
    public string? FieldName { get; init; }

    /// <summary>
    /// Gets the optional input element focused when the user selects this validation error row.
    /// </summary>
    public VisualElement? TargetView { get; init; }
}
