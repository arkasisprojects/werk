using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Cross-platform swipeable row wrapper that reveals leading or trailing <see cref="WkSwipeAction"/> buttons via touch swipe or desktop mouse drag, with reveal or auto-execute modes.
/// Commonly wraps <see cref="WkListRow"/> inside <see cref="WkSection"/> or <see cref="CollectionView"/>.
/// </summary>
[ContentProperty(nameof(BodyContent))]
public sealed partial class WkSwipeableRow : ContentView
{
    private const double DefaultActionWidth = 76.0;
    private const double PanLockThresholdPx = 6.0;
    private const double OpenThresholdRatio = 0.45;
    private const double ExecuteThresholdRatio = 0.6;
    private const int SideClosed = 0;
    private const int SideLeading = 1;
    private const int SideTrailing = -1;

    private readonly HorizontalStackLayout _leadingTray;
    private readonly HorizontalStackLayout _trailingTray;
    private readonly ContentView _bodyHost;
    private readonly BoxView _dragOverlay;
    private readonly BoxView _closeOverlay;
    private readonly Grid _contentHost;
    private readonly RectangleGeometry _leadingClip = new();
    private readonly RectangleGeometry _trailingClip = new();
    private readonly WkCollectionSubscription _leadingSubscription;
    private readonly WkCollectionSubscription _trailingSubscription;
    private int _openSide;
    private int _animationVersion;
    private double _dragStartX;
    private bool _isDragging;
    private bool _panLocked;
    private bool _panRejected;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSwipeableRow"/> class.
    /// </summary>
    public WkSwipeableRow()
    {
        _leadingTray = new HorizontalStackLayout
        {
            Spacing = 0.0,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Fill,
            Clip = _leadingClip,
            IsVisible = false,
        };
        _trailingTray = new HorizontalStackLayout
        {
            Spacing = 0.0,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Fill,
            Clip = _trailingClip,
            IsVisible = false,
        };

        _bodyHost = new ContentView();
        _dragOverlay = new BoxView { InputTransparent = true, Opacity = 0.0 }
            .Fill()
            .DynamicResource(BoxView.ColorProperty, ColorKeys.OnSurface);
        _closeOverlay = new BoxView { BackgroundColor = Colors.Transparent, IsVisible = false };
        TapGestureRecognizer closeTap = new();
        closeTap.Tapped += (_, _) => Close();
        _closeOverlay.GestureRecognizers.Add(closeTap);

        _contentHost = new Grid { Children = { _bodyHost, _dragOverlay, _closeOverlay } };
        WkAccessibility.SetDecorative(_dragOverlay);
        PanGestureRecognizer pan = new();
        pan.PanUpdated += OnPanUpdated;
        _contentHost.GestureRecognizers.Add(pan);

        Content = new Grid
        {
            IsClippedToBounds = true,
            Children = { _leadingTray, _trailingTray, _contentHost },
        };

        SizeChanged += (_, _) => UpdateTrayClips(_contentHost.TranslationX);
        Unloaded += (_, _) => CloseImmediately();
        HandlerChanging += OnRowHandlerChanging;

        _leadingSubscription = new(this, RebuildTrays);
        _trailingSubscription = new(this, RebuildTrays);

        RebuildTrays();
    }

    /// <summary>
    /// Occurs when a horizontal swipe gesture locks and begins moving the row content.
    /// </summary>
    public event EventHandler? SwipeStarted;

    /// <summary>
    /// Occurs when a swipe animation finishes settling; the event argument is <see langword="true"/> if an action tray remains open, or <see langword="false"/> if the row is closed.
    /// </summary>
    public event EventHandler<bool>? SwipeEnded;

    /// <summary>
    /// Occurs after an enabled <see cref="WkSwipeAction"/> is invoked via tray tap or execute-mode swipe.
    /// </summary>
    public event EventHandler<WkSwipeAction>? ActionInvoked;

    /// <summary>
    /// Gets or sets the main row view translated during swipe gestures.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the actions revealed when swiping right from the leading edge.
    /// </summary>
    /// <remarks>Supports dynamic updates when the supplied collection implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkSwipeAction>? LeadingActions { get; set; }

