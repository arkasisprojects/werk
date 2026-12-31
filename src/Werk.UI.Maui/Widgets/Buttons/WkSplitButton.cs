using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Joined action button pairing a primary <see cref="WkButton"/>-style action with a dropdown chevron that opens an anchored <see cref="WkActionMenu"/>.
/// </summary>
public sealed partial class WkSplitButton : ContentView
{
    private const double SmallChevronWidth = 38.0;
    private const double MediumChevronWidth = 42.0;
    private const double LargeChevronWidth = 46.0;
    private const double SpinnerSize = 20.0;
    private const double DividerOpacity = 0.28;

    private readonly Border _pillBorder;
    private readonly RoundRectangle _strokeShape;
    private readonly Grid _primaryContainer;
    private readonly SfEffectsView _primaryEffects;
    private readonly BoxView _primaryStateLayer;
    private readonly Grid _primaryContentStack;
    private readonly Image _primaryIconImage;
    private readonly Label _primaryLabel;
    private readonly WkProgressSpinner _spinner;
    private readonly BoxView _divider;
    private readonly Grid _chevronContainer;
    private readonly SfEffectsView _chevronEffects;
    private readonly BoxView _chevronStateLayer;
    private readonly Image _chevronIconImage;
    private readonly WkIconSource _primaryIconSource;
    private readonly WkIconSource _chevronIconSource;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkCollectionSubscription _menuItemsSubscription;
    private readonly WkActionMenu _menu;
    private readonly WkPointerState _primaryPointer;
    private readonly WkPointerState _chevronPointer;
    private bool _syncingMenuOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSplitButton"/> class.
    /// </summary>
    public WkSplitButton()
    {
        _primaryIconSource = new() { IconSize = WkSize.Small };
        _chevronIconSource = new()
        {
            Glyph = MaterialGlyphs.KeyboardArrowDown,
            IconSize = WkSize.Small,
        };
        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) };

        Content = new Grid
        {
            Children =
            {
                new Border
                {
                    StrokeShape = _strokeShape,
                    StrokeThickness = ControlSizes.StrokeNone,
                    Stroke = Brush.Transparent,
                    Content = new Grid
                    {
                        ColumnSpacing = 0.0,
                        ColumnDefinitions = GridRowsColumns.Columns.Define(
                            GridLength.Star,
                            GridLength.Auto,
                            GridLength.Auto
                        ),
                        Children =
                        {
                            BuildSegment(
                                    new Grid
                                    {
                                        Children =
                                        {
                                            new BoxView { InputTransparent = true, Opacity = 0.0 }
                                                .Fill()
                                                .Assign(out _primaryStateLayer),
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
                                                        Source = _primaryIconSource,
                                                        IsVisible = false,
                                                    }
                                                        .CenterVertical()
                                                        .Column(0)
                                                        .Assign(out _primaryIconImage),
                                                    new Label
                                                    {
                                                        FontAutoScalingEnabled = true,
                                                        LineBreakMode =
                                                            LineBreakMode.TailTruncation,
                                                        MaxLines = 1,
                                                        HorizontalTextAlignment =
                                                            TextAlignment.Center,
                                                        VerticalTextAlignment =
                                                            TextAlignment.Center,
                                                    }
                                                        .CenterVertical()
                                                        .Column(1)
                                                        .Assign(out _primaryLabel),
                                                },
                                            }.Assign(out _primaryContentStack),
                                            new WkProgressSpinner()
                                                .Size(SpinnerSize)
                                                .Center()
                                                .Assign(out _spinner),
                                        },
                                    },
                                    out _primaryEffects
                                )
                                .Assign(out _primaryContainer)
                                .Column(0),
                            new BoxView
                            {
                                WidthRequest = ControlSizes.StrokeThin,
                                VerticalOptions = LayoutOptions.Fill,
                            }
                                .Assign(out _divider)
                                .Column(1),
                            BuildSegment(
                                    new Grid
                                    {
                                        Children =
                                        {
                                            new BoxView { InputTransparent = true, Opacity = 0.0 }
                                                .Fill()
                                                .Assign(out _chevronStateLayer),
                                            new Image
                                            {
                                                Aspect = Aspect.AspectFit,
                                                Source = _chevronIconSource,
                                            }
                                                .Center()
                                                .Assign(out _chevronIconImage),
                                        },
                                    },
                                    out _chevronEffects
                                )
                                .Assign(out _chevronContainer)
                                .Column(2),
                        },
                    },
                }
                    .Padding(0)
                    .Assign(out _pillBorder),
                new WkActionMenu { AnchorView = this, Placement = MenuPlacement }.Assign(out _menu),
            },
        };

        _primaryPointer = new(_primaryContainer, UpdateInteractionState);
        _chevronPointer = new(_chevronContainer, UpdateInteractionState);
        _primaryEffects.TouchUp += OnPrimaryTouchUp;
        _chevronEffects.TouchUp += OnChevronTouchUp;
        _menu.Closed += OnMenuClosed;
        _menu.PropertyChanged += OnMenuPropertyChanged;
        _commandSubscription = new(this, UpdateCommandState);
        _menuItemsSubscription = new(this, UpdateMenuState);
        WkAccessibility.SetDecorative(_primaryStateLayer);
        WkAccessibility.SetDecorative(_primaryIconImage);
        WkAccessibility.SetDecorative(_primaryLabel);
        WkAccessibility.SetDecorative(_chevronStateLayer);
        WkAccessibility.SetDecorative(_chevronIconImage);
        WkAccessibility.SetDecorative(_spinner);
        WkAccessibility.SetDecorative(_divider);
        WkAccessibility.SetSemantics(_chevronEffects, WkUIStrings.Current.MoreOptions);

        ApplySize();
        UpdateCommandState();
        UpdateMenuState();
    }

    /// <summary>
    /// Occurs when the primary action segment is tapped while enabled, not loading, and allowed by <see cref="Command"/>.
    /// </summary>
    /// <remarks>
    /// Raised after <see cref="Command"/> is executed, if assigned.
    /// </remarks>
    public event EventHandler? Clicked;

    /// <summary>
    /// Occurs when the attached <see cref="WkActionMenu"/> closes.
    /// </summary>
    public event EventHandler? MenuClosed;

    /// <summary>
    /// Gets or sets the text label displayed in the primary segment.
    /// </summary>
    [BindableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional Material Symbols Rounded glyph displayed before <see cref="Text"/> in the primary segment.
    /// </summary>
    /// <remarks>
    /// Set to <see langword="null"/> or an empty string to hide the leading icon.
    /// </remarks>
    [BindableProperty]
    public partial string? Glyph { get; set; }

    /// <summary>
    /// Gets or sets the visual emphasis variant applied to both segments and their divider.
    /// </summary>
    [BindableProperty]
    public partial WkButtonVariant Variant { get; set; } = WkButtonVariant.Primary;

    /// <summary>
    /// Gets or sets the size preset controlling height, padding, typography, icon size, and chevron segment width.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets a value indicating whether an inline loading spinner is displayed in the primary segment.
    /// </summary>
    /// <remarks>
    /// While <see langword="true"/>, both segments are disabled, the primary content stack is hidden while preserving width, and any open menu is closed.
    /// </remarks>
    [BindableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the primary segment is tapped.
    /// </summary>
    /// <remarks>
    /// <see cref="ICommand.CanExecute"/> affects only the primary segment; the dropdown chevron remains enabled as long as the control is enabled, not loading, and <see cref="MenuItems"/> is non-empty.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ICommand.CanExecute"/> and <see cref="ICommand.Execute"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets an optional title shown in the dropdown menu header and forwarded as the chevron segment's accessibility description when non-whitespace.
    /// </summary>
    [BindableProperty]
    public partial string? MenuTitle { get; set; }

    /// <summary>
    /// Gets or sets the action items displayed in the anchored dropdown menu.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or empty, the chevron segment is disabled and any open menu is closed.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkActionItem>? MenuItems { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the dropdown menu relative to this control.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement MenuPlacement { get; set; } = WkActionMenuPlacement.Auto;

    /// <summary>
    /// Gets or sets a value indicating whether the anchored dropdown menu is currently open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default. Attempts to open while disabled, loading, or when <see cref="MenuItems"/> is <see langword="null"/> or empty are coerced back to <see langword="false"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsMenuOpen { get; set; }

    /// <summary>
    /// Gets or sets the corner radius applied to the outer joined border.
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
                _primaryIconSource.Glyph = Glyph ?? string.Empty;
                _primaryIconImage.IsVisible = !string.IsNullOrEmpty(Glyph);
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
            case nameof(IsEnabled):
                if (IsLoading || !IsEnabled)
                {
                    _primaryPointer.Reset();
                    _chevronPointer.Reset();
                    if (IsMenuOpen)
                    {
                        SyncMenuOpen(false);
                    }
                }

                UpdateCommandState();
                break;
            case nameof(CommandParameter):
                UpdateCommandState();
                break;
            case nameof(IsMenuOpen):
                if (!_syncingMenuOpen)
                {
                    SyncMenuOpen(IsMenuOpen);
                }

                break;
            case nameof(MenuTitle):
                _menu.Title = MenuTitle;
                WkAccessibility.SetSemantics(
                    _chevronEffects,
                    !string.IsNullOrWhiteSpace(MenuTitle)
                        ? MenuTitle
                        : WkUIStrings.Current.MoreOptions
                );
                break;
            case nameof(MenuItems):
                _menuItemsSubscription.Set(MenuItems);
                _menu.Items = MenuItems;
                UpdateMenuState();
                break;
            case nameof(MenuPlacement):
                _menu.Placement = MenuPlacement;
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    WkAccessibility.ForwardSemantics(
                        this,
                        _primaryEffects,
                        fallbackDescription: Text
                    );
                }

                break;
        }
    }

    private static Grid BuildSegment(View content, out SfEffectsView effects)
    {
        effects = WkToneResources.CreateEffectsView(content).Fill();
        return new Grid { Children = { effects } };
    }

    private void OnPrimaryTouchUp(object? sender, EventArgs e)
    {
        if (!IsPrimaryEffectivelyEnabled())
        {
            UpdateCommandState();
            return;
        }

        Command?.Execute(CommandParameter);

        Clicked?.Invoke(this, EventArgs.Empty);
    }

    private void OnChevronTouchUp(object? sender, EventArgs e)
    {
        if (!IsChevronEffectivelyEnabled())
        {
            return;
        }

        IsMenuOpen = !IsMenuOpen;
    }

    private void OnMenuClosed(object? sender, EventArgs e)
    {
        SyncIsMenuOpenFromMenu(false);
        MenuClosed?.Invoke(this, EventArgs.Empty);
    }

    private void OnMenuPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_syncingMenuOpen && e.PropertyName == nameof(WkActionMenu.IsOpen))
        {
            SyncIsMenuOpenFromMenu(_menu.IsOpen);
        }
    }

    private void SyncMenuOpen(bool open)
    {
        if (open && !IsChevronEffectivelyEnabled())
        {
            SyncIsMenuOpenFromMenu(false);
            return;
        }

        using WkSyncScope _ = new(ref _syncingMenuOpen);
        _menu.IsOpen = open;
        bool effectiveOpen = _menu.IsOpen;
        if (IsMenuOpen != effectiveOpen)
        {
            IsMenuOpen = effectiveOpen;
        }
    }

    private void SyncIsMenuOpenFromMenu(bool open)
    {
        if (IsMenuOpen == open)
        {
            return;
        }

        using WkSyncScope _ = new(ref _syncingMenuOpen);
        IsMenuOpen = open;
    }

    private void UpdateCommandState()
    {
        ApplyLoadingState();
        ApplyVariant();
    }

    private void UpdateMenuState()
    {
        if (MenuItems is not { Count: > 0 } && IsMenuOpen)
        {
            SyncMenuOpen(false);
        }

        ApplyLoadingState();
        ApplyVariant();
    }

    private bool IsPrimaryEffectivelyEnabled()
    {
        return IsEnabled && !IsLoading && _commandSubscription.CanExecute(CommandParameter);
    }

    private bool IsChevronEffectivelyEnabled()
    {
        return IsEnabled && !IsLoading && MenuItems is { Count: > 0 };
    }

    private void ApplySize()
    {
        (double minHeight, double horizontalPadding, Theme.Typography typography, double iconSize) =
            WkButtonVisuals.ResolveMetrics(Size, Variant);

        double chevronWidth = Size switch
        {
            WkSize.Small => SmallChevronWidth,
            WkSize.Large => LargeChevronWidth,
            _ => MediumChevronWidth,
        };

        _pillBorder.MinimumHeightRequest = minHeight;
        _primaryContainer.MinimumHeightRequest = minHeight;
        WkButtonVisuals.ApplyContentStyle(
            _primaryLabel,
            _primaryIconImage,
            _primaryIconSource,
            iconSize,
            typography
        );
        _primaryContentStack.Padding = new Thickness(horizontalPadding, 0.0);

        _chevronContainer.MinimumHeightRequest = minHeight;
        _chevronContainer.WidthRequest = chevronWidth;
        _chevronContainer.MinimumWidthRequest = chevronWidth;
        _chevronIconImage.WidthRequest = iconSize;
        _chevronIconImage.HeightRequest = iconSize;
        _chevronIconSource.Size = iconSize;
    }

    private void ApplyLoadingState()
    {
        bool showSpinner = IsLoading;
        bool primaryEnabled = IsPrimaryEffectivelyEnabled();
        bool chevronEnabled = IsChevronEffectivelyEnabled();

        WkToneResources.SetInteractive(_primaryEffects, primaryEnabled);
        WkToneResources.SetInteractive(_chevronEffects, chevronEnabled);

        _primaryLabel.Text = Text;
        _primaryIconImage.IsVisible = !string.IsNullOrEmpty(Glyph);
        _primaryContentStack.ColumnSpacing =
            !string.IsNullOrEmpty(Glyph) && !string.IsNullOrEmpty(Text) ? Spacings.Space100 : 0.0;
        _primaryContentStack.Opacity = showSpinner ? 0.0 : 1.0;
        _spinner.SetSpinning(showSpinner);
        WkAccessibility.ForwardSemantics(this, _primaryEffects, fallbackDescription: Text);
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

        bool primaryVisuallyDisabled =
            !IsEnabled || !_commandSubscription.CanExecute(CommandParameter);
        bool chevronVisuallyDisabled = !IsEnabled || MenuItems is not { Count: > 0 };
        bool borderVisuallyDisabled = primaryVisuallyDisabled && chevronVisuallyDisabled;

        WkToneResources.SetDynamicStroke(
            _pillBorder,
            borderVisuallyDisabled ? strokeDisabled : strokeNormal,
            strokeThickness
        );
        WkToneResources.SetDynamicBackground(
            _primaryContainer,
            primaryVisuallyDisabled ? bgDisabled : bgNormal
        );
        WkToneResources.SetDynamicBackground(
            _chevronContainer,
            chevronVisuallyDisabled ? bgDisabled : bgNormal
        );

        string primaryFg = primaryVisuallyDisabled ? ColorKeys.OnSurfaceDisabled : fgNormal;
        _primaryLabel.SetDynamicResource(Label.TextColorProperty, primaryFg);
        _primaryIconSource.ColorKey = primaryFg;

        string chevronFg = chevronVisuallyDisabled ? ColorKeys.OnSurfaceDisabled : fgNormal;
        _chevronIconSource.ColorKey = chevronFg;

        _spinner.SetColorKey(primaryFg);
        _primaryStateLayer.SetDynamicResource(BoxView.ColorProperty, fgNormal);
        _chevronStateLayer.SetDynamicResource(BoxView.ColorProperty, fgNormal);
        _ = WkToneResources.ApplyEffectsBrushes(_primaryEffects, fgNormal);
        _ = WkToneResources.ApplyEffectsBrushes(_chevronEffects, fgNormal);

        string dividerColorKey =
            Variant == WkButtonVariant.Outlined
                ? borderVisuallyDisabled
                    ? ColorKeys.OutlineDisabled
                    : ColorKeys.OutlineVariant
                : borderVisuallyDisabled
                    ? ColorKeys.OnSurfaceDisabled
                    : Variant == WkButtonVariant.Ghost
                        ? ColorKeys.OutlineVariant
                        : fgNormal;
        _divider.SetDynamicResource(BoxView.ColorProperty, dividerColorKey);
        _divider.Opacity = Variant is WkButtonVariant.Outlined or WkButtonVariant.Ghost
            ? 1.0
            : DividerOpacity;

        UpdateInteractionState();
    }

    private void UpdateInteractionState()
    {
        bool primaryEnabled = IsPrimaryEffectivelyEnabled();
        if (!primaryEnabled)
        {
            _primaryPointer.Reset();
        }

        bool chevronEnabled = IsChevronEffectivelyEnabled();
        if (!chevronEnabled)
        {
            _chevronPointer.Reset();
        }

        _primaryStateLayer.Opacity = _primaryPointer.ResolveOpacity(primaryEnabled);
        _chevronStateLayer.Opacity = _chevronPointer.ResolveOpacity(chevronEnabled);

        if (Variant == WkButtonVariant.Outlined && (primaryEnabled || chevronEnabled))
        {
            bool highlighted =
                ((_primaryPointer.IsHovered || _primaryPointer.IsPressed) && primaryEnabled)
                || ((_chevronPointer.IsHovered || _chevronPointer.IsPressed) && chevronEnabled);
            WkToneResources.SetDynamicStroke(
                _pillBorder,
                highlighted ? ColorKeys.Outline : ColorKeys.OutlineVariant
            );
        }
    }
}
