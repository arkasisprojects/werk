namespace Werk.UI.Maui.Platform;

/// <summary>
/// Platform registration entry point for Werk.UI.Maui effects view handlers.
/// </summary>
public static partial class WkEffectsViewPlatform
{
    /// <summary>
    /// Registers any platform-specific effects view handler configuration required by the current target framework.
    /// </summary>
    public static void RegisterHandler()
    {
        RegisterPlatformHandler();
    }

    static partial void RegisterPlatformHandler();
}
