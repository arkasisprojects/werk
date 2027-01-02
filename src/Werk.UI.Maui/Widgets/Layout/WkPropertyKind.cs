namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Editor control kind used by <see cref="WkPropertyGrid"/> for a <see cref="WkPropertyItem"/>.
/// </summary>
public enum WkPropertyKind
{
    /// <summary>
    /// Text input editor rendered with <see cref="Inputs.WkTextField"/>.
    /// </summary>
    Text = 0,

    /// <summary>
    /// Numeric input editor rendered with <see cref="Inputs.WkNumericField"/>.
    /// </summary>
    Number = 1,

    /// <summary>
    /// Boolean toggle switch rendered with <see cref="Inputs.WkToggle"/>.
    /// </summary>
    Bool = 2,

    /// <summary>
    /// Dropdown option selector rendered with <see cref="Inputs.WkSelectField"/>.
    /// </summary>
    Choice = 3,

    /// <summary>
    /// Color picker editor rendered with <see cref="Inputs.WkColorPicker"/>.
    /// </summary>
    Color = 4,

    /// <summary>
    /// Non-editable formatted value rendered with <see cref="Typography.WkLabel"/>.
    /// </summary>
    ReadOnly = 5,
}