    /// <summary>
    /// Gets or sets the actions revealed when swiping left from the trailing edge.
    /// </summary>
    /// <remarks>Supports dynamic updates when the supplied collection implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkSwipeAction>? TrailingActions { get; set; }

    /// <summary>
    /// Gets or sets whether swiping right reveals <see cref="LeadingActions"/> or executes the first enabled leading action automatically.
    /// </summary>
    /// <remarks>Defaults to <see cref="SwipeMode.Reveal"/>.</remarks>
    [BindableProperty]
    public partial SwipeMode LeadingSwipeMode { get; set; } = SwipeMode.Reveal;

    /// <summary>
    /// Gets or sets whether swiping left reveals <see cref="TrailingActions"/> or executes the first enabled trailing action automatically.
    /// </summary>
    /// <remarks>Defaults to <see cref="SwipeMode.Reveal"/>.</remarks>
    [BindableProperty]
    public partial SwipeMode TrailingSwipeMode { get; set; } = SwipeMode.Reveal;

    /// <summary>
    /// Gets or sets the width, in device-independent units, allocated to each swipe action button.
    /// </summary>
    /// <remarks>Defaults to <c>76</c> dp. Non-finite values or values less than or equal to zero fall back to <c>76</c> dp.</remarks>
    [BindableProperty]
    public partial double ActionWidth { get; set; } = DefaultActionWidth;

    /// <summary>
    /// Gets a value indicating whether either the leading or trailing action tray is currently open.
    /// </summary>
    public bool IsOpen => _openSide != SideClosed;

    /// <summary>
    /// Animates the row open to reveal <see cref="LeadingActions"/> when enabled and at least one leading action is configured.
    /// </summary>
    public void OpenLeading()
    {
        double width = GetTrayWidth(LeadingActions);
        if (!IsEnabled || width <= 0.0)
        {
            return;
        }

        SnapTo(SideLeading, width);
    }

    /// <summary>
    /// Animates the row open to reveal <see cref="TrailingActions"/> when enabled and at least one trailing action is configured.
    /// </summary>
    public void OpenTrailing()
    {
        double width = GetTrayWidth(TrailingActions);
        if (!IsEnabled || width <= 0.0)
        {
            return;
        }

        SnapTo(SideTrailing, -width);
    }

