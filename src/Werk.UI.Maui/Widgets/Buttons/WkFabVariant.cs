namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Layout variants supported by <see cref="WkFab"/>.
/// </summary>
public enum WkFabVariant
{
    /// <summary>
    /// Fixed-size rounded square floating action button displaying only an icon.
    /// </summary>
    Standard = 0,

    /// <summary>
    /// Pill-shaped floating action button displaying an icon alongside <see cref="WkFab.Text"/> when non-whitespace.
    /// </summary>
    Extended,
}
