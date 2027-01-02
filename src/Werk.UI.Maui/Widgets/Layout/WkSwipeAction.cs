using System;
using System.Windows.Input;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Action descriptor (label, icon, tone, and callback/command) revealed by <see cref="WkSwipeableRow"/> when swiping a row left or right.
/// </summary>
public sealed partial record class WkSwipeAction
{
    /// <summary>Gets the button label and accessibility description for the action.</summary>
    public required string Label { get; init; }

    /// <summary>Gets the optional icon glyph displayed above <see cref="Label"/>.</summary>
    public string? Glyph { get; init; }

    /// <summary>Gets the semantic visual tone applied to the action button. Defaults to <see cref="WkTone.Default"/>.</summary>
    public WkTone Tone { get; init; } = WkTone.Default;

    /// <summary>Gets a value indicating whether the action can be tapped or triggered by execute-mode swipes. Defaults to <see langword="true"/>.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Gets a value indicating whether <see cref="WkSwipeableRow"/> closes automatically when the action is invoked. Defaults to <see langword="true"/>.</summary>
    public bool CloseOnInvoke { get; init; } = true;

    /// <summary>Gets the optional callback invoked when the action runs.</summary>
    /// <remarks>Both <see cref="Action"/> and <see cref="Command"/> are executed if both are specified.</remarks>
    public Action? Action { get; init; }

    /// <summary>Gets the optional command executed when the action runs.</summary>
    /// <remarks>Both <see cref="Action"/> and <see cref="Command"/> are executed if both are specified.</remarks>
    public ICommand? Command { get; init; }

    /// <summary>Gets the optional parameter passed to <see cref="Command"/> when executed.</summary>
    public object? CommandParameter { get; init; }
}
