namespace Werk.UI.Maui.Platform;

/// <summary>
/// Platform registration entry point for synchronizing native window chrome with the active <see cref="Theme.ThemeResourceDictionary"/> theme.
/// </summary>
public static partial class WkWindowThemeSync
{
    /// <summary>
    /// Registers platform-specific window handler hooks that keep native window theming in sync with the app theme.
    /// </summary>
    public static void RegisterHandler()
    {
        RegisterPlatformHandler();
    }

    static partial void RegisterPlatformHandler();
}
