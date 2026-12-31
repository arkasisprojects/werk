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

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Icon-only action button in standard, filled, tonal, or outlined variants.
/// Use <see cref="Typography.WkIcon"/> for non-interactive glyphs, <see cref="WkButton"/> when text or loading state is needed, and <see cref="WkFab"/> for floating primary actions.
/// </summary>
public sealed partial class WkIconButton : ContentView
{
    private const double LargeSize = ControlSizes.FabSize;

    private readonly Border _container;
    private readonly RoundRectangle _strokeShape;
    private readonly SfEffectsView _effectsView;
    private readonly BoxView _stateLayer;
    private readonly WkIcon _icon;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkIconButton"/> class centered within its slot.
    /// </summary>
    public WkIconButton()
    {
        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) };

        this.Center();
        Content = new Border
        {
            StrokeShape = _strokeShape,
            Content = WkToneResources
                .CreateEffectsView(
                    new Grid
                    {
                        Children =
                        {
                            new BoxView { InputTransparent = true, Opacity = 0.0 }
                                .Fill()
                                .Assign(out _stateLayer),
                            new WkIcon().Center().Assign(out _icon),
                        },
                    }
                )
                .Assign(out _effectsView),
        }
            .Padding(0)
            .Assign(out _container);

        _pointer = new(_container, UpdateInteractionState);
        _effectsView.TouchUp += OnEffectsViewTouchUp;
        _commandSubscription = new(this, UpdateEnabledState);
        WkAccessibility.SetDecorative(_stateLayer);
        WkAccessibility.SetDecorative(_icon);

        ApplySize();
        UpdateEnabledState();
    }

    /// <summary>
    /// Occurs when the icon button is tapped while enabled and allowed by <see cref="Command"/>.
    /// </summary>
    /// <remarks>
    /// Raised after <see cref="Command"/> is executed, if assigned.
    /// </remarks>
    public event EventHandler? Clicked;

    /// <summary>
    /// Gets or sets the Material Symbols Rounded glyph displayed inside the button.
    /// </summary>
    [BindableProperty]
    public partial string Glyph { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether to render <see cref="Glyph"/> using the filled Material Symbols Rounded font.
    /// </summary>
    [BindableProperty]
    public partial bool Filled { get; set; }

    /// <summary>
    /// Gets or sets the visual container style of the icon button.
    /// </summary>
    [BindableProperty]
    public partial WkIconButtonVariant Variant { get; set; } = WkIconButtonVariant.Standard;

    /// <summary>
    /// Gets or sets the semantic tone used to resolve container and foreground colors.
    /// </summary>
    /// <remarks>
    /// For <see cref="WkIconButtonVariant.Filled"/>, <see cref="WkTone.Default"/>, <see cref="WkTone.OnPrimary"/>, and <see cref="WkTone.Muted"/> map to <see cref="WkTone.Primary"/>. For <see cref="WkIconButtonVariant.Tonal"/>, <see cref="WkTone.Default"/> and <see cref="WkTone.OnPrimary"/> map to <see cref="WkTone.Secondary"/>. For <see cref="WkIconButtonVariant.Standard"/>, <see cref="WkTone.Default"/> maps to <see cref="WkTone.Muted"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Default;

    /// <summary>
    /// Gets or sets an optional dynamic color resource key overriding the icon foreground and interaction tint while enabled.
    /// </summary>
    /// <remarks>
    /// Ignored while the button is disabled, when <see cref="ColorKeys.OnSurfaceDisabled"/> is always applied.
    /// </remarks>
    [BindableProperty]
    public partial string? IconColorKey { get; set; }

    /// <summary>
    /// Gets or sets the size preset controlling hit-target dimensions and inner icon size.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the command executed when the icon button is tapped.
    /// </summary>
    /// <remarks>
    /// When <see cref="ICommand.CanExecute"/> returns <see langword="false"/> for <see cref="CommandParameter"/>, the button renders in its disabled state and ignores taps.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ICommand.CanExecute"/> and <see cref="ICommand.Execute"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets the corner radius applied to the button container.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="CornerRadii.Small"/> on all corners.
    /// </remarks>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; } = new(CornerRadii.Small);

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(CornerRadius):
                _strokeShape.CornerRadius = CornerRadius;
                break;
            case nameof(Glyph):
                _icon.Glyph = Glyph ?? string.Empty;
                break;
            case nameof(Filled):
                _icon.Filled = Filled;
                break;
            case nameof(Variant):
            case nameof(Tone):
            case nameof(IconColorKey):
                ApplyAppearance();
                break;
            case nameof(Size):
                ApplySize();
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateEnabledState();
                break;
            case nameof(CommandParameter):
            case nameof(IsEnabled):
                if (!IsEnabled)
                {
                    _pointer.Reset();
                }

                UpdateEnabledState();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    WkAccessibility.ForwardSemantics(this, _effectsView);
                }

                break;
        }
    }

    private void OnEffectsViewTouchUp(object? sender, EventArgs e)
    {
        if (!IsEffectivelyEnabled())
        {
            UpdateEnabledState();
            return;
        }

        Command?.Execute(CommandParameter);

        Clicked?.Invoke(this, EventArgs.Empty);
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
        _icon.IsEnabled = effectiveEnabled;
        ApplyAppearance();
        WkAccessibility.ForwardSemantics(this, _effectsView);
    }

    private void ApplySize()
    {
        double hitTarget = Size switch
        {
            WkSize.Small => ControlSizes.SmallControlHeight,
            WkSize.Large => LargeSize,
            _ => ControlSizes.TouchTargetMin,
        };

        _container.WidthRequest = hitTarget;
        _container.HeightRequest = hitTarget;
        _icon.Size = Size;
    }

    private void ApplyAppearance()
    {
        if (!IsEffectivelyEnabled())
        {
            _icon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            _icon.IsEnabled = false;
            switch (Variant)
            {
                case WkIconButtonVariant.Outlined:
                    WkToneResources.SetDynamicBackground(
                        _container,
                        ColorKeys.OnSurfaceDisabledSubtle
                    );
                    WkToneResources.SetDynamicStroke(_container, ColorKeys.OutlineDisabled);
                    break;
                case WkIconButtonVariant.Filled:
                case WkIconButtonVariant.Tonal:
                    WkToneResources.SetDynamicBackground(
                        _container,
                        ColorKeys.OnSurfaceDisabledContainer
                    );
                    WkToneResources.SetDynamicStroke(_container, null);
                    break;
                default:
                    WkToneResources.SetDynamicBackground(_container, null);
                    WkToneResources.SetDynamicStroke(_container, null);
                    break;
            }

            _stateLayer.Opacity = 0.0;
            return;
        }

        _icon.IsEnabled = true;

        string? bgKey = null;
        string? strokeKey = null;
        string iconKey;

        switch (Variant)
        {
            case WkIconButtonVariant.Filled:
            {
                WkTone tone = Tone is WkTone.Default or WkTone.OnPrimary or WkTone.Muted
                    ? WkTone.Primary
                    : Tone;
                (bgKey, string onForegroundKey) = WkToneResources.ResolveFilled(tone);
                iconKey = !string.IsNullOrEmpty(IconColorKey) ? IconColorKey : onForegroundKey;
                break;
            }
            case WkIconButtonVariant.Tonal:
            {
                WkTone tone = Tone is WkTone.Default or WkTone.OnPrimary ? WkTone.Secondary : Tone;
                (_, bgKey, string onContainerKey) = WkToneResources.Resolve(tone);
                iconKey = !string.IsNullOrEmpty(IconColorKey) ? IconColorKey : onContainerKey;
                break;
            }
            case WkIconButtonVariant.Outlined:
            {
                bgKey = null;
                strokeKey = ColorKeys.OutlineVariant;
                iconKey = !string.IsNullOrEmpty(IconColorKey)
                    ? IconColorKey
                    : WkToneResources.Resolve(Tone).ForegroundKey;
                break;
            }
            default:
            {
                WkTone effectiveTone = Tone == WkTone.Default ? WkTone.Muted : Tone;
                iconKey = !string.IsNullOrEmpty(IconColorKey)
                    ? IconColorKey
                    : WkToneResources.Resolve(effectiveTone).ForegroundKey;
                break;
            }
        }

        WkToneResources.SetDynamicBackground(_container, bgKey);
        WkToneResources.SetDynamicStroke(_container, strokeKey);
        _icon.CustomColorKey = iconKey;
        _stateLayer.SetDynamicResource(BoxView.ColorProperty, iconKey);
        _ = WkToneResources.ApplyEffectsBrushes(_effectsView, iconKey);

        UpdateInteractionState();
    }

    private void UpdateInteractionState()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        if (!effectiveEnabled)
        {
            _pointer.Reset();
        }

        _stateLayer.Opacity = _pointer.ResolveOpacity(effectiveEnabled);

        if (Variant == WkIconButtonVariant.Outlined && effectiveEnabled)
        {
            WkToneResources.SetDynamicStroke(
                _container,
                _pointer.IsHovered || _pointer.IsPressed
                    ? ColorKeys.Outline
                    : ColorKeys.OutlineVariant
            );
        }
    }
}
