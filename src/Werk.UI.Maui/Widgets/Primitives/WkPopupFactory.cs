using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Factory and lifecycle helpers for configuring responsive <see cref="SfPopup"/> modals, popovers, and picker containers.
/// </summary>
public static partial class WkPopupFactory
{
    /// <summary>
    /// Default preferred width in device-independent units for modal popups and pickers.
    /// </summary>
    public const double ModalWidth = 340.0;

    /// <summary>
    /// Default preferred width in device-independent units for dialog popups.
    /// </summary>
    public const double DialogWidth = 420.0;

    /// <summary>
    /// Default preferred width in device-independent units for anchored action menus and popovers.
    /// </summary>
    public const double ActionMenuWidth = 240.0;

    /// <summary>
    /// Default maximum height in device-independent units for scrollable popup content.
    /// </summary>
    public const double ScrollMaxHeight = 320.0;

    /// <summary>
    /// Default vertical viewport margin reserved around overlay content in device-independent units.
    /// </summary>
    public const double VerticalOverlayMargin = 180.0;

    private const double MinWidth = 220.0;
    private const double MinHeight = 160.0;
    private const double ViewportFloor = 120.0;
    private const double FallbackViewportWidth = 400.0;
    private const double FallbackViewportHeight = 720.0;

    private static readonly object _strokeThemeKey = new();
    private static readonly SolidColorBrush _scrimBrush = WkToneResources.CreateDynamicBrush(
        ColorKeys.ScrimOverlay,
        WkColorPalette.DefaultLight.Scrim.WithAlpha(StateOpacities.Scrim)
    );

    /// <summary>
    /// Returns the active window size in device-independent units, falling back to main display metrics or default dimensions when unavailable.
    /// </summary>
    /// <param name="anchor">Optional element whose <see cref="VisualElement.Window"/> is inspected first.</param>
    /// <returns>The resolved viewport <see cref="Size"/>.</returns>
    public static Size GetViewportSize(VisualElement? anchor = null)
    {
        Window? window = anchor?.Window
            ?? (Application.Current?.Windows is { Count: > 0 } windows ? windows[0] : null);
        if (window is not null && window.Width > 0.0 && window.Height > 0.0)
        {
            return new Size(window.Width, window.Height);
        }

        DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
        return display.Density > 0.0 && display.Width > 0.0 && display.Height > 0.0
            ? new Size(display.Width / display.Density, display.Height / display.Density)
            : new Size(FallbackViewportWidth, FallbackViewportHeight);
    }

    /// <summary>
    /// Clamps <paramref name="preferredWidth"/> to fit within the viewport width minus <paramref name="horizontalMargin"/>.
    /// </summary>
    /// <param name="preferredWidth">Desired popup width in device-independent units; non-finite or non-positive values fall back to the minimum width.</param>
    /// <param name="horizontalMargin">Total horizontal space reserved outside the popup.</param>
    /// <param name="minWidth">Minimum width when viewport space allows; non-finite or non-positive values fall back to an internal floor.</param>
    /// <returns>The clamped popup width in device-independent units.</returns>
    public static double ResolveResponsiveWidth(
        double preferredWidth,
        double horizontalMargin = Spacings.Space300 * 2.0,
        double minWidth = MinWidth
    )
    {
        double viewportWidth = GetViewportSize().Width;
        double available = Math.Max(ViewportFloor, viewportWidth - horizontalMargin);
        double safeMin = double.IsFinite(minWidth) && minWidth > 0.0 ? minWidth : MinWidth;
        double safePreferred =
            double.IsFinite(preferredWidth) && preferredWidth > 0.0 ? preferredWidth : safeMin;
        return Math.Clamp(safePreferred, Math.Min(safeMin, available), available);
    }

    /// <summary>
    /// Clamps <paramref name="preferredHeight"/> to fit within the viewport height minus <paramref name="verticalMargin"/>.
    /// </summary>
    /// <param name="preferredHeight">Desired popup height in device-independent units; non-finite or non-positive values fall back to the minimum height.</param>
    /// <param name="verticalMargin">Total vertical space reserved outside the popup.</param>
    /// <param name="minHeight">Minimum height when viewport space allows; non-finite or non-positive values fall back to an internal floor.</param>
    /// <returns>The clamped popup height in device-independent units.</returns>
    public static double ResolveResponsiveHeight(
        double preferredHeight,
        double verticalMargin = Spacings.Space600 * 2.0,
        double minHeight = MinHeight
    )
    {
        double viewportHeight = GetViewportSize().Height;
        double available = Math.Max(ViewportFloor, viewportHeight - verticalMargin);
        double safeMin = double.IsFinite(minHeight) && minHeight > 0.0 ? minHeight : MinHeight;
        double safePreferred =
            double.IsFinite(preferredHeight) && preferredHeight > 0.0 ? preferredHeight : safeMin;
        return Math.Clamp(safePreferred, Math.Min(safeMin, available), available);
    }

