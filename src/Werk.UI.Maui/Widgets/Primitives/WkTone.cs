namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Semantic color tone roles mapped to theme resource keys by <see cref="WkToneResources"/>.
/// </summary>
public enum WkTone
{
    /// <summary>
    /// Neutral default surface foreground tone.
    /// </summary>
    Default = 0,

    /// <summary>
    /// Primary brand accent tone.
    /// </summary>
    Primary,

    /// <summary>
    /// Secondary accent tone.
    /// </summary>
    Secondary,

    /// <summary>
    /// Tertiary accent tone.
    /// </summary>
    Tertiary,

    /// <summary>
    /// Subdued supporting text and icon tone.
    /// </summary>
    Muted,

    /// <summary>
    /// High-contrast foreground tone intended for placement on primary-colored surfaces.
    /// </summary>
    OnPrimary,

    /// <summary>
    /// Informational status tone.
    /// </summary>
    Info,

    /// <summary>
    /// Positive or success status tone.
    /// </summary>
    Success,

    /// <summary>
    /// Caution or warning status tone.
    /// </summary>
    Warning,

    /// <summary>
    /// Error or destructive status tone.
    /// </summary>
    Error,
}
