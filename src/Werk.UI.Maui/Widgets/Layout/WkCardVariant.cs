namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Visual surface style for <see cref="WkCard"/>.
/// </summary>
public enum WkCardVariant
{
    /// <summary>
    /// Flat surface framed by a hairline outline stroke.
    /// </summary>
    Outlined = 0,

    /// <summary>
    /// Tonal filled surface without an outline stroke when enabled.
    /// </summary>
    Filled,

    /// <summary>
    /// Raised surface with elevation level 1 when enabled and no outline stroke.
    /// </summary>
    Elevated,
}
