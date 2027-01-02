using System;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// <see cref="ResourceDictionary"/> that populates Material Design 3 base color roles and derived state tokens for the active <see cref="Theme"/> and <see cref="Palette"/>.
/// </summary>
/// <remarks>
/// Lazily caches built light and dark merged dictionaries for the current <see cref="Palette"/> and clears those caches whenever <see cref="Palette"/> changes to a different value.
/// </remarks>
public sealed partial class ThemeResourceDictionary : ResourceDictionary
{
    private const float ControlTrackOffBlend = 0.25f;
    private const double ControlTrackOffMinContrast = 3.1;

    private ResourceDictionary? _light;
    private ResourceDictionary? _dark;
    private AppTheme _theme;
    private WkColorPalette _palette;

    /// <summary>
    /// Initializes a new instance of <see cref="ThemeResourceDictionary"/> using <see cref="AppTheme.Light"/> and <see cref="WkColorPalette.Default"/> and immediately applies the light scheme.
    /// </summary>
    public ThemeResourceDictionary()
        : this(AppTheme.Light, WkColorPalette.Default) { }

    /// <summary>
    /// Initializes a new instance of <see cref="ThemeResourceDictionary"/> with the specified <paramref name="theme"/> and <paramref name="palette"/>, building the active dictionary once.
    /// </summary>
    /// <param name="theme">The initial requested <see cref="AppTheme"/>.</param>
    /// <param name="palette">The initial <see cref="WkColorPalette"/>, or <see langword="null"/> to use <see cref="WkColorPalette.Default"/>.</param>
    public ThemeResourceDictionary(AppTheme theme, WkColorPalette? palette = null)
    {
        _theme = theme;
        _palette = palette ?? WkColorPalette.Default;
        ApplyActiveScheme();
    }

    /// <summary>
    /// Occurs whenever a <see cref="ThemeResourceDictionary"/> instance switches its active merged dictionary to a different theme.
    /// </summary>
    /// <remarks>
    /// Also fires during construction when the initial light dictionary is merged. The event argument is always <see cref="AppTheme.Dark"/> or <see cref="AppTheme.Light"/>.
    /// </remarks>
    public static event EventHandler<AppTheme>? ActiveThemeChanged;

    /// <summary>
    /// Gets or sets the requested <see cref="AppTheme"/> for this dictionary. Defaults to <see cref="AppTheme.Light"/>.
    /// </summary>
    /// <remarks>
    /// Only <see cref="AppTheme.Dark"/> selects the dark scheme; <see cref="AppTheme.Light"/> and <see cref="AppTheme.Unspecified"/> both resolve to the light scheme.
    /// </remarks>
    public AppTheme Theme
    {
        get => _theme;
        set
        {
            if (_theme != value)
            {
                _theme = value;
                ApplyActiveScheme();
            }
        }
    }

    /// <summary>
    /// Gets or sets the <see cref="WkColorPalette"/> providing light and dark color schemes. Defaults to <see cref="WkColorPalette.Default"/>.
    /// </summary>
    /// <remarks>
    /// Setting a palette not equal to the current value discards cached light and dark dictionaries, rebuilds the active scheme, and raises <see cref="ActiveThemeChanged"/>.
    /// </remarks>
    public WkColorPalette Palette
    {
        get => _palette;
        set
        {
            if (!Equals(_palette, value))
            {
                _palette = value;
                _light = null;
                _dark = null;
                ApplyActiveScheme();
            }
        }
    }

