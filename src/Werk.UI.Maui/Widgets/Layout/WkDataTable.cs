using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Sortable, optionally selectable tabular view built from <see cref="WkDataColumn"/> definitions inside a <see cref="CollectionView"/>, supporting <see cref="WkDataTableSortDirection"/> cycling, tri-state <see cref="Inputs.WkCheckBox"/> selection, and row taps.
/// Use <see cref="WkSection"/> with <see cref="WkListRow"/> for simple stacked lists.
/// </summary>
public sealed partial class WkDataTable : ContentView
{
    private const double HeaderMinHeight = 44.0;
    private const double RowMinHeight = 44.0;

    private readonly Grid _headerGrid;
    private readonly WkSearchField _filterField;
    private readonly WkDivider _filterDivider;
    private readonly CollectionView _collectionView;
    private readonly ContentView _emptyView;
    private readonly WkLabel _emptyLabel;
    private readonly WkCollectionSubscription _columnsSubscription;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedItemsSubscription;
    private readonly HashSet<object> _selectedSet = [];
    private readonly List<(
        string Key,
        string Header,
        WkLabel HeaderLabel,
        WkPressable? Pressable,
        WkIcon SortIcon
    )> _headerColumns = [];

    private List<object> _sortedItems = [];
    private WkCheckBox? _selectAllCheckBox;
    private bool _syncingSelection;
    private bool _syncingSort;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDataTable"/> class.
    /// </summary>
    public WkDataTable()
    {
        _filterField = new WkSearchField
        {
            Placeholder = WkUIStrings.Current.FilterTablePlaceholder,
            Margin = new Thickness(Spacings.Space150, Spacings.Space100),
            IsVisible = false,
        };
        _filterField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                if (!string.Equals(FilterText, _filterField.Text, StringComparison.Ordinal))
                {
                    FilterText = _filterField.Text;
                }
            }
        };
        _filterDivider = new WkDivider { IsVisible = false };

        Content = new WkCard
        {
            Variant = WkCardVariant.Outlined,
            Content = new Grid
            {
                RowSpacing = 0.0,
                RowDefinitions = GridRowsColumns.Rows.Define(
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Star
                ),
                Children =
                {
                    _filterField.Row(0),
                    _filterDivider.Row(1),
                    new Grid
                    {
                        MinimumHeightRequest = HeaderMinHeight,
                        ColumnSpacing = Spacings.Space100,
                        Padding = new Thickness(Spacings.Space100, 0.0),
                    }
                        .DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerLow)
                        .Assign(out _headerGrid)
                        .Row(2),
                    new WkDivider().Row(3),
                    new Grid
                    {
                        Children =
                        {
                            new CollectionView
                            {
                                SelectionMode = SelectionMode.None,
                                ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems,
                                MinimumHeightRequest = 0.0,
                            }.Assign(out _collectionView),
                            new ContentView
                            {
                                Padding = new Thickness(Spacings.Space200, Spacings.Space300),
                                IsVisible = false,
                                Content = new WkLabel
                                {
                                    Variant = WkLabelVariant.BodyMedium,
                                    Tone = WkTone.Muted,
                                    HorizontalTextAlignment = TextAlignment.Center,
                                }
                                    .Center()
                                    .Assign(out _emptyLabel),
                            }
                                .IsVisible(false)
                                .Assign(out _emptyView),
                        },
                    }.Row(4),
                },
            },
        }.Padding(0);

        _columnsSubscription = new(this, OnColumnsChanged);
        _itemsSubscription = new(this, OnItemsChanged);
        _selectedItemsSubscription = new(this, SyncSelectionFromProperty);

        ApplyBodySizing();
        ApplyEmptyState();
    }

    /// <summary>
    /// Occurs when an enabled data row is tapped.
    /// </summary>
    public event EventHandler<object>? RowClicked;

    /// <summary>
    /// Occurs when the set of selected rows changes from user interaction, external <see cref="SelectedItems"/> updates, or item removal.
    /// </summary>
    public event EventHandler<IReadOnlyList<object>>? SelectionChanged;

    /// <summary>
    /// Occurs when <see cref="SortColumnKey"/> or <see cref="SortDirection"/> changes from header clicks or property updates.
    /// </summary>
    public event EventHandler<(string? ColumnKey, WkDataTableSortDirection Direction)>? SortChanged;

    private event Action? RowVisualsInvalidated;

    /// <summary>
    /// Gets or sets the column definitions that describe headers, widths, cell content, sorting, and filtering.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkDataColumn>? Columns { get; set; }

    /// <summary>
    /// Gets or sets the source rows displayed by the table.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. <see langword="null"/> entries are excluded, and stale entries are pruned from <see cref="SelectedItems"/>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<object>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether row selection checkboxes and the tri-state select-all header checkbox are shown.
    /// </summary>
    [BindableProperty]
    public partial bool AllowSelection { get; set; }

    /// <summary>
    /// Gets or sets the currently selected row items.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<object>? SelectedItems { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="WkDataColumn.Key"/> of the column currently used for sorting, or <see langword="null"/> when unsorted.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? SortColumnKey { get; set; }

    /// <summary>
    /// Gets or sets the active sort direction applied to <see cref="SortColumnKey"/>.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Clicking a sortable header cycles <see cref="WkDataTableSortDirection.None"/>, <see cref="WkDataTableSortDirection.Ascending"/>, and <see cref="WkDataTableSortDirection.Descending"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial WkDataTableSortDirection SortDirection { get; set; }

    /// <summary>
    /// Gets or sets the message displayed when there are no visible rows.
    /// </summary>
    /// <remarks>
    /// The empty state view is hidden when this value is <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets the maximum height, in device-independent units, for the scrollable table body.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="double.PositiveInfinity"/>. Non-positive or non-finite values clear the maximum height constraint.
    /// </remarks>
    [BindableProperty]
    public partial double MaxBodyHeight { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// Gets or sets a value indicating whether the search filter bar is displayed above the column headers.
    /// </summary>
    /// <remarks>
    /// Setting this property to <see langword="false"/> clears any non-empty <see cref="FilterText"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowFilter { get; set; }

    /// <summary>
    /// Gets or sets the case-insensitive substring query used to filter visible rows across column text selectors and item <see cref="object.ToString"/> fallback values.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="string.Empty"/> and uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text displayed in the filter search field.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.FilterTablePlaceholder"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? FilterPlaceholder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether all rows share a uniform measured height for improved scrolling performance.
    /// </summary>
    /// <remarks>
    /// Switches the internal <see cref="StructuredItemsView.ItemSizingStrategy"/> between <see cref="ItemSizingStrategy.MeasureFirstItem"/> and <see cref="ItemSizingStrategy.MeasureAllItems"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool UseUniformRowHeight { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether odd-indexed unselected rows receive alternating tonal background shading.
    /// </summary>
    [BindableProperty]
    public partial bool ShowStripedRows { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Columns):
                _columnsSubscription.Set(Columns);
                OnColumnsChanged();
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                OnItemsChanged();
                break;
            case nameof(AllowSelection):
                RebuildHeader();
                RebuildItemTemplate();
                UpdateHeaderCheckBoxState();
                break;
            case nameof(SelectedItems):
                _selectedItemsSubscription.Set(SelectedItems);
                if (!_syncingSelection)
                {
                    SyncSelectionFromProperty();
                }

                break;
            case nameof(SortColumnKey):
            case nameof(SortDirection):
                if (!_syncingSort)
                {
                    ApplySortAndNotify();
                }

                break;
            case nameof(EmptyText):
                ApplyEmptyState();
                break;
            case nameof(MaxBodyHeight):
                ApplyBodySizing();
                break;
            case nameof(ShowFilter):
                _filterField.IsVisible = ShowFilter;
                _filterDivider.IsVisible = ShowFilter;
                if (!ShowFilter && !string.IsNullOrEmpty(FilterText))
                {
                    FilterText = string.Empty;
                }

                break;
            case nameof(FilterText):
                if (
                    !string.Equals(
                        _filterField.Text,
                        FilterText ?? string.Empty,
                        StringComparison.Ordinal
                    )
                )
                {
                    _filterField.Text = FilterText ?? string.Empty;
                }

                ApplySortedItems();
                break;
            case nameof(FilterPlaceholder):
                _filterField.Placeholder = string.IsNullOrWhiteSpace(FilterPlaceholder)
                    ? WkUIStrings.Current.FilterTablePlaceholder
                    : FilterPlaceholder;
                break;
            case nameof(UseUniformRowHeight):
                _collectionView.ItemSizingStrategy = UseUniformRowHeight
                    ? ItemSizingStrategy.MeasureFirstItem
                    : ItemSizingStrategy.MeasureAllItems;
                break;
            case nameof(ShowStripedRows):
                RowVisualsInvalidated?.Invoke();
                break;
            case nameof(IsEnabled):
                _filterField.IsEnabled = IsEnabled;
                UpdateHeaderEnabledState();
                UpdateHeaderCheckBoxState();
                RowVisualsInvalidated?.Invoke();
                break;
        }
    }

    private static void ApplyColumnDefinitions(
        Grid grid,
        IReadOnlyList<WkDataColumn> columns,
        bool includeSelection
    )
    {
        grid.ColumnDefinitions.Clear();
        if (includeSelection)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }

        for (int index = 0; index < columns.Count; index++)
        {
            if (columns[index] is { } column)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition(column.Width));
            }
        }
    }

    private static LayoutOptions ResolveHorizontalAlignment(TextAlignment alignment)
    {
        return alignment switch
        {
            TextAlignment.Center => LayoutOptions.Center,
            TextAlignment.End => LayoutOptions.End,
            _ => LayoutOptions.Start,
        };
    }

    private static int CompareKeys(IComparable? left, IComparable? right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        try
        {
            return Comparer<object>.Default.Compare(left, right);
        }
        catch (ArgumentException)
        {
            return string.Compare(left.ToString(), right.ToString(), StringComparison.Ordinal);
        }
    }

    private static bool MatchesFilter(
        object item,
        string filter,
        IReadOnlyList<WkDataColumn> columns
    )
    {
        for (int i = 0; i < columns.Count; i++)
        {
            if (columns[i]?.TextSelector is { } selector)
            {
                string? value = selector(item);
                if (value is not null && value.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        string? fallback = item.ToString();
        return fallback is not null
            && fallback.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private void OnColumnsChanged()
    {
        RebuildHeader();
        RebuildItemTemplate();
        ApplySortedItems();
    }

    private void OnItemsChanged()
    {
        ApplySortedItems();
        if (_selectedSet.Count > 0)
        {
            HashSet<object> validItems = [.. _sortedItems];
            int removed = _selectedSet.RemoveWhere(item => !validItems.Contains(item));
            if (removed > 0)
            {
                PublishSelectionSnapshot();
                RowVisualsInvalidated?.Invoke();
                return;
            }
        }

        UpdateHeaderCheckBoxState();
    }

    private void RebuildHeader()
    {
        _headerGrid.Children.Clear();
        _headerGrid.ColumnDefinitions.Clear();
        _headerColumns.Clear();
        _selectAllCheckBox = null;

        if (Columns is not { Count: > 0 } columns)
        {
            return;
        }

        ApplyColumnDefinitions(_headerGrid, columns, AllowSelection);
        int columnOffset = 0;

        if (AllowSelection)
        {
            WkCheckBox selectAllCheckBox = new()
            {
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                IsEnabled = IsEnabled && _sortedItems.Count > 0,
            };
            WkAccessibility.SetSemantics(selectAllCheckBox, WkUIStrings.Current.SelectAllRows);
            selectAllCheckBox.CheckedChanged += OnSelectAllCheckedChanged;
            _selectAllCheckBox = selectAllCheckBox;

            _headerGrid.Children.Add(selectAllCheckBox.Column(0));
            columnOffset = 1;
        }

        for (int index = 0; index < columns.Count; index++)
        {
            if (columns[index] is not { } column)
            {
                continue;
            }

            LayoutOptions horizontalAlignment = ResolveHorizontalAlignment(column.Alignment);

            WkIcon sortIcon = new()
            {
                Glyph =
                    SortDirection == WkDataTableSortDirection.Descending
                        ? MaterialGlyphs.ArrowDownward
                        : MaterialGlyphs.ArrowUpward,
                Size = WkSize.Small,
                Tone = WkTone.Primary,
                IsEnabled = IsEnabled,
                VerticalOptions = LayoutOptions.Center,
                IsVisible =
                    string.Equals(SortColumnKey, column.Key, StringComparison.Ordinal)
                    && SortDirection != WkDataTableSortDirection.None,
            };
            WkAccessibility.SetDecorative(sortIcon);

            WkLabel headerLabel = new()
            {
                Text = column.Header,
                Variant = WkLabelVariant.LabelLarge,
                Tone = WkTone.Muted,
                IsEnabled = IsEnabled,
                HorizontalTextAlignment = column.Alignment,
                VerticalOptions = LayoutOptions.Center,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
            };

            HorizontalStackLayout headerContent = new()
            {
                Spacing = Spacings.Space50,
                HorizontalOptions = horizontalAlignment,
                VerticalOptions = LayoutOptions.Center,
                Children = { headerLabel, sortIcon },
            };

            Thickness cellPadding = new(Spacings.Space150, Spacings.Space100);
            View headerCell;
            WkPressable? pressableHeader = null;
            if (column.IsSortable)
            {
                WkAccessibility.SetDecorative(headerLabel);
                pressableHeader = new()
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                    ContentPadding = cellPadding,
                    VerticalOptions = LayoutOptions.Center,
                    IsEnabled = IsEnabled,
                    BodyContent = headerContent,
                };
                pressableHeader.Clicked += (_, _) => OnHeaderColumnClicked(column);
                headerCell = pressableHeader;
            }
            else
            {
                headerCell = new ContentView
                {
                    Padding = cellPadding,
                    VerticalOptions = LayoutOptions.Center,
                    Content = headerContent,
                };
            }

            _headerColumns.Add((column.Key, column.Header, headerLabel, pressableHeader, sortIcon));
            _headerGrid.Children.Add(headerCell.Column(index + columnOffset));
        }

        UpdateHeaderSortIcons();
        UpdateHeaderCheckBoxState();
    }

    private void RebuildItemTemplate()
    {
        if (Columns is not { Count: > 0 })
        {
            _collectionView.ClearValue(ItemsView.ItemTemplateProperty);
            return;
        }

        _collectionView.ItemTemplate = new DataTemplate(BuildRowView);
    }

    private VerticalStackLayout BuildRowView()
    {
        IReadOnlyList<WkDataColumn> columns = Columns ?? [];
        bool includeSelection = AllowSelection;

        Grid rowOuterGrid = new()
        {
            MinimumHeightRequest = RowMinHeight,
            ColumnSpacing = 0.0,
            ColumnDefinitions = includeSelection
                ? GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star)
                : GridRowsColumns.Columns.Define(GridLength.Star),
        };

        Grid cellsGrid = new()
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space100, 0.0),
        };
        ApplyColumnDefinitions(cellsGrid, columns, includeSelection: false);

        WkPressable rowPressable = new()
        {
            CornerRadius = new CornerRadius(CornerRadii.None),
            ContentPadding = Thickness.Zero,
            IsEnabled = IsEnabled,
            BodyContent = cellsGrid,
        };

        bool syncingRow = false;
        WkCheckBox? rowCheckBox = null;
        if (includeSelection)
        {
            rowCheckBox = new WkCheckBox
            {
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(Spacings.Space100, 0.0, 0.0, 0.0),
                IsEnabled = IsEnabled,
            };
            WkAccessibility.SetSemantics(rowCheckBox, WkUIStrings.Current.SelectRow);
            rowCheckBox.CheckedChanged += (_, isChecked) =>
            {
                if (syncingRow || rowOuterGrid.BindingContext is not { } boundItem)
                {
                    return;
                }

                SetItemSelected(boundItem, isChecked);
            };

            rowOuterGrid.Children.Add(rowCheckBox.Column(0));
            rowOuterGrid.Children.Add(rowPressable.Column(1));
        }
        else
        {
            rowOuterGrid.Children.Add(rowPressable.Column(0));
        }

        List<Action<object?>> cellBinders = [];
        List<Func<object, string?>> accessibilitySelectors = [];

        for (int index = 0; index < columns.Count; index++)
        {
            if (columns[index] is not { } column)
            {
                continue;
            }

            if (column.CellFactory is { } factory)
            {
                ContentView cellSlot = new()
                {
                    Padding = new Thickness(Spacings.Space150, Spacings.Space100),
                    HorizontalOptions = ResolveHorizontalAlignment(column.Alignment),
                    VerticalOptions = LayoutOptions.Center,
                };
                cellsGrid.Children.Add(cellSlot.Column(index));
                cellBinders.Add(item => cellSlot.Content = item is null ? null : factory(item));
            }
            else
            {
                WkLabel cellLabel = new()
                {
                    Variant = WkLabelVariant.BodyMedium,
                    IsEnabled = IsEnabled,
                    HorizontalTextAlignment = column.Alignment,
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(Spacings.Space150, Spacings.Space100),
                    LineBreakMode = LineBreakMode.TailTruncation,
                    MaxLines = 1,
                };
                cellsGrid.Children.Add(cellLabel.Column(index));

                Func<object, string?>? textSelector = column.TextSelector;
                cellBinders.Add(item =>
                {
                    cellLabel.Text =
                        item is null ? string.Empty
                        : textSelector is not null ? textSelector(item) ?? string.Empty
                        : item.ToString() ?? string.Empty;
                });
                accessibilitySelectors.Add(item =>
                    textSelector is not null ? textSelector(item) : item.ToString()
                );
            }
        }

        WkDivider rowDivider = new();
        VerticalStackLayout rowRoot = new()
        {
            Spacing = 0.0,
            Children = { rowOuterGrid, rowDivider },
        };

        void SyncRowVisuals()
        {
            rowPressable.IsEnabled = IsEnabled;
            bool isSelectedRow = IsItemSelected(rowRoot.BindingContext);
            int rowIndex = rowRoot.BindingContext is { } ctx ? _sortedItems.IndexOf(ctx) : -1;
            string? bgKey =
                isSelectedRow ? ColorKeys.PrimaryStateLayerHover
                : ShowStripedRows && rowIndex % 2 == 1 ? ColorKeys.SurfaceContainerLow
                : null;
            WkToneResources.SetDynamicBackground(rowOuterGrid, bgKey);

            rowDivider.IsVisible =
                _sortedItems.Count == 0 || !Equals(rowRoot.BindingContext, _sortedItems[^1]);

            for (int i = 0; i < cellsGrid.Children.Count; i++)
            {
                if (cellsGrid.Children[i] is VisualElement cell)
                {
                    cell.IsEnabled = IsEnabled;
                }
            }

            if (rowCheckBox is not null)
            {
                rowCheckBox.IsEnabled = IsEnabled;
                if (rowCheckBox.IsChecked != isSelectedRow)
                {
                    using WkSyncScope _ = new(ref syncingRow);
                    rowCheckBox.IsChecked = isSelectedRow;
                }
            }
        }

        void SyncRowData()
        {
            object? item = rowRoot.BindingContext;
            for (int i = 0; i < cellBinders.Count; i++)
            {
                cellBinders[i](item);
            }

            if (item is not null && accessibilitySelectors.Count > 0)
            {
                string?[] parts = new string?[accessibilitySelectors.Count];
                for (int i = 0; i < accessibilitySelectors.Count; i++)
                {
                    parts[i] = accessibilitySelectors[i](item);
                }

                WkAccessibility.SetSemantics(rowPressable, WkAccessibility.JoinParts(parts));
            }
            else
            {
                WkAccessibility.SetSemantics(rowPressable, null, null);
            }

            SyncRowVisuals();
        }

        bool subscribed = false;
        rowRoot.BindingContextChanged += (_, _) => SyncRowData();
        rowRoot.HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                if (subscribed)
                {
                    RowVisualsInvalidated -= SyncRowVisuals;
                    subscribed = false;
                }
            }
            else
            {
                if (!subscribed)
                {
                    RowVisualsInvalidated += SyncRowVisuals;
                    subscribed = true;
                }

                SyncRowVisuals();
            }
        };

        rowPressable.Clicked += (_, _) =>
        {
            if (IsEnabled && rowRoot.BindingContext is { } item)
            {
                RowClicked?.Invoke(this, item);
            }
        };

        return rowRoot;
    }

    private void ApplySortedItems()
    {
        if (Items is not { Count: > 0 } source)
        {
            _sortedItems = [];
        }
        else
        {
            IEnumerable<object> ordered = source.Where(static item => item is not null);
            string filter = (FilterText ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(filter) && Columns is { Count: > 0 } filterColumns)
            {
                ordered = ordered.Where(item => MatchesFilter(item, filter, filterColumns));
            }
            if (
                SortDirection != WkDataTableSortDirection.None
                && !string.IsNullOrEmpty(SortColumnKey)
                && Columns?.FirstOrDefault(col =>
                    col is not null
                    && string.Equals(col.Key, SortColumnKey, StringComparison.Ordinal)
                )
                    is { } sortColumn
            )
            {
                Func<object, IComparable?>? keySelector = sortColumn.SortKeySelector
                    ?? (sortColumn.TextSelector is { } textSelector ? textSelector : null);
                if (keySelector is not null)
                {
                    IComparer<IComparable?> comparer = Comparer<IComparable?>.Create(CompareKeys);
                    ordered =
                        SortDirection == WkDataTableSortDirection.Descending
                            ? ordered.OrderByDescending(keySelector, comparer)
                            : ordered.OrderBy(keySelector, comparer);
                }
            }

            _sortedItems = [.. ordered];
        }

        _collectionView.ItemsSource = _sortedItems;
        RowVisualsInvalidated?.Invoke();
        ApplyEmptyState();
    }

    private void ApplySortAndNotify()
    {
        UpdateHeaderSortIcons();
        ApplySortedItems();
        SortChanged?.Invoke(this, (SortColumnKey, SortDirection));
    }

    private void UpdateHeaderEnabledState()
    {
        for (int index = 0; index < _headerColumns.Count; index++)
        {
            (_, _, WkLabel headerLabel, WkPressable? pressable, WkIcon icon) = _headerColumns[
                index
            ];
            headerLabel.IsEnabled = IsEnabled;
            pressable?.IsEnabled = IsEnabled;
            icon.IsEnabled = IsEnabled;
        }
    }

    private void UpdateHeaderSortIcons()
    {
        for (int index = 0; index < _headerColumns.Count; index++)
        {
            (string key, string header, _, WkPressable? pressable, WkIcon icon) = _headerColumns[
                index
            ];
            bool isActive =
                SortDirection != WkDataTableSortDirection.None
                && string.Equals(SortColumnKey, key, StringComparison.Ordinal);

            icon.IsVisible = isActive;
            if (isActive)
            {
                icon.Glyph =
                    SortDirection == WkDataTableSortDirection.Descending
                        ? MaterialGlyphs.ArrowDownward
                        : MaterialGlyphs.ArrowUpward;
            }

            if (pressable is not null)
            {
                string semantics = isActive
                    ? WkUIStrings.Format(
                        SortDirection == WkDataTableSortDirection.Descending
                            ? WkUIStrings.Current.SortedDescendingFormat
                            : WkUIStrings.Current.SortedAscendingFormat,
                        header
                    )
                    : header;
                WkAccessibility.SetSemantics(pressable, semantics);
            }
        }
    }

    private void ApplyBodySizing()
    {
        if (double.IsFinite(MaxBodyHeight) && MaxBodyHeight > 0.0)
        {
            _collectionView.MaximumHeightRequest = MaxBodyHeight;
        }
        else
        {
            _collectionView.ClearValue(MaximumHeightRequestProperty);
        }
    }

    private void ApplyEmptyState()
    {
        bool hasItems = _sortedItems.Count > 0;
        _collectionView.IsVisible = hasItems;

        bool showEmpty = !hasItems && !string.IsNullOrWhiteSpace(EmptyText);
        _emptyLabel.Text = EmptyText ?? string.Empty;
        _emptyView.IsVisible = showEmpty;
    }

    private void OnHeaderColumnClicked(WkDataColumn column)
    {
        if (!IsEnabled || !column.IsSortable)
        {
            return;
        }

        (string? nextColumnKey, WkDataTableSortDirection nextDirection) = (
            string.Equals(SortColumnKey, column.Key, StringComparison.Ordinal),
            SortDirection
        ) switch
        {
            (true, WkDataTableSortDirection.Ascending) => (
                column.Key,
                WkDataTableSortDirection.Descending
            ),
            (true, WkDataTableSortDirection.Descending) => (null, WkDataTableSortDirection.None),
            _ => (column.Key, WkDataTableSortDirection.Ascending),
        };

        using (new WkSyncScope(ref _syncingSort))
        {
            SortColumnKey = nextColumnKey;
            SortDirection = nextDirection;
        }

        ApplySortAndNotify();
    }

    private void OnSelectAllCheckedChanged(object? sender, bool isChecked)
    {
        if (_syncingSelection)
        {
            return;
        }

        _selectedSet.Clear();
        if (isChecked)
        {
            for (int index = 0; index < _sortedItems.Count; index++)
            {
                _ = _selectedSet.Add(_sortedItems[index]);
            }
        }

        PublishSelectionSnapshot();
        RowVisualsInvalidated?.Invoke();
    }

    private void SetItemSelected(object item, bool isSelected)
    {
        bool changed = isSelected ? _selectedSet.Add(item) : _selectedSet.Remove(item);
        if (!changed)
        {
            UpdateHeaderCheckBoxState();
            return;
        }

        PublishSelectionSnapshot();
        RowVisualsInvalidated?.Invoke();
    }

    private void SyncSelectionFromProperty()
    {
        _selectedSet.Clear();
        if (SelectedItems is { Count: > 0 } selected)
        {
            for (int index = 0; index < selected.Count; index++)
            {
                if (selected[index] is { } item)
                {
                    _ = _selectedSet.Add(item);
                }
            }
        }

        UpdateHeaderCheckBoxState();
        RowVisualsInvalidated?.Invoke();
        SelectionChanged?.Invoke(this, SelectedItems ?? []);
    }

    private void PublishSelectionSnapshot()
    {
        List<object> snapshot = [];
        for (int index = 0; index < _sortedItems.Count; index++)
        {
            object item = _sortedItems[index];
            if (_selectedSet.Contains(item))
            {
                snapshot.Add(item);
            }
        }

        using (new WkSyncScope(ref _syncingSelection))
        {
            SelectedItems = snapshot;
        }

        UpdateHeaderCheckBoxState();
        SelectionChanged?.Invoke(this, snapshot);
    }

    private void UpdateHeaderCheckBoxState()
    {
        if (_selectAllCheckBox is null)
        {
            return;
        }

        int totalRows = _sortedItems.Count;
        int selectedRows = 0;
        for (int index = 0; index < totalRows; index++)
        {
            if (_selectedSet.Contains(_sortedItems[index]))
            {
                selectedRows++;
            }
        }

        bool allSelected = totalRows > 0 && selectedRows == totalRows;
        bool someSelected = totalRows > 0 && selectedRows > 0 && !allSelected;

        _selectAllCheckBox.IsEnabled = IsEnabled && totalRows > 0;
        using WkSyncScope _ = new(ref _syncingSelection);
        _selectAllCheckBox.IsChecked = allSelected;
        _selectAllCheckBox.IsIndeterminate = someSelected;
    }

    private bool IsItemSelected(object? item)
    {
        return item is not null && _selectedSet.Contains(item);
    }
}
