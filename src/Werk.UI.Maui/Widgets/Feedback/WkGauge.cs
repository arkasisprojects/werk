using System;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Circular 270-degree or linear range gauge displaying a bounded value with optional unit formatting, bounds labels, and capacity gradient coloring.
/// Use <see cref="WkProgressIndicator"/> for indeterminate loading or unbounded progress feedback.
/// </summary>
public sealed partial class WkGauge : ContentView
{
    private const double DefaultMaximum = 100.0;
    private const double SmallCircularDiameter = 88.0;
    private const double MediumCircularDiameter = 112.0;
    private const double LargeCircularDiameter = 140.0;
    private const float SmallStrokeWidth = 8f;
    private const float MediumStrokeWidth = 10f;
    private const float LargeStrokeWidth = 12f;
    private const double LinearCanvasHeight = 24.0;
    private const float WarningCapacityThreshold = 0.35f;
    private const float ErrorCapacityThreshold = 0.75f;

    private readonly WkGaugeDrawable _drawable = new();
    private VerticalStackLayout? _circularContainer;
    private Grid? _circularPlotGrid;
    private GraphicsView? _circularGraphicsView;
    private WkLabel? _circularValueLabel;
    private WkLabel? _circularCaptionLabel;
    private VerticalStackLayout? _linearContainer;
    private WkLabel? _linearTitleLabel;
    private WkLabel? _linearValueLabel;
    private GraphicsView? _linearGraphicsView;
    private Grid? _boundsRow;
    private WkLabel? _minBoundLabel;
    private WkLabel? _maxBoundLabel;
    private string _formattedValue = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkGauge"/> class.
    /// </summary>
    public WkGauge()
    {
        WkToneResources.TrackThemeChanged(this, static el => ((WkGauge)el).UpdateThemeColors());
        HandlerChanged += OnGaugeHandlerChanged;

        ApplyVariant();
        ApplySize();
        ApplyLabel();
        ApplyValueAndRange();
        UpdateThemeColors();
    }

    /// <summary>
    /// Gets or sets the gauge layout orientation.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkGaugeVariant.Circular"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkGaugeVariant Variant { get; set; } = WkGaugeVariant.Circular;

    /// <summary>
    /// Gets or sets the current value displayed by the gauge.
    /// </summary>
    /// <remarks>
    /// Finite values are clamped to the effective [<see cref="Minimum"/>, <see cref="Maximum"/>] range; non-finite values fall back to the effective minimum.
    /// </remarks>
    [BindableProperty]
    public partial double Value { get; set; }

    /// <summary>
    /// Gets or sets the lower bound of the gauge range.
    /// </summary>
    /// <remarks>
    /// Non-finite values fall back to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Minimum { get; set; }

    /// <summary>
    /// Gets or sets the upper bound of the gauge range.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>100</c>. Non-finite values fall back to <c>min + 100</c>, and values less than or equal to the effective minimum fall back to <c>min + 1</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Maximum { get; set; } = DefaultMaximum;

    /// <summary>
    /// Gets or sets the optional caption or title displayed with the gauge.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the numeric format string applied to <see cref="Value"/>, <see cref="Minimum"/>, and <see cref="Maximum"/> using <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"0"</c>. Blank or invalid format strings fall back to <c>"0"</c>.
    /// </remarks>
    [BindableProperty]
    public partial string ValueFormat { get; set; } = "0";

