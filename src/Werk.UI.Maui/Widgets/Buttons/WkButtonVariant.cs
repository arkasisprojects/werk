namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Visual emphasis variants supported by <see cref="WkButton"/> and <see cref="WkSplitButton"/>.
/// </summary>
public enum WkButtonVariant
{
    /// <summary>
    /// High-emphasis filled button using primary background and on-primary foreground colors.
    /// </summary>
    Primary = 0,

    /// <summary>
    /// Medium-emphasis filled button using secondary container and on-secondary-container colors.
    /// </summary>
    Secondary,

    /// <summary>
    /// Medium-emphasis transparent button framed with an outline border that strengthens on hover or press.
    /// </summary>
    Outlined,

    /// <summary>
    /// Low-emphasis button without a background or border, displaying primary-colored text and icon.
    /// </summary>
    Ghost,

    /// <summary>
    /// High-emphasis filled button using error background and on-error foreground colors for destructive actions.
    /// </summary>
    Destructive,
}
