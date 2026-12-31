using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Blocking loading scrim overlaid on top of existing content while preserving its layout and input state.
/// Use <see cref="WkStateView{TData}"/> when switching between distinct loading, error, and data views.
/// </summary>
[ContentProperty(nameof(BodyContent))]
public sealed partial class WkBusyOverlay : ContentView
{
    private readonly ContentView _bodyHost = new() { CascadeInputTransparent = true };
    private readonly Grid _overlayLayer;
    private readonly RoundRectangle _scrimShape = new();
    private readonly WkProgressIndicator _indicator;
    private readonly WkLabel _messageLabel;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBusyOverlay"/> class.
    /// </summary>
    public WkBusyOverlay()
    {
        Border scrim = new()
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = _scrimShape,
        };
        scrim.SetDynamicResource(BackgroundColorProperty, ColorKeys.ScrimOverlay);
        scrim.GestureRecognizers.Add(new TapGestureRecognizer());

        _indicator = new WkProgressIndicator
        {
            Variant = WkProgressIndicatorVariant.Circular,
            Size = IndicatorSize,
            Tone = Tone,
            IsIndeterminate = IsIndeterminate,
            Progress = Progress,
            IsVisible = false,
        }.Center();

        _messageLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            IsVisible = false,
        };

        WkCard dialogCard = new()
        {
            Variant = WkCardVariant.Elevated,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Padding = new Thickness(Spacings.Space300, Spacings.Space200),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space150,
                HorizontalOptions = LayoutOptions.Center,
                Children = { _indicator, _messageLabel },
            },
        };

        _overlayLayer = new Grid { IsVisible = false, Children = { scrim, dialogCard } };

        Content = new Grid { Children = { _bodyHost, _overlayLayer } };
        UpdateBusyVisuals();
    }

    /// <summary>
    /// Gets or sets the underlying content rendered beneath the busy scrim.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the blocking loading scrim and indicator are displayed.
    /// </summary>
    /// <remarks>
    /// When set to <see langword="true"/> while loaded, announces <see cref="Message"/> (or the localized loading string) for accessibility and makes <see cref="BodyContent"/> input-transparent.
    /// </remarks>
    [BindableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Gets or sets the optional status message displayed below the progress indicator.
    /// </summary>
    [BindableProperty]
    public partial string? Message { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the overlay progress indicator animates indeterminately.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsIndeterminate { get; set; } = true;

    /// <summary>
    /// Gets or sets the determinate progress percentage forwarded to the overlay <see cref="WkProgressIndicator"/> when <see cref="IsIndeterminate"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial double Progress { get; set; }

    /// <summary>
    /// Gets or sets the semantic color tone forwarded to the overlay <see cref="WkProgressIndicator"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets the size preset forwarded to the overlay <see cref="WkProgressIndicator"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSize IndicatorSize { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the corner radius applied to the blocking scrim border.
    /// </summary>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _bodyHost.Content = BodyContent;
                break;
            case nameof(IsBusy):
                UpdateBusyVisuals();
                if (IsBusy && IsLoaded)
                {
                    WkAccessibility.Announce(
                        string.IsNullOrWhiteSpace(Message) ? WkUIStrings.Current.Loading : Message
                    );
                }

                break;
            case nameof(Message):
                _messageLabel.Text = Message ?? string.Empty;
                _messageLabel.IsVisible = !string.IsNullOrWhiteSpace(Message);
                break;
            case nameof(IsIndeterminate):
                _indicator.IsIndeterminate = IsIndeterminate;
                break;
            case nameof(Progress):
                _indicator.Progress = Progress;
                break;
            case nameof(Tone):
                _indicator.Tone = Tone;
                break;
            case nameof(IndicatorSize):
                _indicator.Size = IndicatorSize;
                break;
            case nameof(CornerRadius):
                _scrimShape.CornerRadius = CornerRadius;
                break;
        }
    }

    private void UpdateBusyVisuals()
    {
        _overlayLayer.IsVisible = IsBusy;
        _indicator.IsVisible = IsBusy;
        _bodyHost.InputTransparent = IsBusy;
    }
}