    /// <summary>
    /// Gets or sets an optional unit suffix appended directly after formatted numeric values.
    /// </summary>
    [BindableProperty]
    public partial string? UnitSuffix { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the active indicator when <see cref="UseCapacityGradient"/> is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. <see cref="WkTone.OnPrimary"/> is mapped to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets a value indicating whether the active indicator uses a success-to-warning-to-error capacity gradient instead of <see cref="Tone"/>.
    /// </summary>
    /// <remarks>
    /// In <see cref="WkGaugeVariant.Linear"/> mode, the formatted value label switches to <see cref="WkTone.Warning"/> at 35% and <see cref="WkTone.Error"/> at 75%.
    /// </remarks>
    [BindableProperty]
    public partial bool UseCapacityGradient { get; set; }

    /// <summary>
    /// Gets or sets the size preset controlling the circular gauge diameter, stroke width, and value typography.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>. Only the stroke width affects <see cref="WkGaugeVariant.Linear"/> layout.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets a value indicating whether minimum and maximum bound labels are displayed in <see cref="WkGaugeVariant.Linear"/> mode.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowBounds { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Variant):
                ApplyVariant();
                ApplySize();
                ApplyLabel();
                ApplyValueAndRange();
                ApplyEnabledState();
                UpdateThemeColors();
                break;
            case nameof(Value):
            case nameof(Minimum):
            case nameof(Maximum):
            case nameof(ValueFormat):
            case nameof(UnitSuffix):
                ApplyValueAndRange();
                break;
            case nameof(Label):
                ApplyLabel();
                break;
            case nameof(Tone):
            case nameof(UseCapacityGradient):
                UpdateThemeColors();
                UpdateLinearValueTone();
                break;
            case nameof(Size):
                ApplySize();
                break;
            case nameof(ShowBounds):
                _boundsRow?.IsVisible = ShowBounds;
                break;
            case nameof(IsEnabled):
                ApplyEnabledState();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void OnGaugeHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is not null)
        {
            UpdateThemeColors();
        }
    }

    private void EnsureCircularView()
    {
        if (_circularContainer is not null)
        {
            return;
        }

        _circularContainer = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                new Grid
                {
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new GraphicsView { Drawable = _drawable }
                            .Fill()
                            .Assign(out _circularGraphicsView),
                        new WkLabel
                        {
                            FontAutoScalingEnabled = false,
                            HorizontalTextAlignment = TextAlignment.Center,
                            VerticalTextAlignment = TextAlignment.Center,
                            MaxLines = 1,
                            LineBreakMode = LineBreakMode.TailTruncation,
                        }
                            .Margin(Spacings.Space150, 0.0)
                            .Center()
                            .Assign(out _circularValueLabel),
                    },
                }.Assign(out _circularPlotGrid),
                new WkLabel
                {
                    Variant = WkLabelVariant.LabelLarge,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                    LineBreakMode = LineBreakMode.TailTruncation,
                }
                    .CenterHorizontal()
                    .IsVisible(false)
                    .Assign(out _circularCaptionLabel),
            },
        };
    }

    private void EnsureLinearView()
    {
        if (_linearContainer is not null)
        {
            return;
        }

        _linearContainer = new VerticalStackLayout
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
                        new WkLabel
                        {
                            Variant = WkLabelVariant.LabelLarge,
                            LineBreakMode = LineBreakMode.TailTruncation,
                        }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _linearTitleLabel)
                            .Column(0),
                        new WkLabel { Variant = WkLabelVariant.LabelLarge, Tone = WkTone.Primary }
                            .CenterVertical()
                            .Assign(out _linearValueLabel)
                            .Column(1),
                    },
                },
                new GraphicsView { Drawable = _drawable }
                    .Height(LinearCanvasHeight)
                    .FillHorizontal()
                    .Assign(out _linearGraphicsView),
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
            },
        };
    }

    private void ApplyVariant()
    {
        _drawable.Variant = Variant;
        if (Variant == WkGaugeVariant.Linear)
        {
            EnsureLinearView();
            Content = _linearContainer;
        }
        else
        {
            EnsureCircularView();
            Content = _circularContainer;
        }

        InvalidateActiveCanvas();
    }

    private void ApplySize()
    {
        (double diameter, float strokeWidth, WkLabelVariant valueVariant) = Size switch
        {
            WkSize.Small => (SmallCircularDiameter, SmallStrokeWidth, WkLabelVariant.TitleSmall),
            WkSize.Large => (
                LargeCircularDiameter,
                LargeStrokeWidth,
                WkLabelVariant.HeadlineMedium
            ),
            _ => (MediumCircularDiameter, MediumStrokeWidth, WkLabelVariant.TitleLarge),
        };

        _drawable.StrokeWidth = strokeWidth;
        if (_circularPlotGrid is not null && _circularValueLabel is not null)
        {
            _circularPlotGrid.WidthRequest = diameter;
            _circularPlotGrid.HeightRequest = diameter;
            _circularValueLabel.Variant = valueVariant;
        }

        InvalidateActiveCanvas();
    }

    private void ApplyLabel()
    {
        string text = Label ?? string.Empty;
        bool hasLabel = !string.IsNullOrWhiteSpace(text);

        if (_circularCaptionLabel is not null)
        {
            _circularCaptionLabel.Text = text;
            _circularCaptionLabel.IsVisible = hasLabel;
        }

        if (_linearTitleLabel is not null)
        {
            _linearTitleLabel.Text = text;
            _linearTitleLabel.IsVisible = hasLabel;
        }

        UpdateAccessibility();
    }

    private void ApplyValueAndRange()
    {
        double min = double.IsFinite(Minimum) ? Minimum : 0.0;
        double rawMax = double.IsFinite(Maximum) ? Maximum : min + DefaultMaximum;
        double upper = rawMax > min ? rawMax : min + 1.0;
        double safeValue = double.IsFinite(Value) ? Math.Clamp(Value, min, upper) : min;

        _drawable.NormalizedValue = (float)Math.Clamp((safeValue - min) / (upper - min), 0.0, 1.0);
        _formattedValue = FormatValue(safeValue);

        _circularValueLabel?.Text = _formattedValue;
        _linearValueLabel?.Text = _formattedValue;
        _minBoundLabel?.Text = FormatValue(min);
        _maxBoundLabel?.Text = FormatValue(upper);
        _boundsRow?.IsVisible = ShowBounds;

        UpdateLinearValueTone();
        UpdateAccessibility();
        InvalidateActiveCanvas();
    }

    private void ApplyEnabledState()
    {
        _drawable.IsEnabled = IsEnabled;
        _circularValueLabel?.IsEnabled = IsEnabled;
        _circularCaptionLabel?.IsEnabled = IsEnabled;
        _linearTitleLabel?.IsEnabled = IsEnabled;
        _linearValueLabel?.IsEnabled = IsEnabled;
        _minBoundLabel?.IsEnabled = IsEnabled;
        _maxBoundLabel?.IsEnabled = IsEnabled;

        UpdateThemeColors();
        UpdateLinearValueTone();
    }

    private void UpdateThemeColors()
    {
        _drawable.TrackColor = IsEnabled
            ? WkToneResources.ResolveColor(ColorKeys.SurfaceContainerHigh, Colors.Transparent)
            : WkToneResources.ResolveColor(
                ColorKeys.OnSurfaceDisabledContainer,
                Colors.Transparent
            );

        string activeKey =
            Tone == WkTone.OnPrimary
                ? ColorKeys.Primary
                : WkToneResources.Resolve(Tone).ForegroundKey;
        _drawable.ActiveColor = IsEnabled
            ? WkToneResources.ResolveColor(activeKey, Colors.Transparent)
            : WkToneResources.ResolveColor(ColorKeys.OnSurfaceDisabled, Colors.Transparent);

        _drawable.SuccessColor = WkToneResources.ResolveColor(
            ColorKeys.Success,
            Colors.Transparent
        );
        _drawable.WarningColor = WkToneResources.ResolveColor(
            ColorKeys.Warning,
            Colors.Transparent
        );
        _drawable.ErrorColor = WkToneResources.ResolveColor(ColorKeys.Error, Colors.Transparent);
        _drawable.SurfaceColor = WkToneResources.ResolveColor(
            ColorKeys.Surface,
            Colors.Transparent
        );
        _drawable.UseCapacityGradient = UseCapacityGradient;

        InvalidateActiveCanvas();
    }

    private void UpdateLinearValueTone()
    {
        if (_linearValueLabel is null)
        {
            return;
        }

        if (!IsEnabled)
        {
            _linearValueLabel.Tone = WkTone.Muted;
            return;
        }

        if (!UseCapacityGradient)
        {
            _linearValueLabel.Tone = Tone == WkTone.OnPrimary ? WkTone.Primary : Tone;
            return;
        }

        float fraction = _drawable.NormalizedValue;
        _linearValueLabel.Tone =
            fraction >= ErrorCapacityThreshold ? WkTone.Error
            : fraction >= WarningCapacityThreshold ? WkTone.Warning
            : WkTone.Success;
    }

    private void InvalidateActiveCanvas()
    {
        if (Variant == WkGaugeVariant.Linear)
        {
            _linearGraphicsView?.Invalidate();
        }
        else
        {
            _circularGraphicsView?.Invalidate();
        }
    }

    private string FormatValue(double value)
    {
        string format = string.IsNullOrWhiteSpace(ValueFormat) ? "0" : ValueFormat;
        string formatted;
        try
        {
            formatted = value.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            formatted = value.ToString("0", CultureInfo.CurrentCulture);
        }

        return string.IsNullOrEmpty(UnitSuffix) ? formatted : $"{formatted}{UnitSuffix}";
    }

    private void UpdateAccessibility()
    {
        if (Content is not View activeView)
        {
            return;
        }

        WkAccessibility.ForwardSemantics(
            this,
            activeView,
            fallbackDescription: WkAccessibility.JoinParts(Label, _formattedValue)
        );
    }
}
