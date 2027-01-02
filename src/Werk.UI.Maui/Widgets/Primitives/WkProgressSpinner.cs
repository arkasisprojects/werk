using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Lightweight rotating indeterminate spinner built on <see cref="GraphicsView"/> with automatic lifecycle pause on detach or hide.
/// Low-level primitive backing <see cref="Buttons.WkButton"/> and <see cref="Buttons.WkSplitButton"/> loading states; prefer <see cref="Feedback.WkProgressIndicator"/> on feature pages.
/// </summary>
public sealed partial class WkProgressSpinner : GraphicsView
{
    private const string AnimationName = "WkProgressSpinnerAnimation";
    private const uint AnimationRateMs = 16u;
    private const float SpinnerStrokeWidth = 2.5f;

    private readonly WkProgressDrawable _drawable = new()
    {
        IsLinear = false,
        IsSpinnerMode = true,
        IsIndeterminate = true,
        StrokeWidth = SpinnerStrokeWidth,
        TrackColor = Colors.Transparent,
    };

    private string _colorKey = ColorKeys.Primary;
    private bool _isSpinning;
    private bool _isAnimating;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkProgressSpinner"/> class in a hidden, non-spinning state.
    /// </summary>
    public WkProgressSpinner()
    {
        Drawable = _drawable;
        IsVisible = false;
        InputTransparent = true;

        WkToneResources.TrackThemeChanged(this, static el => ((WkProgressSpinner)el).UpdateColor());
        HandlerChanging += OnSpinnerHandlerChanging;
        HandlerChanged += OnSpinnerHandlerChanged;
        Loaded += OnSpinnerLoaded;
        Unloaded += OnSpinnerUnloaded;

        UpdateColor();
    }

    /// <summary>
    /// Sets the theme color resource key used to resolve the spinner stroke color on initialization and theme changes.
    /// </summary>
    /// <param name="colorKey">Theme color resource key from <see cref="ColorKeys"/>.</param>
    public void SetColorKey(string colorKey)
    {
        _colorKey = colorKey;
        UpdateColor();
    }

    /// <summary>
    /// Toggles spinner visibility and starts or stops the rotation animation as lifecycle conditions allow.
    /// </summary>
    /// <param name="spinning"><see langword="true"/> to show and spin the indicator; <see langword="false"/> to hide and stop it.</param>
    public void SetSpinning(bool spinning)
    {
        _isSpinning = spinning;
        IsVisible = spinning;
        SyncAnimation();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsVisible))
        {
            SyncAnimation();
        }
    }

    private void OnSpinnerHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            StopAnimation();
        }
    }

    private void OnSpinnerHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is null)
        {
            return;
        }

        UpdateColor();
        SyncAnimation();
    }

    private void OnSpinnerLoaded(object? sender, EventArgs e)
    {
        SyncAnimation();
    }

    private void OnSpinnerUnloaded(object? sender, EventArgs e)
    {
        StopAnimation();
    }

    private void UpdateColor()
    {
        _drawable.ProgressColor = WkToneResources.ResolveColor(_colorKey, Colors.Transparent);
        Invalidate();
    }

    private void SyncAnimation()
    {
        if (_isSpinning && IsLoaded && IsVisible && Handler is not null)
        {
            StartAnimation();
        }
        else
        {
            StopAnimation();
        }
    }

    private void StartAnimation()
    {
        if (_isAnimating)
        {
            return;
        }

        _isAnimating = true;
        Animation animation = new(
            value =>
            {
                _drawable.AnimationPhase = (float)value;
                Invalidate();
            },
            start: 0.0,
            end: 1.0
        );
        animation.Commit(
            this,
            AnimationName,
            rate: AnimationRateMs,
            length: Motion.ExtraLong3,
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
}
