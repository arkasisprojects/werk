using System.Collections.Generic;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Widgets.Inputs;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Metadata and current value for a single editable or read-only row inside <see cref="WkPropertyGrid"/>.
/// </summary>
public sealed partial class WkPropertyItem
{
    /// <summary>
    /// Gets the unique identifier for this property entry.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// Gets the display label shown for this property row.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the optional category header under which this property is grouped.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Gets the optional helper description displayed beneath <see cref="Label"/> and searched by the filter bar.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the editor kind generated for this property. Defaults to <see cref="WkPropertyKind.Text"/>.
    /// </summary>
    public WkPropertyKind Kind { get; init; } = WkPropertyKind.Text;

    /// <summary>
    /// Gets or sets the current property value, updated in place when the user edits the row.
    /// </summary>
    public object? Value { get; set; }

    /// <summary>
    /// Gets the selectable options used when <see cref="Kind"/> is <see cref="WkPropertyKind.Choice"/>.
    /// </summary>
    public IReadOnlyList<WkOption>? Options { get; init; }

    /// <summary>
    /// Gets the optional minimum numeric value enforced when <see cref="Kind"/> is <see cref="WkPropertyKind.Number"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="double.NegativeInfinity"/> when <see langword="null"/>.</remarks>
    public double? Minimum { get; init; }

    /// <summary>
    /// Gets the optional maximum numeric value enforced when <see cref="Kind"/> is <see cref="WkPropertyKind.Number"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="double.PositiveInfinity"/> when <see langword="null"/>.</remarks>
    public double? Maximum { get; init; }

    /// <summary>
    /// Gets or sets the color value used when <see cref="Kind"/> is <see cref="WkPropertyKind.Color"/>, updated in place when the picker changes.
    /// </summary>
    public Color? ColorValue { get; set; }
}
