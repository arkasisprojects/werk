using System;
using System.Threading;
using Microsoft.Extensions.Options;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;

namespace Werk.UI.Maui.Theme;

internal sealed partial class WkPaletteHotReloadBinding : IDisposable
{
    private readonly IDisposable? _subscription;
    private int _disposed;

    public WkPaletteHotReloadBinding(
        IOptionsMonitor<WkColorPalette> optionsMonitor,
        AppTheme initialTheme
    )
    {
        Theme = new(initialTheme, optionsMonitor.CurrentValue);
        _subscription = optionsMonitor.OnChange(OnPaletteChanged);
    }

    public ThemeResourceDictionary Theme { get; }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _subscription?.Dispose();
        }
    }

    private void OnPaletteChanged(WkColorPalette palette, string? name)
    {
        if (
            Volatile.Read(ref _disposed) != 0
            || !string.Equals(
                name ?? Options.DefaultName,
                Options.DefaultName,
                StringComparison.Ordinal
            )
        )
        {
            return;
        }

        IDispatcher? dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is { IsDispatchRequired: true })
        {
            _ = dispatcher.Dispatch(() =>
            {
                if (Volatile.Read(ref _disposed) == 0)
                {
                    Theme.Palette = palette;
                }
            });
            return;
        }

        Theme.Palette = palette;
    }
}
