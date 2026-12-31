namespace Werk.UI.Maui.Theme;

/// <summary>
/// Paired light and dark <see cref="WkColorScheme"/> definitions consumed by <see cref="ThemeResourceDictionary"/>.
/// </summary>
public sealed partial record class WkColorPalette
{
    /// <summary>Gets the light-theme color scheme. Defaults to <see cref="DefaultLight"/>.</summary>
    public WkColorScheme Light { get; init; } = DefaultLight;

    /// <summary>Gets the dark-theme color scheme. Defaults to <see cref="DefaultDark"/>.</summary>
    public WkColorScheme Dark { get; init; } = DefaultDark;
}
