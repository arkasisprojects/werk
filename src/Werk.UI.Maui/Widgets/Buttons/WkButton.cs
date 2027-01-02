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
/// Rounded action button with variant styles, an optional leading icon, and an inline loading spinner.
/// Use <see cref="WkSplitButton"/> for a primary action paired with a dropdown menu, <see cref="WkIconButton"/> for icon-only actions, and <see cref="WkFab"/> for floating page-level actions.
/// </summary>
public sealed partial class WkButton : ContentView
{
    private const double SpinnerSize = 20.0;

    private readonly Border _container;
    private readonly RoundRectangle _strokeShape;
    private readonly SfEffectsView _effectsView;
    private readonly Grid _contentStack;
    private readonly BoxView _stateLayer;
    private readonly Image _iconImage;
    private readonly Label _label;
    private readonly WkProgressSpinner _spinner;
    private readonly WkIconSource _iconSource;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkButton"/> class.
    /// </summary>
    public WkButton()
    {
        _iconSource = new() { IconSize = WkSize.Small };
        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) };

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
                                        HorizontalTextAlignment = TextAlignment.Center,
                                        VerticalTextAlignment = TextAlignment.Center,
                                    }
                                        .CenterVertical()
                                        .Column(1)
                                        .Assign(out _label),
                                },
                            }.Assign(out _contentStack),
                            new WkProgressSpinner().Size(SpinnerSize).Center().Assign(out _spinner),
                        },
                    }
                )
                .Assign(out _effectsView),
        }
            .Padding(0)
            .Assign(out _container);

        _pointer = new(_container, UpdateInteractionState);
        _effectsView.TouchUp += OnEffectsViewTouchUp;
        _commandSubscription = new(this, UpdateCommandState);
        WkAccessibility.SetDecorative(_stateLayer);
        WkAccessibility.SetDecorative(_iconImage);
        WkAccessibility.SetDecorative(_label);
        WkAccessibility.SetDecorative(_spinner);

        ApplySize();
        UpdateCommandState();
    }

    /// <summary>
    /// Occurs when the button is tapped while enabled, not loading, and allowed by <see cref="Command"/>.
    /// </summary>
    /// <remarks>
    /// Raised after <see cref="Command"/> is executed, if assigned.
    /// </remarks>
    public event EventHandler? Clicked;

    /// <summary>
    /// Gets or sets the text label displayed inside the button.
    /// </summary>
    [BindableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional Material Symbols Rounded glyph displayed before <see cref="Text"/>.
    /// </summary>
    /// <remarks>
    /// Set to <see langword="null"/> or an empty string to hide the leading icon.
    /// </remarks>
    [BindableProperty]
    public partial string? Glyph { get; set; }

    /// <summary>
    /// Gets or sets the visual emphasis and surface variant of the button.
    /// </summary>
    [BindableProperty]
    public partial WkButtonVariant Variant { get; set; } = WkButtonVariant.Primary;

    /// <summary>
    /// Gets or sets the size preset controlling minimum height, padding, typography, and icon size.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets a value indicating whether an inline loading spinner is shown.
    /// </summary>
    /// <remarks>
    /// While <see langword="true"/>, interaction is disabled and the content stack is made transparent to preserve the button's measured width.
    /// </remarks>
    [BindableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the button is tapped.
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
            case nameof(Text):
                ApplyLoadingState();
                break;
            case nameof(Glyph):
                _iconSource.Glyph = Glyph ?? string.Empty;
                _iconImage.IsVisible = !string.IsNullOrEmpty(Glyph);
                ApplyLoadingState();
                break;
            case nameof(Variant):
                ApplyVariant();
                break;
            case nameof(Size):
                ApplySize();
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateCommandState();
                break;
            case nameof(IsLoading):
            case nameof(CommandParameter):
            case nameof(IsEnabled):
                if (!IsEnabled || IsLoading)
                {
                    _pointer.Reset();
                }

                UpdateCommandState();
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
            UpdateCommandState();
            return;
        }

        Command?.Execute(CommandParameter);

        Clicked?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateCommandState()
    {
        ApplyLoadingState();
        ApplyVariant();
    }

    private bool IsEffectivelyEnabled()
    {
        return IsEnabled && !IsLoading && _commandSubscription.CanExecute(CommandParameter);
    }

    private void ApplySize()
    {
        (double minHeight, double horizontalPadding, Theme.Typography typography, double iconSize) =
            WkButtonVisuals.ResolveMetrics(Size, Variant);

        _container.MinimumHeightRequest = minHeight;
        WkButtonVisuals.ApplyContentStyle(_label, _iconImage, _iconSource, iconSize, typography);
        _contentStack.Padding = new Thickness(horizontalPadding, 0.0);
    }

    private void ApplyLoadingState()
    {
        bool showSpinner = IsLoading;
        bool effectiveEnabled = IsEffectivelyEnabled();
        WkToneResources.SetInteractive(_effectsView, effectiveEnabled);
        _label.Text = Text;
        _iconImage.IsVisible = !string.IsNullOrEmpty(Glyph);
        _contentStack.ColumnSpacing =
            !string.IsNullOrEmpty(Glyph) && !string.IsNullOrEmpty(Text) ? Spacings.Space100 : 0.0;
        _contentStack.Opacity = showSpinner ? 0.0 : 1.0;
        _spinner.SetSpinning(showSpinner);
        WkAccessibility.ForwardSemantics(this, _effectsView, fallbackDescription: Text);
    }

    private void ApplyVariant()
    {
        (
            string? bgNormal,
            string? bgDisabled,
            string fgNormal,
            string? strokeNormal,
            string? strokeDisabled,
            double strokeThickness
        ) = WkButtonVisuals.ResolveVariantColors(Variant);

        ApplySize();

        bool visuallyDisabled = !IsEnabled || !_commandSubscription.CanExecute(CommandParameter);
        WkToneResources.SetDynamicBackground(_container, visuallyDisabled ? bgDisabled : bgNormal);
        WkToneResources.SetDynamicStroke(
            _container,
            visuallyDisabled ? strokeDisabled : strokeNormal,
            strokeThickness
        );

        string effectiveFg = visuallyDisabled ? ColorKeys.OnSurfaceDisabled : fgNormal;
        _label.SetDynamicResource(Label.TextColorProperty, effectiveFg);
        _iconSource.ColorKey = effectiveFg;
        _spinner.SetColorKey(effectiveFg);
        _stateLayer.SetDynamicResource(BoxView.ColorProperty, fgNormal);
        _ = WkToneResources.ApplyEffectsBrushes(_effectsView, fgNormal);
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

        if (Variant == WkButtonVariant.Outlined && effectiveEnabled)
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
