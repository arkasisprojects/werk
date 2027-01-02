using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Labeled on/off switch row with an optional subtitle for immediate preference or feature toggles.
/// Use <see cref="WkCheckBox"/> for form selections confirmed on submit.
/// </summary>
public sealed partial class WkToggle : ContentView
{
    private const double TrackWidth = 44.0;
    private const double TrackHeight = 24.0;
    private const double ThumbSize = 18.0;
    private const double TrackPadding = 3.0;
    private const double ThumbTravel = 20.0;

    private readonly SfEffectsView _effectsView;
    private readonly Grid _rowGrid;
    private readonly WkLabel _label;
    private readonly WkLabel _subtitleLabel;
    private readonly Border _track;
    private readonly Border _thumb;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of <see cref="WkToggle"/> with default row padding.
    /// </summary>
    public WkToggle()
    {
        Content = WkToneResources
            .CreateEffectsView(
                new Grid
                {
                    ColumnSpacing = Spacings.Space150,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new VerticalStackLayout
                        {
                            Spacing = Spacings.Space25,
                            Children =
                            {
                                new WkLabel { Variant = WkLabelVariant.BodyMedium }
                                    .CenterVertical()
                                    .IsVisible(false)
                                    .Assign(out _label),
                                new WkLabel
                                {
                                    Variant = WkLabelVariant.BodySmall,
                                    Tone = WkTone.Muted,
                                }
                                    .IsVisible(false)
                                    .Assign(out _subtitleLabel),
                            },
                        }
                            .CenterVertical()
                            .Column(0),
                        new Border
                        {
                            StrokeThickness = ControlSizes.StrokeNone,
                            Stroke = Brush.Transparent,
                            StrokeShape = new RoundRectangle
                            {
                                CornerRadius = new CornerRadius(CornerRadii.Full),
                            },
                            Content = new Border
                            {
                                StrokeThickness = ControlSizes.StrokeNone,
                                Stroke = Brush.Transparent,
                                StrokeShape = new RoundRectangle
                                {
                                    CornerRadius = new CornerRadius(CornerRadii.Full),
                                },
                            }
                                .Size(ThumbSize)
                                .Start()
                                .CenterVertical()
                                .Assign(out _thumb),
                        }
                            .Size(TrackWidth, TrackHeight)
                            .Padding(TrackPadding, 0.0)
                            .CenterVertical()
                            .Assign(out _track)
                            .Column(1),
                    },
                }
                    .MinHeight(ControlSizes.TouchTargetMin)
                    .Assign(out _rowGrid)
            )
            .Assign(out _effectsView);

        ContentPadding = new Thickness(Spacings.Space50, Spacings.Space100);

        _pointer = new(_effectsView, UpdateHoverVisuals);
        _effectsView.TouchUp += OnToggleTouchUp;
        _commandSubscription = new(this, UpdateEnabledState);
        WkAccessibility.SetDecorative(_track);
        WkAccessibility.SetDecorative(_thumb);
        WkAccessibility.SetDecorative(_label);
        WkAccessibility.SetDecorative(_subtitleLabel);
        UpdateEnabledState();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs whenever <see cref="IsToggled"/> changes.
    /// </summary>
    public event EventHandler<bool>? Toggled;

    /// <summary>
    /// Gets or sets a value indicating whether the switch is in the on position.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsToggled { get; set; }

    /// <summary>
    /// Gets or sets the primary text displayed beside the switch track.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets optional secondary text displayed beneath <see cref="Label"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the padding applied around the toggle row content.
    /// </summary>
    /// <remarks>
    /// Initialized in the constructor to <c>new Thickness(Spacings.Space50, Spacings.Space100)</c>.
    /// </remarks>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed after the user toggles the switch.
    /// </summary>
    /// <remarks>
    /// The command's <see cref="ICommand.CanExecute"/> result participates in the control's effective enabled state.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="Command"/> and <see cref="ICommand.CanExecute"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(IsToggled):
                ApplyState(animate: IsLoaded);
                Toggled?.Invoke(this, IsToggled);
                break;
            case nameof(Label):
                _label.Text = Label ?? string.Empty;
                _label.IsVisible = !string.IsNullOrWhiteSpace(Label);
                UpdateAccessibility();
                break;
            case nameof(Subtitle):
                _subtitleLabel.Text = Subtitle ?? string.Empty;
                _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
                UpdateAccessibility();
                break;
            case nameof(ContentPadding):
                _rowGrid.Padding = ContentPadding;
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateEnabledState();
                break;
            case nameof(CommandParameter):
            case nameof(IsEnabled):
                UpdateEnabledState();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void OnToggleTouchUp(object? sender, EventArgs e)
    {
        if (!IsEffectivelyEnabled())
        {
            UpdateEnabledState();
            return;
        }

        IsToggled = !IsToggled;
        Command.TryExecute(CommandParameter);
    }

    private bool IsEffectivelyEnabled()
    {
        return IsEnabled && _commandSubscription.CanExecute(CommandParameter);
    }

    private void UpdateEnabledState()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        if (!effectiveEnabled)
        {
            _pointer.Reset();
        }

        WkToneResources.SetInteractive(_effectsView, effectiveEnabled);
        _label.IsEnabled = effectiveEnabled;
        _subtitleLabel.IsEnabled = effectiveEnabled;
        ApplyState(animate: false);
    }

    private void UpdateHoverVisuals()
    {
        WkToneResources.SetDynamicBackground(
            _effectsView,
            _pointer.IsHovered && IsEffectivelyEnabled() ? ColorKeys.OnSurfaceStateLayerHover : null
        );
    }

    private void ApplyState(bool animate)
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        UpdateHoverVisuals();
        _track.StrokeThickness = ControlSizes.StrokeNone;
        if (!effectiveEnabled)
        {
            WkToneResources.SetDynamicBackground(_track, ColorKeys.OnSurfaceDisabledContainer);
            WkToneResources.SetDynamicBackground(_thumb, ColorKeys.OnSurfaceDisabled);
            WkElevation.SetLevel(_thumb, 0);
        }
        else if (IsToggled)
        {
            WkToneResources.SetDynamicBackground(_track, ColorKeys.Primary);
            WkToneResources.SetDynamicBackground(_thumb, ColorKeys.OnPrimary);
            WkElevation.SetLevel(_thumb, 1);
        }
        else
        {
            WkToneResources.SetDynamicBackground(_track, ColorKeys.ControlTrackOff);
            WkToneResources.SetDynamicBackground(_thumb, ColorKeys.ControlThumb);
            WkElevation.SetLevel(_thumb, 1);
        }

        double travel =
            (
                ((IVisualElementController)this).EffectiveFlowDirection
                & EffectiveFlowDirection.RightToLeft
            ) != 0
                ? -ThumbTravel
                : ThumbTravel;
        double targetX = IsToggled ? travel : 0.0;
        if (animate)
        {
            _thumb.CancelAnimations();
            _ = _thumb.TranslateToAsync(targetX, 0.0, Motion.Short3, Motion.Standard);
        }
        else
        {
            _thumb.CancelAnimations();
            _thumb.TranslationX = targetX;
        }
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _effectsView,
            fallbackDescription: WkAccessibility.JoinParts(Label, Subtitle)
        );
    }
}
