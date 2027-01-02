using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Styles;

/// <summary>
/// Provides the attached <c>Level</c> bindable property for applying Material Design 3 elevation levels to any <see cref="VisualElement"/>.
/// </summary>
/// <remarks>
/// Delegates to a platform-specific elevation hook when available and otherwise applies a theme-aware <see cref="Shadow"/> derived from <see cref="Elevation.FromLevel(int)"/>.
/// Non-positive levels clear only shadows owned by <see cref="WkElevation"/>; externally assigned <see cref="VisualElement.Shadow"/> instances are left untouched.
/// </remarks>
[AttachedBindableProperty<int>(
    "Level",
    DefaultValue = 0,
    PropertyChangedMethodName = nameof(OnLevelChanged)
)]
public static partial class WkElevation
{
    private static readonly object _themeKey = new();
    private static readonly BindableProperty _ownedShadowProperty = BindableProperty.CreateAttached(
        "OwnedShadow",
        typeof(Shadow),
        typeof(WkElevation),
        null
    );

    private static void OnLevelChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element || newValue is not int level)
        {
            return;
        }

        bool handled = false;
        ApplyPlatformElevation(element, level, ref handled);
        if (handled)
        {
            return;
        }

        Shadow? ownedShadow = element.GetValue(_ownedShadowProperty) as Shadow;

        if (level <= 0)
        {
            WkToneResources.UntrackThemeChanged(element, _themeKey);
            if (ownedShadow is not null && ReferenceEquals(element.Shadow, ownedShadow))
            {
                element.ClearValue(VisualElement.ShadowProperty);
            }

            return;
        }

        if (element.Shadow is not null && !ReferenceEquals(element.Shadow, ownedShadow))
        {
            return;
        }

        Elevation style = Elevation.FromLevel(level);

        if (ownedShadow is null)
        {
            ownedShadow = new();
            element.SetValue(_ownedShadowProperty, ownedShadow);
        }

        ownedShadow.Offset = style.Offset;
        ownedShadow.Radius = style.Radius;
        ownedShadow.Opacity = style.Opacity;
        ownedShadow.Brush = new SolidColorBrush(
            WkToneResources.ResolveColor(ColorKeys.Shadow, Colors.Black)
        );

        WkToneResources.TrackThemeChanged(
            element,
            static obj => RefreshShadowBrush((VisualElement)obj),
            _themeKey
        );

        if (!ReferenceEquals(element.Shadow, ownedShadow))
        {
            element.Shadow = ownedShadow;
        }
    }

    private static void RefreshShadowBrush(VisualElement element)
    {
        if (
            element.GetValue(_ownedShadowProperty) is Shadow ownedShadow
            && ReferenceEquals(element.Shadow, ownedShadow)
        )
        {
            ownedShadow.Brush = new SolidColorBrush(
                WkToneResources.ResolveColor(ColorKeys.Shadow, Colors.Black)
            );
        }
    }

    static partial void ApplyPlatformElevation(VisualElement element, int level, ref bool handled);
}
