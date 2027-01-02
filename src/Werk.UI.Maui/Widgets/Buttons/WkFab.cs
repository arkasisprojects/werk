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

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Floating action button anchored to the bottom-end corner in standard icon-only or extended icon-plus-label form.
/// Use <see cref="WkFabMenu"/> for an expandable speed-dial action stack, <see cref="WkButton"/> for inline actions, and <see cref="WkIconButton"/> for compact icon actions.
/// </summary>
public sealed partial class WkFab : ContentView
{
    private const double ExtendedMinWidth = 80.0;

    private readonly Border _container;
    private readonly RoundRectangle _strokeShape;
    private readonly SfEffectsView _effectsView;
    private readonly BoxView _stateLayer;
    private readonly Grid _contentStack;
    private readonly Image _iconImage;
    private readonly Label _label;
    private readonly WkIconSource _iconSource;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkFab"/> class aligned to the bottom-end corner with default elevation.
    /// </summary>
    public WkFab()
    {
        _iconSource = new WkIconSource { IconSize = WkSize.Medium, ColorKey = ColorKeys.OnPrimary };

        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Large) };
        this.End().Bottom();
        Content = new Border
        {
            StrokeShape = _strokeShape,
            Stroke = Brush.Transparent,
            StrokeThickness = ControlSizes.StrokeNone,
            Content = WkToneResources
                .CreateEffectsView(
                    new Grid
                    {
                        Children =
                        {
                            new BoxView { InputTransparent = true, Opacity = 0.0 }
                                .Fill()
                                .Assign(out _stateLayer),
                            new Grid
                            {
                                ColumnSpacing = 0.0,
                                ColumnDefinitions = GridRowsColumns.Columns.Define(
                                    GridLength.Auto,
                                    GridLength.Star
                                ),
                                HorizontalOptions = LayoutOptions.Center,
                                VerticalOptions = LayoutOptions.Center,
                                Children =
                                {
                                    new Image
                                    {
                                        Aspect = Aspect.AspectFit,
                                        Source = _iconSource,
                                        WidthRequest = ControlSizes.IconMedium,
                                        HeightRequest = ControlSizes.IconMedium,
                                        IsVisible = false,
                                    }
                                        .CenterVertical()
                                        .Column(0)
                                        .Assign(out _iconImage),
                                    new Label
                                    {
                                        FontAutoScalingEnabled = true,
                                        LineBreakMode = LineBreakMode.TailTruncation,
                                        MaxLines = 1,
                                        VerticalTextAlignment = TextAlignment.Center,
                                        IsVisible = false,
                                    }
                                        .CenterVertical()
                                        .Column(1)
                                        .Assign(out _label),
                                },
                            }.Assign(out _contentStack),
                        },
                    },
                    ColorKeys.OnPrimary
                )
                .Assign(out _effectsView),
        }
            .Padding(0)
            .Assign(out _container);

        Theme.Typography.LabelLarge.ApplyTo(_label);
        _pointer = new(_container, UpdateInteractionState);
        _effectsView.TouchUp += OnEffectsViewTouchUp;
        WkElevation.SetLevel(_container, 3);
        WkAccessibility.SetDecorative(_stateLayer);
        WkAccessibility.SetDecorative(_iconImage);
        WkAccessibility.SetDecorative(_label);

        _commandSubscription = new(this, ApplyVariant);
        ApplyVariant();
    }

    /// <summary>
    /// Occurs when the floating action button is tapped while enabled and allowed by <see cref="Command"/>.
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
    /// Gets or sets optional label text displayed beside the glyph when <see cref="Variant"/> is <see cref="WkFabVariant.Extended"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, the button falls back to the icon-only <see cref="WkFabVariant.Standard"/> layout even if <see cref="Variant"/> is <see cref="WkFabVariant.Extended"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    /// Gets or sets whether the button renders as a fixed-size icon-only button or an extended icon-plus-label pill.
    /// </summary>
    [BindableProperty]
    public partial WkFabVariant Variant { get; set; } = WkFabVariant.Standard;

    /// <summary>
    /// Gets or sets the size preset for the <see cref="WkFabVariant.Standard"/> layout.
    /// </summary>
    /// <remarks>
    /// Ignored while rendering in extended mode, which uses <see cref="ControlSizes.FabSize"/> as its minimum height and <see cref="ControlSizes.IconMedium"/> for the icon.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the command executed when the button is tapped.
    /// </summary>
    /// <remarks>
    /// When <see cref="ICommand.CanExecute"/> returns <see langword="false"/> for <see cref="CommandParameter"/>, the button renders in its disabled state with zero elevation and ignores taps.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ICommand.CanExecute"/> and <see cref="ICommand.Execute"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Glyph):
                _iconSource.Glyph = Glyph ?? string.Empty;
                ApplyVariant();
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                ApplyVariant();
                break;
            case nameof(Text):
            case nameof(Variant):
            case nameof(Size):
            case nameof(CommandParameter):
            case nameof(IsEnabled):
                if (!IsEnabled)
                {
                    _pointer.Reset();
                }

                ApplyVariant();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    WkAccessibility.ForwardSemantics(this, _effectsView, fallbackDescription: Text);
                }

                break;
        }
    }

    private void OnEffectsViewTouchUp(object? sender, EventArgs e)
    {
        if (!IsEffectivelyEnabled())
        {
            ApplyVariant();
            return;
        }

        Command?.Execute(CommandParameter);

        Clicked?.Invoke(this, EventArgs.Empty);
    }

    private bool IsEffectivelyEnabled()
    {
        return IsEnabled && _commandSubscription.CanExecute(CommandParameter);
    }

    private void ApplyVariant()
    {
        bool hasGlyph = !string.IsNullOrEmpty(Glyph);
        bool extended = Variant == WkFabVariant.Extended && !string.IsNullOrWhiteSpace(Text);
        bool effectiveEnabled = IsEffectivelyEnabled();
        WkToneResources.SetInteractive(_effectsView, effectiveEnabled);

        string bgKey = effectiveEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabledContainer;
        string fgKey = effectiveEnabled ? ColorKeys.OnPrimary : ColorKeys.OnSurfaceDisabled;
        WkToneResources.SetDynamicBackground(_container, bgKey);
        _label.SetDynamicResource(Label.TextColorProperty, fgKey);
        _iconSource.ColorKey = fgKey;
        _stateLayer.SetDynamicResource(BoxView.ColorProperty, ColorKeys.OnPrimary);
        WkElevation.SetLevel(_container, effectiveEnabled ? 3 : 0);

        _iconImage.IsVisible = hasGlyph;
        _contentStack.ColumnSpacing = hasGlyph && extended ? Spacings.Space150 : 0.0;

        if (extended)
        {
            _strokeShape.CornerRadius = new CornerRadius(CornerRadii.Large);
            _iconImage.WidthRequest = ControlSizes.IconMedium;
            _iconImage.HeightRequest = ControlSizes.IconMedium;
            _container.ClearValue(WidthRequestProperty);
            _container.ClearValue(HeightRequestProperty);
            _container.MinimumWidthRequest = ExtendedMinWidth;
            _container.MinimumHeightRequest = ControlSizes.FabSize;
            _contentStack.Padding = new Thickness(Spacings.Space200, 0.0);
            _label.Text = Text ?? string.Empty;
            _label.IsVisible = true;
        }
        else
        {
            (double fabDimension, double cornerRadius, double iconSize) = Size switch
            {
                WkSize.Small => (ControlSizes.FabSmall, CornerRadii.Medium, ControlSizes.IconSmall),
                WkSize.Large => (
                    ControlSizes.FabLarge,
                    CornerRadii.ExtraLarge,
                    ControlSizes.IconLarge
                ),
                _ => (ControlSizes.FabSize, CornerRadii.Large, ControlSizes.IconMedium),
            };
            _strokeShape.CornerRadius = new CornerRadius(cornerRadius);
            _iconImage.WidthRequest = iconSize;
            _iconImage.HeightRequest = iconSize;
            _container.WidthRequest = fabDimension;
            _container.HeightRequest = fabDimension;
            _container.MinimumWidthRequest = fabDimension;
            _container.MinimumHeightRequest = fabDimension;
            _contentStack.Padding = Thickness.Zero;
            _label.Text = string.Empty;
            _label.IsVisible = false;
        }

        UpdateInteractionState();
        WkAccessibility.ForwardSemantics(this, _effectsView, fallbackDescription: Text);
    }

    private void UpdateInteractionState()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        if (!effectiveEnabled)
        {
            _pointer.Reset();
        }

        _stateLayer.Opacity = _pointer.ResolveOpacity(effectiveEnabled);
    }
}
