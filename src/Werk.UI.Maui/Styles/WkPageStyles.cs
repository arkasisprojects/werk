using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Internals;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Styles;

/// <summary>
/// Implicit Material Design 3 dynamic-resource styles for <see cref="Microsoft.Maui.Controls.ContentPage"/>, <see cref="Microsoft.Maui.Controls.Shell"/>, and <see cref="Microsoft.Maui.Controls.HybridWebView"/>.
/// </summary>
public static partial class WkPageStyles
{
    /// <summary>
    /// Implicit style applied to <see cref="Microsoft.Maui.Controls.ContentPage"/> and derived types, binding surface background and Shell navigation colors to design-system tokens.
    /// </summary>
    /// <remarks>
    /// Disables the navigation bar shadow and, on non-Apple platforms, also sets <see cref="Microsoft.Maui.Controls.Shell.BackgroundColorProperty"/> to <see cref="ColorKeys.SurfaceContainer"/>.
    /// </remarks>
    public static readonly Style<ContentPage> ContentPage = CreateContentPageStyle();

    /// <summary>
    /// Implicit style applied to <see cref="Microsoft.Maui.Controls.Shell"/> and derived types, binding navigation bar, tab bar, and flyout backdrop colors to design-system tokens.
    /// </summary>
    /// <remarks>
    /// Disables the navigation bar shadow and, on non-Apple platforms, also sets <see cref="Microsoft.Maui.Controls.Shell.BackgroundColorProperty"/>, <see cref="Microsoft.Maui.Controls.Shell.TabBarBackgroundColorProperty"/>, and <see cref="Microsoft.Maui.Controls.Shell.FlyoutBackgroundColorProperty"/>.
    /// </remarks>
    public static readonly Style<Shell> Shell = CreateShellStyle();

    /// <summary>
    /// Implicit style applied to <see cref="Microsoft.Maui.Controls.HybridWebView"/> and derived types, binding <see cref="VisualElement.BackgroundColorProperty"/> to <see cref="ColorKeys.Surface"/>.
    /// </summary>
    public static readonly Style<HybridWebView> HybridWebView = new Style<HybridWebView>(
        (VisualElement.BackgroundColorProperty, new DynamicResource(ColorKeys.Surface))
    ).ApplyToDerivedTypes(true);

    private static Style<ContentPage> CreateContentPageStyle()
    {
        Style<ContentPage> style = new Style<ContentPage>(
            (VisualElement.BackgroundColorProperty, new DynamicResource(ColorKeys.Surface)),
            (
                Microsoft.Maui.Controls.Shell.ForegroundColorProperty,
                new DynamicResource(ColorKeys.OnSurface)
            ),
            (
                Microsoft.Maui.Controls.Shell.TitleColorProperty,
                new DynamicResource(ColorKeys.OnSurface)
            ),
            (
                Microsoft.Maui.Controls.Shell.UnselectedColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceVariant)
            ),
            (
                Microsoft.Maui.Controls.Shell.DisabledColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceDisabled)
            ),
            (Microsoft.Maui.Controls.Shell.NavBarHasShadowProperty, false)
        ).ApplyToDerivedTypes(true);

        if (!IsApplePlatform())
        {
            Style mauiStyle = style;
            mauiStyle.Setters.Add(
                new()
                {
                    Property = Microsoft.Maui.Controls.Shell.BackgroundColorProperty,
                    Value = new DynamicResource(ColorKeys.SurfaceContainer),
                }
            );
        }

        return style;
    }

    private static Style<Shell> CreateShellStyle()
    {
        Style<Shell> style = new Style<Shell>(
            (
                Microsoft.Maui.Controls.Shell.ForegroundColorProperty,
                new DynamicResource(ColorKeys.OnSurface)
            ),
            (
                Microsoft.Maui.Controls.Shell.TitleColorProperty,
                new DynamicResource(ColorKeys.OnSurface)
            ),
            (
                Microsoft.Maui.Controls.Shell.UnselectedColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceVariant)
            ),
            (
                Microsoft.Maui.Controls.Shell.DisabledColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceDisabled)
            ),
            (Microsoft.Maui.Controls.Shell.NavBarHasShadowProperty, false),
            (
                Microsoft.Maui.Controls.Shell.TabBarForegroundColorProperty,
                new DynamicResource(ColorKeys.Primary)
            ),
            (
                Microsoft.Maui.Controls.Shell.TabBarUnselectedColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceVariant)
            ),
            (
                Microsoft.Maui.Controls.Shell.TabBarDisabledColorProperty,
                new DynamicResource(ColorKeys.OnSurfaceDisabled)
            ),
            (
                Microsoft.Maui.Controls.Shell.TabBarTitleColorProperty,
                new DynamicResource(ColorKeys.Primary)
            ),
            (
                Microsoft.Maui.Controls.Shell.FlyoutBackdropProperty,
                new DynamicResource(ColorKeys.ScrimOverlayBrush)
            )
        ).ApplyToDerivedTypes(true);

        if (!IsApplePlatform())
        {
            Style mauiStyle = style;
            mauiStyle.Setters.Add(
                new()
                {
                    Property = Microsoft.Maui.Controls.Shell.BackgroundColorProperty,
                    Value = new DynamicResource(ColorKeys.SurfaceContainer),
                }
            );
            mauiStyle.Setters.Add(
                new()
                {
                    Property = Microsoft.Maui.Controls.Shell.TabBarBackgroundColorProperty,
                    Value = new DynamicResource(ColorKeys.SurfaceContainer),
                }
            );
            mauiStyle.Setters.Add(
                new()
                {
                    Property = Microsoft.Maui.Controls.Shell.FlyoutBackgroundColorProperty,
                    Value = new DynamicResource(ColorKeys.SurfaceContainerLow),
                }
            );
        }

        return style;
    }

    private static bool IsApplePlatform()
    {
        return OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst();
    }
}
