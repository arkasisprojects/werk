using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit;
using Syncfusion.Maui.Toolkit.Shimmer;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Animated skeleton loading placeholder that masks <see cref="BodyContent"/> with a preset <see cref="WkShimmerShape"/> while <see cref="IsActive"/> is true.
/// Pair with <see cref="WkStateView{TData}"/> loading slots.
/// </summary>
public sealed partial class WkShimmer : ContentView
{
    private const double CircleSize = 56.0;
    private const double RectangleHeight = 72.0;

    private readonly SfShimmer _shimmer;
    private readonly ShimmerView _customShimmerView = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="WkShimmer"/> class.
    /// </summary>
    public WkShimmer()
    {
        IsClippedToBounds = true;
        Content = new SfShimmer
        {
            BackgroundColor = Colors.Transparent,
            Fill = WkToneResources.CreateDynamicBrush(ColorKeys.SurfaceContainerHigh),
            IsActive = false,
            Type = ShimmerType.Article,
        }
            .DynamicResource(SfShimmer.WaveColorProperty, ColorKeys.SurfaceBright)
            .Assign(out _shimmer);

        Loaded += OnShimmerLoaded;
        Unloaded += OnShimmerUnloaded;
        WkToneResources.TrackThemeChanged(this, static el => ((WkShimmer)el).RefreshThemeColors());

        UpdateShimmerState();
    }

    /// <summary>
    /// Gets or sets a value indicating whether the animated shimmer placeholder is active.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. The animation runs only while loaded and visible, and excludes the shimmer subtree from accessibility while active.
    /// </remarks>
    [BindableProperty]
    public partial bool IsActive { get; set; } = true;

    /// <summary>
    /// Gets or sets the preset placeholder geometry displayed while active.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkShimmerShape.Article"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkShimmerShape Shape { get; set; } = WkShimmerShape.Article;

    /// <summary>
    /// Gets or sets the underlying content revealed when <see cref="IsActive"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(IsActive):
            case nameof(IsVisible):
                UpdateShimmerState();
                break;
            case nameof(Shape):
                ApplyShape();
                break;
            case nameof(BodyContent):
                if (BodyContent is not null)
                {
                    _shimmer.Content = BodyContent;
                }
                else
                {
                    _shimmer.ClearValue(SfContentView.ContentProperty);
                }

                break;
        }
    }

    private void OnShimmerLoaded(object? sender, EventArgs e)
    {
        UpdateShimmerState();
    }

    private void OnShimmerUnloaded(object? sender, EventArgs e)
    {
        _shimmer.IsActive = false;
    }

    private void RefreshThemeColors()
    {
        _shimmer.Fill = new SolidColorBrush(
            WkToneResources.ResolveColor(ColorKeys.SurfaceContainerHigh, Colors.Transparent)
        );
    }

    private void UpdateShimmerState()
    {
        bool active = IsActive && IsVisible && IsLoaded;
        _shimmer.IsActive = active;
        if (active)
        {
            AutomationProperties.SetIsInAccessibleTree(_shimmer, false);
        }
        else
        {
            _shimmer.ClearValue(AutomationProperties.IsInAccessibleTreeProperty);
        }

        AutomationProperties.SetExcludedWithChildren(_shimmer, active);
        ApplyShape();
    }

    private void ApplyShape()
    {
        bool showShapeBounds = IsActive && IsVisible;
        switch (Shape)
        {
            case WkShimmerShape.Circle:
            {
                _customShimmerView.ShapeType = ShimmerShapeType.Circle;
                _customShimmerView.WidthRequest = CircleSize;
                _customShimmerView.HeightRequest = CircleSize;
                _customShimmerView.HorizontalOptions = LayoutOptions.Start;
                _customShimmerView.VerticalOptions = LayoutOptions.Start;
                _shimmer.MinimumWidthRequest = showShapeBounds ? CircleSize : 0.0;
                _shimmer.MinimumHeightRequest = showShapeBounds ? CircleSize : 0.0;
                if (showShapeBounds)
                {
                    _shimmer.WidthRequest = CircleSize;
                    _shimmer.HeightRequest = CircleSize;
                }
                else
                {
                    _shimmer.ClearValue(WidthRequestProperty);
                    _shimmer.ClearValue(HeightRequestProperty);
                }

                _shimmer.HorizontalOptions = showShapeBounds
                    ? LayoutOptions.Start
                    : LayoutOptions.Fill;
                _shimmer.CustomView = _customShimmerView;
                break;
            }
            case WkShimmerShape.Rectangle:
            {
                _customShimmerView.ShapeType = ShimmerShapeType.RoundedRectangle;
                _customShimmerView.ClearValue(WidthRequestProperty);
                _customShimmerView.HeightRequest = RectangleHeight;
                _customShimmerView.HorizontalOptions = LayoutOptions.Fill;
                _customShimmerView.VerticalOptions = LayoutOptions.Start;
                _shimmer.ClearValue(WidthRequestProperty);
                _shimmer.MinimumWidthRequest = 0.0;
                _shimmer.MinimumHeightRequest = showShapeBounds ? RectangleHeight : 0.0;
                if (showShapeBounds)
                {
                    _shimmer.HeightRequest = RectangleHeight;
                }
                else
                {
                    _shimmer.ClearValue(HeightRequestProperty);
                }

                _shimmer.HorizontalOptions = LayoutOptions.Fill;
                _shimmer.CustomView = _customShimmerView;
                break;
            }
            default:
            {
                _shimmer.ClearValue(WidthRequestProperty);
                _shimmer.ClearValue(HeightRequestProperty);
                _shimmer.MinimumWidthRequest = 0.0;
                _shimmer.MinimumHeightRequest = 0.0;
                _shimmer.HorizontalOptions = LayoutOptions.Fill;
                _shimmer.ClearValue(SfShimmer.CustomViewProperty);
                _shimmer.Type = Shape switch
                {
                    WkShimmerShape.Feed => ShimmerType.Feed,
                    WkShimmerShape.Profile => ShimmerType.CirclePersona,
                    _ => ShimmerType.Article,
                };
                break;
            }
        }
    }
}
