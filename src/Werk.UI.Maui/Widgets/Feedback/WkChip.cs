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

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Standalone selectable, clickable, or dismissible tag pill with an optional leading icon.
/// For managed single- or multi-select tag sets, use <see cref="WkChipGroup"/> instead.
/// </summary>
public sealed partial class WkChip : ContentView
{
    private readonly Border _border;
    private readonly SfEffectsView _effectsView;
    private readonly BoxView _bodyStateLayer;
    private readonly Grid _bodyContent;
    private readonly WkIcon _leadingIcon;
    private readonly WkLabel _label;
    private readonly SfEffectsView _dismissTap;
    private readonly BoxView _dismissStateLayer;
    private readonly WkIcon _dismissIcon;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkCommandSubscription _dismissSubscription;
    private readonly WkPointerState _bodyPointer;
    private readonly WkPointerState _dismissPointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkChip"/> class.
    /// </summary>
    public WkChip()
    {
        this.Start().CenterVertical();
        Content = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Content = new Grid
            {
                ColumnSpacing = 0.0,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    WkToneResources
                        .CreateEffectsView(
                            new Grid
                            {
                                Children =
                                {
                                    new BoxView { InputTransparent = true, Opacity = 0.0 }
                                        .Fill()
                                        .Assign(out _bodyStateLayer),
                                    new Grid
                                    {
                                        ColumnSpacing = 0.0,
                                        ColumnDefinitions = GridRowsColumns.Columns.Define(
                                            GridLength.Auto,
                                            GridLength.Star
                                        ),
                                        Children =
                                        {
                                            new WkIcon { Size = WkSize.Small }
                                                .CenterVertical()
                                                .IsVisible(false)
                                                .Column(0)
                                                .Assign(out _leadingIcon),
                                            new WkLabel
                                            {
                                                Variant = WkLabelVariant.LabelLarge,
                                                MaxLines = 1,
                                                LineBreakMode = LineBreakMode.TailTruncation,
                                            }
                                                .CenterVertical()
                                                .Column(1)
                                                .Assign(out _label),
                                        },
                                    }
                                        .Padding(Spacings.Space150, Spacings.Space75)
                                        .CenterVertical()
                                        .Assign(out _bodyContent),
                                },
                            }
                        )
                        .Assign(out _effectsView)
                        .Column(0),
                    WkToneResources
                        .CreateEffectsView(
                            new Grid
                            {
                                Children =
                                {
                                    new BoxView { InputTransparent = true, Opacity = 0.0 }
                                        .Fill()
                                        .Assign(out _dismissStateLayer),
                                    new WkIcon { Glyph = MaterialGlyphs.Close, Size = WkSize.Small }
                                        .Margins(
                                            left: Spacings.Space50,
                                            top: Spacings.Space75,
                                            right: Spacings.Space125,
                                            bottom: Spacings.Space75
                                        )
                                        .CenterVertical()
                                        .Assign(out _dismissIcon),
                                },
                            }
                        )
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _dismissTap)
                        .Column(1),
                },
            },
        }
            .MinHeight(ControlSizes.SmallControlHeight)
            .Padding(0)
            .Assign(out _border);

        _bodyPointer = new(_effectsView, UpdateInteractionState);
        _dismissPointer = new(_dismissTap, UpdateInteractionState);
        _effectsView.TouchUp += OnChipTouchUp;
        _dismissTap.TouchUp += OnDismissTouchUp;

        _commandSubscription = new(this, UpdateEnabledState);
        _dismissSubscription = new(this, UpdateEnabledState);

        WkAccessibility.SetDecorative(_bodyStateLayer);
        WkAccessibility.SetDecorative(_dismissStateLayer);
        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetDecorative(_label);
        WkAccessibility.SetDecorative(_dismissIcon);
        WkAccessibility.SetSemantics(_dismissTap, WkUIStrings.Current.Dismiss);

        UpdateEnabledState();
    }

    /// <summary>
    /// Occurs when the chip body is tapped while enabled and <see cref="Command"/> can execute.
    /// </summary>
    /// <remarks>
    /// Raised immediately before executing <see cref="Command"/>. Does not toggle <see cref="IsSelected"/> automatically.
    /// </remarks>
    public event EventHandler? Clicked;

    /// <summary>
    /// Occurs when the trailing dismiss icon is tapped while enabled and <see cref="DismissCommand"/> can execute.
    /// </summary>
    /// <remarks>
    /// Raised immediately before executing <see cref="DismissCommand"/>.
    /// </remarks>
    public event EventHandler? Dismissed;

    /// <summary>
    /// Gets or sets the text displayed inside the chip.
    /// </summary>
    [BindableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional icon glyph displayed before <see cref="Text"/>.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the chip is rendered in its selected visual state.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Tapping a standalone chip does not toggle this property; update it in response to <see cref="Clicked"/> or <see cref="Command"/>, or use <see cref="WkChipGroup"/> for managed selection.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the trailing dismiss icon is visible.
    /// </summary>
    [BindableProperty]
    public partial bool IsDismissible { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the chip body is tapped.
    /// </summary>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to both <see cref="Command"/> and <see cref="DismissCommand"/>, including their <see cref="ICommand.CanExecute"/> checks.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the trailing dismiss icon is tapped.
    /// </summary>
    [BindableProperty]
    public partial ICommand? DismissCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Text):
                _label.Text = Text ?? string.Empty;
                UpdateBodySpacing();
                UpdateAccessibility();
                break;
            case nameof(LeadingGlyph):
                _leadingIcon.Glyph = LeadingGlyph ?? string.Empty;
                _leadingIcon.IsVisible = !string.IsNullOrEmpty(LeadingGlyph);
                UpdateBodySpacing();
                break;
            case nameof(IsSelected):
                ApplyAppearance();
                break;
            case nameof(IsDismissible):
                _dismissTap.IsVisible = IsDismissible;
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateEnabledState();
                break;
            case nameof(DismissCommand):
                _dismissSubscription.Set(DismissCommand);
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

    private void OnChipTouchUp(object? sender, EventArgs e)
    {
        if (!IsBodyEnabled())
        {
            return;
        }

        Clicked?.Invoke(this, EventArgs.Empty);
        Command.TryExecute(CommandParameter);
    }

    private void OnDismissTouchUp(object? sender, EventArgs e)
    {
        if (!IsDismissEnabled())
        {
            return;
        }

        Dismissed?.Invoke(this, EventArgs.Empty);
        DismissCommand.TryExecute(CommandParameter);
    }

    private bool IsBodyEnabled()
    {
        return IsEnabled && _commandSubscription.CanExecute(CommandParameter);
    }

    private bool IsDismissEnabled()
    {
        return IsEnabled && _dismissSubscription.CanExecute(CommandParameter);
    }

    private void UpdateBodySpacing()
    {
        _bodyContent.ColumnSpacing =
            !string.IsNullOrEmpty(LeadingGlyph) && !string.IsNullOrEmpty(Text)
                ? Spacings.Space75
                : 0.0;
    }

    private void UpdateEnabledState()
    {
        bool bodyEnabled = IsBodyEnabled();
        bool dismissEnabled = IsDismissEnabled();
        if (!bodyEnabled)
        {
            _bodyPointer.Reset();
        }

        if (!dismissEnabled)
        {
            _dismissPointer.Reset();
        }

        WkToneResources.SetInteractive(_effectsView, bodyEnabled);
        _leadingIcon.IsEnabled = bodyEnabled;
        _label.IsEnabled = bodyEnabled;
        WkToneResources.SetInteractive(_dismissTap, dismissEnabled);
        _dismissIcon.IsEnabled = dismissEnabled;
        ApplyAppearance();
    }

    private void ApplyAppearance()
    {
        UpdateAccessibility();
        bool bodyEnabled = IsBodyEnabled();
        bool dismissEnabled = IsDismissEnabled();

        string fgKey;
        if (!bodyEnabled)
        {
            WkToneResources.SetDynamicBackground(
                _border,
                IsSelected
                    ? ColorKeys.OnSurfaceDisabledContainer
                    : ColorKeys.OnSurfaceDisabledSubtle
            );
            WkToneResources.SetDynamicStroke(_border, ColorKeys.OutlineDisabled);
            _label.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            _leadingIcon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            fgKey = ColorKeys.OnSurface;
        }
        else if (IsSelected)
        {
            WkToneResources.SetDynamicBackground(_border, ColorKeys.SecondaryContainer);
            WkToneResources.SetDynamicStroke(_border, null);
            _label.CustomColorKey = ColorKeys.OnSecondaryContainer;
            _leadingIcon.CustomColorKey = ColorKeys.OnSecondaryContainer;
            fgKey = ColorKeys.OnSecondaryContainer;
        }
        else
        {
            WkToneResources.SetDynamicBackground(_border, null);
            WkToneResources.SetDynamicStroke(_border, ColorKeys.OutlineVariant);
            _label.CustomColorKey = ColorKeys.OnSurface;
            _leadingIcon.CustomColorKey = ColorKeys.OnSurfaceVariant;
            fgKey = ColorKeys.OnSurface;
        }

        _dismissIcon.CustomColorKey =
            !dismissEnabled ? ColorKeys.OnSurfaceDisabled
            : IsSelected && bodyEnabled ? ColorKeys.OnSecondaryContainer
            : ColorKeys.OnSurfaceVariant;

        _bodyStateLayer.SetDynamicResource(BoxView.ColorProperty, fgKey);
        _dismissStateLayer.SetDynamicResource(BoxView.ColorProperty, fgKey);
        _ = WkToneResources.ApplyEffectsBrushes(_effectsView, fgKey);
        _ = WkToneResources.ApplyEffectsBrushes(_dismissTap, fgKey);
        UpdateInteractionState();
    }

    private void UpdateInteractionState()
    {
        bool bodyEnabled = IsBodyEnabled();
        bool dismissEnabled = IsDismissEnabled();
        _bodyStateLayer.Opacity = _bodyPointer.ResolveOpacity(bodyEnabled);
        _dismissStateLayer.Opacity = _dismissPointer.ResolveOpacity(dismissEnabled);

        if (bodyEnabled && !IsSelected)
        {
            WkToneResources.SetDynamicStroke(
                _border,
                _bodyPointer.IsHovered || _bodyPointer.IsPressed
                    ? ColorKeys.Outline
                    : ColorKeys.OutlineVariant
            );
        }
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(this, _effectsView, fallbackDescription: Text);
    }
}
