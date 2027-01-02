using System;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Event payload emitted by <see cref="WkPropertyGrid.PropertyValueChanged"/> when a property editor updates a value.
/// </summary>
public sealed partial class WkPropertyValueChangedEventArgs : EventArgs
{
    /// <summary>
    /// Gets the property item whose value changed.
    /// </summary>
    public required WkPropertyItem Item { get; init; }

    /// <summary>
    /// Gets the updated value assigned to <see cref="WkPropertyItem.Value"/>.
    /// </summary>
    public required object? NewValue { get; init; }
}