    /// <summary>
    /// Creates a themed modal <see cref="SfPopup"/> with a scrim overlay and responsive width.
    /// </summary>
    /// <param name="preferredWidth">Desired popup width before responsive clamping.</param>
    /// <param name="cornerRadius">Corner radius applied to <see cref="PopupStyle.CornerRadius"/>.</param>
    /// <param name="autoSizeHeight">When <see langword="true"/>, sets <see cref="SfPopup.AutoSizeMode"/> to <see cref="PopupAutoSizeMode.Height"/>; otherwise, <see cref="PopupAutoSizeMode.None"/>.</param>
    /// <param name="dismissOnOutsideTap">When <see langword="true"/>, tapping outside the popup dismisses it.</param>
    /// <returns>A configured modal <see cref="SfPopup"/> instance.</returns>
    public static SfPopup CreateModalPopup(
        double preferredWidth = ModalWidth,
        double cornerRadius = CornerRadii.Large,
        bool autoSizeHeight = true,
        bool dismissOnOutsideTap = true
    )
    {
        return new SfPopup
        {
            ShowHeader = false,
            ShowFooter = false,
            ShowCloseButton = false,
            StaysOpen = !dismissOnOutsideTap,
            Padding = Thickness.Zero,
            WidthRequest = ResolveResponsiveWidth(preferredWidth),
            ShowOverlayAlways = true,
            OverlayMode = PopupOverlayMode.Transparent,
            AutoSizeMode = autoSizeHeight ? PopupAutoSizeMode.Height : PopupAutoSizeMode.None,
            PopupStyle = CreatePopupStyle(
                cornerRadius,
                transparentOverlay: false,
                backgroundKey: ColorKeys.SurfaceContainerHigh
            ),
        };
    }

    /// <summary>
    /// Creates a themed popover <see cref="SfPopup"/> that dismisses on outside tap and auto-sizes vertically.
    /// </summary>
    /// <param name="anchored">When <see langword="true"/>, uses a transparent overlay; otherwise, displays the themed scrim overlay.</param>
    /// <param name="preferredWidth">Desired popup width before responsive clamping.</param>
    /// <param name="cornerRadius">Corner radius applied to <see cref="PopupStyle.CornerRadius"/>.</param>
    /// <returns>A configured popover <see cref="SfPopup"/> instance.</returns>
    public static SfPopup CreatePopoverPopup(
        bool anchored,
        double preferredWidth = ActionMenuWidth,
        double cornerRadius = CornerRadii.Medium
    )
    {
        return new SfPopup
        {
            ShowHeader = false,
            ShowFooter = false,
            ShowCloseButton = false,
            StaysOpen = false,
            Padding = Thickness.Zero,
            WidthRequest = ResolveResponsiveWidth(preferredWidth),
            ShowOverlayAlways = true,
            OverlayMode = PopupOverlayMode.Transparent,
            AutoSizeMode = PopupAutoSizeMode.Height,
            PopupStyle = CreatePopupStyle(
                cornerRadius,
                transparentOverlay: anchored,
                backgroundKey: ColorKeys.SurfaceContainer
            ),
        };
    }

    /// <summary>
    /// Creates a padded, themed container layout with a title header, optional extra header action, close button, and body view.
    /// </summary>
    /// <param name="title">Title displayed in the popup header.</param>
    /// <param name="body">Content view rendered below the header.</param>
    /// <param name="onClose">Callback invoked when the header close button is clicked.</param>
    /// <param name="spacing">Vertical spacing between the header and <paramref name="body"/>.</param>
    /// <param name="extraHeaderAction">Optional trailing action view placed before the close button.</param>
    /// <returns>A themed <see cref="VerticalStackLayout"/> container for popup content.</returns>
    public static VerticalStackLayout CreatePickerPopupContainer(
        string title,
        View body,
        Action onClose,
        double spacing = Spacings.Space100,
        View? extraHeaderAction = null
    )
    {
        Grid header = WkOverlayChrome.CreateHeader(
            title,
            onClose,
            out _,
            extraHeaderAction,
            WkLabelVariant.TitleLarge
        );

        return new VerticalStackLayout { Spacing = spacing, Children = { header, body } }
            .Padding(Spacings.Space200)
            .DynamicResource(VisualElement.BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);
    }

    /// <summary>
    /// Creates a small filled primary check-mark <see cref="WkIconButton"/> configured with localized confirm semantics.
    /// </summary>
    /// <param name="onConfirm">Callback invoked when the button is clicked.</param>
    /// <returns>The configured confirm <see cref="WkIconButton"/>.</returns>
    public static WkIconButton CreateConfirmButton(Action onConfirm)
    {
        WkIconButton confirmButton = new()
        {
            Glyph = MaterialGlyphs.Check,
            Variant = WkIconButtonVariant.Filled,
            Tone = WkTone.Primary,
            Size = WkSize.Small,
        };
        WkAccessibility.SetSemantics(confirmButton, WkUIStrings.Current.Confirm);
        confirmButton.Clicked += (_, _) => onConfirm();
        return confirmButton;
    }

