using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Shared styling and metric helpers for button controls such as <see cref="WkButton"/> and <see cref="WkSplitButton"/>.
/// </summary>
public static partial class WkButtonVisuals
{
    /// <summary>
    /// Resolves dynamic color resource keys and border thickness for the specified <see cref="WkButtonVariant"/>.
    /// </summary>
    /// <param name="variant">The button variant to resolve.</param>
    /// <returns>
    /// A tuple containing the normal background key (<c>BgNormal</c>), disabled background key (<c>BgDisabled</c>), normal foreground key (<c>FgNormal</c>), normal stroke key (<c>StrokeNormal</c>), disabled stroke key (<c>StrokeDisabled</c>), and stroke thickness (<c>StrokeThickness</c>). Optional keys are <see langword="null"/> when no fill or stroke applies.
    /// </returns>
    /// <remarks>
    /// Unrecognized values fall back to the <see cref="WkButtonVariant.Primary"/> color tokens.
    /// </remarks>
    public static (
        string? BgNormal,
        string? BgDisabled,
        string FgNormal,
        string? StrokeNormal,
        string? StrokeDisabled,
        double StrokeThickness
    ) ResolveVariantColors(WkButtonVariant variant)
    {
        return variant switch
        {
            WkButtonVariant.Secondary => (
                ColorKeys.SecondaryContainer,
                ColorKeys.OnSurfaceDisabledContainer,
                ColorKeys.OnSecondaryContainer,
                null,
                null,
                ControlSizes.StrokeNone
            ),
            WkButtonVariant.Outlined => (
                null,
                ColorKeys.OnSurfaceDisabledSubtle,
                ColorKeys.OnSurface,
                ColorKeys.OutlineVariant,
                ColorKeys.OutlineDisabled,
                ControlSizes.StrokeThin
            ),
            WkButtonVariant.Ghost => (
                null,
                null,
                ColorKeys.Primary,
                null,
                null,
                ControlSizes.StrokeNone
            ),
            WkButtonVariant.Destructive => (
                ColorKeys.Error,
                ColorKeys.OnSurfaceDisabledContainer,
                ColorKeys.OnError,
                null,
                null,
                ControlSizes.StrokeNone
            ),
            _ => (
                ColorKeys.Primary,
                ColorKeys.OnSurfaceDisabledContainer,
                ColorKeys.OnPrimary,
                null,
                null,
                ControlSizes.StrokeNone
            ),
        };
    }

    /// <summary>
    /// Resolves layout metrics, typography, and icon size for the specified button size and variant.
    /// </summary>
    /// <param name="size">The requested size preset.</param>
    /// <param name="variant">The button variant. <see cref="WkButtonVariant.Ghost"/> uses tighter horizontal padding than other variants.</param>
    /// <returns>
    /// A tuple containing minimum height (<c>MinHeight</c>), horizontal content padding (<c>HorizontalPadding</c>), label typography token (<c>Typography</c>), and icon size in device-independent units (<c>IconSize</c>).
    /// </returns>
    /// <remarks>
    /// Unrecognized <paramref name="size"/> values fall back to <see cref="WkSize.Medium"/> metrics.
    /// </remarks>
    public static (
        double MinHeight,
        double HorizontalPadding,
        Theme.Typography Typography,
        double IconSize
    ) ResolveMetrics(WkSize size, WkButtonVariant variant)
    {
        return size switch
        {
            WkSize.Small => (
                ControlSizes.SmallControlHeight,
                variant == WkButtonVariant.Ghost ? Spacings.Space100 : Spacings.Space150,
                Theme.Typography.LabelMedium,
                ControlSizes.IconExtraSmall
            ),
            WkSize.Large => (
                ControlSizes.LargeControlHeight,
                variant == WkButtonVariant.Ghost ? Spacings.Space150 : Spacings.Space300,
                Theme.Typography.LabelLarge,
                ControlSizes.IconSmall
            ),
            _ => (
                WkFieldChrome.DefaultSingleLineHeight,
                variant == WkButtonVariant.Ghost ? Spacings.Space150 : Spacings.Space250,
                Theme.Typography.LabelLarge,
                ControlSizes.IconSmall
            ),
        };
    }

    /// <summary>
    /// Applies the specified typography token and icon dimensions to a button's label and icon elements.
    /// </summary>
    /// <param name="label">The button text label to style.</param>
    /// <param name="icon">The icon <see cref="Image"/> whose width and height requests are updated.</param>
    /// <param name="iconSource">The <see cref="WkIconSource"/> whose font size is updated.</param>
    /// <param name="iconSize">The icon dimension in device-independent units.</param>
    /// <param name="typography">The typography token applied to <paramref name="label"/>.</param>
    public static void ApplyContentStyle(
        Label label,
        Image icon,
        WkIconSource iconSource,
        double iconSize,
        Theme.Typography typography
    )
    {
        typography.ApplyTo(label);
        icon.WidthRequest = iconSize;
        icon.HeightRequest = iconSize;
        iconSource.Size = iconSize;
    }
}
