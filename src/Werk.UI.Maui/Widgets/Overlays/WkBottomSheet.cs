using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.BottomSheet;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Swipeable bottom sheet overlay with half and full expansion, optional grabber handle, and title bar over <see cref="HostContent"/>.
/// Use <see cref="WkSideSheet"/> for right-edge side panels, <see cref="WkDialog"/> for centered modal confirmations, and <see cref="WkActionMenu"/> for compact option lists.
/// </summary>
public sealed partial class WkBottomSheet : ContentView
{
    private const double DefaultHalfExpandedRatio = 0.5;
    private const double MinHalfExpandedRatio = 0.1;
    private const double MaxHalfExpandedRatio = 0.9;
    private const double GrabberWidthValue = 32.0;
    private const double GrabberHeightValue = 4.0;

    private readonly SfBottomSheet _bottomSheet;
    private readonly WkLabel _titleLabel;
    private readonly WkDivider _headerDivider;
    private readonly ContentView _bodySlot;
    private bool _syncingOpenState;
    private bool _pendingShow;
    private bool _isClosing;
    private bool _pendingReopen;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBottomSheet"/> class.
    /// </summary>
    public WkBottomSheet()
    {
        InputTransparent = true;
        Grid header = WkOverlayChrome.CreateHeader(
            null,
            DismissFromCloseButton,
            out _titleLabel,
            titleVariant: WkLabelVariant.TitleLarge
        );

        Content = new SfBottomSheet
        {
            Content = new Grid(),
            BottomSheetContent = new Grid
            {
                RowSpacing = Spacings.Space100,
                RowDefinitions = GridRowsColumns.Rows.Define(
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Star
                ),
                Children =
                {
                    header.Row(0),
                    new WkDivider().IsVisible(false).Assign(out _headerDivider).Row(1),
                    new ScrollView { Content = new ContentView().Assign(out _bodySlot) }.Row(2),
                },
            },
            AllowedState = BottomSheetAllowedState.All,
            IsModal = true,
            ShowGrabber = true,
            EnableSwiping = true,
            HalfExpandedRatio = DefaultHalfExpandedRatio,
            CollapseOnOverlayTap = false,
            CornerRadius = new CornerRadius(CornerRadii.Large, CornerRadii.Large, 0.0, 0.0),
            GrabberWidth = GrabberWidthValue,
            GrabberHeight = GrabberHeightValue,
            GrabberCornerRadius = new CornerRadius(CornerRadii.Full),
            ContentPadding = new Thickness(Spacings.Space200),
            Background = WkToneResources.CreateDynamicBrush(ColorKeys.SurfaceContainerLow),
            GrabberBackground = WkToneResources.CreateDynamicBrush(
                ColorKeys.OnSurfaceVariantDragHandle
            ),
        }.Assign(out _bottomSheet);

        _bottomSheet.StateChanged += OnSheetStateChanged;
        Loaded += OnSheetLoaded;
        Unloaded += OnSheetUnloaded;
        HandlerChanging += OnSheetHandlerChanging;
    }

    /// <summary>
    /// Occurs when the bottom sheet finishes closing or is detached while open.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the underlying page or container content over which the sheet is presented.
    /// </summary>
    [BindableProperty]
    public partial View? HostContent { get; set; }

