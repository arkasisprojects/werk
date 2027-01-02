using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples;

public sealed partial class SamplesShell : Shell
{
    private readonly SamplesShellPage _controlsPage;
    private readonly ShellThemeDemoPage _shellThemePage;
    private readonly Func<AppTheme> _getTheme;
    private readonly Func<string> _getPalette;
    private readonly FlyoutItem _galleryFlyoutItem;
    private readonly Tab _controlsTab;
    private readonly Tab _shellThemeTab;
    private readonly MenuItem _themeMenuItem;
    private readonly WkLabel _aboutStateLabel = new()
    {
        Variant = WkLabelVariant.BodyMedium,
        Tone = WkTone.Muted,
    };

    public SamplesShell(
        SamplesShellPage controlsPage,
        Action<AppTheme> setTheme,
        Func<AppTheme> getTheme,
        Action<string> setPalette,
        Func<string> getPalette
    )
    {
        _controlsPage = controlsPage;
        _getTheme = getTheme;
        _getPalette = getPalette;

        Title = "Werk.UI.Maui Samples";
        FlyoutBehavior = FlyoutBehavior.Flyout;
        FlyoutHeader = new VerticalStackLayout
        {
            Padding = new Thickness(Spacings.Space200, Spacings.Space250, Spacings.Space200, 0.0),
            Spacing = Spacings.Space50,
            Children =
            {
                new WkLabel { Text = "Werk.UI.Maui", Variant = WkLabelVariant.TitleMedium },
                new WkLabel
                {
                    Text = "Material Design 3 · 118 Controls",
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                },
                new WkDivider { Margin = new Thickness(0.0, Spacings.Space150, 0.0, 0.0) },
            },
        };

        _shellThemePage = new ShellThemeDemoPage(this, setTheme, getTheme, setPalette, getPalette);

        _controlsTab = new Tab
        {
            Title = "Controls",
            Route = "controls",
            Icon = CreateGlyphIcon(MaterialGlyphs.Widgets),
            Items =
            {
                new ShellContent
                {
                    Title = "Controls",
                    Route = "controls-content",
                    Content = _controlsPage,
                },
            },
        };

        _shellThemeTab = new Tab
        {
            Title = "Shell & Theme",
            Route = "shell-theme",
            Icon = CreateGlyphIcon(MaterialGlyphs.Palette),
            Items =
            {
                new ShellContent
                {
                    Title = "Shell & Theme",
                    Route = "shell-theme-content",
                    Content = _shellThemePage,
                },
            },
        };

        _galleryFlyoutItem = new FlyoutItem
        {
            Title = "Gallery",
            Route = "gallery",
            FlyoutDisplayOptions = FlyoutDisplayOptions.AsSingleItem,
            Icon = CreateGlyphIcon(MaterialGlyphs.Widgets),
            Items = { _controlsTab, _shellThemeTab },
        };

        FlyoutItem aboutFlyoutItem = new()
        {
            Title = "About",
            Route = "about",
            Icon = CreateGlyphIcon(MaterialGlyphs.Info),
            Items =
            {
                new ShellContent
                {
                    Title = "About",
                    Route = "about-content",
                    Content = CreateAboutPage(),
                },
            },
        };

        _themeMenuItem = new MenuItem
        {
            Text = "Switch to Dark",
            IconImageSource = CreateGlyphIcon(MaterialGlyphs.DarkMode),
        };
        _themeMenuItem.Clicked += (_, _) =>
        {
            AppTheme next = _getTheme() == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
            setTheme(next);
            FlyoutIsPresented = false;
        };

        Items.Add(_galleryFlyoutItem);
        Items.Add(aboutFlyoutItem);
        Items.Add(_themeMenuItem);

        RefreshPresentation();
    }

    public void EnsureControlsTabVisible()
    {
        FlyoutIsPresented = false;
        CurrentItem = _galleryFlyoutItem;
        _galleryFlyoutItem.CurrentItem = _controlsTab;
    }

    public void SelectTab(string? tabName)
    {
        FlyoutIsPresented = false;
        CurrentItem = _galleryFlyoutItem;
        _galleryFlyoutItem.CurrentItem = string.Equals(
            tabName,
            "shell-theme",
            StringComparison.OrdinalIgnoreCase
        )
            ? _shellThemeTab
            : _controlsTab;
    }

    public void RefreshPresentation()
    {
        bool isDark = _getTheme() == AppTheme.Dark;
        _themeMenuItem.Text = isDark ? "Switch to Light" : "Switch to Dark";
        _themeMenuItem.IconImageSource = CreateGlyphIcon(
            isDark ? MaterialGlyphs.LightMode : MaterialGlyphs.DarkMode
        );
        _aboutStateLabel.Text = $"Active theme: {_getTheme()} · Active palette: {_getPalette()}";
        _controlsPage.RefreshThemeState();
        _shellThemePage.RefreshState();
    }

    private static FontImageSource CreateGlyphIcon(string glyph)
    {
        return new FontImageSource
        {
            Glyph = glyph,
            FontFamily = FontNames.MaterialSymbolsRounded,
            Size = ControlSizes.IconMedium,
        }.DynamicResource(FontImageSource.ColorProperty, ColorKeys.OnSurface);
    }

    private ContentPage CreateAboutPage()
    {
        WkCard infoCard = new()
        {
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Werk.UI.Maui Samples",
                        Variant = WkLabelVariant.TitleMedium,
                    },
                    new WkLabel
                    {
                        Text =
                            "Cross-platform .NET MAUI control library featuring 118 Material Design 3 controls across net11.0, Android, iOS, MacCatalyst, and Windows.",
                        Variant = WkLabelVariant.BodyMedium,
                    },
                    _aboutStateLabel,
                },
            },
        };

        return new ContentPage
        {
            Title = "About",
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(Spacings.Space250),
                    Spacing = Spacings.Space200,
                    Children = { infoCard },
                },
            },
        };
    }
}
