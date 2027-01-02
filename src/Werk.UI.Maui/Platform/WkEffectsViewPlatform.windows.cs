using System.Threading;
using Microsoft.Maui;
using Microsoft.Maui.Handlers;
using SfEffectsView = Syncfusion.Maui.Toolkit.EffectsView.SfEffectsView;
using WinUiColors = Microsoft.UI.Colors;
using WinUiPanel = Microsoft.UI.Xaml.Controls.Panel;
using WinUiSolidColorBrush = Microsoft.UI.Xaml.Media.SolidColorBrush;

namespace Werk.UI.Maui.Platform;

public static partial class WkEffectsViewPlatform
{
    private static int _registered;

    static partial void RegisterPlatformHandler()
    {
        if (Interlocked.Exchange(ref _registered, 1) != 0)
        {
            return;
        }

        ViewHandler.ViewMapper.AppendToMapping(
            nameof(IView.InputTransparent),
            ConfigureEffectsView
        );
        ViewHandler.ViewMapper.AppendToMapping(nameof(IView.Background), ConfigureEffectsView);
    }

    private static void ConfigureEffectsView(IViewHandler handler, IView view)
    {
        if (view is not SfEffectsView effectsView || handler.PlatformView is not WinUiPanel panel)
        {
            return;
        }

        panel.AllowFocusOnInteraction = false;
        panel.UseSystemFocusVisuals = true;

        if (!effectsView.InputTransparent)
        {
            panel.Background ??= new WinUiSolidColorBrush(WinUiColors.Transparent);
        }
        else if (panel.Background is WinUiSolidColorBrush brush && brush.Color.A == 0)
        {
            panel.Background = null;
        }
    }
}
