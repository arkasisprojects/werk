using System;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Samples;

public sealed partial class SamplesApp : Application, IDisposable
{
    private static readonly WkColorPalette _emeraldPalette = new()
    {
        Light = WkColorPalette.DefaultLight with
        {
            Primary = Color.FromRgb(0x04, 0x78, 0x57),
            OnPrimary = Colors.White,
            PrimaryContainer = Color.FromRgb(0xD1, 0xFA, 0xE5),
            OnPrimaryContainer = Color.FromRgb(0x06, 0x4E, 0x3B),
            Secondary = Color.FromRgb(0x0F, 0x76, 0x6E),
            OnSecondary = Colors.White,
            SecondaryContainer = Color.FromRgb(0xCC, 0xFB, 0xF1),
            OnSecondaryContainer = Color.FromRgb(0x13, 0x4E, 0x4A),
            InversePrimary = Color.FromRgb(0x6E, 0xE7, 0xB7),
            SurfaceTint = Color.FromRgb(0x04, 0x78, 0x57),
        },
        Dark = WkColorPalette.DefaultDark with
        {
            Primary = Color.FromRgb(0x34, 0xD3, 0x99),
            OnPrimary = Color.FromRgb(0x06, 0x4E, 0x3B),
            PrimaryContainer = Color.FromRgb(0x06, 0x5F, 0x46),
            OnPrimaryContainer = Color.FromRgb(0xD1, 0xFA, 0xE5),
            Secondary = Color.FromRgb(0x2D, 0xD4, 0xBF),
            OnSecondary = Color.FromRgb(0x13, 0x4E, 0x4A),
            SecondaryContainer = Color.FromRgb(0x11, 0x5E, 0x59),
            OnSecondaryContainer = Color.FromRgb(0xCC, 0xFB, 0xF1),
            InversePrimary = Color.FromRgb(0x04, 0x78, 0x57),
            SurfaceTint = Color.FromRgb(0x34, 0xD3, 0x99),
        },
    };

    private static readonly WkColorPalette _sunsetPalette = new()
    {
        Light = WkColorPalette.DefaultLight with
        {
            Primary = Color.FromRgb(0xC2, 0x41, 0x0C),
            OnPrimary = Colors.White,
            PrimaryContainer = Color.FromRgb(0xFF, 0xED, 0xD5),
            OnPrimaryContainer = Color.FromRgb(0x7C, 0x2D, 0x12),
            Secondary = Color.FromRgb(0xB4, 0x53, 0x09),
            OnSecondary = Colors.White,
            SecondaryContainer = Color.FromRgb(0xFE, 0xF3, 0xC7),
            OnSecondaryContainer = Color.FromRgb(0x78, 0x35, 0x0F),
            InversePrimary = Color.FromRgb(0xFD, 0xBA, 0x74),
            SurfaceTint = Color.FromRgb(0xC2, 0x41, 0x0C),
        },
        Dark = WkColorPalette.DefaultDark with
        {
            Primary = Color.FromRgb(0xFB, 0x92, 0x3C),
            OnPrimary = Color.FromRgb(0x7C, 0x2D, 0x12),
            PrimaryContainer = Color.FromRgb(0x9A, 0x34, 0x12),
            OnPrimaryContainer = Color.FromRgb(0xFF, 0xED, 0xD5),
            Secondary = Color.FromRgb(0xFB, 0xBF, 0x24),
            OnSecondary = Color.FromRgb(0x78, 0x35, 0x0F),
            SecondaryContainer = Color.FromRgb(0x92, 0x40, 0x0E),
            OnSecondaryContainer = Color.FromRgb(0xFE, 0xF3, 0xC7),
            InversePrimary = Color.FromRgb(0xC2, 0x41, 0x0C),
            SurfaceTint = Color.FromRgb(0xFB, 0x92, 0x3C),
        },
    };

    private readonly ThemeResourceDictionary _themeResources;
    private readonly SamplesShellPage _controlsPage;
    private readonly SamplesShell _shell;
    private Window? _mainWindow;
    private string _paletteName = "default";

    public SamplesApp()
    {
        _themeResources = new ThemeResourceDictionary
        {
            Theme = AppTheme.Light,
            Palette = WkColorPalette.Default,
        };

        Resources = new ResourceDictionary
        {
            MergedDictionaries = { _themeResources, new WkDesignSystemStyles() },
        };

        UserAppTheme = AppTheme.Light;
        _controlsPage = new SamplesShellPage(SetTheme, () => _themeResources.Theme);
        _shell = new SamplesShell(
            _controlsPage,
            SetTheme,
            () => _themeResources.Theme,
            SetPalette,
            () => _paletteName
        );
    }

    public void Dispose()
    {
        OnPlatformWindowDestroying();
        GC.SuppressFinalize(this);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        if (_mainWindow is not null)
        {
            return _mainWindow;
        }

        Window window = new(_shell) { Title = "Werk.UI.Maui Samples" };
        window.Created += OnWindowCreated;
        window.Destroying += OnWindowDestroying;
        _mainWindow = window;
        return window;
    }

    partial void OnPlatformWindowCreated(Window window);

    partial void OnPlatformWindowDestroying();

    private void SetTheme(AppTheme theme)
    {
        AppTheme effective = theme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;
        UserAppTheme = effective;
        _themeResources.Theme = effective;
        _shell.RefreshPresentation();
    }

    private void SetPalette(string name)
    {
        string normalized = string.IsNullOrWhiteSpace(name)
            ? "default"
            : name.Trim().ToLowerInvariant();
        WkColorPalette next = normalized switch
        {
            "emerald" => _emeraldPalette,
            "sunset" => _sunsetPalette,
            _ => WkColorPalette.Default,
        };
        _paletteName = normalized is "emerald" or "sunset" ? normalized : "default";
        _themeResources.Palette = next;
        _shell.RefreshPresentation();
    }

    private void OnWindowCreated(object? sender, EventArgs e)
    {
        if (_mainWindow is { } window)
        {
            OnPlatformWindowCreated(window);
        }
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        OnPlatformWindowDestroying();
        if (_mainWindow is not null)
        {
            _mainWindow.Created -= OnWindowCreated;
            _mainWindow.Destroying -= OnWindowDestroying;
            _mainWindow = null;
        }
    }
}
