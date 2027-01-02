using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using MauiApp = Microsoft.Maui.Controls.Application;
using MauiShell = Microsoft.Maui.Controls.Shell;
using MauiShellHandler = Microsoft.Maui.Controls.Handlers.ShellHandler;
using WinUiAppBarButton = Microsoft.UI.Xaml.Controls.AppBarButton;
using WinUiBorder = Microsoft.UI.Xaml.Controls.Border;
using WinUiColor = Windows.UI.Color;
using WinUiCommandBar = Microsoft.UI.Xaml.Controls.CommandBar;
using WinUiFrame = Microsoft.UI.Xaml.Controls.Frame;
using WinUiGrid = Microsoft.UI.Xaml.Controls.Grid;
using WinUiICommandBarElement = Microsoft.UI.Xaml.Controls.ICommandBarElement;
using WinUiNavigationView = Microsoft.UI.Xaml.Controls.NavigationView;
using WinUiRectangle = Microsoft.UI.Xaml.Shapes.Rectangle;
using WinUiResourceDictionary = Microsoft.UI.Xaml.ResourceDictionary;
using WinUiScrollViewer = Microsoft.UI.Xaml.Controls.ScrollViewer;
using WinUiSplitView = Microsoft.UI.Xaml.Controls.SplitView;
using WinUiTextBlock = Microsoft.UI.Xaml.Controls.TextBlock;
using WinUiThickness = Microsoft.UI.Xaml.Thickness;
using WinUiWindow = Microsoft.UI.Xaml.Window;

namespace Werk.UI.Maui.Platform;

public static partial class WkWindowThemeSync
{
    private static readonly TimeSpan ActivationBringIntoViewSuppression = TimeSpan.FromMilliseconds(
        500
    );
    private static readonly ConditionalWeakTable<WinUiWindow, WkWindowThemeState> _trackedWindows =
    [];
    private static readonly ConditionalWeakTable<XamlRoot, WkWindowThemeState> _statesByXamlRoot =
    [];
    private static readonly ConditionalWeakTable<
        WinUiScrollViewer,
        UIElement
    > _trackedScrollContents = [];

    private static int _registered;

    static partial void RegisterPlatformHandler()
    {
        if (Interlocked.Exchange(ref _registered, 1) != 0)
        {
            return;
        }

        ThemeResourceDictionary.ActiveThemeChanged += OnActiveThemeChanged;
        WindowHandler.Mapper.AppendToMapping(nameof(IWindow.Content), static (handler, _) =>
            AttachWindow(handler.PlatformView)
        );
        WindowHandler.Mapper.AppendToMapping(nameof(IWindow.Title), static (handler, _) =>
            AttachWindow(handler.PlatformView)
        );
        MauiShellHandler.Mapper.AppendToMapping(
            nameof(MauiShell.FlyoutBehavior),
            static (handler, _) => AttachFromHandler(handler)
        );
        MauiShellHandler.Mapper.AppendToMapping(
            nameof(MauiShell.FlyoutIsPresented),
            static (handler, _) => AttachFromHandler(handler)
        );
        ScrollViewHandler.Mapper.AppendToMapping(nameof(IScrollView.Content), static (handler, _) =>
            ConfigureScrollViewer(handler.PlatformView)
        );
        ToolbarHandler.Mapper.AppendToMapping("ToolbarItems", static (_, _) =>
            EnqueueApplyTrackedWindows()
        );
        ToolbarHandler.Mapper.AppendToMapping("BarTextColor", static (_, _) =>
            EnqueueApplyTrackedWindows()
        );
    }

    private static void OnActiveThemeChanged(object? sender, AppTheme effectiveTheme)
    {
        EnqueueApplyTrackedWindows(effectiveTheme);
    }

    private static void EnqueueApplyTrackedWindows(AppTheme? themeOverride = null)
    {
        AppTheme effectiveTheme = themeOverride ?? ResolveEffectiveTheme();
        foreach (KeyValuePair<WinUiWindow, WkWindowThemeState> entry in _trackedWindows)
        {
            if (!entry.Value.IsClosed)
            {
                EnqueueApply(entry.Key, entry.Value, effectiveTheme);
            }
        }
    }

