using System.Diagnostics.CodeAnalysis;
using Foundation;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace Werk.UI.Maui.Samples.Platforms.MacCatalyst;

[SuppressMessage(
    "Naming",
    "CA1711",
    Justification = "The AppDelegate class is required by the MacCatalyst platform and cannot be renamed."
)]
[Register("AppDelegate")]
public sealed partial class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }
}
