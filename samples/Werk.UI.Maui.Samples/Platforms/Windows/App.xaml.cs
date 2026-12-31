using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace Werk.UI.Maui.Samples.Platforms.Windows;

public sealed partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }
}
