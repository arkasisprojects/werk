using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Paged horizontal item viewer pairing a <see cref="CarouselView"/> with a themed <see cref="IndicatorView"/> and two-way position synchronization.
/// </summary>
public sealed partial class WkCarousel : ContentView
{
    private const double DefaultIndicatorSize = 8.0;
    private const int DefaultMaximumVisibleIndicators = 8;
    private const int InitialSettleDelayMs = 450;
    private const int RetryDelayMs = 200;
    private const int MaxReconcileRetries = 2;

    private readonly CarouselView _carouselView;
    private readonly IndicatorView _indicatorView;
    private readonly WkCollectionSubscription _itemsSubscription;
    private bool _syncingPosition;
    private bool _syncingCurrentItem;
    private bool _isPointerPressedOnCarousel;
    private int? _targetPosition;
    private int? _lastScrolledCenterIndex;
    private CancellationTokenSource? _reconcileCts;
    private int _lastReportedPosition;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCarousel"/> class.
    /// </summary>
    public WkCarousel()
    {
        Content = new Grid
        {
            RowSpacing = Spacings.Space100,
            RowDefinitions = GridRowsColumns.Rows.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                new CarouselView
                {
                    Loop = false,
                    IsSwipeEnabled = IsSwipeEnabled,
                    PeekAreaInsets = PeekAreaInsets,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Never,
                }
                    .Assign(out _carouselView)
                    .Row(0),
                new IndicatorView
                {
                    IndicatorSize = DefaultIndicatorSize,
                    IndicatorsShape = IndicatorShape.Circle,
                    MaximumVisible = MaximumVisibleIndicators,
                    HorizontalOptions = LayoutOptions.Center,
                }
                    .DynamicResources(
                        (IndicatorView.IndicatorColorProperty, ColorKeys.Outline),
                        (IndicatorView.SelectedIndicatorColorProperty, ColorKeys.Primary)
                    )
                    .Assign(out _indicatorView)
                    .Row(1),
            },
        };

        _carouselView.IndicatorView = _indicatorView;
        PointerGestureRecognizer pointerGesture = new();
        pointerGesture.PointerPressed += (_, _) =>
        {
            _isPointerPressedOnCarousel = true;
            if (_targetPosition is not null)
            {
                CancelProgrammaticNavigation();
            }
        };
        pointerGesture.PointerReleased += (_, _) => _isPointerPressedOnCarousel = false;
        pointerGesture.PointerExited += (_, _) => _isPointerPressedOnCarousel = false;
        _carouselView.GestureRecognizers.Add(pointerGesture);
        _carouselView.PositionChanged += OnCarouselPositionChanged;
        _carouselView.CurrentItemChanged += OnCarouselCurrentItemChanged;
        _carouselView.Scrolled += OnCarouselScrolled;
        Loaded += OnCarouselLoaded;
        Unloaded += OnCarouselUnloaded;
        HandlerChanging += OnCarouselHandlerChanging;
        _itemsSubscription = new(this, SyncItemsState);

