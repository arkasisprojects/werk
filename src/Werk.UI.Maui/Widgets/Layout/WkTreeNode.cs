using System.Collections.Generic;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Hierarchical node descriptor (identifier, label, optional collapsed/expanded glyphs, badge, initial expansion state, and children) rendered by <see cref="WkTreeView"/>.
/// </summary>
public sealed partial record class WkTreeNode
{
    /// <summary>Gets the unique identifier for the node within the tree.</summary>
    /// <remarks>Duplicate identifiers are ignored by <see cref="WkTreeView"/> after the first occurrence.</remarks>
    public required string Id { get; init; }

    /// <summary>Gets the display label rendered for the node.</summary>
    public required string Label { get; init; }

    /// <summary>Gets the optional icon glyph displayed when collapsed or for leaf nodes.</summary>
    public string? Glyph { get; init; }

    /// <summary>Gets the optional icon glyph displayed instead of <see cref="Glyph"/> while the node is expanded.</summary>
    public string? ExpandedGlyph { get; init; }

    /// <summary>Gets the semantic visual tone applied to the node icon when unselected. Defaults to <see cref="WkTone.Muted"/>.</summary>
    public WkTone GlyphTone { get; init; } = WkTone.Muted;

    /// <summary>Gets the optional trailing badge text displayed on the node row.</summary>
    public string? BadgeText { get; init; }

    /// <summary>Gets the semantic visual tone applied to the node badge. Defaults to <see cref="WkTone.Default"/>.</summary>
    public WkTone BadgeTone { get; init; } = WkTone.Default;

    /// <summary>Gets a value indicating whether a parent node starts expanded when <see cref="WkTreeView.Nodes"/> is assigned.</summary>
    public bool IsInitiallyExpanded { get; init; }

    /// <summary>Gets a value indicating whether the node can be selected, invoked, or toggled. Defaults to <see langword="true"/>.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Gets an optional caller-defined payload associated with the node.</summary>
    public object? Tag { get; init; }

    /// <summary>Gets the optional child nodes nested beneath this node.</summary>
    public IReadOnlyList<WkTreeNode>? Children { get; init; }
}
