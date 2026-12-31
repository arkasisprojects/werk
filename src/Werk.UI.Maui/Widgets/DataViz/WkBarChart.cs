using System;
using System.Collections.Generic;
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
/// Interactive vertical or horizontal bar chart with grid lines, value labels, tap-to-select highlighting, and a live readout label.
/// Use <see cref="WkLineChart"/> for continuous time-series trends and <see cref="WkDonutChart"/> for part-to-whole proportions.
/// </summary>
public sealed partial class WkBarChart : ContentView
{
    private const double DefaultChartHeight = 200.0;
    private const double SwatchSize = 10.0;

    private readonly BarChartDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly WkLabel _emptyLabel;
    private readonly WkLabel _readoutLabel;
    private readonly WkWrapLayout _legendLayout;
    private readonly WkCollectionSubscription _pointsSubscription;
    private readonly WkCollectionSubscription _labelsSubscription;
    private readonly WkCollectionSubscription _seriesSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBarChart"/> class.
    /// </summary>
    public WkBarChart()
    {
        _drawable.ResolveBarColor = WkChartPalette.ResolveSeriesColor;
        _canvas = new GraphicsView { Drawable = _drawable, HeightRequest = DefaultChartHeight };
        _canvas.StartInteraction += OnCanvasInteraction;

        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoData,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            IsVisible = true,
        };
        _readoutLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelMedium,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.End,
            IsVisible = false,
        };

        _legendLayout = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space200,
            VerticalSpacing = Spacings.Space75,
            IsVisible = false,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children =
            {
                _readoutLabel,
                new Grid { Children = { _canvas, _emptyLabel } },
                _legendLayout,
            },
        };

        _pointsSubscription = new(this, SyncPoints);
        _labelsSubscription = new(this, SyncPoints);
        _seriesSubscription = new(this, SyncPoints);
        HandlerChanged += (_, _) =>
        {
            if (Handler is not null)
            {
                WkToneResources.TrackThemeChanged(this, static el =>
                    ((WkBarChart)el).UpdateColors()
                );
                UpdateColors();
            }
        };
        Unloaded += (_, _) => WkToneResources.UntrackThemeChanged(this);
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                WkToneResources.UntrackThemeChanged(this);
            }
        };
        UpdateColors();
    }

    /// <summary>
    /// Occurs when a bar or category is tapped in the chart.
    /// </summary>
    /// <remarks>
    /// In single-series mode (<see cref="Points"/>), the event argument is the selected <see cref="WkChartPoint"/>, or <see langword="null"/> when selection is cleared.
    /// In multi-series mode (<see cref="Series"/>), the event argument is always <see langword="null"/>; read <see cref="SelectedIndex"/> for the selected category index.
    /// </remarks>
    public event EventHandler<WkChartPoint?>? PointSelected;

    /// <summary>
    /// Gets or sets the single-series data points to render.
    /// </summary>
    /// <remarks>
    /// Ignored when <see cref="Series"/> contains one or more items. Non-finite or negative values are clamped to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkChartPoint>? Points { get; set; }

    /// <summary>
    /// Gets or sets the category axis labels used in multi-series mode (<see cref="Series"/>).
    /// </summary>
    /// <remarks>
    /// In single-series mode, labels are read from each item's <see cref="WkChartPoint.Label"/> instead.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<string>? Labels { get; set; }

    /// <summary>
    /// Gets or sets the named data series to render as grouped or stacked bars.
    /// </summary>
    /// <remarks>
    /// When non-empty, this takes precedence over <see cref="Points"/> and displays a legend. Non-finite or negative values are clamped to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkChartSeries>? Series { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple <see cref="Series"/> are stacked within each category rather than grouped side by side.
    /// </summary>
    [BindableProperty]
    public partial bool IsStacked { get; set; }

    /// <summary>
    /// Gets or sets the axis orientation of the bars.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkBarOrientation.Vertical"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkBarOrientation Orientation { get; set; } = WkBarOrientation.Vertical;

    /// <summary>
    /// Gets or sets the default semantic tone applied to single-series bars when <see cref="WkChartPoint.Tone"/> is <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets a value indicating whether background grid lines are drawn.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. In <see cref="WkBarOrientation.Vertical"/> orientation, numeric axis tick labels are drawn alongside grid lines when <see cref="ShowLabels"/> is also <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowGridLines { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether category labels (and vertical-mode grid tick labels) are rendered.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowLabels { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether compact numeric value labels are rendered on bars or stacked totals.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. In multi-series mode, value labels are drawn only when <see cref="IsStacked"/> is <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowValues { get; set; } = true;

    /// <summary>
    /// Gets or sets the requested height of the chart canvas in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>200</c>. Non-finite or non-positive values fall back to <c>200</c>.
    /// </remarks>
    [BindableProperty]
    public partial double ChartHeight { get; set; } = DefaultChartHeight;

    /// <summary>
    /// Gets or sets the placeholder message displayed when neither <see cref="Points"/> nor <see cref="Series"/> contains data.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, the localized default no-data message is shown.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the highlighted bar or category, or <c>-1</c> when nothing is selected.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> binding by default. Tapping the already-selected bar or category clears selection back to <c>-1</c>.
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
            case nameof(Labels):
                _labelsSubscription.Set(Labels);
                SyncPoints();
                break;
            case nameof(Series):
                _seriesSubscription.Set(Series);
                SyncPoints();
                break;
            case nameof(IsStacked):
                _drawable.IsStacked = IsStacked;
                _canvas.Invalidate();
                break;
            case nameof(Orientation):
                _drawable.Orientation = Orientation;
                _canvas.Invalidate();
                break;
            case nameof(ShowGridLines):
                _drawable.ShowGridLines = ShowGridLines;
                _canvas.Invalidate();
                break;
            case nameof(ShowLabels):
                _drawable.ShowLabels = ShowLabels;
                _canvas.Invalidate();
                break;
            case nameof(ShowValues):
                _drawable.ShowValues = ShowValues;
                _canvas.Invalidate();
                break;
            case nameof(ChartHeight):
                _canvas.HeightRequest =
                    double.IsFinite(ChartHeight) && ChartHeight > 0.0
                        ? ChartHeight
                        : DefaultChartHeight;
                break;
            case nameof(EmptyText):
                _emptyLabel.Text = string.IsNullOrWhiteSpace(EmptyText)
                    ? WkUIStrings.Current.NoData
                    : EmptyText;
                break;
            case nameof(SelectedIndex):
                _drawable.SelectedIndex = SelectedIndex;
                UpdateReadout();
                _canvas.Invalidate();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                UpdateColors();
                break;
        }
    }

    private void OnCanvasInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || e.Touches.Length == 0)
        {
            return;
        }

        if (Series is { Count: > 0 })
        {
            int multiHit = _drawable.HitTest(e.Touches[0]);
            if (multiHit < 0)
            {
                return;
            }

            SelectedIndex = SelectedIndex == multiHit ? -1 : multiHit;
            UpdateReadout();
            PointSelected?.Invoke(this, null);
            return;
        }

        if (Points is not { Count: > 0 } points)
        {
            return;
        }

        int hit = _drawable.HitTest(e.Touches[0]);
        if (hit < 0)
        {
            return;
        }

        SelectedIndex = SelectedIndex == hit ? -1 : hit;
        WkChartPoint? selected =
            SelectedIndex >= 0 && SelectedIndex < points.Count ? points[SelectedIndex] : null;
        PointSelected?.Invoke(this, selected);
    }

    private void SyncPoints()
    {
        IReadOnlyList<WkChartPoint> points = Points ?? [];
        IReadOnlyList<string> labels = Labels ?? [];
        IReadOnlyList<WkChartSeries> series = Series ?? [];
        _drawable.Points = points;
        _drawable.Labels = labels;
        _drawable.Series = series;

        bool isMulti = series.Count > 0;
        bool hasData = isMulti || points.Count > 0;
        _canvas.IsVisible = hasData;
        _emptyLabel.IsVisible = !hasData;
        _legendLayout.IsVisible = isMulti;

        if (isMulti)
        {
            RebuildLegend(series);
        }
        else if (SelectedIndex >= points.Count)
        {
            SelectedIndex = -1;
        }

        UpdateColors();
        UpdateReadout();
    }

    private void RebuildLegend(IReadOnlyList<WkChartSeries> series)
    {
        _legendLayout.Children.Clear();
        for (int i = 0; i < series.Count; i++)
        {
            WkChartSeries item = series[i];
            WkTone tone = WkChartPalette.ResolveTone(i, item.Tone);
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

            _legendLayout.Children.Add(
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space75,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        swatch,
                        new WkLabel { Text = item.Name, Variant = WkLabelVariant.LabelMedium },
                    },
                }
            );
        }
    }

    private void UpdateReadout()
    {
        if (Series is { Count: > 0 } series && SelectedIndex >= 0)
        {
            string header =
                Labels is not null && SelectedIndex < Labels.Count
                    ? $"{Labels[SelectedIndex]}: "
                    : string.Empty;
            List<string> parts = [];
            for (int i = 0; i < series.Count; i++)
            {
                if (SelectedIndex < series[i].Values.Count)
                {
                    parts.Add(
                        $"{series[i].Name} {WkChartPalette.FormatCompactNumber(series[i].Values[SelectedIndex])}"
                    );
                }
            }

            _readoutLabel.Text = header + string.Join(" · ", parts);
            _readoutLabel.IsVisible = parts.Count > 0;
            return;
        }

        if (Points is { Count: > 0 } points && SelectedIndex >= 0 && SelectedIndex < points.Count)
        {
            WkChartPoint pt = points[SelectedIndex];
            _readoutLabel.Text = string.IsNullOrWhiteSpace(pt.Tooltip)
                ? $"{pt.Label}: {WkChartPalette.FormatCompactNumber(pt.Value)}"
                : pt.Tooltip;
            _readoutLabel.IsVisible = true;
        }
        else
        {
            _readoutLabel.IsVisible = false;
        }
    }

    private void UpdateColors()
    {
        if (Handler is null)
        {
            return;
        }

        _drawable.SeriesColors.Clear();
        IReadOnlyList<WkChartSeries> series = Series ?? [];
        for (int i = 0; i < series.Count; i++)
        {
            _drawable.SeriesColors.Add(
                IsEnabled
                    ? WkChartPalette.ResolveSeriesColor(i, series[i].Tone)
                    : WkToneResources.ResolveColor(ColorKeys.OnSurfaceDisabled, Colors.Transparent)
            );
        }

        _drawable.DefaultBarColor = IsEnabled
            ? WkChartPalette.ResolveColor(Tone)
            : WkToneResources.ResolveColor(ColorKeys.OnSurfaceDisabled, Colors.Transparent);
        _drawable.GridColor = WkToneResources.ResolveColor(
            ColorKeys.OutlineVariant,
            Colors.Transparent
        );
        _drawable.LabelColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceVariant,
            Colors.Transparent
        );
        _drawable.ValueColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurface,
            Colors.Transparent
        );
        _canvas.Invalidate();
    }
}