        ApplyIndicatorVisibility();
        ApplyCarouselHeight();
        ApplyInteractivity();
        SyncItemsState();
    }

    /// <summary>
    /// Occurs when <see cref="Position"/> changes to a new clamped item index.
    /// </summary>
    public event EventHandler<int>? PositionChanged;

    /// <summary>
    /// Occurs when <see cref="CurrentItem"/> changes.
    /// </summary>
    public event EventHandler<object?>? CurrentItemChanged;

    /// <summary>
    /// Gets or sets the collection of items displayed by the carousel.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them and cancels any in-flight programmatic scroll reconciliation.
    /// </remarks>
    [BindableProperty]
    public partial IEnumerable? ItemsSource { get; set; }

    /// <summary>
    /// Gets or sets the template used to render each item in <see cref="ItemsSource"/>.
    /// </summary>
    [BindableProperty]
    public partial DataTemplate? ItemTemplate { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active item.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Values are clamped to the valid bounds of <see cref="ItemsSource"/> (or <c>0</c> when empty), and programmatic updates reconcile against the underlying <see cref="CarouselView"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int Position { get; set; }

    /// <summary>
    /// Gets or sets the currently active item from <see cref="ItemsSource"/>.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial object? CurrentItem { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the page indicator dots are visible beneath the carousel.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowIndicators { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum number of indicator dots displayed simultaneously.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>8</c>. Values less than <c>1</c> are clamped to <c>1</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MaximumVisibleIndicators { get; set; } = DefaultMaximumVisibleIndicators;

    /// <summary>
    /// Gets or sets the inset padding revealing adjacent items at the leading and trailing edges of the carousel.
    /// </summary>
    [BindableProperty]
    public partial Thickness PeekAreaInsets { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling wraps continuously between the first and last items.
    /// </summary>
    /// <remarks>
    /// Enabled on the underlying <see cref="CarouselView"/> only when <see cref="ItemsSource"/> contains at least two items.
    /// </remarks>
    [BindableProperty]
    public partial bool Loop { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can navigate between items by swiping.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Also requires <see cref="VisualElement.IsEnabled"/> to be <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsSwipeEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the explicit height request, in device-independent units, for the inner <see cref="CarouselView"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="double.NaN"/>. Non-positive or non-finite values clear the explicit height request.
    /// </remarks>
    [BindableProperty]
    public partial double CarouselHeight { get; set; } = double.NaN;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(ItemsSource):
                _itemsSubscription.Set(ItemsSource);
                CancelProgrammaticNavigation();
                _lastScrolledCenterIndex = null;
                _carouselView.ItemsSource = ItemsSource;
                SyncItemsState();
                break;
            case nameof(ItemTemplate):
                _carouselView.ItemTemplate = ItemTemplate;
                break;
            case nameof(Position):
            {
                int target = ClampPosition(Position);
                if (target != Position)
                {
                    Position = target;
                    break;
                }

                if (!_syncingPosition)
                {
                    bool isRapid = _targetPosition is not null;
                    _targetPosition = target;
                    ApplyProgrammaticPosition(target, forceInstant: isRapid);
                    SyncCurrentItemToPosition(target);
                    _ = ReconcileProgrammaticPositionAsync(target);
                }

                if (target != _lastReportedPosition)
                {
                    _lastReportedPosition = target;
                    PositionChanged?.Invoke(this, target);
                }

                break;
            }
            case nameof(CurrentItem):
                if (!_syncingCurrentItem && !Equals(_carouselView.CurrentItem, CurrentItem))
                {
                    CancelProgrammaticNavigation();
                    using (new WkSyncScope(ref _syncingCurrentItem))
                    {
                        _carouselView.CurrentItem = CurrentItem;
                    }
                }

                CurrentItemChanged?.Invoke(this, CurrentItem);
                break;
            case nameof(ShowIndicators):
                ApplyIndicatorVisibility();
                break;
            case nameof(MaximumVisibleIndicators):
                _indicatorView.MaximumVisible = Math.Max(1, MaximumVisibleIndicators);
                break;
            case nameof(PeekAreaInsets):
                _carouselView.PeekAreaInsets = PeekAreaInsets;
                break;
            case nameof(Loop):
                SyncLoop();
                break;
            case nameof(IsSwipeEnabled):
            case nameof(IsEnabled):
                ApplyInteractivity();
                break;
            case nameof(CarouselHeight):
                ApplyCarouselHeight();
                break;
        }
    }

    private static bool HasAtLeastTwoItems(IEnumerable? items)
    {
        if (items is null)
        {
            return false;
        }

        if (items is ICollection collection)
        {
            return collection.Count >= 2;
        }

        IEnumerator enumerator = items.GetEnumerator();
        try
        {
            return enumerator.MoveNext() && enumerator.MoveNext();
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    private static bool TryGetItemCount(IEnumerable? items, out int count)
    {
        if (items is null)
        {
            count = 0;
            return false;
        }

        if (items is ICollection collection)
        {
            count = collection.Count;
            return true;
        }

        count = 0;
        IEnumerator enumerator = items.GetEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                count++;
            }

            return true;
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    private static bool TryGetItemAt(IEnumerable? items, int index, out object? item)
    {
        item = null;
        if (items is null || index < 0)
        {
            return false;
        }

        if (items is IList list)
        {
            if (index >= list.Count)
            {
                return false;
            }

            item = list[index];
            return true;
        }

        int current = 0;
        IEnumerator enumerator = items.GetEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                if (current == index)
                {
                    item = enumerator.Current;
                    return true;
                }

                current++;
            }

            return false;
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    private bool IsUserDraggingCarousel()
    {
        return _isPointerPressedOnCarousel
            || (!OperatingSystem.IsWindows() && _carouselView.IsDragging);
    }

    private void RestoreScrollAnimation()
    {
        _carouselView.IsScrollAnimated = true;
    }

    private void CancelProgrammaticNavigation()
    {
        CancelReconcile();
        _targetPosition = null;
        RestoreScrollAnimation();
    }

    private bool IsVisibleCenterAligned(int target)
    {
        if (_lastScrolledCenterIndex is null)
        {
            return true;
        }

        int center = _lastScrolledCenterIndex.Value;
        if (Loop && TryGetItemCount(ItemsSource, out int count) && count > 0)
        {
            center %= count;
        }

        return center == target;
    }

    private int ClampPosition(int raw)
    {
        int clamped = Math.Max(0, raw);
        if (TryGetItemCount(ItemsSource, out int count))
        {
            clamped = count > 0 ? Math.Clamp(clamped, 0, count - 1) : 0;
        }

        return clamped;
    }

    private void ApplyProgrammaticPosition(int target, bool forceInstant)
    {
        using WkSyncScope _ = new(ref _syncingPosition);
        if (forceInstant)
        {
            _carouselView.IsScrollAnimated = false;
            _carouselView.Position = target;
            if (
                _carouselView.Handler is not null
                && TryGetItemCount(ItemsSource, out int count)
                && target < count
            )
            {
                _carouselView.ScrollTo(target, position: ScrollToPosition.Center, animate: false);
            }
        }
        else
        {
            RestoreScrollAnimation();
            if (_carouselView.Position != target)
            {
                _carouselView.Position = target;
            }
        }
    }

    private void SyncCurrentItemToPosition(int target)
    {
        if (!TryGetItemAt(ItemsSource, target, out object? item) || Equals(CurrentItem, item))
        {
            return;
        }

        using WkSyncScope _ = new(ref _syncingCurrentItem);
        CurrentItem = item;
    }

    private async Task ReconcileProgrammaticPositionAsync(int target)
    {
        CancelReconcile();
        using CancellationTokenSource cts = new();
        _reconcileCts = cts;
        CancellationToken token = cts.Token;

        try
        {
            for (int attempt = 0; attempt <= MaxReconcileRetries; attempt++)
            {
                await Task.Delay(attempt == 0 ? InitialSettleDelayMs : RetryDelayMs, token);
                if (
                    token.IsCancellationRequested
                    || !ReferenceEquals(_reconcileCts, cts)
                    || _targetPosition != target
                )
                {
                    return;
                }

                if (IsUserDraggingCarousel())
                {
                    _targetPosition = null;
                    RestoreScrollAnimation();
                    return;
                }

                if (_carouselView.Position == target && IsVisibleCenterAligned(target))
                {
                    _targetPosition = null;
                    RestoreScrollAnimation();
                    if (!Equals(CurrentItem, _carouselView.CurrentItem))
                    {
                        using WkSyncScope _ = new(ref _syncingCurrentItem);
                        CurrentItem = _carouselView.CurrentItem;
                    }

                    return;
                }

                if (attempt < MaxReconcileRetries)
                {
                    ApplyProgrammaticPosition(target, forceInstant: true);
                }
                else
                {
                    _targetPosition = null;
                    RestoreScrollAnimation();
                    int settled = _carouselView.Position;
                    if (Position != settled)
                    {
                        using (new WkSyncScope(ref _syncingPosition))
                        {
                            Position = settled;
                        }
                    }

                    SyncCurrentItemToPosition(settled);
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_reconcileCts, cts))
            {
                _reconcileCts = null;
            }
        }
    }

    private void CancelReconcile()
    {
        CancellationTokenSource? pending = Interlocked.Exchange(ref _reconcileCts, null);
        if (pending is null)
        {
            return;
        }

        try
        {
            pending.Cancel();
        }
        catch (ObjectDisposedException) { }
    }

    private void OnCarouselLoaded(object? sender, EventArgs e)
    {
        if (
            Position != _carouselView.Position
            && TryGetItemCount(ItemsSource, out int count)
            && count > 0
        )
        {
            ApplyProgrammaticPosition(Position, forceInstant: true);
            RestoreScrollAnimation();
        }
    }

    private void OnCarouselUnloaded(object? sender, EventArgs e)
    {
        _isPointerPressedOnCarousel = false;
        CancelProgrammaticNavigation();
    }

    private void OnCarouselHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is not null)
        {
            return;
        }

        _isPointerPressedOnCarousel = false;
        CancelProgrammaticNavigation();
    }

    private void OnCarouselScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        _lastScrolledCenterIndex = e.CenterItemIndex;
        if (IsUserDraggingCarousel() && _targetPosition is not null)
        {
            CancelProgrammaticNavigation();
        }
    }

    private void OnCarouselPositionChanged(object? sender, PositionChangedEventArgs e)
    {
        if (_syncingPosition)
        {
            return;
        }

        if (_targetPosition is int pending)
        {
            if (!IsUserDraggingCarousel())
            {
                if (e.CurrentPosition != pending)
                {
                    _ = Dispatcher.Dispatch(() =>
                    {
                        if (
                            _targetPosition == pending
                            && !IsUserDraggingCarousel()
                            && _carouselView.Position != pending
                        )
                        {
                            ApplyProgrammaticPosition(pending, forceInstant: true);
                        }
                    });
                }

                return;
            }

            CancelProgrammaticNavigation();
        }

        if (Position == e.CurrentPosition)
        {
            return;
        }

        using WkSyncScope scope = new(ref _syncingPosition);
        Position = e.CurrentPosition;
    }

    private void OnCarouselCurrentItemChanged(object? sender, CurrentItemChangedEventArgs e)
    {
        if (_syncingCurrentItem || _targetPosition is not null)
        {
            return;
        }

        if (Equals(CurrentItem, e.CurrentItem))
        {
            return;
        }

        using WkSyncScope _ = new(ref _syncingCurrentItem);
        CurrentItem = e.CurrentItem;
    }

    private void SyncItemsState()
    {
        SyncLoop();
        int clamped = ClampPosition(Position);
        if (clamped != Position)
        {
            Position = clamped;
        }
    }

    private void SyncLoop()
    {
        _carouselView.Loop = Loop && HasAtLeastTwoItems(ItemsSource);
    }

    private void ApplyIndicatorVisibility()
    {
        _indicatorView.IsVisible = ShowIndicators;
    }

    private void ApplyCarouselHeight()
    {
        if (double.IsFinite(CarouselHeight) && CarouselHeight > 0.0)
        {
            _carouselView.HeightRequest = CarouselHeight;
        }
        else
        {
            _carouselView.ClearValue(HeightRequestProperty);
        }
    }

    private void ApplyInteractivity()
    {
        _carouselView.IsEnabled = IsEnabled;
        _carouselView.IsSwipeEnabled = IsEnabled && IsSwipeEnabled;
        _indicatorView.IsEnabled = IsEnabled;
        _indicatorView.SetDynamicResource(
            IndicatorView.IndicatorColorProperty,
            IsEnabled ? ColorKeys.Outline : ColorKeys.OutlineDisabled
        );
        _indicatorView.SetDynamicResource(
            IndicatorView.SelectedIndicatorColorProperty,
            IsEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabled
        );
    }
}
