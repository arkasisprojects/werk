using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Dual-thumb continuous or stepped range slider built on <see cref="GraphicsView"/> with live value readout, optional bounds labels, and helper text.
/// Use <see cref="WkSlider"/> for single-value selection and <see cref="WkNumericField"/> when exact keyboard entry is preferred.
/// </summary>
public sealed partial class WkRangeSlider : ContentView
{
    private const double ComparisonEpsilon = 1e-6;
    private const double DefaultMaximum = 100.0;
    private const double DefaultLower = 20.0;
    private const double DefaultUpper = 80.0;
    private const double CanvasHeight = 44.0;
    private const double OverlapThresholdPx = 0.5;
    private const double DragDirectionThresholdPx = 1.0;
    private const int ThumbNone = 0;
    private const int ThumbLower = 1;
    private const int ThumbUpper = 2;

    private readonly WkSliderTrackDrawable _drawable = new()
    {
        IsRange = true,
        LowerFraction = 0.2,
        UpperFraction = 0.8,
    };
    private readonly Grid _headerRow;
    private readonly WkLabel _label;
    private readonly WkLabel _valueLabel;
    private readonly GraphicsView _graphicsView;
    private readonly Grid _boundsRow;
    private readonly WkLabel _minBoundLabel;
    private readonly WkLabel _maxBoundLabel;
    private readonly WkLabel _helperLabel;
    private bool _syncingValues;
    private double _requestedLower = DefaultLower;
    private double _requestedUpper = DefaultUpper;
    private int _activeThumb;
    private bool _pendingOverlapChoice;
    private double _startX;
    private bool _isDragging;

