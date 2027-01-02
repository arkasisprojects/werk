using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Compact semantic status dot with an optional text label and gentle pulsing halo animation for live presence or connection states.
/// Use <see cref="WkBadge"/> for unread counters and <see cref="WkChip"/> for interactive status filters.
/// </summary>
public sealed partial class WkStatusIndicator : ContentView
{
    private const string PulseAnimationName = "WkStatusIndicatorPulse";
    private const double SmallDot = 8.0;
    private const double MediumDot = 10.0;
    private const double LargeDot = 14.0;
    private const double PulsePeakScale = 2.2;
    private const double PulseStartOpacity = 0.6;

    private readonly Border _halo;
    private readonly Border _dot;
    private readonly Grid _dotHost;
    private readonly WkLabel _label;
    private bool _pulseRunning;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkStatusIndicator"/> class.
    /// </summary>
    public WkStatusIndicator()
    {
        _halo = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Opacity = 0.0,
            InputTransparent = true,
        }.Center();

        _dot = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            InputTransparent = true,
        }.Center();

        _dotHost = new Grid { Children = { _halo, _dot } }.CenterVertical();
        _label = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            IsVisible = false,
        }.CenterVertical();

        Content = new HorizontalStackLayout
        {
            Spacing = Spacings.Space100,
            VerticalOptions = LayoutOptions.Center,
            Children = { _dotHost, _label },
        };

        WkAccessibility.SetDecorative(_halo);
        WkAccessibility.SetDecorative(_dot);
        Loaded += (_, _) => UpdatePulseState();
        Unloaded += (_, _) => StopPulse();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                StopPulse();
            }
        };

        ApplyAppearance();
    }

    /// <summary>
    /// Gets or sets the semantic tone applied to the status dot and pulsing halo.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Success"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Success;

    /// <summary>
    /// Gets or sets the size preset controlling the dot diameter and adjacent label typography.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the optional text label displayed beside the status dot.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the halo continuously pulses outward around the dot.
    /// </summary>
    /// <remarks>
    /// The animation runs only when enabled, visible, and loaded.
    /// </remarks>
    [BindableProperty]
    public partial bool IsPulsing { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Tone):
            case nameof(Size):
            case nameof(Label):
            case nameof(IsEnabled):
                ApplyAppearance();
                break;
            case nameof(IsPulsing):
            case nameof(IsVisible):
                UpdatePulseState();
                break;
        }
    }

    private void ApplyAppearance()
    {
        double dotSize = Size switch
        {
            WkSize.Small => SmallDot,
            WkSize.Large => LargeDot,
            _ => MediumDot,
        };
        double hostSize = dotSize * PulsePeakScale;

        _dotHost.WidthRequest = hostSize;
        _dotHost.HeightRequest = hostSize;
        _dot.WidthRequest = dotSize;
        _dot.HeightRequest = dotSize;
        _halo.WidthRequest = dotSize;
        _halo.HeightRequest = dotSize;

        (string fgKey, _, _) = WkToneResources.Resolve(Tone);
        string colorKey = IsEnabled ? fgKey : ColorKeys.OnSurfaceDisabled;
        WkToneResources.SetDynamicBackground(_dot, colorKey);
        WkToneResources.SetDynamicBackground(_halo, colorKey);

        _label.Text = Label ?? string.Empty;
        _label.IsVisible = !string.IsNullOrWhiteSpace(Label);
        _label.IsEnabled = IsEnabled;
        _label.Variant =
            Size == WkSize.Large ? WkLabelVariant.LabelMedium : WkLabelVariant.BodySmall;

        UpdatePulseState();
    }

    private void UpdatePulseState()
    {
        bool shouldPulse = IsPulsing && IsEnabled && IsVisible && IsLoaded;
        if (shouldPulse && !_pulseRunning)
        {
            _pulseRunning = true;
            Animation pulse = new()
            {
                { 0.0, 1.0, new Animation(v => _halo.Scale = v, 1.0, PulsePeakScale) },
                { 0.0, 1.0, new Animation(v => _halo.Opacity = v, PulseStartOpacity, 0.0) },
            };
            pulse.Commit(
                _halo,
                PulseAnimationName,
                length: Motion.ExtraLong4,
                easing: Motion.StandardDecelerate,
                repeat: () => _pulseRunning
            );
        }
        else if (!shouldPulse && _pulseRunning)
        {
            StopPulse();
        }
    }

    private void StopPulse()
    {
        _pulseRunning = false;
        _halo.AbortAnimation(PulseAnimationName);
        _halo.Scale = 1.0;
        _halo.Opacity = 0.0;
    }
}
