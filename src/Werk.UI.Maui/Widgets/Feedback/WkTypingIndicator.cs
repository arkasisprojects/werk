using System;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Animated three-dot wave indicator for live chat typing status or streaming responses, optionally wrapped in a chat-bubble container.
/// Pair with <see cref="Layout.WkChatMessageList"/>.
/// </summary>
public sealed partial class WkTypingIndicator : ContentView
{
    private const string WaveAnimationName = "WkTypingIndicatorWave";
    private const double DotSize = 7.0;
    private const double BounceHeight = -4.0;
    private const double MinDotOpacity = 0.35;
    private const uint CycleDurationMs = 1200;

    private readonly Border[] _dots = new Border[3];
    private readonly Border _bubble;
    private readonly WkLabel _label;
    private bool _running;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTypingIndicator"/> class.
    /// </summary>
    public WkTypingIndicator()
    {
        HorizontalStackLayout dotsRow = new()
        {
            Spacing = Spacings.Space50,
            VerticalOptions = LayoutOptions.Center,
            HeightRequest = DotSize + Math.Abs(BounceHeight) + 2.0,
        };
        for (int i = 0; i < 3; i++)
        {
            Border dot = new()
            {
                WidthRequest = DotSize,
                HeightRequest = DotSize,
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
                Opacity = MinDotOpacity,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0.0, 0.0, 0.0, 1.0),
            };
            _dots[i] = dot;
            dotsRow.Children.Add(dot);
        }

        _bubble = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(
                    CornerRadii.Large,
                    CornerRadii.Large,
                    CornerRadii.Large,
                    CornerRadii.ExtraSmall
                ),
            },
            Padding = new Thickness(Spacings.Space150, Spacings.Space75),
            Content = dotsRow,
        };

        _label = new WkLabel
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Muted,
            IsVisible = false,
            VerticalOptions = LayoutOptions.Center,
        };

        Content = new HorizontalStackLayout
        {
            Spacing = Spacings.Space100,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Start,
            Children = { _bubble, _label },
        };

        Loaded += (_, _) => UpdateAnimationState();
        Unloaded += (_, _) => StopAnimation();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                StopAnimation();
            }
        };

        ApplyAppearance();
    }

    /// <summary>
    /// Gets or sets a value indicating whether the three-dot wave animation is active.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. The animation runs only when enabled, visible, and loaded.
    /// </remarks>
    [BindableProperty]
    public partial bool IsActive { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional status text displayed beside the indicator.
    /// </summary>
    /// <remarks>
    /// Also used as the accessibility description; when null or whitespace, falls back to the localized default typing label.
    /// </remarks>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the animated dots.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Muted"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Muted;

    /// <summary>
    /// Gets or sets a value indicating whether the dots are framed inside a rounded chat-bubble container.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowBubble { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Tone):
            case nameof(ShowBubble):
            case nameof(Label):
            case nameof(IsEnabled):
                ApplyAppearance();
                break;
            case nameof(IsActive):
            case nameof(IsVisible):
                UpdateAnimationState();
                break;
        }
    }

    private static void ApplyDotPhase(Border dot, double progress, double phaseOffset)
    {
        double local = (progress - phaseOffset + 1.0) % 1.0;
        double wave = local < 0.5 ? Math.Sin(local * 2.0 * Math.PI) : 0.0;
        dot.TranslationY = BounceHeight * wave;
        dot.Opacity = MinDotOpacity + ((1.0 - MinDotOpacity) * wave);
    }

    private void ApplyAppearance()
    {
        (string fgKey, _, _) = WkToneResources.Resolve(Tone);
        string dotKey = IsEnabled ? fgKey : ColorKeys.OnSurfaceDisabled;
        for (int i = 0; i < 3; i++)
        {
            WkToneResources.SetDynamicBackground(_dots[i], dotKey);
        }

        if (ShowBubble)
        {
            WkToneResources.SetDynamicBackground(_bubble, ColorKeys.SurfaceContainerLow);
            _bubble.Padding = new Thickness(Spacings.Space150, Spacings.Space75);
        }
        else
        {
            WkToneResources.SetDynamicBackground(_bubble, null);
            _bubble.Padding = Thickness.Zero;
        }

        _label.Text = Label ?? string.Empty;
        _label.IsVisible = !string.IsNullOrWhiteSpace(Label);
        _label.IsEnabled = IsEnabled;
        WkAccessibility.SetSemantics(
            this,
            !string.IsNullOrWhiteSpace(Label) ? Label : WkUIStrings.Current.TypingDefault
        );

        UpdateAnimationState();
    }

    private void UpdateAnimationState()
    {
        bool shouldRun = IsActive && IsEnabled && IsVisible && IsLoaded;
        if (shouldRun && !_running)
        {
            _running = true;
            Animation wave = new(progress =>
            {
                ApplyDotPhase(_dots[0], progress, 0.0);
                ApplyDotPhase(_dots[1], progress, 0.2);
                ApplyDotPhase(_dots[2], progress, 0.4);
            });
            wave.Commit(
                this,
                WaveAnimationName,
                length: CycleDurationMs,
                easing: Easing.Linear,
                repeat: () => _running
            );
        }
        else if (!shouldRun && _running)
        {
            StopAnimation();
        }
    }

    private void StopAnimation()
    {
        _running = false;
        this.AbortAnimation(WaveAnimationName);
        for (int i = 0; i < 3; i++)
        {
            _dots[i].TranslationY = 0.0;
            _dots[i].Opacity = MinDotOpacity;
        }
    }
}
