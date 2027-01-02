namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Rendering style for <see cref="WkSparkline"/>.
/// </summary>
public enum WkSparklineVariant
{
    /// <summary>
    /// Renders a continuous stroked line connecting consecutive values.
    /// </summary>
    Line = 0,

    /// <summary>
    /// Renders a stroked line with a translucent fill beneath it down to the baseline.
    /// </summary>
    Area = 1,

    /// <summary>
    /// Renders a sequence of compact rounded vertical bars.
    /// </summary>
    Bar = 2,
}
