using System;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Modal lightbox image viewer with zoom controls, pinch-to-zoom, double-tap toggle, clamped panning, optional title, and caption.
/// Commonly launched when tapping photo attachments in <see cref="Inputs.WkFilePicker"/>.
/// </summary>
public sealed partial class WkImageViewer : ContentView
{
    private const double PreferredWidth = 720.0;
    private const double PreferredViewportHeight = 460.0;
    private const double DefaultMaxZoom = 4.0;
    private const double MinZoom = 1.0;
    private const double ZoomStep = 0.5;
    private const double DoubleTapZoom = 2.0;
    private const double ZoomEpsilon = 0.01;

    private readonly WkPopupHost _popupHost;
    private Image? _activeImage;
    private Grid? _activeViewport;
    private WkLabel? _activeZoomLabel;
    private WkLabel? _activeTitleLabel;
    private WkLabel? _activeCaptionLabel;
    private WkIconButton? _activeZoomOutButton;
    private WkIconButton? _activeZoomInButton;
    private WkIconButton? _activeResetButton;
    private WkIconButton? _activePrevButton;
    private WkIconButton? _activeNextButton;
    private double _startScale = 1.0;
    private double _panStartX;
    private double _panStartY;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkImageViewer"/> class.
    /// </summary>
    public WkImageViewer()
    {
        SfPopup popup = WkPopupFactory.CreateModalPopup(
            preferredWidth: PreferredWidth,
            cornerRadius: CornerRadii.Large,
            autoSizeHeight: true,
            dismissOnOutsideTap: true
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: _ => HandlePopupClosed(),
            onDetaching: ResetActiveRefs
        );

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when the image viewer popup closes.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Occurs when the user clicks the previous-image toolbar button.
    /// </summary>
    public event EventHandler? PreviousRequested;

    /// <summary>
    /// Occurs when the user clicks the next-image toolbar button.
    /// </summary>
    public event EventHandler? NextRequested;

    /// <summary>
    /// Gets or sets the image displayed inside the viewer viewport.
    /// </summary>
    /// <remarks>
    /// Changing this property resets <see cref="ZoomScale"/> back to <c>1.0</c>.
    /// </remarks>
    [BindableProperty]
    public partial ImageSource? ImageSource { get; set; }

    /// <summary>
    /// Gets or sets the optional title displayed in the viewer header bar.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the optional caption displayed beneath the image viewport.
    /// </summary>
    [BindableProperty]
    public partial string? Caption { get; set; }

    /// <summary>
    /// Gets or sets the maximum allowed zoom factor. Defaults to <c>4.0</c>.
    /// </summary>
    /// <remarks>
    /// Non-finite values or values less than <c>1.0</c> fall back to <c>4.0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double MaxZoom { get; set; } = DefaultMaxZoom;

    /// <summary>
    /// Gets or sets a value indicating whether previous and next navigation buttons are shown in the header toolbar.
    /// </summary>
    [BindableProperty]
    public partial bool ShowNavigation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the previous-image navigation button is enabled.
    /// </summary>
    [BindableProperty]
    public partial bool CanGoPrevious { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the next-image navigation button is enabled.
    /// </summary>
    [BindableProperty]
    public partial bool CanGoNext { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the image viewer modal is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so outside-tap dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Gets the current zoom scale factor, starting at <c>1.0</c>.
    /// </summary>
    public double ZoomScale { get; private set; } = 1.0;

    /// <summary>
    /// Sets the image source and opens the viewer modal, optionally updating <see cref="Title"/> and <see cref="Caption"/>.
    /// </summary>
    /// <param name="source">The image source to display.</param>
    /// <param name="title">Optional title to assign; when <see langword="null"/>, the current <see cref="Title"/> is preserved.</param>
    /// <param name="caption">Optional caption to assign; when <see langword="null"/>, the current <see cref="Caption"/> is preserved.</param>
    public void Open(ImageSource source, string? title = null, string? caption = null)
    {
        ImageSource = source;
        if (title is not null)
        {
            Title = title;
        }

        if (caption is not null)
        {
            Caption = caption;
        }

        IsOpen = true;
    }

    /// <summary>
    /// Closes the image viewer modal if it is open.
    /// </summary>
    public void Close()
    {
        _popupHost.Close();
    }

    /// <summary>
    /// Increases <see cref="ZoomScale"/> by <c>0.5</c>, clamped to the effective <see cref="MaxZoom"/>.
    /// </summary>
    public void ZoomIn()
    {
        ApplyScale(ZoomScale + ZoomStep);
    }

    /// <summary>
    /// Decreases <see cref="ZoomScale"/> by <c>0.5</c>, clamped to a minimum of <c>1.0</c>.
    /// </summary>
    public void ZoomOut()
    {
        ApplyScale(ZoomScale - ZoomStep);
    }

    /// <summary>
    /// Resets <see cref="ZoomScale"/> to <c>1.0</c> and clears any pan translation.
    /// </summary>
    public void ResetZoom()
    {
        ApplyScale(MinZoom);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(ImageSource):
                _activeImage?.Source = ImageSource;
                ResetZoom();
                break;
            case nameof(Title):
                _activeTitleLabel?.Text = Title ?? string.Empty;
                break;
            case nameof(Caption):
                if (_activeCaptionLabel is not null)
                {
                    _activeCaptionLabel.Text = Caption ?? string.Empty;
                    _activeCaptionLabel.IsVisible = !string.IsNullOrWhiteSpace(Caption);
                }

                break;
            case nameof(MaxZoom):
                ApplyScale(ZoomScale);
                break;
            case nameof(ShowNavigation):
                _activePrevButton?.IsVisible = ShowNavigation;
                _activeNextButton?.IsVisible = ShowNavigation;
                break;
            case nameof(CanGoPrevious):
                _activePrevButton?.IsEnabled = CanGoPrevious;
                break;
            case nameof(CanGoNext):
                _activeNextButton?.IsEnabled = CanGoNext;
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static WkIconButton CreateToolbarButton(
        string glyph,
        string description,
        Action onClicked
    )
    {
        WkIconButton button = new()
        {
            Glyph = glyph,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        SemanticProperties.SetDescription(button, description);
        button.Clicked += (_, _) => onClicked();
        return button;
    }

    private void PresentPopup(SfPopup popup)
    {
        double width = WkPopupFactory.ResolveResponsiveWidth(PreferredWidth);
        double viewportHeight = WkPopupFactory.ResolveResponsiveHeight(
            PreferredViewportHeight,
            verticalMargin: WkPopupFactory.VerticalOverlayMargin
        );
        popup.WidthRequest = width;

        WkLabel titleLabel = new()
        {
            Text = Title ?? string.Empty,
            Variant = WkLabelVariant.TitleMedium,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
        };
        WkLabel zoomLabel = new()
        {
            Text = "100%",
            Variant = WkLabelVariant.LabelMedium,
            Tone = WkTone.Muted,
            MinimumWidthRequest = 38.0,
            HorizontalTextAlignment = TextAlignment.Center,
        };

        WkIconButton prevBtn = CreateToolbarButton(
            MaterialGlyphs.ChevronLeft,
            WkUIStrings.Current.PreviousImage,
            () => PreviousRequested?.Invoke(this, EventArgs.Empty)
        );
        prevBtn.IsVisible = ShowNavigation;
        prevBtn.IsEnabled = CanGoPrevious;

        WkIconButton nextBtn = CreateToolbarButton(
            MaterialGlyphs.ChevronRight,
            WkUIStrings.Current.NextImage,
            () => NextRequested?.Invoke(this, EventArgs.Empty)
        );
        nextBtn.IsVisible = ShowNavigation;
        nextBtn.IsEnabled = CanGoNext;

        WkIconButton zoomOutBtn = CreateToolbarButton(
            MaterialGlyphs.ZoomOut,
            WkUIStrings.Current.ZoomOut,
            ZoomOut
        );
        WkIconButton zoomInBtn = CreateToolbarButton(
            MaterialGlyphs.ZoomIn,
            WkUIStrings.Current.ZoomIn,
            ZoomIn
        );
        WkIconButton resetBtn = CreateToolbarButton(
            MaterialGlyphs.FitScreen,
            WkUIStrings.Current.ResetZoom,
            ResetZoom
        );
        WkIconButton closeBtn = CreateToolbarButton(
            MaterialGlyphs.Close,
            WkUIStrings.Current.Close,
            Close
        );

        Grid header = new()
        {
            ColumnSpacing = Spacings.Space50,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children =
            {
                titleLabel.CenterVertical().Column(0),
                prevBtn.CenterVertical().Column(1),
                nextBtn.CenterVertical().Column(2),
                zoomOutBtn.CenterVertical().Column(3),
                zoomLabel.CenterVertical().Column(4),
                zoomInBtn.CenterVertical().Column(5),
                resetBtn.CenterVertical().Column(6),
                closeBtn.CenterVertical().Column(7),
            },
        };

        Image image = new()
        {
            Source = ImageSource,
            Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
        };
        Grid viewport = new()
        {
            HeightRequest = viewportHeight,
            IsClippedToBounds = true,
            Children = { image },
        };
        viewport.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceDim);

        PinchGestureRecognizer pinch = new();
        pinch.PinchUpdated += OnPinchUpdated;
        viewport.GestureRecognizers.Add(pinch);

        PanGestureRecognizer pan = new();
        pan.PanUpdated += OnPanUpdated;
        viewport.GestureRecognizers.Add(pan);

        TapGestureRecognizer doubleTap = new() { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += (_, _) =>
            ApplyScale(ZoomScale > MinZoom + 0.05 ? MinZoom : DoubleTapZoom);
        viewport.GestureRecognizers.Add(doubleTap);

        WkLabel captionLabel = new()
        {
            Text = Caption ?? string.Empty,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            IsVisible = !string.IsNullOrWhiteSpace(Caption),
        };

        VerticalStackLayout container = new()
        {
            Spacing = Spacings.Space150,
            Padding = new Thickness(Spacings.Space200),
            Children = { header, viewport, captionLabel },
        };
        container.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);

        _activeImage = image;
        _activeViewport = viewport;
        _activeZoomLabel = zoomLabel;
        _activeTitleLabel = titleLabel;
        _activeCaptionLabel = captionLabel;
        _activeZoomOutButton = zoomOutBtn;
        _activeZoomInButton = zoomInBtn;
        _activeResetButton = resetBtn;
        _activePrevButton = prevBtn;
        _activeNextButton = nextBtn;
        ResetZoom();

        popup.ContentTemplate = new DataTemplate(() => container);
        popup.Show();
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        switch (e.Status)
        {
            case GestureStatus.Started:
                _startScale = ZoomScale;
                break;
            case GestureStatus.Running:
                ApplyScale(_startScale * e.Scale);
                break;
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (_activeImage is null || ZoomScale <= MinZoom + ZoomEpsilon)
        {
            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStartX = _activeImage.TranslationX;
                _panStartY = _activeImage.TranslationY;
                break;
            case GestureStatus.Running:
                (double maxX, double maxY) = ResolvePanBounds();
                _activeImage.TranslationX = Math.Clamp(_panStartX + e.TotalX, -maxX, maxX);
                _activeImage.TranslationY = Math.Clamp(_panStartY + e.TotalY, -maxY, maxY);
                break;
        }
    }

    private (double MaxX, double MaxY) ResolvePanBounds()
    {
        if (
            _activeViewport is null
            || _activeViewport.Width <= 0.0
            || _activeViewport.Height <= 0.0
        )
        {
            return (0.0, 0.0);
        }

        double maxX = _activeViewport.Width * (ZoomScale - 1.0) * 0.5;
        double maxY = _activeViewport.Height * (ZoomScale - 1.0) * 0.5;
        return (Math.Max(0.0, maxX), Math.Max(0.0, maxY));
    }

    private void ApplyScale(double requestedScale)
    {
        double safeMax = double.IsFinite(MaxZoom) && MaxZoom >= MinZoom ? MaxZoom : DefaultMaxZoom;
        double next = double.IsFinite(requestedScale)
            ? Math.Clamp(requestedScale, MinZoom, safeMax)
            : MinZoom;

        bool changed = Math.Abs(next - ZoomScale) > 0.001;
        ZoomScale = next;

        if (_activeImage is not null)
        {
            _activeImage.Scale = ZoomScale;
            if (ZoomScale <= MinZoom + ZoomEpsilon)
            {
                _activeImage.TranslationX = 0.0;
                _activeImage.TranslationY = 0.0;
            }
            else
            {
                (double maxX, double maxY) = ResolvePanBounds();
                _activeImage.TranslationX = Math.Clamp(_activeImage.TranslationX, -maxX, maxX);
                _activeImage.TranslationY = Math.Clamp(_activeImage.TranslationY, -maxY, maxY);
            }
        }

        _activeZoomLabel?.Text =
            $"{Math.Round(ZoomScale * 100.0).ToString("0", CultureInfo.CurrentCulture)}%";

        bool canZoomOut = ZoomScale > MinZoom + ZoomEpsilon;
        bool canZoomIn = ZoomScale < safeMax - ZoomEpsilon;
        _activeZoomOutButton?.IsEnabled = canZoomOut;
        _activeResetButton?.IsEnabled = canZoomOut;
        _activeZoomInButton?.IsEnabled = canZoomIn;

        if (changed)
        {
            OnPropertyChanged(nameof(ZoomScale));
        }
    }

    private void HandlePopupClosed()
    {
        ResetActiveRefs();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void ResetActiveRefs()
    {
        _activeImage = null;
        _activeViewport = null;
        _activeZoomLabel = null;
        _activeTitleLabel = null;
        _activeCaptionLabel = null;
        _activeZoomOutButton = null;
        _activeZoomInButton = null;
        _activeResetButton = null;
        _activePrevButton = null;
        _activeNextButton = null;
        ZoomScale = MinZoom;
    }
}
