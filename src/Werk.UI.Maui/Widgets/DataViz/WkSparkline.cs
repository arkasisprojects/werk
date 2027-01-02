using System.Collections.Generic;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Compact inline sparkline chart rendered as a line, filled area, or mini bar series without axes or chrome.
/// Use <see cref="WkLineChart"/> for labeled multi-series charts and <see cref="Feedback.WkKpiCard"/> to pair trends with metrics.
/// </summary>
public sealed partial class WkSparkline : ContentView
{
    private const double DefaultHeight = 40.0;

    private readonly SparklineDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly WkCollectionSubscription _valuesSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSparkline"/> class.
    /// </summary>
    public WkSparkline()
    {
        _canvas = new GraphicsView { Drawable = _drawable, HeightRequest = DefaultHeight };
        Content = _canvas;
        HeightRequest = DefaultHeight;

        _valuesSubscription = new(this, SyncValues);
        WkToneResources.TrackThemeChanged(this, static el => ((WkSparkline)el).UpdateColors());
        HandlerChanged += (_, _) => UpdateColors();
        UpdateColors();
    }

    /// <summary>
    /// Gets or sets the ordered numeric values plotted in the sparkline.
    /// </summary>
    /// <remarks>
    /// Non-finite values are treated as <c>0</c> during normalization and drawing.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<double>? Values { get; set; }

    /// <summary>
    /// Gets or sets the visual rendering style of the sparkline.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSparklineVariant.Line"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSparklineVariant Variant { get; set; } = WkSparklineVariant.Line;

    /// <summary>
    /// Gets or sets the semantic color tone used for strokes, fills, and bars.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets a value indicating whether a dot marker is drawn at the final datum.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Applies to <see cref="WkSparklineVariant.Line"/> and <see cref="WkSparklineVariant.Area"/>; ignored for <see cref="WkSparklineVariant.Bar"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowEndpointDot { get; set; } = true;

    /// <summary>
    /// Gets or sets the requested height of the sparkline and its canvas in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>40</c>. Non-finite or non-positive values fall back to <c>40</c>.
    /// </remarks>
    [BindableProperty]
    public partial double ChartHeight { get; set; } = DefaultHeight;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Values):
                _valuesSubscription.Set(Values);
                SyncValues();
                break;
            case nameof(Variant):
                _drawable.Variant = Variant;
                _canvas.Invalidate();
                break;
            case nameof(ShowEndpointDot):
                _drawable.ShowEndpointDot = ShowEndpointDot;
                _canvas.Invalidate();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                UpdateColors();
                break;
            case nameof(ChartHeight):
                double height =
                    double.IsFinite(ChartHeight) && ChartHeight > 0.0 ? ChartHeight : DefaultHeight;
                HeightRequest = height;
                _canvas.HeightRequest = height;
                break;
        }
    }

    private void SyncValues()
    {
        _drawable.Values = Values ?? [];
        _canvas.Invalidate();
    }

    private void UpdateColors()
    {
        _drawable.StrokeColor = IsEnabled
            ? WkChartPalette.ResolveColor(Tone)
            : WkToneResources.ResolveColor(Theme.ColorKeys.OnSurfaceDisabled, Colors.Transparent);
        _canvas.Invalidate();
    }
}
