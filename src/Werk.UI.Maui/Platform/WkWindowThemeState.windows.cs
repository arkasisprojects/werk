using Microsoft.UI.Xaml;
using WinUiColor = Windows.UI.Color;
using WinUiSolidColorBrush = Microsoft.UI.Xaml.Media.SolidColorBrush;

namespace Werk.UI.Maui.Platform;

/// <summary>
/// Per-window theme tracking state and reusable WinUI brushes maintained by <see cref="WkWindowThemeSync"/> on Windows.
/// </summary>
public sealed partial class WkWindowThemeState
{
    /// <summary>
    /// Gets or sets a value indicating whether the associated window has closed.
    /// </summary>
    public bool IsClosed { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the associated window is currently deactivated.
    /// </summary>
    public bool IsDeactivated { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="LastActivatedTimestamp"/> holds a recorded timestamp.
    /// </summary>
    public bool HasActivationTimestamp { get; set; }

    /// <summary>
    /// Gets or sets the timestamp recorded when the associated window was last activated.
    /// </summary>
    public long LastActivatedTimestamp { get; set; }

    /// <summary>
    /// Gets or sets the native Win32 window handle (<c>HWND</c>) for the associated window.
    /// </summary>
    public nint Hwnd { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="Microsoft.Maui.ApplicationModel.AppTheme"/> queued to be applied to the window.
    /// </summary>
    public Microsoft.Maui.ApplicationModel.AppTheme PendingTheme { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="PendingTheme"/> has not yet been applied.
    /// </summary>
    public bool ApplyPending { get; set; }

    /// <summary>
    /// Gets or sets the root <see cref="FrameworkElement"/> currently monitored for load events.
    /// </summary>
    public FrameworkElement? TrackedRoot { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="RoutedEventHandler"/> attached to <see cref="TrackedRoot"/>.
    /// </summary>
    public RoutedEventHandler? RootLoadedHandler { get; set; }

    /// <summary>
    /// Gets the reusable brush representing the window title foreground color.
    /// </summary>
    public WinUiSolidColorBrush TitleBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush representing muted foreground text or inactive caption chrome.
    /// </summary>
    public WinUiSolidColorBrush MutedBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.Surface"/> token.
    /// </summary>
    public WinUiSolidColorBrush SurfaceBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.SurfaceContainerLow"/> token.
    /// </summary>
    public WinUiSolidColorBrush SurfaceContainerLowBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.SurfaceContainer"/> token.
    /// </summary>
    public WinUiSolidColorBrush SurfaceContainerBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush representing hover state-layer background tint.
    /// </summary>
    public WinUiSolidColorBrush HoverBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush representing pressed state-layer background tint.
    /// </summary>
    public WinUiSolidColorBrush PressedBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.Primary"/> token.
    /// </summary>
    public WinUiSolidColorBrush PrimaryBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.SecondaryContainer"/> token.
    /// </summary>
    public WinUiSolidColorBrush SecondaryContainerBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.OnSecondaryContainer"/> token.
    /// </summary>
    public WinUiSolidColorBrush OnSecondaryContainerBrush { get; } = new();

    /// <summary>
    /// Gets the reusable brush mapped to the <see cref="Theme.ColorKeys.OutlineVariant"/> token.
    /// </summary>
    public WinUiSolidColorBrush OutlineVariantBrush { get; } = new();

    /// <summary>
    /// Gets a reusable fully transparent brush (<c>#00000000</c>).
    /// </summary>
    public WinUiSolidColorBrush TransparentBrush { get; } = new(WinUiColor.FromArgb(0, 0, 0, 0));
}
