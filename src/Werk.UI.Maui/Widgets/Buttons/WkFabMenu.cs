using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Buttons;

/// <summary>
/// Expandable speed-dial <see cref="WkFab"/> revealing a stack of <see cref="WkActionItem"/> actions over an optional scrim and <see cref="HostContent"/>.
/// Use <see cref="WkFab"/> for single floating actions and <see cref="WkActionMenu"/> for anchor-positioned menus.
/// </summary>
public sealed partial class WkFabMenu : ContentView
{
    private const int PillElevationLevel = 2;

    private readonly Grid _rootGrid;
    private readonly ContentView _hostSlot;
    private readonly BoxView _scrim;
    private readonly VerticalStackLayout _actionsStack;
    private readonly WkFab _mainFab;
    private readonly WkCollectionSubscription _itemsSubscription;
    private bool _syncingOpen;
    private bool _actionsDirty = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkFabMenu"/> class in a closed state.
    /// </summary>
    public WkFabMenu()
    {
        CascadeInputTransparent = false;

        Content = new Grid
        {
            CascadeInputTransparent = false,
            Children =
            {
                new ContentView().IsVisible(false).Assign(out _hostSlot),
                new BoxView { IsVisible = false, InputTransparent = true }
                    .DynamicResource(BoxView.ColorProperty, ColorKeys.ScrimOverlay)
                    .Assign(out _scrim),
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space150,
                    Margin = new Thickness(Spacings.Space200),
                    CascadeInputTransparent = false,
                    InputTransparent = true,
                    Children =
                    {
                        new VerticalStackLayout
                        {
                            Spacing = Spacings.Space100,
                            HorizontalOptions = LayoutOptions.End,
                            IsVisible = false,
                            CascadeInputTransparent = false,
                            InputTransparent = true,
                        }.Assign(out _actionsStack),
                        new WkFab { Glyph = MaterialGlyphs.Add }.Assign(out _mainFab),
                    },
                }
                    .End()
                    .Bottom(),
            },
        }.Assign(out _rootGrid);

        TapGestureRecognizer scrimTap = new();
        scrimTap.Tapped += OnScrimTapped;
        _scrim.GestureRecognizers.Add(scrimTap);

        _mainFab.Clicked += OnMainFabClicked;
        _itemsSubscription = new(this, MarkActionsDirty);

