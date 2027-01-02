using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Dual-list shuttle transferring <see cref="WkOption"/> items between <see cref="AvailableItems"/> and <see cref="SelectedItems"/> with optional search filtering and responsive stacking on compact screens.
/// Use <see cref="Inputs.WkCheckBoxGroup"/> for smaller single-column multi-select lists.
/// </summary>
public sealed partial class WkTransferList : ContentView
{
    private const double DefaultListHeight = 260.0;
    private const string DragValueKey = "WkTransferList.Value";
    private const string DragSourceKey = "WkTransferList.Source";
    private const string SourceAvailable = "Available";
    private const string SourceSelected = "Selected";

    private readonly Grid _root = new()
    {
        RowSpacing = Spacings.Space150,
        ColumnSpacing = Spacings.Space150,
    };
    private readonly Border _availablePane;
    private readonly Border _selectedPane;
    private readonly WkLabel _availableTitleLabel;
    private readonly WkLabel _selectedTitleLabel;
    private readonly WkBadge _availableBadge;
    private readonly WkBadge _selectedBadge;
    private readonly WkSearchField _availableSearch;
    private readonly WkSearchField _selectedSearch;
    private readonly ScrollView _availableScroll;
    private readonly ScrollView _selectedScroll;
    private readonly VerticalStackLayout _availableStack = new() { Spacing = 0.0 };
    private readonly VerticalStackLayout _selectedStack = new() { Spacing = 0.0 };
    private readonly StackLayout _controlsStack = new()
    {
        Spacing = Spacings.Space75,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };
    private readonly WkIconButton _moveRightButton;
    private readonly WkIconButton _moveAllRightButton;
    private readonly WkIconButton _moveLeftButton;
    private readonly WkIconButton _moveAllLeftButton;
    private readonly HashSet<string> _pendingAvailable = [];
    private readonly HashSet<string> _pendingSelected = [];
    private readonly WkCollectionSubscription _availableSubscription;
    private readonly WkCollectionSubscription _selectedSubscription;
    private bool _isCompact;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTransferList"/> class.
    /// </summary>
    public WkTransferList()
    {
        _availablePane = CreatePane(
            out _availableTitleLabel,
            out _availableBadge,
            out _availableSearch,
            out _availableScroll,
            _availableStack
        );
        _selectedPane = CreatePane(
            out _selectedTitleLabel,
            out _selectedBadge,
            out _selectedSearch,
            out _selectedScroll,
            _selectedStack
        );

        _availableSearch.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                RebuildAvailableList();
            }
        };
        _selectedSearch.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                RebuildSelectedList();
            }
        };

        AttachDropTarget(_selectedPane, expectedSource: SourceAvailable, toSelected: true);
        AttachDropTarget(_availablePane, expectedSource: SourceSelected, toSelected: false);
        Unloaded += (_, _) => ResetPaneStrokes();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                ResetPaneStrokes();
            }
        };

        _moveRightButton = CreateTransferButton(
            MaterialGlyphs.ChevronRight,
            WkUIStrings.Current.MoveRight,
            () => TransferSelected(toSelected: true)
        );
        _moveAllRightButton = CreateTransferButton(
            MaterialGlyphs.KeyboardDoubleArrowRight,
            WkUIStrings.Current.MoveAllRight,
            () => TransferAll(toSelected: true)
        );
        _moveLeftButton = CreateTransferButton(
            MaterialGlyphs.ChevronLeft,
            WkUIStrings.Current.MoveLeft,
            () => TransferSelected(toSelected: false)
        );
        _moveAllLeftButton = CreateTransferButton(
            MaterialGlyphs.KeyboardDoubleArrowLeft,
            WkUIStrings.Current.MoveAllLeft,
            () => TransferAll(toSelected: false)
        );

        _controlsStack.Children.Add(_moveRightButton);
        _controlsStack.Children.Add(_moveAllRightButton);
        _controlsStack.Children.Add(_moveLeftButton);
        _controlsStack.Children.Add(_moveAllLeftButton);

        _root.Children.Add(_availablePane);
        _root.Children.Add(_controlsStack);
        _root.Children.Add(_selectedPane);
        Content = _root;

        _availableSubscription = new(this, RebuildAvailableList);
        _selectedSubscription = new(this, RebuildSelectedList);

        SizeChanged += (_, _) => UpdateResponsiveLayout();
        ApplyListHeight();
        UpdateTitles();
        UpdateResponsiveLayout();
        RebuildAvailableList();
        RebuildSelectedList();
    }

    /// <summary>
    /// Occurs after one or more items are transferred between <see cref="AvailableItems"/> and <see cref="SelectedItems"/>.
    /// </summary>
    public event EventHandler? ItemsTransferred;

    /// <summary>
    /// Gets or sets the source options displayed in the available pane.
    /// </summary>
    /// <remarks>Defaults to two-way binding. Transfers replace this property with a new list instance. Supports collection change notifications when implementing <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkOption>? AvailableItems { get; set; }

    /// <summary>
    /// Gets or sets the options displayed in the selected pane.
    /// </summary>
    /// <remarks>Defaults to two-way binding. Transfers replace this property with a new list instance. Supports collection change notifications when implementing <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkOption>? SelectedItems { get; set; }

    /// <summary>
    /// Gets or sets the header title displayed for the available pane.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/> or whitespace.</remarks>
    [BindableProperty]
    public partial string? AvailableTitle { get; set; }

    /// <summary>
    /// Gets or sets the header title displayed for the selected pane.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/> or whitespace.</remarks>
    [BindableProperty]
    public partial string? SelectedTitle { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether search filter inputs are visible in both panes.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>.</remarks>
    [BindableProperty]
    public partial bool ShowSearch { get; set; } = true;

    /// <summary>
    /// Gets or sets the scrollable viewport height, in device-independent units, for each list pane.
    /// </summary>
    /// <remarks>Defaults to <c>260</c> dp. Non-finite values or values less than or equal to zero fall back to <c>260</c> dp.</remarks>
    [BindableProperty]
    public partial double ListHeight { get; set; } = DefaultListHeight;

    /// <summary>
    /// Gets or sets a value indicating whether items can be dragged and dropped between panes.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>. Dragging a checked item transfers all currently checked items in that pane.</remarks>
    [BindableProperty]
    public partial bool IsDragDropEnabled { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(AvailableItems):
                _availableSubscription.Set(AvailableItems);
                RebuildAvailableList();
                break;
            case nameof(SelectedItems):
                _selectedSubscription.Set(SelectedItems);
                RebuildSelectedList();
                break;
            case nameof(AvailableTitle):
            case nameof(SelectedTitle):
                UpdateTitles();
                break;
            case nameof(ShowSearch):
                _availableSearch.IsVisible = ShowSearch;
                _selectedSearch.IsVisible = ShowSearch;
                break;
            case nameof(ListHeight):
                ApplyListHeight();
                break;
            case nameof(IsDragDropEnabled):
                RebuildAvailableList();
                RebuildSelectedList();
                break;
            case nameof(IsEnabled):
                _availableSearch.IsEnabled = IsEnabled;
                _selectedSearch.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    ResetPaneStrokes();
                }

                RebuildAvailableList();
                RebuildSelectedList();
                break;
        }
    }

    private static WkIconButton CreateTransferButton(string glyph, string semantics, Action onClick)
    {
        WkIconButton button = new()
        {
            Glyph = glyph,
            Variant = WkIconButtonVariant.Tonal,
            Size = WkSize.Small,
        };
        WkAccessibility.SetSemantics(button, semantics);
        button.Clicked += (_, _) => onClick();
        return button;
    }

    private static Border CreatePane(
        out WkLabel titleLabel,
        out WkBadge countBadge,
        out WkSearchField searchField,
        out ScrollView scrollView,
        VerticalStackLayout listStack
    )
    {
        titleLabel = new WkLabel
        {
            Variant = WkLabelVariant.TitleSmall,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
        };
        countBadge = new WkBadge { Tone = WkTone.Secondary };
        searchField = new WkSearchField { Placeholder = WkUIStrings.Current.SearchPlaceholder };
        scrollView = new ScrollView { Content = listStack };

        Grid header = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                titleLabel.CenterVertical().Column(0),
                countBadge.CenterVertical().Column(1),
            },
        };

        return new Border
        {
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            StrokeThickness = ControlSizes.StrokeThin,
            Padding = new Thickness(Spacings.Space150),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children = { header, searchField, scrollView },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
    }

    private static void PrunePending(HashSet<string> pending, IReadOnlyList<WkOption>? source)
    {
        if (pending.Count == 0)
        {
            return;
        }

        HashSet<string> present = [];
        if (source is not null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                _ = present.Add(source[i].Value);
            }
        }

        pending.IntersectWith(present);
    }

    private void UpdateTitles()
    {
        _availableTitleLabel.Text = string.IsNullOrWhiteSpace(AvailableTitle)
            ? WkUIStrings.Current.Available
            : AvailableTitle;
        _selectedTitleLabel.Text = string.IsNullOrWhiteSpace(SelectedTitle)
            ? WkUIStrings.Current.SelectedItems
            : SelectedTitle;
    }

    private void ApplyListHeight()
    {
        double height =
            double.IsFinite(ListHeight) && ListHeight > 0.0 ? ListHeight : DefaultListHeight;
        _availableScroll.HeightRequest = height;
        _selectedScroll.HeightRequest = height;
    }

    private void UpdateResponsiveLayout()
    {
        bool compact = Width is > 0.0 and < WkBreakpoints.Medium;
        if (_root.RowDefinitions.Count > 0 && compact == _isCompact)
        {
            return;
        }

        _isCompact = compact;
        _root.ColumnDefinitions.Clear();
        _root.RowDefinitions.Clear();

        if (compact)
        {
            _root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(_availablePane, 0);
            Grid.SetColumn(_availablePane, 0);
            Grid.SetRow(_controlsStack, 1);
            Grid.SetColumn(_controlsStack, 0);
            Grid.SetRow(_selectedPane, 2);
            Grid.SetColumn(_selectedPane, 0);
            _controlsStack.Orientation = StackOrientation.Horizontal;
            _moveRightButton.Glyph = MaterialGlyphs.ArrowDownward;
            _moveLeftButton.Glyph = MaterialGlyphs.ArrowUpward;
        }
        else
        {
            _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Grid.SetRow(_availablePane, 0);
            Grid.SetColumn(_availablePane, 0);
            Grid.SetRow(_controlsStack, 0);
            Grid.SetColumn(_controlsStack, 1);
            Grid.SetRow(_selectedPane, 0);
            Grid.SetColumn(_selectedPane, 2);
            _controlsStack.Orientation = StackOrientation.Vertical;
            _moveRightButton.Glyph = MaterialGlyphs.ChevronRight;
            _moveLeftButton.Glyph = MaterialGlyphs.ChevronLeft;
        }
    }

    private void RebuildAvailableList()
    {
        PrunePending(_pendingAvailable, AvailableItems);
        BuildList(
            _availableStack,
            _availableBadge,
            AvailableItems,
            _availableSearch.Text,
            _pendingAvailable,
            isAvailableList: true
        );
        UpdateTransferButtons();
    }

    private void RebuildSelectedList()
    {
        PrunePending(_pendingSelected, SelectedItems);
        BuildList(
            _selectedStack,
            _selectedBadge,
            SelectedItems,
            _selectedSearch.Text,
            _pendingSelected,
            isAvailableList: false
        );
        UpdateTransferButtons();
    }

    private void BuildList(
        VerticalStackLayout stack,
        WkBadge badge,
        IReadOnlyList<WkOption>? items,
        string? query,
        HashSet<string> pending,
        bool isAvailableList
    )
    {
        stack.Children.Clear();
        int totalCount = items?.Count ?? 0;
        badge.Text = totalCount.ToString(System.Globalization.CultureInfo.InvariantCulture);

        if (items is not { Count: > 0 })
        {
            return;
        }

        string sourceTag = isAvailableList ? SourceAvailable : SourceSelected;
        for (int i = 0; i < items.Count; i++)
        {
            WkOption option = items[i];
            if (!option.MatchesQuery(query))
            {
                continue;
            }

            WkCheckBox checkBox = new()
            {
                Label = option.Label,
                Subtitle = option.Subtitle,
                IsChecked = pending.Contains(option.Value),
                IsEnabled = IsEnabled,
            };
            checkBox.CheckedChanged += (_, isChecked) =>
            {
                _ = isChecked ? pending.Add(option.Value) : pending.Remove(option.Value);

                UpdateTransferButtons();
            };
            if (IsEnabled && IsDragDropEnabled)
            {
                DragGestureRecognizer drag = new() { CanDrag = true };
                drag.DragStarting += (_, e) =>
                {
                    e.Data.Text = option.Value;
                    e.Data.Properties[DragValueKey] = option.Value;
                    e.Data.Properties[DragSourceKey] = sourceTag;
                    checkBox.Opacity = 0.6;
                };
                drag.DropCompleted += (_, _) => checkBox.Opacity = 1.0;
                checkBox.GestureRecognizers.Add(drag);
            }

            stack.Children.Add(checkBox);
        }
    }

    private void AttachDropTarget(Border pane, string expectedSource, bool toSelected)
    {
        DropGestureRecognizer drop = new() { AllowDrop = true };
        drop.DragOver += (_, e) =>
        {
            bool valid =
                IsEnabled
                && IsDragDropEnabled
                && e.Data.Properties.TryGetValue(DragSourceKey, out object? srcObj)
                && srcObj is string src
                && string.Equals(src, expectedSource, StringComparison.Ordinal);
            if (valid)
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                WkToneResources.SetDynamicStroke(
                    pane,
                    ColorKeys.Primary,
                    ControlSizes.StrokeMedium
                );
            }
            else
            {
                e.AcceptedOperation = DataPackageOperation.None;
            }
        };
        drop.DragLeave += (_, _) =>
            WkToneResources.SetDynamicStroke(pane, ColorKeys.OutlineVariant);
        drop.Drop += (_, e) =>
        {
            WkToneResources.SetDynamicStroke(pane, ColorKeys.OutlineVariant);
            if (
                IsEnabled
                && IsDragDropEnabled
                && e.Data.Properties.TryGetValue(DragSourceKey, out object? srcObj)
                && srcObj is string src
                && string.Equals(src, expectedSource, StringComparison.Ordinal)
                && e.Data.Properties.TryGetValue(DragValueKey, out object? valObj)
                && valObj is string value
            )
            {
                TransferFromDrag(value, toSelected);
            }
        };
        pane.GestureRecognizers.Add(drop);
    }

    private void ResetPaneStrokes()
    {
        WkToneResources.SetDynamicStroke(_availablePane, ColorKeys.OutlineVariant);
        WkToneResources.SetDynamicStroke(_selectedPane, ColorKeys.OutlineVariant);
    }

    private void TransferFromDrag(string value, bool toSelected)
    {
        if (!IsEnabled)
        {
            return;
        }

        HashSet<string> pending = toSelected ? _pendingAvailable : _pendingSelected;
        if (pending.Contains(value))
        {
            TransferSelected(toSelected);
            return;
        }

        List<WkOption> source = [.. (toSelected ? AvailableItems : SelectedItems) ?? []];
        List<WkOption> target = [.. (toSelected ? SelectedItems : AvailableItems) ?? []];
        List<WkOption> remaining = [];
        bool moved = false;
        for (int i = 0; i < source.Count; i++)
        {
            WkOption item = source[i];
            if (!moved && string.Equals(item.Value, value, StringComparison.Ordinal))
            {
                target.Add(item);
                moved = true;
            }
            else
            {
                remaining.Add(item);
            }
        }

        if (!moved)
        {
            return;
        }

        if (toSelected)
        {
            AvailableItems = remaining;
            SelectedItems = target;
        }
        else
        {
            SelectedItems = remaining;
            AvailableItems = target;
        }

        ItemsTransferred?.Invoke(this, EventArgs.Empty);
    }

    private void TransferSelected(bool toSelected)
    {
        if (!IsEnabled)
        {
            return;
        }

        HashSet<string> pending = toSelected ? _pendingAvailable : _pendingSelected;
        if (pending.Count == 0)
        {
            return;
        }

        List<WkOption> source = [.. (toSelected ? AvailableItems : SelectedItems) ?? []];
        List<WkOption> target = [.. (toSelected ? SelectedItems : AvailableItems) ?? []];

        List<WkOption> remaining = [];
        bool movedAny = false;
        for (int i = 0; i < source.Count; i++)
        {
            WkOption item = source[i];
            if (pending.Contains(item.Value))
            {
                target.Add(item);
                movedAny = true;
            }
            else
            {
                remaining.Add(item);
            }
        }

        if (!movedAny)
        {
            return;
        }

        pending.Clear();
        if (toSelected)
        {
            AvailableItems = remaining;
            SelectedItems = target;
        }
        else
        {
            SelectedItems = remaining;
            AvailableItems = target;
        }

        ItemsTransferred?.Invoke(this, EventArgs.Empty);
    }

    private void TransferAll(bool toSelected)
    {
        if (!IsEnabled)
        {
            return;
        }

        List<WkOption> source = [.. (toSelected ? AvailableItems : SelectedItems) ?? []];
        if (source.Count == 0)
        {
            return;
        }

        List<WkOption> target = [.. (toSelected ? SelectedItems : AvailableItems) ?? []];
        target.AddRange(source);

        _pendingAvailable.Clear();
        _pendingSelected.Clear();
        if (toSelected)
        {
            AvailableItems = [];
            SelectedItems = target;
        }
        else
        {
            SelectedItems = [];
            AvailableItems = target;
        }

        ItemsTransferred?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateTransferButtons()
    {
        _moveRightButton.IsEnabled = IsEnabled && _pendingAvailable.Count > 0;
        _moveAllRightButton.IsEnabled = IsEnabled && (AvailableItems?.Count ?? 0) > 0;
        _moveLeftButton.IsEnabled = IsEnabled && _pendingSelected.Count > 0;
        _moveAllLeftButton.IsEnabled = IsEnabled && (SelectedItems?.Count ?? 0) > 0;
    }
}
