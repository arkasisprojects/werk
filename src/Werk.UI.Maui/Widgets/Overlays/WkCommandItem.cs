using System;
using System.Windows.Input;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Searchable action descriptor (title, optional subtitle, category, icon, keyboard shortcut, and callback/command) displayed by <see cref="WkCommandPalette"/>.
/// </summary>
public sealed partial record class WkCommandItem
{
    /// <summary>
    /// Gets the primary command title displayed in the palette and matched during filtering.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets the optional secondary description displayed beneath <see cref="Title"/> and matched during filtering.
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// Gets the optional category badge text displayed in the command row and matched during filtering.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Gets the optional leading icon glyph rendered beside <see cref="Title"/>.
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// Gets the optional keyboard shortcut hint rendered at the trailing edge of the command row.
    /// </summary>
    public string? Shortcut { get; init; }

    /// <summary>
    /// Gets the semantic visual tone applied to the leading icon glyph. Defaults to <see cref="WkTone.Default"/>.
    /// </summary>
    public WkTone Tone { get; init; } = WkTone.Default;

    /// <summary>
    /// Gets a value indicating whether the command item can be executed from the palette. Defaults to <see langword="true"/>.
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    /// Gets the optional callback invoked when the command is executed, before <see cref="Command"/> runs.
    /// </summary>
    public Action? Action { get; init; }

    /// <summary>
    /// Gets the optional command executed when the command item is selected.
    /// </summary>
    public ICommand? Command { get; init; }

    /// <summary>
    /// Gets the optional parameter passed to <see cref="Command"/> when executed.
    /// </summary>
    public object? CommandParameter { get; init; }
}