    /// <summary>
    /// Animates the row back to its closed resting position if open or displaced.
    /// </summary>
    public void Close()
    {
        if (_openSide == SideClosed && Math.Abs(_contentHost.TranslationX) < 0.5)
        {
            return;
        }

        SnapTo(SideClosed, 0.0);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _bodyHost.Content = BodyContent;
                break;
            case nameof(LeadingActions):
                _leadingSubscription.Set(LeadingActions);
                RebuildTrays();
                break;
            case nameof(TrailingActions):
                _trailingSubscription.Set(TrailingActions);
                RebuildTrays();
                break;
            case nameof(ActionWidth):
                RebuildTrays();
                break;
            case nameof(IsEnabled):
                if (!IsEnabled)
                {
                    CloseImmediately();
                }

                RebuildTrays();
                break;
        }
    }

    private static WkSwipeAction? FirstEnabledAction(IReadOnlyList<WkSwipeAction>? actions)
    {
        if (actions is null)
        {
            return null;
        }

        for (int i = 0; i < actions.Count; i++)
        {
            if (actions[i] is { IsEnabled: true } action)
            {
                return action;
            }
        }

        return null;
    }

    private double ResolveActionWidth()
    {
        return double.IsFinite(ActionWidth) && ActionWidth > 0.0 ? ActionWidth : DefaultActionWidth;
    }

    private double GetTrayWidth(IReadOnlyList<WkSwipeAction>? actions)
    {
        return actions is { Count: > 0 } ? actions.Count * ResolveActionWidth() : 0.0;
    }

    private void RebuildTrays()
    {
        BuildTray(_leadingTray, LeadingActions);
        BuildTray(_trailingTray, TrailingActions);

        double leadingWidth = GetTrayWidth(LeadingActions);
        double trailingWidth = GetTrayWidth(TrailingActions);
        if (_openSide == SideLeading && leadingWidth <= 0.0)
        {
            CloseImmediately();
        }
        else if (_openSide == SideTrailing && trailingWidth <= 0.0)
        {
            CloseImmediately();
        }
        else if (_openSide == SideLeading)
        {
            _contentHost.TranslationX = leadingWidth;
        }
        else if (_openSide == SideTrailing)
        {
            _contentHost.TranslationX = -trailingWidth;
        }

        UpdateTrayClips(_contentHost.TranslationX);
    }

    private void BuildTray(HorizontalStackLayout tray, IReadOnlyList<WkSwipeAction>? actions)
    {
        tray.Children.Clear();
        if (actions is not { Count: > 0 })
        {
            return;
        }

        double width = ResolveActionWidth();
        for (int i = 0; i < actions.Count; i++)
        {
            if (actions[i] is not { } action)
            {
                continue;
            }

            bool interactive = IsEnabled && action.IsEnabled;
            (string bgKey, string fgKey) = WkToneResources.ResolveFilled(action.Tone);

            VerticalStackLayout content = new()
            {
                Spacing = Spacings.Space25,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };

            if (!string.IsNullOrEmpty(action.Glyph))
            {
                WkIcon icon = new()
                {
                    Glyph = action.Glyph,
                    Size = WkSize.Small,
                    CustomColorKey = interactive ? fgKey : ColorKeys.OnSurfaceDisabled,
                    InputTransparent = true,
                };
                content.Children.Add(icon.Center());
            }

            WkLabel label = new()
            {
                Text = action.Label,
                Variant = WkLabelVariant.LabelSmall,
                CustomColorKey = interactive ? fgKey : ColorKeys.OnSurfaceDisabled,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                InputTransparent = true,
            };
            content.Children.Add(label.Center());

            SfEffectsView button = WkToneResources.CreateEffectsView(
                content,
                fgKey,
                isInteractive: interactive
            );
            button.WidthRequest = width;
            button.VerticalOptions = LayoutOptions.Fill;
            WkToneResources.SetDynamicBackground(
                button,
                interactive ? bgKey : ColorKeys.OnSurfaceDisabledContainer
            );
            button.TouchUp += (_, _) => InvokeAction(action);
            WkAccessibility.SetSemantics(button, action.Label);

            tray.Children.Add(button);
        }
    }

    private void InvokeAction(WkSwipeAction action)
    {
        if (!IsEnabled || !action.IsEnabled)
        {
            return;
        }

        if (action.CloseOnInvoke)
        {
            Close();
        }

        action.Action?.Invoke();
        action.Command.TryExecute(action.CommandParameter);

        ActionInvoked?.Invoke(this, action);
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _animationVersion++;
                _contentHost.CancelAnimations();
                _dragStartX = _contentHost.TranslationX;
                _isDragging = true;
                _panLocked = false;
                _panRejected = false;
                break;

            case GestureStatus.Running:
                if (!_isDragging || _panRejected)
                {
                    return;
                }

                if (!_panLocked)
                {
                    if (
                        Math.Abs(e.TotalX) < PanLockThresholdPx
                        && Math.Abs(e.TotalY) < PanLockThresholdPx
                    )
                    {
                        return;
                    }

                    if (Math.Abs(e.TotalY) >= Math.Abs(e.TotalX))
                    {
                        _panRejected = true;
                        return;
                    }

                    _panLocked = true;
                    _dragOverlay.Opacity = StateOpacities.Dragged;
                    SwipeStarted?.Invoke(this, EventArgs.Empty);
                }

                double leadingWidth = GetTrayWidth(LeadingActions);
                double trailingWidth = GetTrayWidth(TrailingActions);
                double clamped = Math.Clamp(_dragStartX + e.TotalX, -trailingWidth, leadingWidth);
                _contentHost.TranslationX = clamped;
                UpdateTrayClips(clamped);
                break;

            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                if (!_isDragging)
                {
                    return;
                }

                _isDragging = false;
                _dragOverlay.Opacity = 0.0;
                if (!_panLocked)
                {
                    return;
                }

                SettleAfterPan();
                break;
        }
    }

    private void SettleAfterPan()
    {
        double dx = _contentHost.TranslationX;
        double leadingWidth = GetTrayWidth(LeadingActions);
        double trailingWidth = GetTrayWidth(TrailingActions);

        if (dx > 0.0 && leadingWidth > 0.0)
        {
            SettleSide(dx, leadingWidth, SideLeading, LeadingSwipeMode, LeadingActions);
            return;
        }

        if (dx < 0.0 && trailingWidth > 0.0)
        {
            SettleSide(-dx, trailingWidth, SideTrailing, TrailingSwipeMode, TrailingActions);
            return;
        }

        SnapTo(SideClosed, 0.0);
    }

    private void SettleSide(
        double distance,
        double trayWidth,
        int side,
        SwipeMode mode,
        IReadOnlyList<WkSwipeAction>? actions
    )
    {
        double actionWidth = ResolveActionWidth();
        if (mode == SwipeMode.Execute)
        {
            double executeAt = Math.Min(actionWidth, trayWidth * ExecuteThresholdRatio);
            SnapTo(SideClosed, 0.0);
            if (distance >= executeAt && FirstEnabledAction(actions) is { } action)
            {
                InvokeAction(action);
            }

            return;
        }

        double openThreshold = Math.Min(
            actionWidth * OpenThresholdRatio,
            trayWidth * OpenThresholdRatio
        );
        if (distance >= openThreshold)
        {
            SnapTo(side, side == SideLeading ? trayWidth : -trayWidth);
        }
        else
        {
            SnapTo(SideClosed, 0.0);
        }
    }

    private void SnapTo(int targetSide, double targetX)
    {
        _ = SnapToAsync(targetSide, targetX);
    }

    private async Task SnapToAsync(int targetSide, double targetX)
    {
        int version = ++_animationVersion;
        bool wasOpen = _openSide != SideClosed;
        _openSide = targetSide;
        _closeOverlay.IsVisible = targetSide != SideClosed;

        _contentHost.CancelAnimations();
        if (Math.Abs(_contentHost.TranslationX - targetX) < 0.5)
        {
            _contentHost.TranslationX = targetX;
            UpdateTrayClips(targetX);
            if (wasOpen != IsOpen)
            {
                OnPropertyChanged(nameof(IsOpen));
            }

            SwipeEnded?.Invoke(this, IsOpen);
            return;
        }

        if (targetX != 0.0)
        {
            UpdateTrayClips(targetX);
        }

        _ = await _contentHost.TranslateToAsync(
            targetX,
            0.0,
            Motion.Short4,
            Motion.StandardDecelerate
        );
        if (version != _animationVersion)
        {
            return;
        }

        UpdateTrayClips(_contentHost.TranslationX);
        if (wasOpen != IsOpen)
        {
            OnPropertyChanged(nameof(IsOpen));
        }

        SwipeEnded?.Invoke(this, IsOpen);
    }

    private void CloseImmediately()
    {
        _animationVersion++;
        bool wasOpen = _openSide != SideClosed;
        _openSide = SideClosed;
        _isDragging = false;
        _panLocked = false;
        _panRejected = false;
        _dragOverlay.Opacity = 0.0;
        _closeOverlay.IsVisible = false;
        _contentHost.CancelAnimations();
        _contentHost.TranslationX = 0.0;
        UpdateTrayClips(0.0);
        if (wasOpen)
        {
            OnPropertyChanged(nameof(IsOpen));
        }
    }

    private void UpdateTrayClips(double dx)
    {
        double height = Math.Max(0.0, Height);
        if (dx > 0.5)
        {
            _leadingTray.IsVisible = true;
            _trailingTray.IsVisible = false;
            _leadingClip.Rect = new Rect(0.0, 0.0, dx, height);
        }
        else if (dx < -0.5)
        {
            double reveal = -dx;
            double trayWidth = GetTrayWidth(TrailingActions);
            _leadingTray.IsVisible = false;
            _trailingTray.IsVisible = true;
            _trailingClip.Rect = new Rect(Math.Max(0.0, trayWidth - reveal), 0.0, reveal, height);
        }
        else
        {
            _leadingTray.IsVisible = false;
            _trailingTray.IsVisible = false;
        }
    }

    private void OnRowHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            CloseImmediately();
        }
    }
}
