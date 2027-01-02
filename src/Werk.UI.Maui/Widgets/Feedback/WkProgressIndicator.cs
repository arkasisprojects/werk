using System;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Circular or linear progress indicator supporting both indeterminate loading and determinate progress values.
/// Use <see cref="WkGauge"/> for bounded telemetry or capacity ranges and <see cref="WkShimmer"/> for content-shaped skeleton placeholders.
/// </summary>
public sealed partial class WkProgressIndicator : ContentView
{
    private const string AnimationName = "WkProgressIndicatorAnimation";
    private const uint AnimationRateMs = 16u;
    private const uint CircularIndeterminateDurationMs = 1500u;
    private const uint LinearIndeterminateDurationMs = 1800u;
    private const double SmallCircularSize = 24.0;
    private const double MediumCircularSize = 48.0;
    private const double LargeCircularSize = 56.0;
    private const float SmallStrokeThickness = 3f;
    private const float MediumStrokeThickness = 4f;
    private const float LargeStrokeThickness = 5f;
    private const float SmallBarHeight = 3f;
    private const float MediumBarHeight = 4f;
    private const float LargeBarHeight = 6f;

    private readonly WkProgressDrawable _drawable = new() { IsSpinnerMode = false };
    private readonly GraphicsView _graphicsView;
    private bool _isAnimating;
    private WkProgressIndicatorVariant _activeAnimationVariant;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkProgressIndicator"/> class.
    /// </summary>
    public WkProgressIndicator()
    {
        Content = new GraphicsView { Drawable = _drawable }.Assign(out _graphicsView);

        WkToneResources.TrackThemeChanged(this, static el => ((WkProgressIndicator)el).ApplyTone());
        HandlerChanging += OnIndicatorHandlerChanging;
        HandlerChanged += OnIndicatorHandlerChanged;
        Loaded += OnIndicatorLoaded;
        Unloaded += OnIndicatorUnloaded;

        UpdateSizeCore();
        UpdateToneCore();
        UpdateProgressCore();
        UpdateAccessibility();
        _graphicsView.Invalidate();
    }

    /// <summary>
    /// Gets or sets the indicator shape variant.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkProgressIndicatorVariant.Circular"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkProgressIndicatorVariant Variant { get; set; } =
        WkProgressIndicatorVariant.Circular;

    /// <summary>
    /// Gets or sets a value indicating whether the indicator renders a continuous indeterminate animation instead of <see cref="Progress"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. The animation runs only when enabled, loaded, visible, and attached to a handler.
    /// </remarks>
    [BindableProperty]
    public partial bool IsIndeterminate { get; set; } = true;

    /// <summary>
    /// Gets or sets the determinate progress percentage on a <c>0</c>–<c>100</c> scale.
    /// </summary>
    /// <remarks>
    /// Non-finite values default to <c>0</c> and finite values are clamped to <c>[0, 100]</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Progress { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the active progress arc or bar.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. <see cref="WkTone.OnPrimary"/> is mapped to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets the size preset controlling circular diameter and stroke width or linear bar height.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Variant):
                _drawable.IsLinear = Variant == WkProgressIndicatorVariant.Linear;
                UpdateSizeCore();
                UpdateProgressCore();
                _graphicsView.Invalidate();
                break;
            case nameof(IsIndeterminate):
            case nameof(Progress):
            case nameof(IsVisible):
                UpdateProgressCore();
                UpdateAccessibility();
                _graphicsView.Invalidate();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                ApplyTone();
                SyncAnimation();
                break;
            case nameof(Size):
                UpdateSizeCore();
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

