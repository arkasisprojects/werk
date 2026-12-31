using System;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Small floating <see cref="WkFab"/> that monitors a <see cref="TargetScrollView"/> and fades and scales into view past <see cref="VisibilityThreshold"/> to scroll back to the top.
/// </summary>
public sealed partial class WkBackToTopButton : ContentView
{
    private const double DefaultThreshold = 240.0;

    private readonly WkFab _fab;
    private ScrollView? _subscribedScrollView;
    private bool _isShown;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBackToTopButton"/> class in a hidden state.
    /// </summary>
    public WkBackToTopButton()
    {
        _fab = new WkFab
        {
            Glyph = MaterialGlyphs.VerticalAlignTop,
            Variant = WkFabVariant.Standard,
            Size = WkSize.Small,
        };
        WkAccessibility.SetSemantics(_fab, WkUIStrings.Current.BackToTop);
        _fab.Clicked += (_, _) => ScrollToTop();

        Content = _fab;
        Opacity = 0.0;
        Scale = 0.8;
        IsVisible = false;
        InputTransparent = true;

        Unloaded += (_, _) => DetachScrollView();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                DetachScrollView();
            }
        };
        Loaded += (_, _) => AttachScrollView(TargetScrollView);
    }

    /// <summary>
    /// Occurs when <see cref="ScrollToTop"/> initiates scrolling a non-null <see cref="TargetScrollView"/> back to the top.
    /// </summary>
    /// <remarks>
    /// Raised immediately after starting the scroll animation rather than after the animation completes.
    /// </remarks>
    public event EventHandler? ScrolledToTop;

    /// <summary>
    /// Gets or sets the <see cref="ScrollView"/> monitored for vertical scroll offset and scrolled back to the top when activated.
    /// </summary>
    [BindableProperty]
    public partial ScrollView? TargetScrollView { get; set; }

    /// <summary>
    /// Gets or sets the vertical scroll offset, in device-independent units, at or above which the button becomes visible.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>240.0</c>. Negative or non-finite values fall back to <c>240.0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double VisibilityThreshold { get; set; } = DefaultThreshold;

    /// <summary>
    /// Animates <see cref="TargetScrollView"/> to offset <c>(0, 0)</c> and raises <see cref="ScrolledToTop"/>.
    /// </summary>
    /// <remarks>
    /// Does nothing when <see cref="TargetScrollView"/> is <see langword="null"/>.
    /// </remarks>
    public void ScrollToTop()
    {
        if (TargetScrollView is { } scroll)
        {
            _ = scroll.ScrollToAsync(0.0, 0.0, animated: true);
            ScrolledToTop?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(TargetScrollView):
                AttachScrollView(TargetScrollView);
                break;
            case nameof(VisibilityThreshold):
                UpdateVisibility(TargetScrollView?.ScrollY ?? 0.0);
                break;
            case nameof(IsEnabled):
                _fab.IsEnabled = IsEnabled;
                break;
        }
    }

    private void AttachScrollView(ScrollView? scrollView)
    {
        if (ReferenceEquals(_subscribedScrollView, scrollView))
        {
            if (scrollView is not null)
            {
                UpdateVisibility(scrollView.ScrollY);
            }

            return;
        }

        DetachScrollView();
        if (scrollView is null)
        {
            UpdateVisibility(0.0);
            return;
        }

        _subscribedScrollView = scrollView;
        _subscribedScrollView.Scrolled += OnTargetScrolled;
        UpdateVisibility(scrollView.ScrollY);
    }

    private void DetachScrollView()
    {
        if (_subscribedScrollView is { } scroll)
        {
            scroll.Scrolled -= OnTargetScrolled;
            _subscribedScrollView = null;
        }
    }

    private void OnTargetScrolled(object? sender, ScrolledEventArgs e)
    {
        UpdateVisibility(e.ScrollY);
    }

    private void UpdateVisibility(double scrollY)
    {
        double threshold =
            double.IsFinite(VisibilityThreshold) && VisibilityThreshold >= 0.0
                ? VisibilityThreshold
                : DefaultThreshold;
        bool shouldShow = scrollY >= threshold;
        if (shouldShow == _isShown)
        {
            return;
        }

        _isShown = shouldShow;
        this.CancelAnimations();

        if (shouldShow)
        {
            IsVisible = true;
            InputTransparent = false;
            _ = this.FadeToAsync(1.0, Motion.Short3, Motion.Standard);
            _ = this.ScaleToAsync(1.0, Motion.Short3, Motion.Standard);
        }
        else
        {
            _ = HideAsync();
        }
    }

    private async System.Threading.Tasks.Task HideAsync()
    {
        InputTransparent = true;
        System.Threading.Tasks.Task fade = this.FadeToAsync(0.0, Motion.Short3, Motion.Standard);
        System.Threading.Tasks.Task scale = this.ScaleToAsync(0.8, Motion.Short3, Motion.Standard);
        await System.Threading.Tasks.Task.WhenAll(fade, scale);
        if (!_isShown)
        {
            IsVisible = false;
        }
    }
}
