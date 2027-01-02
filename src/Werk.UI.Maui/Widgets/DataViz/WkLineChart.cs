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
/// Interactive multi-series line and area chart with theme-tracked legend swatches, tap-to-inspect crosshair, and readout summary.
/// Use <see cref="WkSparkline"/> for compact inline trends and <see cref="WkBarChart"/> for discrete category comparisons.
/// </summary>
public sealed partial class WkLineChart : ContentView
{
    private const double DefaultChartHeight = 220.0;
    private const double SwatchSize = 10.0;

    private readonly LineChartDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly WkLabel _emptyLabel;
    private readonly WkLabel _readoutLabel;
    private readonly WkWrapLayout _legendLayout;
    private readonly WkCollectionSubscription _labelsSubscription;
    private readonly WkCollectionSubscription _seriesSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkLineChart"/> class.
    /// </summary>
    public WkLineChart()
    {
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
            IsVisible = false,
        };
        _legendLayout = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space200,
            VerticalSpacing = Spacings.Space75,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space100,
            Children =
            {
                _readoutLabel,
                new Grid { Children = { _canvas, _emptyLabel } },
                _legendLayout,
            },
        };

        _labelsSubscription = new(this, SyncData);
        _seriesSubscription = new(this, SyncData);
        WkToneResources.TrackThemeChanged(this, static el => ((WkLineChart)el).UpdateColors());
        HandlerChanged += (_, _) => UpdateColors();
        UpdateColors();
    }

    /// <summary>
    /// Occurs when a data index is tapped on the chart canvas.
    /// </summary>
    /// <remarks>
    /// The event argument is the updated <see cref="SelectedIndex"/>, or <c>-1</c> when tapping the already-selected index clears selection.
    /// </remarks>
    public event EventHandler<int>? PointSelected;

    /// <summary>
    /// Gets or sets the category or timestamp labels displayed along the horizontal axis and in the selection readout.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<string>? Labels { get; set; }

    /// <summary>
    /// Gets or sets the numeric data series plotted as lines (and optional area fills).
    /// </summary>
    /// <remarks>
    /// Non-finite values are treated as <c>0</c> during plotting and range calculation.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkChartSeries>? Series { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a translucent filled area is drawn beneath each line series.
    /// </summary>
    /// <remarks>
    /// Requires at least two values in a series to render a filled area.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowAreaFill { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether circular markers are drawn at every data point.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Even when <see langword="false"/>, markers remain visible at <see cref="SelectedIndex"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowPoints { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether horizontal grid lines and vertical-axis tick labels are drawn.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowGridLines { get; set; } = true;

    /// <summary>
    /// Gets or sets the requested height of the chart canvas in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>220</c>. Non-finite or non-positive values fall back to <c>220</c>.
    /// </remarks>
    [BindableProperty]
    public partial double ChartHeight { get; set; } = DefaultChartHeight;

    /// <summary>
    /// Gets or sets the placeholder message displayed when <see cref="Series"/> is empty or <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, the localized default no-data message is shown.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets the zero-based data index highlighted by the crosshair and readout, or <c>-1</c> when nothing is selected.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int SelectedIndex { get; set; } = -1;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Labels):
                _labelsSubscription.Set(Labels);
                SyncData();
                break;
            case nameof(Series):
                _seriesSubscription.Set(Series);
                SyncData();
                break;
            case nameof(ShowAreaFill):
                _drawable.ShowAreaFill = ShowAreaFill;
                _canvas.Invalidate();
                break;
            case nameof(ShowPoints):
                _drawable.ShowPoints = ShowPoints;
                _canvas.Invalidate();
                break;
            case nameof(ShowGridLines):
                _drawable.ShowGridLines = ShowGridLines;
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
            case nameof(IsEnabled):
                UpdateColors();
                break;
        }
    }

    private void OnCanvasInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || e.Touches.Length == 0 || Series is not { Count: > 0 })
        {
            return;
        }

        int hit = _drawable.HitTestIndex(e.Touches[0]);
        if (hit < 0)
        {
            return;
        }

        SelectedIndex = SelectedIndex == hit ? -1 : hit;
        PointSelected?.Invoke(this, SelectedIndex);
    }

    private void SyncData()
    {
        IReadOnlyList<string> labels = Labels ?? [];
        IReadOnlyList<WkChartSeries> series = Series ?? [];
        _drawable.Labels = labels;
        _drawable.Series = series;
        bool hasData = series.Count > 0;
        _canvas.IsVisible = hasData;
        _legendLayout.IsVisible = hasData;
        _emptyLabel.IsVisible = !hasData;

        RebuildLegend(series);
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
        if (SelectedIndex < 0 || Series is not { Count: > 0 } series)
        {
            _readoutLabel.IsVisible = false;
            return;
        }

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
    }

    private void UpdateColors()
    {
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

        _drawable.GridColor = WkToneResources.ResolveColor(
            ColorKeys.OutlineVariant,
            Colors.Transparent
        );
        _drawable.LabelColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceVariant,
            Colors.Transparent
        );
        _drawable.CrosshairColor = WkToneResources.ResolveColor(
            ColorKeys.Outline,
            Colors.Transparent
        );
        _canvas.Invalidate();
    }
}
