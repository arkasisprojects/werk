using System;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples;

public sealed partial class ShellThemeDemoPage : ContentPage
{
    private readonly Shell _shell;
    private readonly Action<AppTheme> _setTheme;
    private readonly Func<AppTheme> _getTheme;
    private readonly Action<string> _setPalette;
    private readonly Func<string> _getPalette;
    private readonly WkLabel _themeStatusLabel = new() { Variant = WkLabelVariant.BodyMedium };
    private readonly WkLabel _paletteStatusLabel = new() { Variant = WkLabelVariant.BodyMedium };
    private readonly WkLabel _flyoutStatusLabel = new() { Variant = WkLabelVariant.BodyMedium };

    public ShellThemeDemoPage(
        Shell shell,
        Action<AppTheme> setTheme,
        Func<AppTheme> getTheme,
        Action<string> setPalette,
        Func<string> getPalette
    )
    {
        _shell = shell;
        _setTheme = setTheme;
        _getTheme = getTheme;
        _setPalette = setPalette;
        _getPalette = getPalette;

        Title = "Shell & Theme";

        WkButton lightButton = CreateActionButton("Light", () => _setTheme(AppTheme.Light));
        WkButton darkButton = CreateActionButton("Dark", () => _setTheme(AppTheme.Dark));

        WkButton defaultPaletteButton = CreateActionButton("Default", () => _setPalette("default"));
        WkButton emeraldPaletteButton = CreateActionButton("Emerald", () => _setPalette("emerald"));
        WkButton sunsetPaletteButton = CreateActionButton("Sunset", () => _setPalette("sunset"));

        WkButton flyoutModeButton = CreateActionButton("Flyout", () =>
            SetFlyoutBehavior(FlyoutBehavior.Flyout)
        );
        WkButton lockedModeButton = CreateActionButton("Locked", () =>
            SetFlyoutBehavior(FlyoutBehavior.Locked)
        );
        WkButton disabledModeButton = CreateActionButton("Disabled", () =>
            SetFlyoutBehavior(FlyoutBehavior.Disabled)
        );
        WkButton openFlyoutButton = new()
        {
            Text = "Open Flyout",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        openFlyoutButton.Clicked += (_, _) =>
        {
            if (_shell.FlyoutBehavior == FlyoutBehavior.Disabled)
            {
                _shell.FlyoutBehavior = FlyoutBehavior.Flyout;
            }

            _shell.FlyoutIsPresented = true;
            RefreshState();
        };

        WkCard statusCard = new()
        {
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Active Shell State",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                    _themeStatusLabel,
                    _paletteStatusLabel,
                    _flyoutStatusLabel,
                },
            },
        };

        WkCard summaryCard = new()
        {
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Active Shell Customizations",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                    new WkLabel
                    {
                        Text =
                            "WkPageStyles.Shell applies Material Design 3 colors to navigation bars, tab bars, flyout background, and flyout scrim across platforms.",
                        Variant = WkLabelVariant.BodyMedium,
                        Tone = WkTone.Muted,
                    },
                    new WkLabel
                    {
                        Text =
                            "Windows (WkWindowThemeSync): syncs WinUI NavigationView pane/selection indicator, title bar caption colors, and suppresses focus jump on activation.",
                        Variant = WkLabelVariant.BodyMedium,
                        Tone = WkTone.Muted,
                    },
                    new WkLabel
                    {
                        Text =
                            "Android (WkShellItemHandler): updates BottomNavigationView active indicator pill to PrimaryContainer on theme and tab changes.",
                        Variant = WkLabelVariant.BodyMedium,
                        Tone = WkTone.Muted,
                    },
                    new WkLabel
                    {
                        Text =
                            "iOS / MacCatalyst (WkShellHandler): renders a rounded glass/blur flyout surface synchronized with the active theme.",
                        Variant = WkLabelVariant.BodyMedium,
                        Tone = WkTone.Muted,
                    },
                },
            },
        };

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space200,
            Padding = new Thickness(Spacings.Space250),
            Children =
            {
                CreateGroup("Theme", lightButton, darkButton),
                CreateGroup(
                    "Color Palette",
                    defaultPaletteButton,
                    emeraldPaletteButton,
                    sunsetPaletteButton
                ),
                CreateGroup(
                    "Flyout Behavior",
                    flyoutModeButton,
                    lockedModeButton,
                    disabledModeButton,
                    openFlyoutButton
                ),
                statusCard,
                summaryCard,
            },
        };

        Content = new ScrollView { Content = body };
        RefreshState();
    }

    public void RefreshState()
    {
        _themeStatusLabel.Text = $"Theme: {_getTheme()}";
        _paletteStatusLabel.Text = $"Palette: {_getPalette()}";
        _flyoutStatusLabel.Text = $"FlyoutBehavior: {_shell.FlyoutBehavior}";
    }

    private static WkButton CreateActionButton(string text, Action onClick)
    {
        WkButton button = new()
        {
            Text = text,
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        button.Clicked += (_, _) => onClick();
        return button;
    }

    private static VerticalStackLayout CreateGroup(string heading, params View[] controls)
    {
        HorizontalStackLayout row = new() { Spacing = Spacings.Space100 };
        foreach (View control in controls)
        {
            row.Children.Add(control);
        }

        return new VerticalStackLayout
        {
            Spacing = Spacings.Space100,
            Children =
            {
                new WkLabel
                {
                    Text = heading.ToUpperInvariant(),
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                },
                row,
            },
        };
    }

    private void SetFlyoutBehavior(FlyoutBehavior behavior)
    {
        _shell.FlyoutBehavior = behavior;
        RefreshState();
    }
}
