using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Single selectable radio row with a label, optional subtitle, and leading icon.
/// Normally managed inside <see cref="WkRadioGroup"/> to enforce mutually exclusive selection.
/// </summary>
public sealed partial class WkRadioButton : ContentView
{
    private const double InnerDotSize = 8.0;

    private readonly SfEffectsView _effectsView;
    private readonly Grid _rowGrid;
    private readonly Border _outerCircle;
    private readonly Border _innerDot;
    private readonly WkIcon _leadingIcon;
    private readonly WkLabel _label;
    private readonly WkLabel _subtitleLabel;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of <see cref="WkRadioButton"/> with default row padding.
    /// </summary>
    public WkRadioButton()
    {
        Content = WkToneResources
            .CreateEffectsView(
                new Grid
                {
                    ColumnSpacing = Spacings.Space125,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Auto,
                        GridLength.Auto,
                        GridLength.Star
                    ),
                    Children =
                    {
                        new Grid
                        {
                            Children =
                            {
                                new Border
                                {
                                    InputTransparent = true,
                                    StrokeThickness = ControlSizes.StrokeMedium,
                                    StrokeShape = new RoundRectangle
                                    {
                                        CornerRadius = new CornerRadius(CornerRadii.Full),
                                    },
                                }
                                    .Fill()
                                    .Padding(0)
                                    .Assign(out _outerCircle),
                                new Border
                                {
                                    StrokeThickness = ControlSizes.StrokeNone,
                                    Stroke = Brush.Transparent,
                                    StrokeShape = new RoundRectangle
                                    {
                                        CornerRadius = new CornerRadius(CornerRadii.Full),
                                    },
                                }
                                    .Size(InnerDotSize)
                                    .Center()
                                    .IsVisible(false)
                                    .Assign(out _innerDot),
                            },
                        }
                            .Size(ControlSizes.SelectionControlSize)
                            .Center()
                            .Column(0),
                        new WkIcon { Size = WkSize.Small, Tone = WkTone.Muted }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _leadingIcon)
                            .Column(1),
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
                            .Column(2),
                    },
                }
                    .MinHeight(ControlSizes.TouchTargetMin)
                    .Assign(out _rowGrid)
            )
            .Assign(out _effectsView);

        ContentPadding = new Thickness(Spacings.Space50, Spacings.Space100);

        _pointer = new(_effectsView, ApplyState);
        _effectsView.TouchUp += OnRadioTouchUp;
        _commandSubscription = new(this, UpdateEnabledState);
        WkAccessibility.SetDecorative(_outerCircle);
        WkAccessibility.SetDecorative(_innerDot);
        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetDecorative(_label);
        WkAccessibility.SetDecorative(_subtitleLabel);
        UpdateEnabledState();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the enabled row is tapped.
    /// </summary>
    /// <remarks>
    /// Raised even if <see cref="IsSelected"/> is already <see langword="true"/>.
    /// </remarks>
    public event EventHandler? Selected;

    /// <summary>
    /// Gets or sets a value indicating whether the radio indicator is selected.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Programmatic updates change visual state without raising <see cref="Selected"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets the primary text displayed beside the radio indicator.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets optional secondary text displayed beneath <see cref="Label"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets an optional icon glyph displayed between the radio indicator and the text column.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets the padding applied around the radio row content.
    /// </summary>
    /// <remarks>
    /// Initialized in the constructor to <c>new Thickness(Spacings.Space50, Spacings.Space100)</c>.
    /// </remarks>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the row is tapped.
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
            case nameof(IsSelected):
                ApplyState();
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
            case nameof(LeadingGlyph):
                _leadingIcon.Glyph = LeadingGlyph ?? string.Empty;
                _leadingIcon.IsVisible = !string.IsNullOrEmpty(LeadingGlyph);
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

    private void OnRadioTouchUp(object? sender, EventArgs e)
    {
        if (!IsEffectivelyEnabled())
        {
            UpdateEnabledState();
            return;
        }

        if (!IsSelected)
        {
            IsSelected = true;
        }

        Selected?.Invoke(this, EventArgs.Empty);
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
        _leadingIcon.IsEnabled = effectiveEnabled;
        _label.IsEnabled = effectiveEnabled;
        _subtitleLabel.IsEnabled = effectiveEnabled;
        ApplyState();
    }

    private void ApplyState()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        _innerDot.IsVisible = IsSelected;

        if (!effectiveEnabled)
        {
            WkToneResources.SetDynamicBackground(_effectsView, null);
            if (IsSelected)
            {
                WkToneResources.SetDynamicBackground(
                    _outerCircle,
                    ColorKeys.OnSurfaceDisabledContainer
                );
                WkToneResources.SetDynamicStroke(
                    _outerCircle,
                    ColorKeys.OnSurfaceDisabledContainer,
                    ControlSizes.StrokeMedium
                );
                WkToneResources.SetDynamicBackground(_innerDot, ColorKeys.OnSurfaceDisabled);
            }
            else
            {
                WkToneResources.SetDynamicBackground(
                    _outerCircle,
                    ColorKeys.OnSurfaceDisabledSubtle
                );
                WkToneResources.SetDynamicStroke(
                    _outerCircle,
                    ColorKeys.OutlineDisabled,
                    ControlSizes.StrokeMedium
                );
            }

            _leadingIcon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            return;
        }

        if (IsSelected)
        {
            string activeKey = _pointer.IsHovered ? ColorKeys.PrimaryHover : ColorKeys.Primary;
            WkToneResources.SetDynamicBackground(_outerCircle, activeKey);
            WkToneResources.SetDynamicStroke(_outerCircle, activeKey, ControlSizes.StrokeMedium);
            WkToneResources.SetDynamicBackground(_innerDot, ColorKeys.OnPrimary);
            _leadingIcon.CustomColorKey = ColorKeys.Primary;
        }
        else
        {
            WkToneResources.SetDynamicBackground(_outerCircle, ColorKeys.SurfaceContainerLowest);
            WkToneResources.SetDynamicStroke(
                _outerCircle,
                _pointer.IsHovered ? ColorKeys.Primary : ColorKeys.Outline,
                ControlSizes.StrokeMedium
            );
            WkToneResources.SetDynamicBackground(_innerDot, null);
            _leadingIcon.CustomColorKey = ColorKeys.OnSurfaceVariant;
        }

        WkToneResources.SetDynamicBackground(
            _effectsView,
            _pointer.IsHovered ? ColorKeys.OnSurfaceStateLayerHover : null
        );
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
