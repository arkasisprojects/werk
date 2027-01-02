using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Plain Material Design 3 tooltip wrapper showing a brief <c>InverseSurface</c> label after a hover delay or optional tap on its <see cref="BodyContent"/>.
/// Use <see cref="WkRichTooltip"/> for titled explanations with an action link and <see cref="WkPopover"/> for interactive content.
/// </summary>
[ContentProperty(nameof(BodyContent))]
public sealed partial class WkTooltip : ContentView
{
    private const double MinTooltipWidth = 64.0;
    private const double MaxTooltipWidth = 240.0;
    private const double ApproxCharWidth = 7.2;
    private const double HorizontalPadding = Spacings.Space150;
    private const double EstimatedHeight = 32.0;

    private readonly ContentView _host = new();
    private readonly WkPopupHost _popupHost;
    private CancellationTokenSource? _hoverCts;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTooltip"/> class.
    /// </summary>
    public WkTooltip()
    {
        SfPopup popup = CreateTooltipPopup();
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            canOpen: () => IsEnabled && !string.IsNullOrWhiteSpace(Text)
        );

        PointerGestureRecognizer pointer = new();
        pointer.PointerEntered += OnPointerEntered;
        pointer.PointerExited += OnPointerExited;
        _host.GestureRecognizers.Add(pointer);

        TapGestureRecognizer tap = new();
        tap.Tapped += OnTapped;
        _host.GestureRecognizers.Add(tap);

        Content = _host;
        Unloaded += (_, _) => CancelHoverDelay();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                CancelHoverDelay();
            }
        };
    }

    /// <summary>
    /// Gets or sets the wrapped target content that triggers the tooltip on hover or optional tap.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the brief tooltip message displayed when open.
    /// </summary>
    /// <remarks>
    /// Blank values prevent opening and close the tooltip if it is currently visible.
    /// </remarks>
    [BindableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the tooltip relative to <see cref="BodyContent"/>. Defaults to <see cref="WkActionMenuPlacement.Top"/>.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement Placement { get; set; } = WkActionMenuPlacement.Top;

    /// <summary>
    /// Gets or sets a value indicating whether tapping <see cref="BodyContent"/> toggles tooltip visibility and keeps it open on pointer exit.
    /// </summary>
    [BindableProperty]
    public partial bool OpenOnTap { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the tooltip popup is currently open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Displays a transient plain tooltip anchored to <paramref name="anchor"/>.
    /// </summary>
    /// <param name="anchor">The view to anchor the tooltip to, or <see langword="null"/> to present it unanchored.</param>
    /// <param name="text">The tooltip text to display. If <see langword="null"/> or whitespace, no tooltip is shown.</param>
    /// <param name="placement">Preferred placement relative to <paramref name="anchor"/>.</param>
    public static void Show(
        View? anchor,
        string text,
        WkActionMenuPlacement placement = WkActionMenuPlacement.Top
    )
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        double width = EstimateWidth(text);
        SfPopup popup = CreateTooltipPopup(width);
        popup.Closed += (_, _) => WkPopupFactory.DetachPopup(popup, clearContentTemplate: true);
        WkPopupFactory.AttachStaticUnloadHost(popup, anchor);
        popup.ContentTemplate = new DataTemplate(() => BuildTooltipView(text));
        WkPopupPlacement.Present(
            popup,
            anchor,
            placement,
            width,
            EstimatedHeight,
            minWidth: MinTooltipWidth
        );
        WkAccessibility.Announce(text);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _host.Content = BodyContent;
                break;
            case nameof(Text):
                if (string.IsNullOrWhiteSpace(Text) && IsOpen)
                {
                    _popupHost.Close();
                }
                else
                {
                    RefreshOpenTooltip();
                }

                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
            case nameof(IsEnabled):
                if (!IsEnabled)
                {
                    CancelHoverDelay();
                    if (IsOpen)
                    {
                        _popupHost.Close();
                    }
                }

                break;
        }
    }

    private static double EstimateWidth(string text)
    {
        double estimated = (text.Trim().Length * ApproxCharWidth) + (HorizontalPadding * 2.0);
        return Math.Clamp(estimated, MinTooltipWidth, MaxTooltipWidth);
    }

    private static SfPopup CreateTooltipPopup(double preferredWidth = MaxTooltipWidth)
    {
        return new SfPopup
        {
            ShowHeader = false,
            ShowFooter = false,
            ShowCloseButton = false,
            StaysOpen = false,
            Padding = Thickness.Zero,
            WidthRequest = WkPopupFactory.ResolveResponsiveWidth(
                preferredWidth,
                minWidth: MinTooltipWidth
            ),
            ShowOverlayAlways = false,
            OverlayMode = PopupOverlayMode.Transparent,
            AutoSizeMode = PopupAutoSizeMode.Height,
            PopupStyle = new PopupStyle
            {
                CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                HasShadow = false,
                StrokeThickness = 0,
                Stroke = Colors.Transparent,
                PopupBackground = WkToneResources.CreateDynamicBrush(ColorKeys.InverseSurface),
                OverlayColor = Brush.Transparent,
            },
        };
    }

    private static Border BuildTooltipView(string text)
    {
        return new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            Padding = new Thickness(Spacings.Space150, Spacings.Space75),
            Content = new WkLabel
            {
                Text = text.Trim(),
                Variant = WkLabelVariant.LabelMedium,
                CustomColorKey = ColorKeys.InverseOnSurface,
                HorizontalTextAlignment = TextAlignment.Center,
                MaxLines = 3,
                LineBreakMode = LineBreakMode.TailTruncation,
            },
        }.DynamicResource(BackgroundColorProperty, ColorKeys.InverseSurface);
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        _ = StartHoverDelayAsync();
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        CancelHoverDelay();
        if (IsOpen && !OpenOnTap)
        {
            _popupHost.Close();
        }
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (!OpenOnTap || !IsEnabled || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        CancelHoverDelay();
        IsOpen = !IsOpen;
    }

    private async Task StartHoverDelayAsync()
    {
        CancelHoverDelay();
        CancellationTokenSource cts = new();
        _hoverCts = cts;
        try
        {
            await Task.Delay((int)Motion.Medium2, cts.Token);
            if (!cts.IsCancellationRequested && IsEnabled && !string.IsNullOrWhiteSpace(Text))
            {
                IsOpen = true;
            }
        }
        catch (OperationCanceledException) { }
    }

    private void CancelHoverDelay()
    {
        if (_hoverCts is { } cts)
        {
            _hoverCts = null;
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void PresentPopup(SfPopup popup)
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            _popupHost.SetOpenSilently(false);
            return;
        }

        double width = EstimateWidth(Text);
        popup.ContentTemplate = new DataTemplate(() => BuildTooltipView(Text));
        WkPopupPlacement.Present(
            popup,
            _host,
            Placement,
            width,
            EstimatedHeight,
            minWidth: MinTooltipWidth
        );
        WkAccessibility.Announce(Text);
    }

    private void RefreshOpenTooltip()
    {
        if (!IsOpen || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        double width = EstimateWidth(Text);
        _popupHost.Refresh(popup =>
        {
            popup.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(
                width,
                minWidth: MinTooltipWidth
            );
            popup.ContentTemplate = new DataTemplate(() => BuildTooltipView(Text));
        });
    }
}
