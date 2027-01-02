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
/// Labeled single-value slider built on <see cref="GraphicsView"/> with optional step snapping, formatted live value readout, and helper text.
/// Use <see cref="WkRangeSlider"/> for dual-thumb intervals and <see cref="WkNumericField"/> when exact keyboard entry is preferred.
/// </summary>
public sealed partial class WkSlider : ContentView
{
    private const double ComparisonEpsilon = 1e-6;
    private const double DefaultMaximum = 100.0;
    private const double CanvasHeight = 44.0;

    private readonly WkSliderTrackDrawable _drawable = new() { IsRange = false };
    private readonly Grid _headerRow;
    private readonly WkLabel _label;
    private readonly WkLabel _valueLabel;
    private readonly GraphicsView _graphicsView;
    private readonly Grid _boundsRow;
    private readonly WkLabel _minBoundLabel;
    private readonly WkLabel _maxBoundLabel;
    private readonly WkLabel _helperLabel;
    private bool _syncingValue;
    private double _requestedValue;
    private bool _isDragging;

    /// <summary>
    /// Initializes a new instance of <see cref="WkSlider"/> with default bounds <c>0</c>–<c>100</c>.
    /// </summary>
    public WkSlider()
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
        _graphicsView.SizeChanged += OnGraphicsSizeChanged;

        WkToneResources.TrackThemeChanged(this, static el => ((WkSlider)el).RefreshThemeColors());
        HandlerChanged += OnSliderHandlerChanged;
        Loaded += OnSliderLoaded;

        UpdateHeaderVisibility();
        UpdateBoundsDisplay();
        UpdateVisualState(fireEvent: false);
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes to a normalized finite value while loaded.
    /// </summary>
    public event EventHandler<double>? ValueChanged;