    /// <summary>
    /// Gets or sets the scrollable content displayed inside the sheet body.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the optional header title displayed above a divider at the top of the sheet.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the bottom sheet is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default. Setting this to <see langword="true"/> opens the sheet to its half-expanded state, deferring presentation until loaded if necessary.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnIsOpenChanged)
    )]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Gets or sets the fraction of host height used when the sheet opens in the half-expanded state. Defaults to <c>0.5</c>.
    /// </summary>
    /// <remarks>
    /// Values are clamped to the range <c>[0.1, 0.9]</c>; non-finite values fall back to <c>0.5</c>.
    /// </remarks>
    [BindableProperty]
    public partial double HalfExpandedRatio { get; set; } = DefaultHalfExpandedRatio;

    /// <summary>
    /// Gets or sets a value indicating whether the top grabber handle is displayed. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowGrabber { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether users can expand, collapse, or dismiss the sheet by swiping. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool EnableSwiping { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(HostContent):
                _bottomSheet.Content = HostContent ?? new Grid();
                UpdateInputTransparency();
                break;
            case nameof(BodyContent):
                _bodySlot.Content = BodyContent;
                break;
            case nameof(Title):
                bool hasTitle = !string.IsNullOrWhiteSpace(Title);
                _titleLabel.Text = Title ?? string.Empty;
                _titleLabel.IsVisible = hasTitle;
                _headerDivider.IsVisible = hasTitle;
                break;
            case nameof(HalfExpandedRatio):
                _bottomSheet.HalfExpandedRatio = double.IsFinite(HalfExpandedRatio)
                    ? Math.Clamp(HalfExpandedRatio, MinHalfExpandedRatio, MaxHalfExpandedRatio)
                    : DefaultHalfExpandedRatio;
                break;
            case nameof(ShowGrabber):
                _bottomSheet.ShowGrabber = ShowGrabber;
                break;
            case nameof(EnableSwiping):
                _bottomSheet.EnableSwiping = EnableSwiping;
                break;
        }
    }

    private static void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (
            bindable is not WkBottomSheet sheet
            || sheet._syncingOpenState
            || newValue is not bool open
        )
        {
            return;
        }

        sheet.UpdateInputTransparency();
        if (open)
        {
            if (sheet._isClosing)
            {
                sheet._pendingReopen = true;
                return;
            }

            if (sheet.IsLoaded)
            {
                sheet._pendingShow = false;
                sheet._bottomSheet.State = BottomSheetState.HalfExpanded;
                sheet._bottomSheet.Show();
                WkAccessibility.Announce(sheet.Title);
            }
            else
            {
                sheet._pendingShow = true;
            }
        }
        else
        {
            sheet._pendingShow = false;
            sheet._pendingReopen = false;
            if (sheet._bottomSheet.IsOpen)
            {
                sheet._isClosing = true;
                sheet._bottomSheet.Close();
            }
            else
            {
                sheet._isClosing = false;
                sheet.Closed?.Invoke(sheet, EventArgs.Empty);
            }
        }
    }

    private void OnSheetLoaded(object? sender, EventArgs e)
    {
        if (_pendingShow && IsOpen && !_isClosing)
        {
            _pendingShow = false;
            _bottomSheet.State = BottomSheetState.HalfExpanded;
            _bottomSheet.Show();
            WkAccessibility.Announce(Title);
        }
    }

    private void OnSheetUnloaded(object? sender, EventArgs e)
    {
        CleanupOnDetach();
    }

    private void OnSheetHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            CleanupOnDetach();
        }
    }

    private void CleanupOnDetach()
    {
        _pendingShow = false;
        _pendingReopen = false;
        _isClosing = false;
        if (_bottomSheet.IsOpen)
        {
            _bottomSheet.Close();
        }

        if (IsOpen)
        {
            CompleteClose();
        }
    }

    private void OnSheetStateChanged(object? sender, StateChangedEventArgs e)
    {
        if (e.NewState == BottomSheetState.Collapsed && IsOpen && !_isClosing)
        {
            _isClosing = true;
            _bottomSheet.Close();
            return;
        }

        if (e.NewState == BottomSheetState.Hidden)
        {
            _isClosing = false;
            if (_pendingReopen)
            {
                _pendingReopen = false;
                if (IsOpen && IsLoaded)
                {
                    _bottomSheet.State = BottomSheetState.HalfExpanded;
                    _bottomSheet.Show();
                    WkAccessibility.Announce(Title);
                    return;
                }
            }

            if (IsOpen)
            {
                CompleteClose();
            }
        }
    }

    private void DismissFromCloseButton()
    {
        _pendingShow = false;
        _pendingReopen = false;
        if (_bottomSheet.IsOpen)
        {
            _isClosing = true;
            _bottomSheet.Close();
            return;
        }

        if (IsOpen)
        {
            CompleteClose();
        }
    }

    private void CompleteClose()
    {
        _pendingShow = false;
        using (new WkSyncScope(ref _syncingOpenState))
        {
            IsOpen = false;
        }

        UpdateInputTransparency();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateInputTransparency()
    {
        InputTransparent = HostContent is null && !IsOpen;
    }
}