    /// <summary>
    /// Applies the resolved color for <paramref name="colorKey"/> to <see cref="PopupStyle.Stroke"/> and updates it automatically when the active theme changes.
    /// </summary>
    /// <param name="style">The popup style to update.</param>
    /// <param name="colorKey">Theme color resource key used for the stroke color.</param>
    public static void TrackStrokeStyle(PopupStyle style, string colorKey)
    {
        style.Stroke = WkToneResources.ResolveColor(colorKey, Colors.Transparent);
        WkToneResources.TrackThemeChanged(
            style,
            obj =>
                ((PopupStyle)obj).Stroke = WkToneResources.ResolveColor(
                    colorKey,
                    Colors.Transparent
                ),
            _strokeThemeKey
        );
    }

    /// <summary>
    /// Walks up from <paramref name="anchor"/> to find the nearest visible, loaded <see cref="VisualElement"/>, falling back to the active page.
    /// </summary>
    /// <param name="anchor">The starting element associated with a popup.</param>
    /// <returns>The resolved unload host element, or <see langword="null"/> if none is found.</returns>
    public static VisualElement? ResolveUnloadHost(VisualElement? anchor)
    {
        Element? current = anchor;
        while (current is not null)
        {
            if (current is VisualElement ve && ve.IsVisible && ve.IsLoaded)
            {
                return ve;
            }

            current = current.Parent;
        }

        return ResolveFallbackPage(anchor);
    }

    /// <summary>
    /// Subscribes to the unload event of the resolved host for <paramref name="anchor"/> so <paramref name="popup"/> dismisses and detaches automatically when the host unloads.
    /// </summary>
    /// <param name="popup">The popup to dismiss and detach on host unload.</param>
    /// <param name="anchor">Optional anchor element used to locate the unload host.</param>
    public static void AttachStaticUnloadHost(SfPopup popup, VisualElement? anchor)
    {
        VisualElement? host = ResolveUnloadHost(anchor);
        if (host is null)
        {
            return;
        }

        void OnHostUnloaded(object? sender, EventArgs e)
        {
            host.Unloaded -= OnHostUnloaded;
            popup.Dismiss();
            DetachPopup(popup, clearContentTemplate: true);
        }

        host.Unloaded += OnHostUnloaded;
        popup.Closed += (_, _) => host.Unloaded -= OnHostUnloaded;
    }

    /// <summary>
    /// Sets <see cref="PopupStyle.OverlayColor"/> to transparent when <paramref name="anchored"/> is <see langword="true"/>, or to the shared dynamic scrim brush otherwise.
    /// </summary>
    /// <param name="popup">The popup whose overlay style is updated.</param>
    /// <param name="anchored">Whether the popup is anchored to a target element.</param>
    public static void ApplyOverlayMode(SfPopup popup, bool anchored)
    {
        popup.PopupStyle.OverlayColor = anchored ? Brush.Transparent : _scrimBrush;
    }

    /// <summary>
    /// Clears <see cref="Element.Parent"/> on <paramref name="popup"/> and optionally clears its <see cref="SfPopup.ContentTemplateProperty"/>.
    /// </summary>
    /// <param name="popup">The popup to detach.</param>
    /// <param name="clearContentTemplate">When <see langword="true"/>, clears <see cref="SfPopup.ContentTemplateProperty"/> so template content can be collected.</param>
    public static void DetachPopup(SfPopup popup, bool clearContentTemplate = false)
    {
        popup.Parent = null;
        if (clearContentTemplate)
        {
            popup.ClearValue(SfPopup.ContentTemplateProperty);
        }
    }

    /// <summary>
    /// Resolves the current page for <paramref name="anchor"/>'s window or the primary application window, unwrapping <see cref="Shell.CurrentPage"/> when available.
    /// </summary>
    /// <param name="anchor">Optional anchor element whose window is queried first.</param>
    /// <returns>The resolved page element, or <see langword="null"/> if no page is available.</returns>
    public static VisualElement? ResolveFallbackPage(VisualElement? anchor)
    {
        Page? page = anchor?.Window?.Page
            ?? (Application.Current?.Windows is { Count: > 0 } windows ? windows[0].Page : null);
        return page is Shell shell ? shell.CurrentPage ?? shell : page;
    }

    private static PopupStyle CreatePopupStyle(
        double cornerRadius,
        bool transparentOverlay,
        string backgroundKey
    )
    {
        PopupStyle style = new()
        {
            CornerRadius = new CornerRadius(cornerRadius),
            HasShadow = true,
            StrokeThickness = (int)ControlSizes.StrokeThin,
            PopupBackground = WkToneResources.CreateDynamicBrush(backgroundKey),
            OverlayColor = transparentOverlay ? Brush.Transparent : _scrimBrush,
        };
        TrackStrokeStyle(style, ColorKeys.OutlineVariant);
        return style;
    }
}
