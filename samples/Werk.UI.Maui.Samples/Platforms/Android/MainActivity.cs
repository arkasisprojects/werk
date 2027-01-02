using Android.App;
using Android.Content.PM;
using Android.Views;
using Microsoft.Maui;

namespace Werk.UI.Maui.Samples.Platforms.Android;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density
        | ConfigChanges.Keyboard
        | ConfigChanges.KeyboardHidden
        | ConfigChanges.Navigation,
    WindowSoftInputMode = SoftInput.AdjustResize
)]
public sealed partial class MainActivity : MauiAppCompatActivity;