        ApplyOpenState();
    }

    /// <summary>
    /// Occurs when <see cref="IsOpen"/> transitions from <see langword="true"/> to <see langword="false"/>.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets optional content hosted behind the scrim and floating action stack.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> and the scrim is hidden, the menu container becomes input-transparent so pointer events pass through to sibling content.
    /// </remarks>
    [BindableProperty]
    public partial View? HostContent { get; set; }

    /// <summary>
    /// Gets or sets the Material Symbols Rounded glyph displayed on the primary FAB while the menu is closed.
    /// </summary>
    [BindableProperty]
    public partial string Glyph { get; set; } = MaterialGlyphs.Add;

    /// <summary>
    /// Gets or sets the Material Symbols Rounded glyph displayed on the primary FAB while the menu is open.
    /// </summary>
    [BindableProperty]
    public partial string CloseGlyph { get; set; } = MaterialGlyphs.Close;

    /// <summary>
    /// Gets or sets the speed-dial action items displayed above the primary FAB when expanded.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> entries are ignored. Items without a glyph fall back to <see cref="MaterialGlyphs.Add"/>. Changes to observable collections rebuild the stack or close the menu when empty.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkActionItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the speed-dial action stack is expanded.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default. Attempts to open while disabled or when <see cref="Items"/> is <see langword="null"/> or empty are coerced back to <see langword="false"/>.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnIsOpenChanged)
    )]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a dismissible scrim overlay is displayed behind the expanded action stack.
    /// </summary>
    [BindableProperty]
    public partial bool ShowScrim { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(HostContent):
                _hostSlot.Content = HostContent;
                _hostSlot.IsVisible = HostContent is not null;
                UpdateInputTransparency();
                break;
            case nameof(Glyph):
            case nameof(CloseGlyph):
                _mainFab.Glyph = IsOpen ? CloseGlyph : Glyph;
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                MarkActionsDirty();
                break;
            case nameof(ShowScrim):
                UpdateInputTransparency();
                break;
            case nameof(IsEnabled):
                _mainFab.IsEnabled = IsEnabled;
                if (!IsEnabled && IsOpen)
                {
                    IsOpen = false;
                }

                MarkActionsDirty();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    WkAccessibility.ForwardSemantics(this, _mainFab);
                }

                break;
        }
    }

    private static void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not WkFabMenu menu || menu._syncingOpen || newValue is not bool open)
        {
            return;
        }

        if (!open)
        {
            menu.ApplyOpenState();
            if (oldValue is true)
            {
                menu.Closed?.Invoke(menu, EventArgs.Empty);
            }

            return;
        }

        if (!menu.IsEnabled || menu.Items is not { Count: > 0 })
        {
            menu.SetOpenSilently(false);
            menu.ApplyOpenState();
            return;
        }

        if (menu._actionsDirty)
        {
            menu.RebuildActions();
        }

        menu.ApplyOpenState();
    }

    private void SetOpenSilently(bool open)
    {
        using WkSyncScope _ = new(ref _syncingOpen);
        IsOpen = open;
    }

    private void OnMainFabClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled || Items is not { Count: > 0 })
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnScrimTapped(object? sender, TappedEventArgs e)
    {
        if (IsOpen)
        {
            IsOpen = false;
        }
    }

    private void MarkActionsDirty()
    {
        _actionsDirty = true;
        if (Items is not { Count: > 0 } && IsOpen)
        {
            IsOpen = false;
            return;
        }

        if (IsOpen)
        {
            RebuildActions();
        }
    }

    private void RebuildActions()
    {
        _actionsStack.Children.Clear();
        _actionsDirty = false;

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        foreach (WkActionItem? item in items)
        {
            if (item is not null)
            {
                _actionsStack.Children.Add(BuildActionRow(item));
            }
        }
    }

    private Grid BuildActionRow(WkActionItem item)
    {
        bool itemEnabled =
            IsEnabled
            && item.IsEnabled
            && (item.Command is null || item.Command.CanExecute(item.CommandParameter));

        void ExecuteItem()
        {
            if (!IsEnabled || !item.IsEnabled)
            {
                return;
            }

            if (item.Command is not null && !item.Command.CanExecute(item.CommandParameter))
            {
                return;
            }

            IsOpen = false;
            item.Action?.Invoke();
            item.Command.TryExecute(item.CommandParameter);
        }

        string? semantics = WkAccessibility.JoinParts(item.Label, item.Subtitle);
        WkLabel pillLabel = new()
        {
            Text = item.Label,
            Variant = WkLabelVariant.LabelLarge,
            Tone = item.Tone,
            IsEnabled = itemEnabled,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        WkAccessibility.SetDecorative(pillLabel);

        Border labelPill = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Content = new WkPressable
            {
                CornerRadius = new CornerRadius(CornerRadii.Small),
                ContentPadding = new Thickness(Spacings.Space150, Spacings.Space75),
                IsEnabled = itemEnabled,
                BodyContent = pillLabel,
            }.Invoke(pressable =>
            {
                WkAccessibility.SetSemantics(pressable, semantics);
                pressable.Clicked += (_, _) => ExecuteItem();
            }),
        }
            .Padding(0)
            .End()
            .CenterVertical()
            .DynamicResources(
                (
                    BackgroundColorProperty,
                    itemEnabled ? ColorKeys.SurfaceContainerHigh : ColorKeys.SurfaceContainer
                ),
                (
                    Border.StrokeProperty,
                    itemEnabled ? ColorKeys.OutlineVariant : ColorKeys.OutlineDisabled
                )
            );
        WkElevation.SetLevel(labelPill, itemEnabled ? PillElevationLevel : 0);

        WkIconButton actionButton = new()
        {
            Variant = WkIconButtonVariant.Filled,
            Size = WkSize.Medium,
            Glyph = string.IsNullOrEmpty(item.Glyph) ? MaterialGlyphs.Add : item.Glyph,
            Tone = item.Tone == WkTone.Default ? WkTone.Primary : item.Tone,
            IsEnabled = itemEnabled,
        };
        WkAccessibility.SetSemantics(actionButton, semantics);
        actionButton.Clicked += (_, _) => ExecuteItem();

        return new Grid
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            HorizontalOptions = LayoutOptions.End,
            CascadeInputTransparent = false,
            InputTransparent = true,
            Children = { labelPill.Column(0), actionButton.Column(1) },
        };
    }

    private void ApplyOpenState()
    {
        _mainFab.Glyph = IsOpen ? CloseGlyph : Glyph;
        _actionsStack.IsVisible = IsOpen;
        UpdateInputTransparency();
    }

    private void UpdateInputTransparency()
    {
        bool scrimVisible = IsOpen && ShowScrim;
        bool blockHost = scrimVisible;
        bool rootTransparent = HostContent is null && !blockHost;
        InputTransparent = rootTransparent;
        _rootGrid.InputTransparent = rootTransparent;

        _scrim.IsVisible = scrimVisible;
        _scrim.InputTransparent = !scrimVisible;
    }
}
