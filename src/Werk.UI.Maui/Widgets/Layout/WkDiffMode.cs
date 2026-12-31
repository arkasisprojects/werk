namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Display layout mode for <see cref="WkDiffViewer"/>.
/// </summary>
public enum WkDiffMode
{
    /// <summary>
    /// Selects <see cref="Unified"/> below the medium width breakpoint and <see cref="SideBySide"/> otherwise.
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Displays original and modified lines interleaved in a single column with dual line-number gutters.
    /// </summary>
    Unified = 1,

    /// <summary>
    /// Displays original and modified lines in parallel left and right columns.
    /// </summary>
    SideBySide = 2,
}