    /// <summary>
    /// Initializes a new instance of <see cref="WkRangeSlider"/> with default bounds <c>0</c>–<c>100</c> and initial range <c>20</c>–<c>80</c>.
    /// </summary>
    public WkRangeSlider()
    {
        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new WkLabel { Variant = WkLabelVariant.LabelLarge }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _label)
                            .Column(0),
                        new WkLabel { Variant = WkLabelVariant.LabelLarge, Tone = WkTone.Muted }
                            .CenterVertical()
                            .Assign(out _valueLabel)
                            .Column(1),
                    },
                }.Assign(out _headerRow),
                new GraphicsView { Drawable = _drawable }
                    .Height(CanvasHeight)
                    .FillHorizontal()
                    .Assign(out _graphicsView),
                new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new WkLabel { Variant = WkLabelVariant.LabelSmall, Tone = WkTone.Muted }
                            .Assign(out _minBoundLabel)
                            .Column(0),
                        new WkLabel
                        {
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                            HorizontalTextAlignment = TextAlignment.End,
                        }
                            .Assign(out _maxBoundLabel)
                            .Column(1),
                    },
                }.Assign(out _boundsRow),
                new WkLabel { Variant = WkLabelVariant.BodySmall, Tone = WkTone.Muted }
                    .IsVisible(false)
                    .Assign(out _helperLabel),
            },
        };

        _graphicsView.StartInteraction += OnGraphicsStartInteraction;
        _graphicsView.DragInteraction += OnGraphicsDragInteraction;
        _graphicsView.EndInteraction += OnGraphicsEndInteraction;
        _graphicsView.CancelInteraction += OnGraphicsCancelInteraction;
        _graphicsView.SizeChanged += (_, _) => _graphicsView.Invalidate();

        WkToneResources.TrackThemeChanged(this, static el =>
            ((WkRangeSlider)el).RefreshThemeColors()
        );
        HandlerChanged += OnRangeSliderHandlerChanged;
        Loaded += OnRangeSliderLoaded;

        UpdateHeaderVisibility();
        UpdateBoundsDisplay();
        UpdateVisualState(fireEvent: false);
    }

    /// <summary>
    /// Occurs when <see cref="LowerValue"/> or <see cref="UpperValue"/> changes to a normalized finite value while loaded.
    /// </summary>
    public event EventHandler<(double Lower, double Upper)>? RangeChanged;

    /// <summary>
    /// Gets or sets the optional label displayed on the left side of the header row.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the lower bound of the slider range.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0</c>. Bounds are normalized using <see cref="WkSliderTrackDrawable.NormalizeBounds"/>.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangePropertyChanged))]
    public partial double Minimum { get; set; }

    /// <summary>
    /// Gets or sets the upper bound of the slider range.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>100</c>. Bounds are normalized using <see cref="WkSliderTrackDrawable.NormalizeBounds"/>.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangePropertyChanged))]
    public partial double Maximum { get; set; } = DefaultMaximum;

    /// <summary>
    /// Gets or sets the lower thumb value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and defaults to <c>20</c>. Non-finite values fall back to the normalized minimum.
    /// Once loaded, values are snapped to <see cref="Step"/>, clamped to the normalized bounds, and capped at <see cref="UpperValue"/>.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnLowerValuePropertyChanged)
    )]
    public partial double LowerValue { get; set; } = DefaultLower;

    /// <summary>
    /// Gets or sets the upper thumb value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and defaults to <c>80</c>. Non-finite values fall back to the normalized maximum.
    /// Once loaded, values are snapped to <see cref="Step"/>, clamped to the normalized bounds, and floored at <see cref="LowerValue"/>.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnUpperValuePropertyChanged)
    )]
    public partial double UpperValue { get; set; } = DefaultUpper;

    /// <summary>
    /// Gets or sets the step increment used to snap dragged and assigned values.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0</c> (continuous movement). Non-positive or non-finite values disable snapping.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangePropertyChanged))]
    public partial double Step { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the formatted range readout is shown in the header row.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowValue { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether minimum and maximum bound labels are shown below the track.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowBounds { get; set; } = true;

    /// <summary>
    /// Gets or sets the numeric format string applied to the range readout and bound labels.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"0"</c>. Formatted via <see cref="WkSliderTrackDrawable.FormatValue"/>.
    /// </remarks>
    [BindableProperty]
    public partial string ValueFormat { get; set; } = "0";

    /// <summary>
    /// Gets or sets an optional unit suffix appended to the range readout and bound labels via <see cref="WkSliderTrackDrawable.AppendUnitSuffix"/>.
    /// </summary>
    [BindableProperty]
    public partial string? UnitSuffix { get; set; }

    /// <summary>
    /// Gets or sets optional muted helper text displayed below the bounds row.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _label.Text = Label ?? string.Empty;
                _label.IsVisible = !string.IsNullOrWhiteSpace(Label);
                UpdateHeaderVisibility();
                UpdateAccessibility();
                break;
            case nameof(ShowValue):
                UpdateHeaderVisibility();
                UpdateAccessibility();
                break;
            case nameof(ShowBounds):
                _boundsRow.IsVisible = ShowBounds;
                break;
            case nameof(ValueFormat):
            case nameof(UnitSuffix):
                UpdateBoundsDisplay();
                UpdateVisualState(fireEvent: false);
                break;
            case nameof(HelperText):
                _helperLabel.Text = HelperText ?? string.Empty;
                _helperLabel.IsVisible = !string.IsNullOrWhiteSpace(HelperText);
                UpdateAccessibility();
                break;
            case nameof(IsEnabled):
                _drawable.IsEnabled = IsEnabled;
                _label.IsEnabled = IsEnabled;
                _valueLabel.IsEnabled = IsEnabled;
                _minBoundLabel.IsEnabled = IsEnabled;
                _maxBoundLabel.IsEnabled = IsEnabled;
                _helperLabel.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    ResetDragState();
                }

                _graphicsView.Invalidate();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private static void OnLowerValuePropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is WkRangeSlider slider && newValue is double raw)
        {
            slider.HandleEndpointChanged(isLower: true, raw);
        }
    }

    private static void OnUpperValuePropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is WkRangeSlider slider && newValue is double raw)
        {
            slider.HandleEndpointChanged(isLower: false, raw);
        }
    }

    private void HandleEndpointChanged(bool isLower, double raw)
    {
        (double min, double max) = GetNormalizedBounds();
        if (!double.IsFinite(raw))
        {
            double fallback = isLower ? min : max;
            using (new WkSyncScope(ref _syncingValues))
            {
                if (isLower)
                {
                    LowerValue = fallback;
                }
                else
                {
                    UpperValue = fallback;
                }
            }

            if (isLower)
            {
                _requestedLower = fallback;
            }
            else
            {
                _requestedUpper = fallback;
            }

            UpdateVisualState(fireEvent: false);
            return;
        }

        if (isLower)
        {
            _requestedLower = raw;
        }
        else
        {
            _requestedUpper = raw;
        }

        if (_syncingValues)
        {
            return;
        }

        bool crossesPreload = isLower ? raw > _requestedUpper : raw < _requestedLower;
        if (!IsLoaded && (raw < min || raw > max || crossesPreload))
        {
            UpdateVisualState(fireEvent: false);
            return;
        }

        double normalized = isLower
            ? Math.Min(SnapAndClamp(raw, min, max), SnapAndClamp(UpperValue, min, max))
            : Math.Max(SnapAndClamp(raw, min, max), SnapAndClamp(LowerValue, min, max));
        if (Math.Abs(normalized - raw) > ComparisonEpsilon)
        {
            if (isLower)
            {
                LowerValue = normalized;
            }
            else
            {
                UpperValue = normalized;
            }

            return;
        }

        UpdateVisualState(fireEvent: true);
    }

    private static void OnRangePropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is not WkRangeSlider slider)
        {
            return;
        }

        slider.UpdateBoundsDisplay();
        slider.ReconcileRangeAndValues(fireEvent: slider.IsLoaded, allowDeferral: !slider.IsLoaded);
    }

    private void OnRangeSliderLoaded(object? sender, EventArgs e)
    {
        RefreshThemeColors();
        UpdateBoundsDisplay();
        ReconcileRangeAndValues(fireEvent: false, allowDeferral: false);
    }

    private void OnRangeSliderHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is not null)
        {
            RefreshThemeColors();
        }
        else
        {
            ResetDragState();
        }
    }

    private void RefreshThemeColors()
    {
        _drawable.RefreshColors();
        _graphicsView.Invalidate();
    }

    private void OnGraphicsStartInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || _graphicsView.Width <= 0.0 || e.Touches.Length == 0)
        {
            return;
        }

        double x = e.Touches[0].X;
        _startX = x;
        _isDragging = true;
        (_activeThumb, _pendingOverlapChoice) = ResolveThumbSelection(x);
        if (!_pendingOverlapChoice)
        {
            UpdateThumbFromX(_activeThumb, x);
        }
    }

    private void OnGraphicsDragInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || !_isDragging || _graphicsView.Width <= 0.0 || e.Touches.Length == 0)
        {
            return;
        }

        double x = e.Touches[0].X;
        if (_pendingOverlapChoice && Math.Abs(x - _startX) > DragDirectionThresholdPx)
        {
            _activeThumb = x > _startX ? ThumbUpper : ThumbLower;
            _pendingOverlapChoice = false;
        }

        if (!_pendingOverlapChoice && _activeThumb != ThumbNone)
        {
            UpdateThumbFromX(_activeThumb, x);
        }
    }

    private void OnGraphicsEndInteraction(object? sender, TouchEventArgs e)
    {
        ResetDragState();
    }

    private void OnGraphicsCancelInteraction(object? sender, EventArgs e)
    {
        ResetDragState();
    }

    private void ResetDragState()
    {
        _activeThumb = ThumbNone;
        _pendingOverlapChoice = false;
        _isDragging = false;
    }

    private (int Thumb, bool PendingOverlap) ResolveThumbSelection(double x)
    {
        if (
            !WkSliderTrackDrawable.TryGetTrackMetrics(
                _graphicsView.Width,
                out double inset,
                out double trackWidth
            )
        )
        {
            return (ThumbLower, false);
        }

        (double min, double max) = GetNormalizedBounds();
        double lowerX =
            inset + (WkSliderTrackDrawable.GetFraction(LowerValue, min, max) * trackWidth);
        double upperX =
            inset + (WkSliderTrackDrawable.GetFraction(UpperValue, min, max) * trackWidth);

        if (Math.Abs(lowerX - upperX) <= OverlapThresholdPx)
        {
            if (Math.Abs(x - lowerX) > OverlapThresholdPx)
            {
                return (x > lowerX ? ThumbUpper : ThumbLower, false);
            }

            return (LowerValue <= min + ComparisonEpsilon ? ThumbUpper : ThumbLower, true);
        }

        double distLower = Math.Abs(x - lowerX);
        double distUpper = Math.Abs(x - upperX);
        return (distLower <= distUpper ? ThumbLower : ThumbUpper, false);
    }

    private void UpdateThumbFromX(int thumb, double x)
    {
        if (
            !WkSliderTrackDrawable.TryGetTrackMetrics(
                _graphicsView.Width,
                out double inset,
                out double trackWidth
            )
        )
        {
            return;
        }

        (double min, double max) = GetNormalizedBounds();
        double fraction = Math.Clamp((x - inset) / trackWidth, 0.0, 1.0);
        double raw = min + (fraction * (max - min));
        double snapped = SnapAndClamp(raw, min, max);

        if (thumb == ThumbLower)
        {
            double clampedLower = Math.Min(snapped, UpperValue);
            if (Math.Abs(clampedLower - LowerValue) > ComparisonEpsilon)
            {
                LowerValue = clampedLower;
            }
        }
        else if (thumb == ThumbUpper)
        {
            double clampedUpper = Math.Max(snapped, LowerValue);
            if (Math.Abs(clampedUpper - UpperValue) > ComparisonEpsilon)
            {
                UpperValue = clampedUpper;
            }
        }
    }

    private (double Min, double Max) GetNormalizedBounds()
    {
        return WkSliderTrackDrawable.NormalizeBounds(Minimum, Maximum, DefaultMaximum);
    }

    private double SnapAndClamp(double raw, double min, double max)
    {
        return WkSliderTrackDrawable.NormalizeStepValue(raw, min, max, Step);
    }

    private void ReconcileRangeAndValues(bool fireEvent, bool allowDeferral)
    {
        if (allowDeferral && Maximum < Minimum)
        {
            UpdateVisualState(fireEvent: false);
            return;
        }

        (double min, double max) = GetNormalizedBounds();
        double sourceLower = IsLoaded ? LowerValue : _requestedLower;
        double sourceUpper = IsLoaded ? UpperValue : _requestedUpper;

        double normLower = SnapAndClamp(sourceLower, min, max);
        double normUpper = SnapAndClamp(sourceUpper, min, max);
        if (normLower > normUpper)
        {
            normUpper = normLower;
        }

        bool lowerChanged = Math.Abs(normLower - LowerValue) > ComparisonEpsilon;
        bool upperChanged = Math.Abs(normUpper - UpperValue) > ComparisonEpsilon;

        if (lowerChanged || upperChanged)
        {
            using (new WkSyncScope(ref _syncingValues))
            {
                if (lowerChanged)
                {
                    LowerValue = normLower;
                }

                if (upperChanged)
                {
                    UpperValue = normUpper;
                }
            }
        }

        UpdateVisualState(fireEvent: fireEvent && (lowerChanged || upperChanged));
    }

    private void UpdateVisualState(bool fireEvent)
    {
        (double min, double max) = GetNormalizedBounds();
        double effectiveLower = SnapAndClamp(LowerValue, min, max);
        double effectiveUpper = Math.Max(effectiveLower, SnapAndClamp(UpperValue, min, max));

        double lowerFraction = WkSliderTrackDrawable.GetFraction(effectiveLower, min, max);
        double upperFraction = Math.Max(
            lowerFraction,
            WkSliderTrackDrawable.GetFraction(effectiveUpper, min, max)
        );

        _drawable.LowerFraction = lowerFraction;
        _drawable.UpperFraction = upperFraction;
        _graphicsView.Invalidate();

        _valueLabel.Text = WkSliderTrackDrawable.AppendUnitSuffix(
            $"{WkSliderTrackDrawable.FormatValue(effectiveLower, ValueFormat)} – {WkSliderTrackDrawable.FormatValue(effectiveUpper, ValueFormat)}",
            UnitSuffix
        );
        UpdateAccessibility();

        if (fireEvent)
        {
            RangeChanged?.Invoke(this, (LowerValue, UpperValue));
        }
    }

    private void UpdateBoundsDisplay()
    {
        (double min, double max) = GetNormalizedBounds();
        _minBoundLabel.Text = WkSliderTrackDrawable.AppendUnitSuffix(
            WkSliderTrackDrawable.FormatValue(min, ValueFormat),
            UnitSuffix
        );
        _maxBoundLabel.Text = WkSliderTrackDrawable.AppendUnitSuffix(
            WkSliderTrackDrawable.FormatValue(max, ValueFormat),
            UnitSuffix
        );
        _boundsRow.IsVisible = ShowBounds;
    }

    private void UpdateHeaderVisibility()
    {
        _valueLabel.IsVisible = ShowValue;
        _headerRow.IsVisible = _label.IsVisible || ShowValue;
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _graphicsView,
            fallbackDescription: WkAccessibility.JoinParts(
                Label,
                ShowValue ? _valueLabel.Text : null
            ),
            fallbackHint: HelperText
        );
    }
}