    private static void AttachFromHandler(MauiShellHandler handler)
    {
        if (
            handler.VirtualView?.Window?.Handler?.PlatformView is WinUiWindow platformWindow
            && _trackedWindows.TryGetValue(platformWindow, out WkWindowThemeState? state)
            && !state.IsClosed
        )
        {
            EnqueueApply(platformWindow, state, ResolveEffectiveTheme());
        }
    }

    private static void EnqueueApply(
        WinUiWindow platformWindow,
        WkWindowThemeState state,
        AppTheme theme
    )
    {
        state.PendingTheme = theme;
        if (state.IsClosed || state.ApplyPending)
        {
            return;
        }

        state.ApplyPending = true;
        if (
            !platformWindow.DispatcherQueue.TryEnqueue(() =>
            {
                state.ApplyPending = false;
                if (!state.IsClosed)
                {
                    ApplyWindowTheme(platformWindow, state, state.PendingTheme);
                }
            })
        )
        {
            state.ApplyPending = false;
        }
    }

    private static void AttachWindow(WinUiWindow platformWindow)
    {
        WkWindowThemeState state = _trackedWindows.GetValue(
            platformWindow,
            static _ => new WkWindowThemeState()
        );
        if (state.IsClosed)
        {
            return;
        }

        state.Hwnd = WinRT.Interop.WindowNative.GetWindowHandle(platformWindow);

        if (state.RootLoadedHandler is null)
        {
            void OnWindowActivated(object sender, WindowActivatedEventArgs args)
            {
                TrackXamlRoot(platformWindow.Content as FrameworkElement, state);
                if (args.WindowActivationState == WindowActivationState.Deactivated)
                {
                    state.IsDeactivated = true;
                    return;
                }

                state.IsDeactivated = false;
                state.LastActivatedTimestamp = TimeProvider.System.GetTimestamp();
                state.HasActivationTimestamp = true;
            }

            void OnRootLoaded(object sender, RoutedEventArgs args)
            {
                TrackXamlRoot(platformWindow.Content as FrameworkElement, state);
                EnqueueApply(platformWindow, state, ResolveEffectiveTheme());
            }

            void OnClosed(object sender, WindowEventArgs args)
            {
                state.IsClosed = true;
                platformWindow.Activated -= OnWindowActivated;
                if (state.TrackedRoot?.XamlRoot is { } xamlRoot)
                {
                    _ = _statesByXamlRoot.Remove(xamlRoot);
                }

                if (state.TrackedRoot is not null && state.RootLoadedHandler is not null)
                {
                    state.TrackedRoot.Loaded -= state.RootLoadedHandler;
                }

                state.TrackedRoot = null;
                state.RootLoadedHandler = null;
                platformWindow.Closed -= OnClosed;
                _ = _trackedWindows.Remove(platformWindow);
            }

            state.RootLoadedHandler = OnRootLoaded;
            platformWindow.Activated += OnWindowActivated;
            platformWindow.Closed += OnClosed;
        }

        FrameworkElement? currentRoot = platformWindow.Content as FrameworkElement;
        if (!ReferenceEquals(currentRoot, state.TrackedRoot))
        {
            if (state.TrackedRoot is not null && state.RootLoadedHandler is not null)
            {
                state.TrackedRoot.Loaded -= state.RootLoadedHandler;
            }

            state.TrackedRoot = currentRoot;
            if (currentRoot is not null && state.RootLoadedHandler is not null)
            {
                currentRoot.Loaded += state.RootLoadedHandler;
            }

            EnqueueApply(platformWindow, state, ResolveEffectiveTheme());
        }

        TrackXamlRoot(currentRoot, state);
        ApplyWindowTheme(platformWindow, state, ResolveEffectiveTheme());
    }

