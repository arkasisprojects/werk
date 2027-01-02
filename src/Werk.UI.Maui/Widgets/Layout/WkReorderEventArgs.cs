using System;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Event payload emitted by <see cref="WkReorderableList.ItemReordered"/> after an item moves to a new index.
/// </summary>
public sealed partial class WkReorderEventArgs : EventArgs
{
    /// <summary>Gets the item that was moved.</summary>
    public required WkReorderItem Item { get; init; }

    /// <summary>Gets the zero-based index the item occupied before the move.</summary>
    public required int OldIndex { get; init; }

    /// <summary>Gets the zero-based index the item occupies after the move.</summary>
    public required int NewIndex { get; init; }
}