    /// <summary>
    /// Gets or sets the optional label displayed on the left side of the header row.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the current slider value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Non-finite values fall back to the normalized minimum.
    /// Once loaded, values are snapped to <see cref="Step"/> and clamped to the normalized bounds.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnValuePropertyChanged)
    )]
    public partial double Value { get; set; }

    /// <summary>
    /// Gets or sets the lower bound of the slider range.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0</c>. Bounds are normalized using <see cref="WkSliderTrackDrawable.NormalizeBounds"/>.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangeChanged))]
    public partial double Minimum { get; set; }

    /// <summary>
    /// Gets or sets the upper bound of the slider range.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>100</c>. Bounds are normalized using <see cref="WkSliderTrackDrawable.NormalizeBounds"/>.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangeChanged))]
    public partial double Maximum { get; set; } = DefaultMaximum;

    /// <summary>
    /// Gets or sets the step increment used to snap dragged and assigned values.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0</c> (continuous movement). Non-positive or non-finite values disable snapping.
    /// </remarks>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangeChanged))]
    public partial double Step { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the formatted current value is shown in the header row.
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
    /// Defaults to <see langword="false"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowBounds { get; set; }

    /// <summary>
    /// Gets or sets the numeric format string applied to the value readout and bound labels.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"0"</c>. Formatted via <see cref="WkSliderTrackDrawable.FormatValue"/>.
    /// </remarks>
    [BindableProperty]
    public partial string ValueFormat { get; set; } = "0";

    /// <summary>
    /// Gets or sets an optional unit suffix appended to the value readout and bound labels via <see cref="WkSliderTrackDrawable.AppendUnitSuffix"/>.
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
                UpdateValueDisplay();
                UpdateHeaderVisibility();
                UpdateAccessibility();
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
                    _isDragging = false;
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

    private static void OnValuePropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is not WkSlider slider || newValue is not double raw)
        {
            return;
        }

        if (!double.IsFinite(raw))
        {
            double fallback = slider.GetNormalizedBounds().Min;
            using (new WkSyncScope(ref slider._syncingValue))
            {
                slider.Value = fallback;
            }

            slider._requestedValue = fallback;
            slider.UpdateVisualState(fireEvent: false);
            return;
        }

        slider._requestedValue = raw;
        if (slider._syncingValue)
        {
            return;
        }

        (double min, double max) = slider.GetNormalizedBounds();
        if (!slider.IsLoaded && (raw < min || raw > max))
        {
            slider.UpdateVisualState(fireEvent: false);
            return;
        }

        double normalized = slider.NormalizeValue(raw);
        if (Math.Abs(normalized - raw) > ComparisonEpsilon)
        {
            slider.Value = normalized;
            return;
        }

        slider.UpdateVisualState(fireEvent: true);
    }

    private static void OnRangeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not WkSlider slider)
        {
            return;
        }

        slider.UpdateBoundsDisplay();
        slider.ReconcileRangeAndValue(fireEvent: slider.IsLoaded, allowDeferral: !slider.IsLoaded);
    }

    private void OnSliderLoaded(object? sender, EventArgs e)
    {
        RefreshThemeColors();
        UpdateBoundsDisplay();
        ReconcileRangeAndValue(fireEvent: false, allowDeferral: false);
    }

    private void OnSliderHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is not null)
        {
            RefreshThemeColors();
        }
        else
        {
            _isDragging = false;
        }
    }

    private void RefreshThemeColors()
    {
        _drawable.RefreshColors();
        _graphicsView.Invalidate();
    }

    private void OnGraphicsSizeChanged(object? sender, EventArgs e)
    {
        _graphicsView.Invalidate();
    }

    private void OnGraphicsStartInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || _graphicsView.Width <= 0.0 || e.Touches.Length == 0)
        {
            return;
        }

        _isDragging = true;
        UpdateValueFromX(e.Touches[0].X);
    }

    private void OnGraphicsDragInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || !_isDragging || _graphicsView.Width <= 0.0 || e.Touches.Length == 0)
        {
            return;
        }

        UpdateValueFromX(e.Touches[0].X);
    }

    private void OnGraphicsEndInteraction(object? sender, TouchEventArgs e)
    {
        _isDragging = false;
    }

    private void OnGraphicsCancelInteraction(object? sender, EventArgs e)
    {
        _isDragging = false;
    }

    private void UpdateValueFromX(double x)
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
        double normalized = NormalizeValue(raw);
        if (Math.Abs(normalized - Value) > ComparisonEpsilon)
        {
            Value = normalized;
        }
    }

    private (double Min, double Max) GetNormalizedBounds()
    {
        return WkSliderTrackDrawable.NormalizeBounds(Minimum, Maximum, DefaultMaximum);
    }

    private double NormalizeValue(double raw)
    {
        (double min, double max) = GetNormalizedBounds();
        return WkSliderTrackDrawable.NormalizeStepValue(raw, min, max, Step);
    }

    private void ReconcileRangeAndValue(bool fireEvent, bool allowDeferral)
    {
        if (allowDeferral && Maximum < Minimum)
        {
            UpdateVisualState(fireEvent: false);
            return;
        }

        double source = IsLoaded ? Value : _requestedValue;
        double normalized = NormalizeValue(source);
        bool changed = Math.Abs(normalized - Value) > ComparisonEpsilon;

        if (changed)
        {
            using (new WkSyncScope(ref _syncingValue))
            {
                Value = normalized;
            }
        }

        UpdateVisualState(fireEvent: fireEvent && changed);
    }

    private void UpdateVisualState(bool fireEvent)
    {
        (double min, double max) = GetNormalizedBounds();
        double effective = NormalizeValue(Value);
        _drawable.UpperFraction = WkSliderTrackDrawable.GetFraction(effective, min, max);
        _graphicsView.Invalidate();
        UpdateValueDisplay();
        UpdateAccessibility();

        if (fireEvent)
        {
            ValueChanged?.Invoke(this, Value);
        }
    }

    private void UpdateValueDisplay()
    {
        _valueLabel.Text = WkSliderTrackDrawable.AppendUnitSuffix(
            WkSliderTrackDrawable.FormatValue(Value, ValueFormat),
            UnitSuffix
        );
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