    private static void ApplyWindowTheme(
        WinUiWindow platformWindow,
        WkWindowThemeState state,
        AppTheme effective
    )
    {
        bool isDark = effective == AppTheme.Dark;
        WkColorScheme fallback = isDark ? WkColorPalette.DefaultDark : WkColorPalette.DefaultLight;

        WinUiColor fg = WkToneResources
            .ResolveColor(ColorKeys.OnSurface, fallback.OnSurface)
            .ToWindowsColor();
        WinUiColor muted = WkToneResources
            .ResolveColor(ColorKeys.OnSurfaceVariant, fallback.OnSurfaceVariant)
            .ToWindowsColor();
        WinUiColor hoverBg = WkToneResources
            .ResolveColor(ColorKeys.SurfaceContainerHigh, fallback.SurfaceContainerHigh)
            .ToWindowsColor();
        WinUiColor pressedBg = WkToneResources
            .ResolveColor(ColorKeys.SurfaceContainerHighest, fallback.SurfaceContainerHighest)
            .ToWindowsColor();
        WinUiColor transparent = WinUiColor.FromArgb(0, 0, 0, 0);

        state.TitleBrush.Color = fg;
        state.MutedBrush.Color = muted;
        state.SurfaceBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.Surface, fallback.Surface)
            .ToWindowsColor();
        state.SurfaceContainerLowBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.SurfaceContainerLow, fallback.SurfaceContainerLow)
            .ToWindowsColor();
        state.SurfaceContainerBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.SurfaceContainer, fallback.SurfaceContainer)
            .ToWindowsColor();
        state.HoverBrush.Color = hoverBg;
        state.PressedBrush.Color = pressedBg;
        state.PrimaryBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.Primary, fallback.Primary)
            .ToWindowsColor();
        state.SecondaryContainerBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.SecondaryContainer, fallback.SecondaryContainer)
            .ToWindowsColor();
        state.OnSecondaryContainerBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.OnSecondaryContainer, fallback.OnSecondaryContainer)
            .ToWindowsColor();
        state.OutlineVariantBrush.Color = WkToneResources
            .ResolveColor(ColorKeys.OutlineVariant, fallback.OutlineVariant)
            .ToWindowsColor();

        if (platformWindow.Content is FrameworkElement rootElement)
        {
            rootElement.Resources["WindowCaptionForeground"] = state.TitleBrush;
            rootElement.Resources["WindowCaptionForegroundDisabled"] = state.MutedBrush;
            ApplyNavigationViewResources(rootElement.Resources, state);
            ApplyCommandBarResources(rootElement.Resources, state);
            rootElement.RequestedTheme = isDark ? ElementTheme.Dark : ElementTheme.Light;

            string? windowTitle = platformWindow.AppWindow?.Title ?? platformWindow.Title;
            ApplyVisualTree(rootElement, state, windowTitle, insideTitleBar: false);
        }

        if (
            platformWindow.AppWindow?.TitleBar is { } titleBar
            && AppWindowTitleBar.IsCustomizationSupported()
        )
        {
            titleBar.ForegroundColor = fg;
            titleBar.InactiveForegroundColor = muted;
            titleBar.ButtonBackgroundColor = transparent;
            titleBar.ButtonInactiveBackgroundColor = transparent;
            titleBar.ButtonForegroundColor = fg;
            titleBar.ButtonInactiveForegroundColor = muted;
            titleBar.ButtonHoverForegroundColor = fg;
            titleBar.ButtonHoverBackgroundColor = hoverBg;
            titleBar.ButtonPressedForegroundColor = fg;
            titleBar.ButtonPressedBackgroundColor = pressedBg;
        }
    }

    private static void ApplyNavigationViewResources(
        WinUiResourceDictionary resources,
        WkWindowThemeState state
    )
    {
        resources["NavigationViewContentGridBorderBrush"] = state.TransparentBrush;
        resources["NavigationViewContentGridBorderThickness"] = new WinUiThickness(0);
        resources["NavigationViewDefaultPaneBackground"] = state.SurfaceContainerLowBrush;
        resources["NavigationViewExpandedPaneBackground"] = state.SurfaceContainerLowBrush;
        resources["NavigationViewTopPaneBackground"] = state.SurfaceContainerBrush;
        resources["NavigationViewSelectionIndicatorForeground"] = state.PrimaryBrush;
        resources["NavigationViewItemBackgroundSelected"] = state.SecondaryContainerBrush;
        resources["NavigationViewItemBackgroundSelectedPointerOver"] =
            state.SecondaryContainerBrush;
        resources["NavigationViewItemBackgroundSelectedPressed"] = state.SecondaryContainerBrush;
        resources["NavigationViewItemForegroundSelected"] = state.OnSecondaryContainerBrush;
        resources["NavigationViewItemForegroundSelectedPointerOver"] =
            state.OnSecondaryContainerBrush;
        resources["NavigationViewItemForeground"] = state.TitleBrush;
        resources["NavigationViewItemForegroundPointerOver"] = state.TitleBrush;
        resources["NavigationViewItemBackgroundPointerOver"] = state.HoverBrush;
        resources["NavigationViewItemBackgroundPressed"] = state.PressedBrush;
        resources["FocusVisualPrimaryBrush"] = state.PrimaryBrush;
        resources["FocusVisualSecondaryBrush"] = state.SurfaceBrush;
        resources["SystemControlFocusVisualPrimaryBrush"] = state.PrimaryBrush;
        resources["SystemControlFocusVisualSecondaryBrush"] = state.SurfaceBrush;
    }

    private static void ApplyCommandBarResources(
        WinUiResourceDictionary resources,
        WkWindowThemeState state
    )
    {
        resources["AppBarButtonForeground"] = state.TitleBrush;
        resources["AppBarButtonForegroundPointerOver"] = state.TitleBrush;
        resources["AppBarButtonForegroundPressed"] = state.TitleBrush;
        resources["AppBarButtonForegroundDisabled"] = state.MutedBrush;
        resources["AppBarButtonBackgroundPointerOver"] = state.HoverBrush;
        resources["AppBarButtonBackgroundPressed"] = state.PressedBrush;
        resources["CommandBarForeground"] = state.TitleBrush;
    }

    private static void ApplyAppBarButtonTheme(WinUiAppBarButton button, WkWindowThemeState state)
    {
        button.Foreground = state.TitleBrush;
        ApplyCommandBarResources(button.Resources, state);
    }

    private static void ApplyCommandBarItems(
        Windows.Foundation.Collections.IObservableVector<WinUiICommandBarElement> items,
        WkWindowThemeState state
    )
    {
        foreach (WinUiICommandBarElement item in items)
        {
            if (item is WinUiAppBarButton appBarButton)
            {
                ApplyAppBarButtonTheme(appBarButton, state);
            }
        }
    }

    private static void ApplyVisualTree(
        DependencyObject node,
        WkWindowThemeState state,
        string? windowTitle,
        bool insideTitleBar
    )
    {
        bool isTitleBarElement =
            insideTitleBar
            || (
                node is FrameworkElement fe
                && fe.Name.Contains("TitleBar", StringComparison.OrdinalIgnoreCase)
            );

        switch (node)
        {
            case WinUiTextBlock textBlock
                when string.Equals(textBlock.Name, "AppTitle", StringComparison.Ordinal)
                    || string.Equals(textBlock.Name, "WindowTitle", StringComparison.Ordinal)
                    || (
                        isTitleBarElement
                        && !string.IsNullOrEmpty(windowTitle)
                        && string.Equals(textBlock.Text, windowTitle, StringComparison.Ordinal)
                    ):
                textBlock.Foreground = state.TitleBrush;
                break;
            case WinUiNavigationView navView:
                ApplyNavigationViewResources(navView.Resources, state);
                break;
            case WinUiCommandBar commandBar:
                commandBar.Foreground = state.TitleBrush;
                ApplyCommandBarResources(commandBar.Resources, state);
                ApplyCommandBarItems(commandBar.PrimaryCommands, state);
                ApplyCommandBarItems(commandBar.SecondaryCommands, state);
                break;
            case WinUiAppBarButton appBarButton:
                ApplyAppBarButtonTheme(appBarButton, state);
                break;
            case WinUiSplitView splitView:
                splitView.PaneBackground = state.SurfaceContainerLowBrush;
                break;
            case WinUiGrid grid
                when string.Equals(grid.Name, "ContentGrid", StringComparison.Ordinal):
                grid.BorderThickness = new WinUiThickness(0);
                grid.BorderBrush = state.TransparentBrush;
                break;
            case WinUiGrid grid
                when string.Equals(grid.Name, "PaneContentGrid", StringComparison.Ordinal):
                grid.Background = state.SurfaceContainerLowBrush;
                grid.BorderBrush = state.OutlineVariantBrush;
                grid.BorderThickness =
                    grid.FlowDirection == Microsoft.UI.Xaml.FlowDirection.RightToLeft
                        ? new WinUiThickness(1, 0, 0, 0)
                        : new WinUiThickness(0, 0, 1, 0);
                break;
            case WinUiBorder border
                when string.Equals(border.Name, "ContentGrid", StringComparison.Ordinal):
                border.BorderThickness = new WinUiThickness(0);
                border.BorderBrush = state.TransparentBrush;
                break;
            case WinUiRectangle rect
                when string.Equals(rect.Name, "SelectionIndicator", StringComparison.Ordinal):
                rect.Fill = state.PrimaryBrush;
                break;
            case WinUiScrollViewer scrollViewer:
                ConfigureScrollViewer(scrollViewer);
                break;
        }

        if (!isTitleBarElement && node is WinUiFrame or ContentPanel)
        {
            return;
        }

        int childCount = VisualTreeHelper.GetChildrenCount(node);
        for (int index = 0; index < childCount; index++)
        {
            ApplyVisualTree(
                VisualTreeHelper.GetChild(node, index),
                state,
                windowTitle,
                isTitleBarElement
            );
        }
    }

    private static void ConfigureScrollViewer(WinUiScrollViewer scrollViewer)
    {
        scrollViewer.IsTabStop = false;
        scrollViewer.UseSystemFocusVisuals = false;

        if (_trackedScrollContents.TryGetValue(scrollViewer, out UIElement? previousContent))
        {
            previousContent.BringIntoViewRequested -= OnScrollViewerContentBringIntoViewRequested;
            _ = _trackedScrollContents.Remove(scrollViewer);
        }

        if (scrollViewer.Content is UIElement contentElement)
        {
            contentElement.BringIntoViewRequested += OnScrollViewerContentBringIntoViewRequested;
            _trackedScrollContents.AddOrUpdate(scrollViewer, contentElement);
        }
    }

    private static void TrackXamlRoot(FrameworkElement? element, WkWindowThemeState state)
    {
        if (element?.XamlRoot is { } xamlRoot)
        {
            _statesByXamlRoot.AddOrUpdate(xamlRoot, state);
        }
    }

    private static void OnScrollViewerContentBringIntoViewRequested(
        UIElement sender,
        BringIntoViewRequestedEventArgs args
    )
    {
        if (
            args.TargetElement is Microsoft.UI.Xaml.Controls.Control targetControl
            && targetControl.FocusState == FocusState.Unfocused
        )
        {
            args.Handled = true;
            return;
        }

        if (
            sender.XamlRoot is { } xamlRoot
            && _statesByXamlRoot.TryGetValue(xamlRoot, out WkWindowThemeState? state)
            && (
                state.IsDeactivated
                || (state.Hwnd != 0 && GetForegroundWindow() != state.Hwnd)
                || (
                    state.HasActivationTimestamp
                    && TimeProvider.System.GetElapsedTime(state.LastActivatedTimestamp)
                        < ActivationBringIntoViewSuppression
                )
            )
        )
        {
            args.Handled = true;
        }
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    private static AppTheme ResolveEffectiveTheme()
    {
        return MauiApp.Current is not { } app ? AppTheme.Light
            : app.UserAppTheme != AppTheme.Unspecified ? app.UserAppTheme
            : app.RequestedTheme;
    }
}
