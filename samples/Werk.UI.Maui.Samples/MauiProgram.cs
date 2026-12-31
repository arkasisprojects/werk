using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;

namespace Werk.UI.Maui.Samples;

public static partial class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        return MauiApp
            .CreateBuilder()
            .UseMauiApp<SamplesApp>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMarkup()
            .UseWerkUI()
            .Build();
    }
}
