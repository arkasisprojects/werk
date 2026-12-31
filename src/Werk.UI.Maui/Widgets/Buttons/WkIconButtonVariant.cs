namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Visual container variants supported by <see cref="WkIconButton"/>.
/// </summary>
public enum WkIconButtonVariant
{
    /// <summary>
    /// Transparent icon-only button without a background fill or border.
    /// </summary>
    Standard = 0,

    /// <summary>
    /// High-emphasis button with a solid toned background and contrasting icon color.
    /// </summary>
    Filled,

    /// <summary>
    /// Medium-emphasis button with a container-toned background and matching on-container icon color.
    /// </summary>
    Tonal,

    /// <summary>
    /// Medium-emphasis transparent button framed with an outline border that strengthens on hover or press.
    /// </summary>
    Outlined,
}
