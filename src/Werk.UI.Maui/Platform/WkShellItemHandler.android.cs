using System.ComponentModel;
using Android.Content.Res;
using AndroidX.ViewPager2.Widget;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Platform;

/// <summary>
/// Android <see cref="ShellItemHandler"/> that keeps the bottom navigation bar's active indicator pill tinted with <see cref="ColorKeys.PrimaryContainer"/> on theme and tab changes.
/// </summary>
public sealed partial class WkShellItemHandler : ShellItemHandler
{
    private Shell? _trackedShell;
    private bool _isConnected;

    /// <inheritdoc />
    protected override void ConnectHandler(ViewPager2 platformView)
    {
        base.ConnectHandler(platformView);
        _isConnected = true;

        ThemeResourceDictionary.ActiveThemeChanged += OnActiveThemeChanged;

        if (VirtualView?.Parent is Shell shell)
        {
            _trackedShell = shell;
            _trackedShell.PropertyChanged += OnShellPropertyChanged;
        }

        ApplyActiveIndicatorColor();
        platformView.Post(() =>
        {
            if (_isConnected)
            {
                ApplyActiveIndicatorColor();
            }
        });
    }

    /// <inheritdoc />
    protected override void DisconnectHandler(ViewPager2 platformView)
    {
        _isConnected = false;

        ThemeResourceDictionary.ActiveThemeChanged -= OnActiveThemeChanged;
        _trackedShell?.PropertyChanged -= OnShellPropertyChanged;
        _trackedShell = null;

        base.DisconnectHandler(platformView);
    }

    /// <inheritdoc />
    protected override void OnSectionChanged(ShellSection shellSection, bool animate)
    {
        base.OnSectionChanged(shellSection, animate);
        ApplyActiveIndicatorColor();
    }

    private void OnActiveThemeChanged(object? sender, AppTheme e)
    {
        ApplyActiveIndicatorColor();
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName == Shell.TabBarForegroundColorProperty.PropertyName
            || e.PropertyName == Shell.TabBarBackgroundColorProperty.PropertyName
            || e.PropertyName == Shell.TabBarIsVisibleProperty.PropertyName
            || e.PropertyName == nameof(Shell.CurrentItem)
        )
        {
            ApplyActiveIndicatorColor();
        }
    }

    private void ApplyActiveIndicatorColor()
    {
        if (
            BottomNavigationView is { } bottomNavigation
            && Application.Current?.Resources.TryGetValue(
                ColorKeys.PrimaryContainer,
                out object? rawColor
            ) == true
            && rawColor is Color indicatorColor
        )
        {
            bottomNavigation.ItemActiveIndicatorColor = ColorStateList.ValueOf(
                indicatorColor.ToPlatform()
            );
        }
    }
}