    private static ResourceDictionary BuildDictionary(WkColorScheme scheme)
    {
        ResourceDictionary dictionary = new()
        {
            { ColorKeys.Primary, scheme.Primary },
            { ColorKeys.OnPrimary, scheme.OnPrimary },
            { ColorKeys.PrimaryContainer, scheme.PrimaryContainer },
            { ColorKeys.OnPrimaryContainer, scheme.OnPrimaryContainer },
            { ColorKeys.PrimaryFixed, scheme.PrimaryFixed },
            { ColorKeys.PrimaryFixedDim, scheme.PrimaryFixedDim },
            { ColorKeys.OnPrimaryFixed, scheme.OnPrimaryFixed },
            { ColorKeys.OnPrimaryFixedVariant, scheme.OnPrimaryFixedVariant },
            { ColorKeys.Secondary, scheme.Secondary },
            { ColorKeys.OnSecondary, scheme.OnSecondary },
            { ColorKeys.SecondaryContainer, scheme.SecondaryContainer },
            { ColorKeys.OnSecondaryContainer, scheme.OnSecondaryContainer },
            { ColorKeys.SecondaryFixed, scheme.SecondaryFixed },
            { ColorKeys.SecondaryFixedDim, scheme.SecondaryFixedDim },
            { ColorKeys.OnSecondaryFixed, scheme.OnSecondaryFixed },
            { ColorKeys.OnSecondaryFixedVariant, scheme.OnSecondaryFixedVariant },
            { ColorKeys.Tertiary, scheme.Tertiary },
            { ColorKeys.OnTertiary, scheme.OnTertiary },
            { ColorKeys.TertiaryContainer, scheme.TertiaryContainer },
            { ColorKeys.OnTertiaryContainer, scheme.OnTertiaryContainer },
            { ColorKeys.TertiaryFixed, scheme.TertiaryFixed },
            { ColorKeys.TertiaryFixedDim, scheme.TertiaryFixedDim },
            { ColorKeys.OnTertiaryFixed, scheme.OnTertiaryFixed },
            { ColorKeys.OnTertiaryFixedVariant, scheme.OnTertiaryFixedVariant },
            { ColorKeys.Error, scheme.Error },
            { ColorKeys.OnError, scheme.OnError },
            { ColorKeys.ErrorContainer, scheme.ErrorContainer },
            { ColorKeys.OnErrorContainer, scheme.OnErrorContainer },
            { ColorKeys.Success, scheme.Success },
            { ColorKeys.OnSuccess, scheme.OnSuccess },
            { ColorKeys.SuccessContainer, scheme.SuccessContainer },
            { ColorKeys.OnSuccessContainer, scheme.OnSuccessContainer },
            { ColorKeys.Warning, scheme.Warning },
            { ColorKeys.OnWarning, scheme.OnWarning },
            { ColorKeys.WarningContainer, scheme.WarningContainer },
            { ColorKeys.OnWarningContainer, scheme.OnWarningContainer },
            { ColorKeys.Info, scheme.Info },
            { ColorKeys.OnInfo, scheme.OnInfo },
            { ColorKeys.InfoContainer, scheme.InfoContainer },
            { ColorKeys.OnInfoContainer, scheme.OnInfoContainer },
            { ColorKeys.SurfaceDim, scheme.SurfaceDim },
            { ColorKeys.Surface, scheme.Surface },
            { ColorKeys.SurfaceBright, scheme.SurfaceBright },
            { ColorKeys.SurfaceContainerLowest, scheme.SurfaceContainerLowest },
            { ColorKeys.SurfaceContainerLow, scheme.SurfaceContainerLow },
            { ColorKeys.SurfaceContainer, scheme.SurfaceContainer },
            { ColorKeys.SurfaceContainerHigh, scheme.SurfaceContainerHigh },
            { ColorKeys.SurfaceContainerHighest, scheme.SurfaceContainerHighest },
            { ColorKeys.OnSurface, scheme.OnSurface },
            { ColorKeys.OnSurfaceVariant, scheme.OnSurfaceVariant },
            { ColorKeys.Outline, scheme.Outline },
            { ColorKeys.OutlineVariant, scheme.OutlineVariant },
            { ColorKeys.Shadow, scheme.Shadow },
            { ColorKeys.Scrim, scheme.Scrim },
            { ColorKeys.InverseSurface, scheme.InverseSurface },
            { ColorKeys.InverseOnSurface, scheme.InverseOnSurface },
            { ColorKeys.InversePrimary, scheme.InversePrimary },
            { ColorKeys.SurfaceTint, scheme.SurfaceTint },
        };

        PopulateDerivedTokens(dictionary, scheme);
        return dictionary;
    }

