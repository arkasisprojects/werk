using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using AndroidColor = Android.Graphics.Color;
using AndroidView = Android.Views.View;

namespace Werk.UI.Maui.Styles;

public static partial class WkElevation
{
    private static readonly BindableProperty _isHandlerHookedProperty =
        BindableProperty.CreateAttached(
            "IsHandlerHooked",
            typeof(bool),
            typeof(WkElevation),
            false
        );

    static partial void ApplyPlatformElevation(VisualElement element, int level, ref bool handled)
    {
        handled = true;

        if (level > 0)
        {
            WkToneResources.TrackThemeChanged(
                element,
                static obj =>
                {
                    VisualElement el = (VisualElement)obj;
                    int lvl = GetLevel(el);
                    if (lvl > 0)
                    {
                        ApplyToAndroidView(el, lvl);
                    }
                },
                _themeKey
            );
            if (!(bool)element.GetValue(_isHandlerHookedProperty))
            {
                element.SetValue(_isHandlerHookedProperty, true);
                element.HandlerChanged += OnElementHandlerChanged;
            }
        }
        else
        {
            WkToneResources.UntrackThemeChanged(element, _themeKey);
            if ((bool)element.GetValue(_isHandlerHookedProperty))
            {
                element.SetValue(_isHandlerHookedProperty, false);
                element.HandlerChanged -= OnElementHandlerChanged;
            }
        }

        ApplyToAndroidView(element, level);
    }

    private static void OnElementHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is VisualElement element)
        {
            ApplyToAndroidView(element, GetLevel(element));
        }
    }

    private static void ApplyToAndroidView(VisualElement element, int level)
    {
        if (element.Handler?.PlatformView is not AndroidView nativeView)
        {
            return;
        }

        Elevation style = Elevation.FromLevel(level);

        float density = nativeView.Context?.Resources?.DisplayMetrics?.Density ?? 1f;
        nativeView.Elevation = style.Dp * density;

        if (level > 0 && OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            Color baseShadow = WkToneResources.ResolveColor(ColorKeys.Shadow, Colors.Black);
            AndroidColor nativeShadow = baseShadow.WithAlpha(style.Opacity).ToPlatform();
            nativeView.SetOutlineAmbientShadowColor(nativeShadow);
            nativeView.SetOutlineSpotShadowColor(nativeShadow);
        }
    }
}
