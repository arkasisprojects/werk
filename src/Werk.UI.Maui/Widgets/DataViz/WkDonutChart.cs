using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Interactive donut or pie chart displaying part-to-whole proportions with tap-to-highlight slices, center summary readout, and an interactive legend.
/// Use <see cref="Feedback.WkGauge"/> for a single bounded progress value.
/// </summary>
public sealed partial class WkDonutChart : ContentView
{
    private const double DefaultDiameter = 180.0;
    private const double SwatchSize = 10.0;

    private readonly DonutChartDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly Grid _chartHost;
    private readonly WkLabel _centerValueLabel;
    private readonly WkLabel _centerCaptionLabel;
    private readonly WkWrapLayout _legendLayout;
    private readonly WkCollectionSubscription _pointsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDonutChart"/> class.
    /// </summary>
    public WkDonutChart()
    {
        _canvas = new GraphicsView
        {
            Drawable = _drawable,
            WidthRequest = DefaultDiameter,
            HeightRequest = DefaultDiameter,
        };
        _canvas.StartInteraction += OnCanvasInteraction;

        _centerValueLabel = new WkLabel
        {
            Variant = WkLabelVariant.TitleLarge,
            HorizontalTextAlignment = TextAlignment.Center,
            InputTransparent = true,
        };
        _centerCaptionLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            InputTransparent = true,
        };

        VerticalStackLayout centerStack = new()
        {
            Spacing = 0.0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            Children = { _centerValueLabel, _centerCaptionLabel },
        };

        _chartHost = new Grid
        {
            WidthRequest = DefaultDiameter,
            HeightRequest = DefaultDiameter,
            HorizontalOptions = LayoutOptions.Center,
            Children = { _canvas, centerStack },
        };

