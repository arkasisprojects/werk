namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Specifies the preferred placement of an anchored overlay popup relative to its anchor view.
/// </summary>
public enum WkActionMenuPlacement
{
    /// <summary>
    /// Automatically selects above or below based on available viewport space and aligns to the left edge when right-side space is insufficient.
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Positions the popup below the anchor view.
    /// </summary>
    Bottom = 1,

    /// <summary>
    /// Positions the popup above the anchor view.
    /// </summary>
    Top = 2,

    /// <summary>
    /// Positions the popup to the left of the anchor view.
    /// </summary>
    Left = 3,

    /// <summary>
    /// Positions the popup to the right of the anchor view.
    /// </summary>
    Right = 4,

    /// <summary>
    /// Positions the popup below the anchor view, aligned to its left edge.
    /// </summary>
    BottomLeft = 5,

    /// <summary>
    /// Positions the popup below the anchor view, aligned to its right edge.
    /// </summary>
    BottomRight = 6,

    /// <summary>
    /// Positions the popup above the anchor view, aligned to its left edge.
    /// </summary>
    TopLeft = 7,

    /// <summary>
    /// Positions the popup above the anchor view, aligned to its right edge.
    /// </summary>
    TopRight = 8,
}
