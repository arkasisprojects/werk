namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Layout variants supported by <see cref="WkGauge"/> and <see cref="WkGaugeDrawable"/>.
/// </summary>
public enum WkGaugeVariant
{
    /// <summary>
    /// Renders a 270-degree circular arc gauge with a centered value label.
    /// </summary>
    Circular = 0,

    /// <summary>
    /// Renders a horizontal linear track gauge with a thumb marker and optional bounds labels.
    /// </summary>
    Linear,
}
