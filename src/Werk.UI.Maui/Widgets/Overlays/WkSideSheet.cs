using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Full-height right-edge slide-over panel with header, scrollable <see cref="BodyContent"/>, optional <see cref="FooterContent"/>, and scrim over <see cref="HostContent"/>.
/// Use <see cref="WkBottomSheet"/> for bottom-anchored sheets and <see cref="WkDialog"/> for centered modal confirmations.
/// </summary>
public sealed partial class WkSideSheet : ContentView
{
    private const double DefaultSheetWidth = 360.0;
    private const double MinSheetWidth = 260.0;

    private readonly ContentView _hostSlot;
    private readonly BoxView _scrim;
    private readonly Border _panel;
    private readonly WkLabel _titleLabel;
    private readonly ContentView _bodySlot;
    private readonly VerticalStackLayout _footerContainer;
    private readonly ContentView _footerSlot;
    private CancellationTokenSource? _animationCts;
    private bool _syncingOpenState;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSideSheet"/> class.
    /// </summary>
    public WkSideSheet()
    {
        Content = new Grid
        {
            Children =
            {
                new ContentView().Assign(out _hostSlot),
                new BoxView { IsVisible = false, Opacity = 0.0 }
                    .DynamicResource(BoxView.ColorProperty, ColorKeys.ScrimOverlay)
                    .Assign(out _scrim),
                new Border
                {
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Fill,
                    StrokeThickness = ControlSizes.StrokeThin,
                    IsVisible = false,
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(
                            CornerRadii.Large,
                            0.0,
                            CornerRadii.Large,
                            0.0
                        ),
                    },
                    Content = new Grid
                    {
                        RowSpacing = 0.0,
                        RowDefinitions = GridRowsColumns.Rows.Define(
                            GridLength.Auto,
                            GridLength.Star,
                            GridLength.Auto
                        ),
                        Children =
                        {
                            new VerticalStackLayout
                            {
                                Spacing = 0.0,
                                Children =
                                {
                                    WkOverlayChrome
                                        .CreateHeader(
                                            null,
                                            DismissFromUser,
                                            out _titleLabel,
                                            titleVariant: WkLabelVariant.TitleLarge
                                        )
                                        .Padding(Spacings.Space200, Spacings.Space150),
                                    new WkDivider(),
                                },
                            }.Row(0),
                            new ScrollView
                            {
                                Content = new ContentView()
                                    .Padding(Spacings.Space200)
                                    .Assign(out _bodySlot),
                            }.Row(1),
                            new VerticalStackLayout
                            {
                                Spacing = 0.0,
                                IsVisible = false,
                                Children =
                                {
                                    new WkDivider(),
                                    new ContentView()
                                        .Padding(Spacings.Space200)
                                        .Assign(out _footerSlot),
                                },
                            }
                                .Assign(out _footerContainer)
                                .Row(2),
                        },
                    }.Padding(0),
                }
                    .Padding(0)
                    .DynamicResources(
                        (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
                        (Border.StrokeProperty, ColorKeys.OutlineVariant)
                    )
                    .Assign(out _panel),
            },
        };

        WkElevation.SetLevel(_panel, 1);

        TapGestureRecognizer scrimTap = new();
        scrimTap.Tapped += OnScrimTapped;
        _scrim.GestureRecognizers.Add(scrimTap);

        Loaded += OnSheetLoaded;
        Unloaded += OnSheetUnloaded;
        HandlerChanging += OnSheetHandlerChanging;
        HandlerChanged += OnSheetSizeOrHandlerChanged;
        SizeChanged += OnSheetSizeOrHandlerChanged;

        _ = ApplyPanelWidth(updateClosedTranslation: true);
        UpdateInputTransparency();
    }

    /// <summary>
    /// Occurs after the side sheet finishes closing or is detached while open.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the underlying page or container content over which the side sheet slides.
    /// </summary>
    [BindableProperty]
    public partial View? HostContent { get; set; }

    /// <summary>
    /// Gets or sets the scrollable content displayed inside the sheet body.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets optional content displayed in a fixed footer region beneath a divider at the bottom of the sheet.
    /// </summary>
    [BindableProperty]
    public partial View? FooterContent { get; set; }

    /// <summary>
    /// Gets or sets the optional title displayed in the sheet header bar.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the desired width of the side sheet panel in device-independent units. Defaults to <c>360.0</c>.
    /// </summary>
    /// <remarks>
    /// Non-finite or non-positive values fall back to <c>360.0</c>; the effective width is clamped between <c>260.0</c> (or the available space when smaller) and the available viewport width minus horizontal margin.
    /// </remarks>
    [BindableProperty]
    public partial double SheetWidth { get; set; } = DefaultSheetWidth;

