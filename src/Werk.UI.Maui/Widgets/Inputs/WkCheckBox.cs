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
/// Labeled tri-state checkbox row supporting checked, unchecked, and <see cref="IsIndeterminate"/> states with an optional subtitle and ripple feedback.
/// Use <see cref="WkToggle"/> for immediate on/off settings and <see cref="WkRadioGroup"/> for mutually exclusive options.
/// </summary>
public sealed partial class WkCheckBox : ContentView
{
    private readonly SfEffectsView _effectsView;
    private readonly Grid _rowGrid;
    private readonly Border _box;
    private readonly WkIcon _checkIcon;
    private readonly WkLabel _label;
    private readonly WkLabel _subtitleLabel;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCheckBox"/> class.
    /// </summary>
    public WkCheckBox()
    {
        Content = WkToneResources
            .CreateEffectsView(
                new Grid
                {
                    ColumnSpacing = Spacings.Space150,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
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
                                        CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                                    },
                                }
                                    .Fill()
                                    .Padding(0)
                                    .Assign(out _box),
                                new WkIcon
                                {
                                    Glyph = MaterialGlyphs.Check,
                                    Size = WkSize.Small,
                                    Tone = WkTone.OnPrimary,
                                }
                                    .Center()
                                    .IsVisible(false)
                                    .Assign(out _checkIcon),
                            },
                        }
                            .Size(ControlSizes.SelectionControlSize)
                            .CenterVertical()
                            .Column(0),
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
                            .Column(1),
                    },
                }
                    .MinHeight(ControlSizes.TouchTargetMin)
                    .Assign(out _rowGrid)
            )
            .Assign(out _effectsView);

        ContentPadding = new Thickness(Spacings.Space50, Spacings.Space100);

        _pointer = new(_effectsView, ApplyState);
        _effectsView.TouchUp += OnCheckBoxTouchUp;
        _commandSubscription = new(this, UpdateEnabledState);
        WkAccessibility.SetDecorative(_box);
        WkAccessibility.SetDecorative(_checkIcon);
        WkAccessibility.SetDecorative(_label);
        WkAccessibility.SetDecorative(_subtitleLabel);
        UpdateEnabledState();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="IsChecked"/> changes, or when user interaction clears <see cref="IsIndeterminate"/>.
    /// </summary>
    public event EventHandler<bool>? CheckedChanged;

    /// <summary>
    /// Gets or sets a value indicating whether the checkbox is checked.
    /// </summary>
    /// <remarks>
    /// Setting this property clears <see cref="IsIndeterminate"/> if set and raises <see cref="CheckedChanged"/>. Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsChecked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the checkbox renders in its indeterminate state.
    /// </summary>
    /// <remarks>
    /// Tapping an indeterminate checkbox clears this flag and resolves to a checked state, raising <see cref="CheckedChanged"/> with <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsIndeterminate { get; set; }

    /// <summary>
    /// Gets or sets the primary label text displayed beside the checkbox.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets optional secondary description text displayed below <see cref="Label"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the padding applied around the checkbox row content.
    /// </summary>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed when the user toggles the checkbox.
    /// </summary>
    /// <remarks>
    /// When <see cref="ICommand.CanExecute"/> returns <see langword="false"/>, the checkbox is disabled.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Command"/> when executed and queried via <see cref="ICommand.CanExecute"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(IsChecked):
                if (IsIndeterminate)
                {
                    IsIndeterminate = false;
                }

                ApplyState();
                CheckedChanged?.Invoke(this, IsChecked);
                break;
            case nameof(IsIndeterminate):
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

    private void OnCheckBoxTouchUp(object? sender, EventArgs e)
    {
        if (!IsEffectivelyEnabled())
        {
            UpdateEnabledState();
            return;
        }

        if (IsIndeterminate)
        {
            bool wasChecked = IsChecked;
            IsIndeterminate = false;
            if (wasChecked)
            {
                ApplyState();
                CheckedChanged?.Invoke(this, true);
            }
            else
            {
                IsChecked = true;
            }
        }
        else
        {
            IsChecked = !IsChecked;
        }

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
        ApplyState();
    }

    private void ApplyState()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        bool isActive = IsChecked || IsIndeterminate;
        _checkIcon.Glyph = IsIndeterminate
            ? MaterialGlyphs.CheckIndeterminateSmall
            : MaterialGlyphs.Check;
        _checkIcon.IsVisible = isActive;
        _checkIcon.IsEnabled = effectiveEnabled;

        if (!effectiveEnabled)
        {
            WkToneResources.SetDynamicBackground(_effectsView, null);
            if (isActive)
            {
                WkToneResources.SetDynamicBackground(_box, ColorKeys.OnSurfaceDisabledContainer);
                WkToneResources.SetDynamicStroke(
                    _box,
                    ColorKeys.OnSurfaceDisabledContainer,
                    ControlSizes.StrokeMedium
                );
                _checkIcon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            }
            else
            {
                WkToneResources.SetDynamicBackground(_box, ColorKeys.OnSurfaceDisabledSubtle);
                WkToneResources.SetDynamicStroke(
                    _box,
                    ColorKeys.OutlineDisabled,
                    ControlSizes.StrokeMedium
                );
            }

            return;
        }

        if (isActive)
        {
            string activeKey = _pointer.IsHovered ? ColorKeys.PrimaryHover : ColorKeys.Primary;
            WkToneResources.SetDynamicBackground(_box, activeKey);
            WkToneResources.SetDynamicStroke(_box, activeKey, ControlSizes.StrokeMedium);
            _checkIcon.CustomColorKey = ColorKeys.OnPrimary;
        }
        else
        {
            WkToneResources.SetDynamicBackground(_box, ColorKeys.SurfaceContainerLowest);
            WkToneResources.SetDynamicStroke(
                _box,
                _pointer.IsHovered ? ColorKeys.Primary : ColorKeys.Outline,
                ControlSizes.StrokeMedium
            );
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