    private static void PopulateDerivedTokens(ResourceDictionary palette, WkColorScheme scheme)
    {
        Color primary = GetColor(palette, ColorKeys.Primary);
        Color onPrimary = GetColor(palette, ColorKeys.OnPrimary);
        Color surface = GetColor(palette, ColorKeys.Surface);
        Color surfaceContainerLowest = GetColor(palette, ColorKeys.SurfaceContainerLowest);
        Color surfaceContainerHighest = GetColor(palette, ColorKeys.SurfaceContainerHighest);
        Color onSurface = GetColor(palette, ColorKeys.OnSurface);
        Color onSurfaceVariant = GetColor(palette, ColorKeys.OnSurfaceVariant);
        Color outline = GetColor(palette, ColorKeys.Outline);

        palette.Add(
            ColorKeys.OnSurfaceDisabled,
            onSurface.WithAlpha(StateOpacities.DisabledContent)
        );
        palette.Add(
            ColorKeys.OnSurfaceDisabledContainer,
            onSurface.WithAlpha(StateOpacities.DisabledContainer)
        );
        palette.Add(
            ColorKeys.OnSurfaceDisabledSubtle,
            onSurface.WithAlpha(StateOpacities.DisabledSubtle)
        );
        palette.Add(ColorKeys.OnSurfaceStateLayerHover, onSurface.WithAlpha(StateOpacities.Hover));
        palette.Add(
            ColorKeys.OnSurfaceVariantDragHandle,
            onSurfaceVariant.WithAlpha(StateOpacities.DragHandle)
        );

        Color scrimOverlay = scheme.Scrim.WithAlpha(StateOpacities.Scrim);
        palette.Add(ColorKeys.ScrimOverlay, scrimOverlay);
        palette.Add(ColorKeys.ScrimOverlayBrush, new SolidColorBrush(scrimOverlay));
        palette.Add(ColorKeys.OutlineDisabled, outline.WithAlpha(StateOpacities.DisabledBorder));
        Color controlThumb = surface.GetLuminosity() > 0.5f ? surfaceContainerLowest : onSurface;
        palette.Add(ColorKeys.ControlThumb, controlThumb);
        palette.Add(
            ColorKeys.ControlTrackOff,
            surface.GetLuminosity() > 0.5f
                ? WkColorMath.EnsureMinContrast(
                    WkColorMath.BlendStateLayer(outline, onSurfaceVariant, ControlTrackOffBlend),
                    controlThumb,
                    onSurfaceVariant,
                    ControlTrackOffMinContrast
                )
                : surfaceContainerHighest
        );

        palette.Add(
            ColorKeys.PrimaryHover,
            WkColorMath.BlendStateLayer(primary, onPrimary, StateOpacities.Hover)
        );
        palette.Add(ColorKeys.PrimaryStateLayerHover, primary.WithAlpha(StateOpacities.Hover));
    }

    private static Color GetColor(ResourceDictionary palette, string key)
    {
        return (Color)palette[key];
    }

    private void ApplyActiveScheme()
    {
        AppTheme effectiveTheme = Theme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;
        ResourceDictionary target =
            effectiveTheme == AppTheme.Dark
                ? (_dark ??= BuildDictionary(Palette.Dark))
                : (_light ??= BuildDictionary(Palette.Light));

        if (MergedDictionaries.Contains(target))
        {
            return;
        }

        MergedDictionaries.Clear();
        MergedDictionaries.Add(target);
        ActiveThemeChanged?.Invoke(this, effectiveTheme);
    }
}