        _legendLayout = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space200,
            VerticalSpacing = Spacings.Space75,
            HorizontalOptions = LayoutOptions.Center,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children = { _chartHost, _legendLayout },
        };

        _pointsSubscription = new(this, SyncPoints);
        WkToneResources.TrackThemeChanged(this, static el => ((WkDonutChart)el).UpdateColors());
        HandlerChanged += (_, _) => UpdateColors();
        UpdateColors();
    }

    /// <summary>
    /// Occurs when a slice or legend item is tapped.
    /// </summary>
    /// <remarks>
    /// The event argument is the selected <see cref="WkChartPoint"/>, or <see langword="null"/> when selection is cleared.
    /// </remarks>
    public event EventHandler<WkChartPoint?>? PointSelected;

    /// <summary>
    /// Gets or sets the data points rendered as slices.
    /// </summary>
    /// <remarks>
    /// Non-finite or negative values are clamped to <c>0</c> when computing totals and slice arcs.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkChartPoint>? Points { get; set; }

    /// <summary>
    /// Gets or sets the cutout ratio relative to the outer radius.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0.62</c>. Rendering clamps the ratio to <c>[0.0, 0.85]</c> (with <c>0</c> drawing a solid pie). Center labels are hidden when this value is <c>0.25</c> or less.
    /// </remarks>
    [BindableProperty]
    public partial double InnerRadiusRatio { get; set; } = 0.62;

    /// <summary>
    /// Gets or sets the width and height of the chart in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>180</c>. Non-finite values or values less than or equal to <c>40</c> fall back to <c>180</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Diameter { get; set; } = DefaultDiameter;

    /// <summary>
    /// Gets or sets the primary text displayed inside the donut cutout when no slice is selected.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, the formatted total is shown if positive; otherwise the localized no-data label is displayed.
    /// </remarks>
    [BindableProperty]
    public partial string? CenterTitle { get; set; }

    /// <summary>
    /// Gets or sets the secondary caption displayed beneath <see cref="CenterTitle"/> when no slice is selected.
    /// </summary>
    /// <remarks>
    /// Hidden when <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? CenterSubtitle { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the highlighted slice, or <c>-1</c> when nothing is selected.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> binding by default. Tapping the already-selected slice or legend entry clears selection back to <c>-1</c>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int SelectedIndex { get; set; } = -1;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Points):
                _pointsSubscription.Set(Points);
                SyncPoints();
                break;
            case nameof(InnerRadiusRatio):
                _drawable.InnerRadiusRatio = InnerRadiusRatio;
                UpdateCenterText();
                _canvas.Invalidate();
                break;
            case nameof(Diameter):
                double size =
                    double.IsFinite(Diameter) && Diameter > 40.0 ? Diameter : DefaultDiameter;
                _chartHost.WidthRequest = size;
                _chartHost.HeightRequest = size;
                _canvas.WidthRequest = size;
                _canvas.HeightRequest = size;
                break;
            case nameof(CenterTitle):
            case nameof(CenterSubtitle):
                UpdateCenterText();
                break;
            case nameof(SelectedIndex):
                _drawable.SelectedIndex = SelectedIndex;
                UpdateCenterText();
                _canvas.Invalidate();
                break;
            case nameof(IsEnabled):
                UpdateColors();
                break;
        }
    }

    private void OnCanvasInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || e.Touches.Length == 0 || Points is not { Count: > 0 } points)
        {
            return;
        }

        int hit = _drawable.HitTest(e.Touches[0]);
        if (hit < 0)
        {
            return;
        }

        SelectIndex(SelectedIndex == hit ? -1 : hit, points);
    }

    private void SelectIndex(int index, IReadOnlyList<WkChartPoint> points)
    {
        SelectedIndex = index;
        WkChartPoint? selected = index >= 0 && index < points.Count ? points[index] : null;
        PointSelected?.Invoke(this, selected);
    }

    private void SyncPoints()
    {
        IReadOnlyList<WkChartPoint> points = Points ?? [];
        _drawable.Points = points;
        if (SelectedIndex >= points.Count)
        {
            SelectedIndex = -1;
        }

        RebuildLegend(points);
        UpdateColors();
        UpdateCenterText();
    }

    private void RebuildLegend(IReadOnlyList<WkChartPoint> points)
    {
        _legendLayout.Children.Clear();
        for (int i = 0; i < points.Count; i++)
        {
            int capturedIndex = i;
            WkChartPoint pt = points[i];
            WkTone tone = WkChartPalette.ResolveTone(i, pt.Tone);
            string colorKey = WkToneResources.Resolve(tone).ForegroundKey;

            Border swatch = new()
            {
                WidthRequest = SwatchSize,
                HeightRequest = SwatchSize,
                StrokeThickness = ControlSizes.StrokeNone,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
                VerticalOptions = LayoutOptions.Center,
            };
            WkToneResources.SetDynamicBackground(swatch, colorKey);

            HorizontalStackLayout itemRow = new()
            {
                Spacing = Spacings.Space75,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    swatch,
                    new WkLabel
                    {
                        Text = $"{pt.Label} ({WkChartPalette.FormatCompactNumber(pt.Value)})",
                        Variant = WkLabelVariant.LabelMedium,
                    },
                },
            };
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                if (IsEnabled && Points is { Count: > 0 } current)
                {
                    SelectIndex(SelectedIndex == capturedIndex ? -1 : capturedIndex, current);
                }
            };
            itemRow.GestureRecognizers.Add(tap);
            _legendLayout.Children.Add(itemRow);
        }
    }

    private void UpdateCenterText()
    {
        if (InnerRadiusRatio <= 0.25)
        {
            _centerValueLabel.IsVisible = false;
            _centerCaptionLabel.IsVisible = false;
            return;
        }

        _centerValueLabel.IsVisible = true;
        _centerCaptionLabel.IsVisible = true;

        IReadOnlyList<WkChartPoint> points = Points ?? [];
        double total = 0.0;
        for (int i = 0; i < points.Count; i++)
        {
            total += double.IsFinite(points[i].Value) ? Math.Max(0.0, points[i].Value) : 0.0;
        }

        if (SelectedIndex >= 0 && SelectedIndex < points.Count && total > 1e-9)
        {
            WkChartPoint pt = points[SelectedIndex];
            double pct = Math.Max(0.0, pt.Value) / total * 100.0;
            _centerValueLabel.Text = $"{pct.ToString("0.#", CultureInfo.CurrentCulture)}%";
            _centerCaptionLabel.Text = pt.Label;
            return;
        }

        _centerValueLabel.Text =
            !string.IsNullOrWhiteSpace(CenterTitle) ? CenterTitle
            : total > 0.0 ? WkChartPalette.FormatCompactNumber(total)
            : WkUIStrings.Current.NoData;
        _centerCaptionLabel.Text = CenterSubtitle ?? string.Empty;
        _centerCaptionLabel.IsVisible = !string.IsNullOrWhiteSpace(_centerCaptionLabel.Text);
    }

    private void UpdateColors()
    {
        _drawable.SliceColors.Clear();
        IReadOnlyList<WkChartPoint> points = Points ?? [];
        for (int i = 0; i < points.Count; i++)
        {
            _drawable.SliceColors.Add(
                IsEnabled
                    ? WkChartPalette.ResolveSeriesColor(i, points[i].Tone)
                    : WkToneResources.ResolveColor(ColorKeys.OnSurfaceDisabled, Colors.Transparent)
            );
        }

        _canvas.Invalidate();
    }
}
