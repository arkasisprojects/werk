using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Windows.Graphics;
using WinRT.Interop;
using WinUiWindow = Microsoft.UI.Xaml.Window;

namespace Werk.UI.Maui.Samples;

public sealed partial class SamplesApp
{
    private HarnessBridge? _bridge;

    partial void OnPlatformWindowCreated(Window window)
    {
        if (window.Handler?.PlatformView is not WinUiWindow platformWindow)
        {
            return;
        }

        platformWindow.AppWindow?.MoveAndResize(new RectInt32(80, 60, 1280, 860));
        nint hwnd = WindowNative.GetWindowHandle(platformWindow);
        Win32CaptureAndInput.BringToFront(hwnd);

        _bridge?.Dispose();
        _bridge = new HarnessBridge(
            window,
            platformWindow,
            hwnd,
            _shell,
            _controlsPage,
            SetTheme,
            () => _themeResources.Theme,
            SetPalette,
            () => _paletteName
        );
        _bridge.Start();
    }

    partial void OnPlatformWindowDestroying()
    {
        _bridge?.Dispose();
        _bridge = null;
    }
}