    /// <summary>
    /// Gets or sets a value indicating whether tapping the dimmed backdrop closes the sheet. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool DismissOnOverlayTap { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the side sheet panel is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so scrim taps and close-button clicks synchronize back to the bound property.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnIsOpenChanged)
    )]
    public partial bool IsOpen { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(HostContent):
                _hostSlot.Content = HostContent;
                UpdateInputTransparency();
                break;
            case nameof(BodyContent):
                _bodySlot.Content = BodyContent;
                break;
            case nameof(FooterContent):
                _footerSlot.Content = FooterContent;
                _footerContainer.IsVisible = FooterContent is not null;
                break;
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                _titleLabel.IsVisible = !string.IsNullOrWhiteSpace(Title);
                break;
            case nameof(SheetWidth):
                _ = ApplyPanelWidth(updateClosedTranslation: !IsOpen && _animationCts is null);
                break;
        }
    }

    private static void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (
            bindable is not WkSideSheet sheet
            || sheet._syncingOpenState
            || newValue is not bool open
        )
        {
            return;
        }

        if (open)
        {
            sheet.OpenSheet();
        }
        else if (oldValue is true)
        {
            sheet.CloseSheet();
        }
    }

    private void OnSheetLoaded(object? sender, EventArgs e)
    {
        _ = ApplyPanelWidth(updateClosedTranslation: !IsOpen && _animationCts is null);
    }

    private void OnSheetUnloaded(object? sender, EventArgs e)
    {
        CleanupOnDetach();
    }

    private void OnSheetHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is not null)
        {
            return;
        }

        CleanupOnDetach();
    }

    private void CleanupOnDetach()
    {
        CancelAnimationsCore();
        bool wasOpen = IsOpen || _panel.IsVisible || _scrim.IsVisible;
        if (IsOpen)
        {
            using (new WkSyncScope(ref _syncingOpenState))
            {
                IsOpen = false;
            }
        }

        if (wasOpen)
        {
            _scrim.Opacity = 0.0;
            CompleteClose();
        }
    }

    private void OnSheetSizeOrHandlerChanged(object? sender, EventArgs e)
    {
        _ = ApplyPanelWidth(updateClosedTranslation: !IsOpen && _animationCts is null);
    }

    private void OnScrimTapped(object? sender, TappedEventArgs e)
    {
        if (DismissOnOverlayTap)
        {
            DismissFromUser();
        }
    }

    private void DismissFromUser()
    {
        if (IsOpen)
        {
            IsOpen = false;
        }
    }

    private void OpenSheet()
    {
        CancelAnimationsCore();
        UpdateInputTransparency();
        double width = ApplyPanelWidth(updateClosedTranslation: false);

        if (!_panel.IsVisible)
        {
            _scrim.Opacity = 0.0;
            _panel.TranslationX = ResolveClosedTranslationX(width);
        }

        _scrim.IsVisible = true;
        _panel.IsVisible = true;

        if (IsLoaded)
        {
            CancellationTokenSource cts = new();
            _animationCts = cts;
            _ = AnimateOpenAsync(cts);
        }
        else
        {
            _scrim.Opacity = 1.0;
            _panel.TranslationX = 0.0;
        }

        WkAccessibility.Announce(Title);
    }

    private void CloseSheet()
    {
        CancelAnimationsCore();
        UpdateInputTransparency();
        double width = ApplyPanelWidth(updateClosedTranslation: false);

        if (IsLoaded && _panel.IsVisible)
        {
            CancellationTokenSource cts = new();
            _animationCts = cts;
            _ = AnimateCloseAsync(width, cts);
        }
        else
        {
            _scrim.Opacity = 0.0;
            _panel.TranslationX = ResolveClosedTranslationX(width);
            CompleteClose();
        }
    }

    private async Task AnimateOpenAsync(CancellationTokenSource cts)
    {
        try
        {
            _ = await Task.WhenAll(
                _scrim.FadeToAsync(1.0, Motion.Medium1, Motion.EmphasizedDecelerate),
                _panel.TranslateToAsync(0.0, 0.0, Motion.Medium1, Motion.EmphasizedDecelerate)
            );
        }
        finally
        {
            ClearAnimationCts(cts);
        }
    }

    private async Task AnimateCloseAsync(double panelWidth, CancellationTokenSource cts)
    {
        CancellationToken token = cts.Token;
        double targetX = ResolveClosedTranslationX(panelWidth);
        try
        {
            bool[] results = await Task.WhenAll(
                _scrim.FadeToAsync(0.0, Motion.Short4, Motion.EmphasizedAccelerate),
                _panel.TranslateToAsync(targetX, 0.0, Motion.Short4, Motion.EmphasizedAccelerate)
            );
            if (token.IsCancellationRequested || IsOpen)
            {
                return;
            }

            if (results[0] || results[1])
            {
                _scrim.Opacity = 0.0;
                _panel.TranslationX = targetX;
            }

            CompleteClose();
        }
        finally
        {
            ClearAnimationCts(cts);
        }
    }

    private double ResolveClosedTranslationX(double panelWidth)
    {
        return
            (
                ((IVisualElementController)this).EffectiveFlowDirection
                & EffectiveFlowDirection.RightToLeft
            ) != 0
            ? -panelWidth
            : panelWidth;
    }

    private void CompleteClose()
    {
        _scrim.IsVisible = false;
        _panel.IsVisible = false;
        UpdateInputTransparency();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private double ApplyPanelWidth(bool updateClosedTranslation)
    {
        double viewportWidth = WkPopupFactory.GetViewportSize(this).Width;
        double effectiveWidth = Width > 0.0 ? Math.Min(Width, viewportWidth) : viewportWidth;
        double safeSheetWidth =
            double.IsFinite(SheetWidth) && SheetWidth > 0.0 ? SheetWidth : DefaultSheetWidth;
        double maxAvailable = Math.Max(1.0, effectiveWidth - Spacings.Space600);
        double clampedWidth = Math.Clamp(
            safeSheetWidth,
            Math.Min(MinSheetWidth, maxAvailable),
            maxAvailable
        );

        _panel.WidthRequest = clampedWidth;
        if (updateClosedTranslation && !IsOpen)
        {
            _panel.TranslationX = ResolveClosedTranslationX(clampedWidth);
        }

        return clampedWidth;
    }

    private void CancelAnimationsCore()
    {
        if (_animationCts is { } existing)
        {
            _animationCts = null;
            existing.Cancel();
            existing.Dispose();
        }

        _panel.CancelAnimations();
        _scrim.CancelAnimations();
    }

    private void ClearAnimationCts(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_animationCts, cts))
        {
            _animationCts = null;
            cts.Dispose();
        }
    }

    private void UpdateInputTransparency()
    {
        InputTransparent = HostContent is null && !IsOpen;
    }
}