    private void OnIndicatorHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            StopAnimation();
        }
    }

    private void OnIndicatorHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is null)
        {
            return;
        }

        ApplyTone();
        SyncAnimation();
    }

    private void OnIndicatorLoaded(object? sender, EventArgs e)
    {
        SyncAnimation();
    }

    private void OnIndicatorUnloaded(object? sender, EventArgs e)
    {
        StopAnimation();
    }

    private void UpdateSizeCore()
    {
        _drawable.IsLinear = Variant == WkProgressIndicatorVariant.Linear;
        if (_drawable.IsLinear)
        {
            float barHeight = Size switch
            {
                WkSize.Small => SmallBarHeight,
                WkSize.Large => LargeBarHeight,
                _ => MediumBarHeight,
            };
            _drawable.StrokeWidth = barHeight;
            _graphicsView.ClearValue(WidthRequestProperty);
            _graphicsView.HeightRequest = barHeight;
            _graphicsView.HorizontalOptions = LayoutOptions.Fill;
            _graphicsView.VerticalOptions = LayoutOptions.Center;
        }
        else
        {
            (double circularDim, float stroke) = Size switch
            {
                WkSize.Small => (SmallCircularSize, SmallStrokeThickness),
                WkSize.Large => (LargeCircularSize, LargeStrokeThickness),
                _ => (MediumCircularSize, MediumStrokeThickness),
            };
            _drawable.StrokeWidth = stroke;
            _graphicsView.WidthRequest = circularDim;
            _graphicsView.HeightRequest = circularDim;
            _graphicsView.HorizontalOptions = LayoutOptions.Center;
            _graphicsView.VerticalOptions = LayoutOptions.Center;
        }
    }

    private void UpdateToneCore()
    {
        if (!IsEnabled)
        {
            _drawable.ProgressColor = WkToneResources.ResolveColor(
                ColorKeys.OnSurfaceDisabled,
                Colors.Transparent
            );
            _drawable.TrackColor = WkToneResources.ResolveColor(
                ColorKeys.OnSurfaceDisabledContainer,
                Colors.Transparent
            );
            return;
        }

        string fgKey =
            Tone == WkTone.OnPrimary
                ? ColorKeys.Primary
                : WkToneResources.Resolve(Tone).ForegroundKey;

        _drawable.ProgressColor = WkToneResources.ResolveColor(fgKey, Colors.Transparent);
        _drawable.TrackColor = WkToneResources.ResolveColor(
            ColorKeys.SurfaceContainerHigh,
            Colors.Transparent
        );
    }

    private void ApplyTone()
    {
        UpdateToneCore();
        _graphicsView.Invalidate();
    }

    private void UpdateProgressCore()
    {
        double safeProgress = double.IsFinite(Progress) ? Progress : 0.0;
        _drawable.IsIndeterminate = IsIndeterminate;
        _drawable.Fraction = (float)Math.Clamp(safeProgress / 100.0, 0.0, 1.0);
        SyncAnimation();
    }

    private void SyncAnimation()
    {
        bool shouldAnimate =
            IsEnabled && IsIndeterminate && IsLoaded && IsVisible && Handler is not null;
        if (!shouldAnimate)
        {
            StopAnimation();
            return;
        }

        if (_isAnimating && _activeAnimationVariant != Variant)
        {
            StopAnimation();
        }

        StartAnimation();
    }

    private void StartAnimation()
    {
        if (_isAnimating)
        {
            return;
        }

        _isAnimating = true;
        _activeAnimationVariant = Variant;
        uint duration =
            Variant == WkProgressIndicatorVariant.Linear
                ? LinearIndeterminateDurationMs
                : CircularIndeterminateDurationMs;

        Animation animation = new(
            value =>
            {
                _drawable.AnimationPhase = (float)value;
                _graphicsView.Invalidate();
            },
            start: 0.0,
            end: 1.0
        );
        animation.Commit(
            this,
            AnimationName,
            rate: AnimationRateMs,
            length: duration,
            easing: Motion.Linear,
            repeat: () => _isAnimating
        );
    }

    private void StopAnimation()
    {
        if (!_isAnimating)
        {
            return;
        }

        _isAnimating = false;
        _ = this.AbortAnimation(AnimationName);
    }

    private void UpdateAccessibility()
    {
        double safeProgress = double.IsFinite(Progress) ? Math.Clamp(Progress, 0.0, 100.0) : 0.0;
        string fallback = IsIndeterminate
            ? WkUIStrings.Current.Loading
            : string.Create(CultureInfo.CurrentCulture, $"{safeProgress:0}%");
        WkAccessibility.ForwardSemantics(this, _graphicsView, fallbackDescription: fallback);
    }
}
