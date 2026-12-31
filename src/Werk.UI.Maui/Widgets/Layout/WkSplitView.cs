using System;
using System.Diagnostics;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Resizable two-pane container with a draggable splitter handle and double-tap reset supporting horizontal or vertical orientation.
/// Use <see cref="WkMasterDetailLayout"/> for responsive breakpoint-driven pane collapsing without a drag handle.
/// </summary>
public sealed partial class WkSplitView : ContentView
{
    private const double DefaultLeadingSize = 280.0;
    private const double DefaultMinLeadingSize = 140.0;
    private const double DefaultMinTrailingSize = 160.0;
    private const double SplitterHitSize = 16.0;
    private const double DoubleTapWindowMs = 350.0;

    private readonly Grid _root = new() { ColumnSpacing = 0.0, RowSpacing = 0.0 };
    private readonly ContentView _leadingHost = new();
    private readonly ContentView _trailingHost = new();
    private readonly SplitterDrawable _splitterDrawable = new();
    private readonly GraphicsView _dragSurface;
    private double _dragStartLeadingSize;
    private double _dragStartPointerPos;
    private long _lastTapTicks;
    private bool _isDragging;
    private bool _isHovered;
    private bool _usePlatformDrag;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSplitView"/> class with horizontal orientation and a resizable splitter.
    /// </summary>
    public WkSplitView()
    {
        _dragSurface = new GraphicsView
        {
            Drawable = _splitterDrawable,
            BackgroundColor = Colors.Transparent,
        };
        _dragSurface.StartInteraction += OnSplitterStartInteraction;
        _dragSurface.DragInteraction += OnSplitterDragInteraction;
        _dragSurface.EndInteraction += OnSplitterEndInteraction;
        _dragSurface.CancelInteraction += OnSplitterCancelInteraction;
        _dragSurface.StartHoverInteraction += OnSplitterStartHoverInteraction;
        _dragSurface.EndHoverInteraction += OnSplitterEndHoverInteraction;
        _dragSurface.HandlerChanged += (_, _) =>
        {
            bool handled = false;
            AttachPlatformDragCapture(ref handled);
            _usePlatformDrag = handled;
        };
        _dragSurface.HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                DetachPlatformDragCapture();
                _usePlatformDrag = false;
            }
        };

        _root.Children.Add(_leadingHost);
        _root.Children.Add(_dragSurface);
        _root.Children.Add(_trailingHost);

        Content = _root;
        WkToneResources.TrackThemeChanged(this, static el =>
            ((WkSplitView)el).UpdateSplitterVisuals()
        );
        HandlerChanged += (_, _) => UpdateSplitterVisuals();
        SizeChanged += (_, _) => ApplySizes();
        Unloaded += (_, _) => ResetDrag();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                ResetDrag();
            }
        };

        ApplyOrientation();
        UpdateSplitterVisuals();
    }

    /// <summary>
    /// Occurs when the user drags the splitter handle or double-taps it to reset <see cref="LeadingSize"/>.
    /// </summary>
    public event EventHandler<double>? SplitChanged;

    /// <summary>
    /// Gets or sets the content displayed in the leading (left or top) pane.
    /// </summary>
    [BindableProperty]
    public partial View? LeadingContent { get; set; }

    /// <summary>
    /// Gets or sets the content displayed in the trailing (right or bottom) pane.
    /// </summary>
    [BindableProperty]
    public partial View? TrailingContent { get; set; }

    /// <summary>
    /// Gets or sets whether the panes are arranged horizontally (side by side) or vertically (stacked).
    /// </summary>
    /// <remarks>Defaults to <see cref="StackOrientation.Horizontal"/>.</remarks>
    [BindableProperty]
    public partial StackOrientation Orientation { get; set; } = StackOrientation.Horizontal;

    /// <summary>
    /// Gets or sets the width or height, in device-independent units, of the leading pane.
    /// </summary>
    /// <remarks>Defaults to <c>280</c> dp with two-way binding. Clamped between <see cref="MinLeadingSize"/> and the remaining space after subtracting the splitter handle and <see cref="MinTrailingSize"/>. Double-tapping the splitter resets this value to <c>280</c> dp.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial double LeadingSize { get; set; } = DefaultLeadingSize;

    /// <summary>
    /// Gets or sets the minimum size, in device-independent units, enforced on the leading pane.
    /// </summary>
    /// <remarks>Defaults to <c>140</c> dp. Non-finite or negative values fall back to <c>140</c> dp.</remarks>
    [BindableProperty]
    public partial double MinLeadingSize { get; set; } = DefaultMinLeadingSize;

    /// <summary>
    /// Gets or sets the minimum size, in device-independent units, enforced on the trailing pane.
    /// </summary>
    /// <remarks>Defaults to <c>160</c> dp. Non-finite or negative values fall back to <c>160</c> dp.</remarks>
    [BindableProperty]
    public partial double MinTrailingSize { get; set; } = DefaultMinTrailingSize;

    /// <summary>
    /// Gets or sets a value indicating whether the user can drag or double-tap the splitter handle to resize panes.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>.</remarks>
    [BindableProperty]
    public partial bool IsResizable { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(LeadingContent):
                _leadingHost.Content = LeadingContent;
                break;
            case nameof(TrailingContent):
                _trailingHost.Content = TrailingContent;
                break;
            case nameof(Orientation):
                ResetDrag();
                ApplyOrientation();
                break;
            case nameof(LeadingSize):
            case nameof(MinLeadingSize):
            case nameof(MinTrailingSize):
                ApplySizes();
                break;
            case nameof(IsResizable):
            case nameof(IsEnabled):
                if (!IsResizable || !IsEnabled)
                {
                    ResetDrag();
                }

                UpdateSplitterVisuals();
                break;
        }
    }

    private void ApplyOrientation()
    {
        _root.ColumnDefinitions.Clear();
        _root.RowDefinitions.Clear();

        if (Orientation == StackOrientation.Horizontal)
        {
            _root.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(DefaultLeadingSize)));
            _root.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(SplitterHitSize)));
            _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            Grid.SetColumn(_leadingHost, 0);
            Grid.SetRow(_leadingHost, 0);
            Grid.SetColumn(_dragSurface, 1);
            Grid.SetRow(_dragSurface, 0);
            Grid.SetColumn(_trailingHost, 2);
            Grid.SetRow(_trailingHost, 0);

            _splitterDrawable.IsHorizontal = true;
            _dragSurface.WidthRequest = SplitterHitSize;
            _dragSurface.ClearValue(HeightRequestProperty);
            _dragSurface.HorizontalOptions = LayoutOptions.Fill;
            _dragSurface.VerticalOptions = LayoutOptions.Fill;
        }
        else
        {
            _root.RowDefinitions.Add(new RowDefinition(new GridLength(DefaultLeadingSize)));
            _root.RowDefinitions.Add(new RowDefinition(new GridLength(SplitterHitSize)));
            _root.RowDefinitions.Add(new RowDefinition(GridLength.Star));

            Grid.SetRow(_leadingHost, 0);
            Grid.SetColumn(_leadingHost, 0);
            Grid.SetRow(_dragSurface, 1);
            Grid.SetColumn(_dragSurface, 0);
            Grid.SetRow(_trailingHost, 2);
            Grid.SetColumn(_trailingHost, 0);

            _splitterDrawable.IsHorizontal = false;
            _dragSurface.HeightRequest = SplitterHitSize;
            _dragSurface.ClearValue(WidthRequestProperty);
            _dragSurface.HorizontalOptions = LayoutOptions.Fill;
            _dragSurface.VerticalOptions = LayoutOptions.Fill;
        }

        ApplySizes();
        _dragSurface.Invalidate();
    }

    private double ClampSize(double requested)
    {
        double minLead =
            double.IsFinite(MinLeadingSize) && MinLeadingSize >= 0.0
                ? MinLeadingSize
                : DefaultMinLeadingSize;
        double minTrail =
            double.IsFinite(MinTrailingSize) && MinTrailingSize >= 0.0
                ? MinTrailingSize
                : DefaultMinTrailingSize;
        double safeRequest = double.IsFinite(requested) ? requested : DefaultLeadingSize;

        double totalSpan = Orientation == StackOrientation.Horizontal ? Width : Height;
        if (totalSpan <= 0.0)
        {
            return Math.Max(minLead, safeRequest);
        }

        double maxLead = Math.Max(minLead, totalSpan - SplitterHitSize - minTrail);
        return Math.Clamp(safeRequest, minLead, maxLead);
    }

    private void ApplySizes()
    {
        double clamped = ClampSize(LeadingSize);
        if (Orientation == StackOrientation.Horizontal && _root.ColumnDefinitions.Count == 3)
        {
            _root.ColumnDefinitions[0].Width = new GridLength(clamped);
        }
        else if (Orientation == StackOrientation.Vertical && _root.RowDefinitions.Count == 3)
        {
            _root.RowDefinitions[0].Height = new GridLength(clamped);
        }
    }

    private double GetPointerAxisInRoot(PointF touch)
    {
        return Orientation == StackOrientation.Horizontal
            ? _dragSurface.X + touch.X
            : _dragSurface.Y + touch.Y;
    }

    private void BeginSplitterDrag(double pointerAxisInRoot)
    {
        if (!IsEnabled || !IsResizable)
        {
            return;
        }

        long now = Stopwatch.GetTimestamp();
        if (
            _lastTapTicks != 0
            && Stopwatch.GetElapsedTime(_lastTapTicks, now).TotalMilliseconds <= DoubleTapWindowMs
        )
        {
            _lastTapTicks = 0;
            _isDragging = false;
            SetLeadingSize(DefaultLeadingSize);
            UpdateSplitterVisuals();
            return;
        }

        _lastTapTicks = now;
        _dragStartLeadingSize = ClampSize(LeadingSize);
        _dragStartPointerPos = pointerAxisInRoot;
        _isDragging = true;
        UpdateSplitterVisuals();
    }

    private void UpdateSplitterDrag(double pointerAxisInRoot)
    {
        if (!IsEnabled || !IsResizable || !_isDragging)
        {
            return;
        }

        double delta = pointerAxisInRoot - _dragStartPointerPos;
        if (Math.Abs(delta) > 0.5)
        {
            _lastTapTicks = 0;
        }

        SetLeadingSize(_dragStartLeadingSize + delta);
    }

    private void EndSplitterDrag()
    {
        _isDragging = false;
        ReleasePlatformDragCapture();
        UpdateSplitterVisuals();
    }

    private void OnSplitterStartInteraction(object? sender, TouchEventArgs e)
    {
        if (_usePlatformDrag || e.Touches.Length == 0)
        {
            return;
        }

        BeginSplitterDrag(GetPointerAxisInRoot(e.Touches[0]));
    }

    private void OnSplitterDragInteraction(object? sender, TouchEventArgs e)
    {
        if (_usePlatformDrag || e.Touches.Length == 0)
        {
            return;
        }

        UpdateSplitterDrag(GetPointerAxisInRoot(e.Touches[0]));
    }

    private void OnSplitterEndInteraction(object? sender, TouchEventArgs e)
    {
        if (_usePlatformDrag)
        {
            return;
        }

        EndSplitterDrag();
    }

    private void OnSplitterCancelInteraction(object? sender, EventArgs e)
    {
        if (_usePlatformDrag)
        {
            return;
        }

        EndSplitterDrag();
    }

    private void OnSplitterStartHoverInteraction(object? sender, TouchEventArgs e)
    {
        _isHovered = true;
        UpdateSplitterVisuals();
    }

    private void OnSplitterEndHoverInteraction(object? sender, EventArgs e)
    {
        _isHovered = false;
        UpdateSplitterVisuals();
    }

    private void SetLeadingSize(double requested)
    {
        double clamped = ClampSize(requested);
        if (Math.Abs(clamped - LeadingSize) <= 0.5)
        {
            ApplySizes();
            return;
        }

        LeadingSize = clamped;
        SplitChanged?.Invoke(this, clamped);
    }

    private void ResetDrag()
    {
        ReleasePlatformDragCapture();
        if (!_isDragging && !_isHovered)
        {
            return;
        }

        _isDragging = false;
        _isHovered = false;
        UpdateSplitterVisuals();
    }

    private void UpdateSplitterVisuals()
    {
        bool canResize = IsEnabled && IsResizable;
        bool active = canResize && (_isDragging || _isHovered);
        _splitterDrawable.ShowGrip = canResize;
        _splitterDrawable.LineColor = WkToneResources.ResolveColor(
            ColorKeys.OutlineVariant,
            Colors.Transparent
        );
        _splitterDrawable.GripColor = WkToneResources.ResolveColor(
            active ? ColorKeys.Primary : ColorKeys.OnSurfaceVariantDragHandle,
            Colors.Transparent
        );
        _splitterDrawable.StateLayerColor =
            canResize && _isDragging
                ? WkToneResources
                    .ResolveColor(ColorKeys.Primary, Colors.Transparent)
                    .WithAlpha(StateOpacities.Dragged)
            : canResize && _isHovered
                ? WkToneResources
                    .ResolveColor(ColorKeys.OnSurface, Colors.Transparent)
                    .WithAlpha(StateOpacities.Hover)
            : Colors.Transparent;
        _dragSurface.Invalidate();
    }

    partial void AttachPlatformDragCapture(ref bool handled);

    partial void DetachPlatformDragCapture();

    partial void ReleasePlatformDragCapture();
}
