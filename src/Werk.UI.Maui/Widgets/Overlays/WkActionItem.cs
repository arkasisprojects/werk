using System;
using System.Windows.Input;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Action descriptor (label, icon, tone, and callback/command) displayed by <see cref="WkActionMenu"/>, <see cref="Buttons.WkSplitButton"/>, and <see cref="Buttons.WkFabMenu"/>.
/// </summary>
public sealed partial record class WkActionItem
{
    /// <summary>
    /// Gets the primary display text shown for the action.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the optional leading icon glyph rendered beside <see cref="Label"/>.
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// Gets the optional secondary description rendered beneath <see cref="Label"/>.
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// Gets the semantic visual tone applied to the action label and icon. Defaults to <see cref="WkTone.Default"/>.
    /// </summary>
    public WkTone Tone { get; init; } = WkTone.Default;

    /// <summary>
    /// Gets a value indicating whether the action can be invoked. Defaults to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// When <see cref="Command"/> is also specified, the item is enabled only if both <see cref="IsEnabled"/> is <see langword="true"/> and <see cref="ICommand.CanExecute"/> returns <see langword="true"/>.
    /// </remarks>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    /// Gets the optional callback invoked when the action is selected, after <see cref="Command"/> executes.
    /// </summary>
    public Action? Action { get; init; }

    /// <summary>
    /// Gets the optional command evaluated for enabled state and executed when the action is selected.
    /// </summary>
    public ICommand? Command { get; init; }

    /// <summary>
    /// Gets the optional parameter passed to <see cref="Command"/> for both availability checks and execution.
    /// </summary>
    public object? CommandParameter { get; init; }
}
