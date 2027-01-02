using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Interactive before/after comparison container with a clipped foreground layer, draggable <see cref="MaterialGlyphs.CompareArrows"/> divider handle (horizontal-locked so vertical scrolling stays smooth), and optional pill labels.
/// </summary>
public sealed partial class WkComparisonSlider : ContentView
{
    private const double HandleSize = 40.0;
    private const double PanLockThresholdPx = 6.0;

    private readonly ContentView _afterHost = new();
    private readonly ContentView _beforeHost;
    private readonly RectangleGeometry _beforeClip = new();
    private readonly BoxView _dividerLine;
    private readonly Border _handle;
    private readonly Border _beforeBadge;
    private readonly Border _afterBadge;
    private readonly WkLabel _beforeLabelView;
    private readonly WkLabel _afterLabelView;
    private readonly Grid _root;
    private double _dragStartPosition;
    private bool _isDragging;
    private bool _panLocked;
    private bool _panRejected;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkComparisonSlider"/> class.
    /// </summary>
    public WkComparisonSlider()
    {
        _beforeHost = new ContentView { Clip = _beforeClip };
        _dividerLine = new BoxView { WidthRequest = 2.0, InputTransparent = true }
            .CenterVertical()
            .DynamicResource(BoxView.ColorProperty, ColorKeys.Surface);
        _dividerLine.HorizontalOptions = LayoutOptions.Start;
        _dividerLine.VerticalOptions = LayoutOptions.Fill;

        _handle = new Border
        {
            WidthRequest = HandleSize,
            HeightRequest = HandleSize,
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = Thickness.Zero,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Content = new WkIcon
            {
                Glyph = MaterialGlyphs.CompareArrows,
                Size = WkSize.Small,
                Tone = WkTone.Primary,
                InputTransparent = true,
            }.Center(),
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerHigh),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        WkElevation.SetLevel(_handle, 2);

        _beforeBadge = BuildOverlayLabel(WkUIStrings.Current.Before, out _beforeLabelView)
            .Start()
            .Top()
            .Margins(Spacings.Space150, Spacings.Space150);
        _afterBadge = BuildOverlayLabel(WkUIStrings.Current.After, out _afterLabelView)
            .End()
            .Top()
            .Margins(Spacings.Space150, Spacings.Space150);

        _root = new Grid
        {
            IsClippedToBounds = true,
            Children =
            {
                _afterHost,
                _beforeHost,
                _beforeBadge,
                _afterBadge,
                _dividerLine,
                _handle,
            },
        };

        PanGestureRecognizer pan = new();
        pan.PanUpdated += OnPanUpdated;
        _handle.GestureRecognizers.Add(pan);

        Content = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = _root,
        }.DynamicResource(Border.StrokeProperty, ColorKeys.OutlineVariant);

        _root.SizeChanged += (_, _) => UpdateGeometry();
        UpdateLabels();
        UpdateGeometry();
    }

    /// <summary>
    /// Occurs when <see cref="Position"/> changes to a new clamped split ratio.
    /// </summary>
    public event EventHandler<double>? PositionChanged;

    /// <summary>
    /// Gets or sets the foreground view clipped to the left side of the divider handle.
    /// </summary>
    [BindableProperty]
    public partial View? BeforeContent { get; set; }

    /// <summary>
    /// Gets or sets the background view revealed to the right side of the divider handle.
    /// </summary>
    [BindableProperty]
    public partial View? AfterContent { get; set; }

    /// <summary>
    /// Gets or sets the normalized horizontal split ratio in the range <c>[0.0, 1.0]</c>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0.5</c> and uses two-way binding by default. Non-finite values fall back to <c>0.5</c>, and out-of-range values are clamped.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial double Position { get; set; } = 0.5;

    /// <summary>
    /// Gets or sets the overlay pill text shown at the top-start corner above <see cref="BeforeContent"/>.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.Before"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? BeforeLabel { get; set; }

    /// <summary>
    /// Gets or sets the overlay pill text shown at the top-end corner above <see cref="AfterContent"/>.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.After"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? AfterLabel { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the before and after corner badge labels are displayed.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowLabels { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BeforeContent):
                _beforeHost.Content = BeforeContent;
                break;
            case nameof(AfterContent):
                _afterHost.Content = AfterContent;
                break;
            case nameof(Position):
                double clamped = double.IsFinite(Position) ? Math.Clamp(Position, 0.0, 1.0) : 0.5;
                if (Math.Abs(clamped - Position) > 1e-6)
                {
                    Position = clamped;
                    return;
                }

                UpdateGeometry();
                PositionChanged?.Invoke(this, Position);
                break;
            case nameof(BeforeLabel):
            case nameof(AfterLabel):
            case nameof(ShowLabels):
                UpdateLabels();
                break;
        }
    }

    private static Border BuildOverlayLabel(string text, out WkLabel label)
    {
        label = new WkLabel
        {
            Text = text,
            Variant = WkLabelVariant.LabelSmall,
            CustomColorKey = ColorKeys.InverseOnSurface,
        };
        return new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = new Thickness(Spacings.Space100, Spacings.Space50),
            InputTransparent = true,
            Content = label,
        }.DynamicResource(BackgroundColorProperty, ColorKeys.InverseSurface);
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (!IsEnabled || _root.Width <= 0.0)
        {
            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _isDragging = true;
                _panLocked = false;
                _panRejected = false;
                _dragStartPosition = Position;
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
                }

                double delta = e.TotalX / _root.Width;
                Position = Math.Clamp(_dragStartPosition + delta, 0.0, 1.0);
                break;
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                _isDragging = false;
                _panLocked = false;
                _panRejected = false;
                break;
        }
    }

    private void UpdateLabels()
    {
        _beforeBadge.IsVisible = ShowLabels;
        _afterBadge.IsVisible = ShowLabels;
        _beforeLabelView.Text = string.IsNullOrWhiteSpace(BeforeLabel)
            ? WkUIStrings.Current.Before
            : BeforeLabel;
        _afterLabelView.Text = string.IsNullOrWhiteSpace(AfterLabel)
            ? WkUIStrings.Current.After
            : AfterLabel;
    }

    private void UpdateGeometry()
    {
        double w = _root.Width;
        double h = _root.Height;
        if (w <= 0.0 || h <= 0.0)
        {
            return;
        }

        double splitX = Math.Clamp(Position, 0.0, 1.0) * w;
        _beforeClip.Rect = new Rect(0.0, 0.0, splitX, h);
        _dividerLine.TranslationX = splitX - 1.0;
        _handle.TranslationX = Math.Clamp(
            splitX - (HandleSize * 0.5),
            0.0,
            Math.Max(0.0, w - HandleSize)
        );
    }
}
