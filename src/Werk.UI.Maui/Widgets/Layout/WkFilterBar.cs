using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Composable filter toolbar combining <see cref="WkSearchField"/>, optional sort <see cref="WkSelectField"/>, view-mode <see cref="WkSegmentedControl"/>, multi-select filter <see cref="WkChip"/>s, and a clear action.
/// Designed to sit above <see cref="WkDataTable"/>, <see cref="WkTreeView"/>, or collection lists.
/// </summary>
public sealed partial class WkFilterBar : ContentView
{
    private const double SortMinWidth = 160.0;

    private readonly Grid _topRow;
    private readonly WkSearchField _searchField;
    private readonly WkSelectField _sortField;
    private readonly WkSegmentedControl _viewModeControl;
    private readonly WkWrapLayout _filtersRow;
    private readonly WkButton _clearButton;
    private readonly WkCollectionSubscription _filtersSubscription;
    private readonly WkCollectionSubscription _activeFiltersSubscription;
    private readonly WkCollectionSubscription _sortSubscription;
    private readonly WkCollectionSubscription _viewModesSubscription;
    private bool _syncingSearch;
    private bool _syncingSort;
    private bool _syncingViewMode;
    private bool _syncingFilters;

    /// <summary>
    /// Initializes a new instance of <see cref="WkFilterBar"/>.
    /// </summary>
    public WkFilterBar()
    {
        _searchField = new WkSearchField
        {
            Placeholder = SearchPlaceholder ?? WkUIStrings.Current.SearchPlaceholder,
        };
        _searchField.PropertyChanged += OnSearchFieldPropertyChanged;

        _sortField = new WkSelectField
        {
            Placeholder = SortPlaceholder ?? WkUIStrings.Current.SortPlaceholder,
            MinimumWidthRequest = SortMinWidth,
            IsVisible = false,
        };
        _sortField.SelectionChanged += OnSortSelectionChanged;

        _viewModeControl = new WkSegmentedControl { IsVisible = false };
        _viewModeControl.SelectedIndexChanged += OnViewModeIndexChanged;

        _topRow = new Grid
        {
            ColumnSpacing = Spacings.Space150,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children =
            {
                _searchField.CenterVertical().Column(0),
                _sortField.CenterVertical().Column(1),
                _viewModeControl.CenterVertical().Column(2),
            },
        };

        _filtersRow = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space100,
            VerticalSpacing = Spacings.Space75,
            IsVisible = false,
        };

        _clearButton = new WkButton
        {
            Text = ClearText ?? WkUIStrings.Current.Clear,
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
            Glyph = MaterialGlyphs.Close,
            IsVisible = false,
        };
        _clearButton.Clicked += (_, _) => ClearAll();

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space100,
            Children = { _topRow, _filtersRow },
        };

        _filtersSubscription = new(this, RebuildFilters);
        _activeFiltersSubscription = new(this, RebuildFilters);
        _sortSubscription = new(this, SyncSortVisibility);
        _viewModesSubscription = new(this, SyncViewModes);

        SyncTopRowVisibility();
        RebuildFilters();
    }

    /// <summary>
    /// Occurs when the user edits the search query or when <see cref="ClearAll"/> clears a non-empty query.
    /// </summary>
    public event EventHandler<string>? SearchTextChanged;

    /// <summary>
    /// Occurs when the user toggles a filter chip or when <see cref="ClearAll"/> clears active filters.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? ActiveFiltersChanged;

    /// <summary>
    /// Occurs when the user changes the selected sort option in the sort picker.
    /// </summary>
    public event EventHandler<WkOption?>? SortOptionChanged;

    /// <summary>
    /// Occurs when the user selects a different view mode in the segmented control.
    /// </summary>
    public event EventHandler<int>? ViewModeChanged;

    /// <summary>
    /// Occurs after <see cref="ClearAll"/> resets a non-empty search query, non-empty active filters, or both.
    /// </summary>
    public event EventHandler? FiltersCleared;

    /// <summary>
    /// Gets or sets the current search query text. Defaults to <see cref="string.Empty"/>.
    /// </summary>
    /// <remarks>Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text shown in the search field.
    /// </summary>
    /// <remarks>Falls back to <see cref="WkUIStrings.SearchPlaceholder"/> when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? SearchPlaceholder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the search field is visible. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowSearch { get; set; } = true;

    /// <summary>
    /// Gets or sets the filter options rendered as selectable <see cref="WkChip"/> elements.
    /// </summary>
    /// <remarks>The filter chip row and clear button are hidden when this collection is <see langword="null"/> or empty.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Filters { get; set; }

    /// <summary>
    /// Gets or sets the values of currently selected filter chips, matched ordinally against <see cref="WkOption.Value"/>.
    /// </summary>
    /// <remarks>Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<string>? ActiveFilters { get; set; }

    /// <summary>
    /// Gets or sets the options displayed in the sort picker.
    /// </summary>
    /// <remarks>The sort picker is hidden when this collection is <see langword="null"/> or empty.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? SortOptions { get; set; }

    /// <summary>
    /// Gets or sets the currently selected sort option.
    /// </summary>
    /// <remarks>Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial WkOption? SelectedSortOption { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text shown in the sort picker.
    /// </summary>
    /// <remarks>Falls back to <see cref="WkUIStrings.SortPlaceholder"/> when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? SortPlaceholder { get; set; }

    /// <summary>
    /// Gets or sets the items displayed in the view-mode segmented control.
    /// </summary>
    /// <remarks>The segmented control is hidden when this collection is <see langword="null"/> or empty.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkSegmentItem>? ViewModes { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the selected item in <see cref="ViewModes"/>.
    /// </summary>
    /// <remarks>Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int SelectedViewModeIndex { get; set; }

    /// <summary>
    /// Gets or sets the label displayed on the clear button.
    /// </summary>
    /// <remarks>Falls back to <see cref="WkUIStrings.Clear"/> when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? ClearText { get; set; }

    /// <summary>
    /// Clears <see cref="SearchText"/> and <see cref="ActiveFilters"/> and raises the corresponding change events.
    /// </summary>
    /// <remarks>
    /// Does nothing if the control is disabled or if both <see cref="SearchText"/> and <see cref="ActiveFilters"/> are already empty.
    /// Does not reset <see cref="SelectedSortOption"/> or <see cref="SelectedViewModeIndex"/>.
    /// </remarks>
    public void ClearAll()
    {
        if (!IsEnabled)
        {
            return;
        }

        bool hadSearch = !string.IsNullOrEmpty(SearchText);
        bool hadFilters = ActiveFilters is { Count: > 0 };
        if (!hadSearch && !hadFilters)
        {
            return;
        }

        using (new WkSyncScope(ref _syncingSearch))
        {
            SearchText = string.Empty;
            _searchField.Text = string.Empty;
        }

        using (new WkSyncScope(ref _syncingFilters))
        {
            ActiveFilters = [];
        }

        RebuildFilters();
        if (hadSearch)
        {
            SearchTextChanged?.Invoke(this, string.Empty);
        }

        if (hadFilters)
        {
            ActiveFiltersChanged?.Invoke(this, []);
        }

        FiltersCleared?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(SearchText):
                if (!_syncingSearch)
                {
                    using (new WkSyncScope(ref _syncingSearch))
                    {
                        _searchField.Text = SearchText ?? string.Empty;
                    }

                    UpdateClearVisibility();
                }

                break;
            case nameof(SearchPlaceholder):
                _searchField.Placeholder = SearchPlaceholder
                    ?? WkUIStrings.Current.SearchPlaceholder;
                break;
            case nameof(ShowSearch):
                SyncTopRowVisibility();
                break;
            case nameof(Filters):
                _filtersSubscription.Set(Filters);
                RebuildFilters();
                break;
            case nameof(ActiveFilters):
                if (!_syncingFilters)
                {
                    _activeFiltersSubscription.Set(ActiveFilters);
                    RebuildFilters();
                }

                break;
            case nameof(SortOptions):
                _sortSubscription.Set(SortOptions);
                SyncSortVisibility();
                break;
            case nameof(SelectedSortOption):
                if (!_syncingSort)
                {
                    using WkSyncScope _ = new(ref _syncingSort);
                    _sortField.SelectedOption = SelectedSortOption;
                }

                break;
            case nameof(SortPlaceholder):
                _sortField.Placeholder = SortPlaceholder ?? WkUIStrings.Current.SortPlaceholder;
                break;
            case nameof(ViewModes):
                _viewModesSubscription.Set(ViewModes);
                SyncViewModes();
                break;
            case nameof(SelectedViewModeIndex):
                if (!_syncingViewMode)
                {
                    using WkSyncScope _ = new(ref _syncingViewMode);
                    _viewModeControl.SelectedIndex = SelectedViewModeIndex;
                }

                break;
            case nameof(ClearText):
                _clearButton.Text = ClearText ?? WkUIStrings.Current.Clear;
                break;
            case nameof(IsEnabled):
                _searchField.IsEnabled = IsEnabled;
                _sortField.IsEnabled = IsEnabled;
                _viewModeControl.IsEnabled = IsEnabled;
                _clearButton.IsEnabled = IsEnabled;
                RebuildFilters();
                break;
        }
    }

    private void OnSearchFieldPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e
    )
    {
        if (_syncingSearch || e.PropertyName != nameof(WkSearchField.Text))
        {
            return;
        }

        string next = _searchField.Text ?? string.Empty;
        using (new WkSyncScope(ref _syncingSearch))
        {
            SearchText = next;
        }

        UpdateClearVisibility();
        SearchTextChanged?.Invoke(this, next);
    }

    private void OnSortSelectionChanged(object? sender, WkOption? option)
    {
        if (_syncingSort)
        {
            return;
        }

        using (new WkSyncScope(ref _syncingSort))
        {
            SelectedSortOption = option;
        }

        SortOptionChanged?.Invoke(this, option);
    }

    private void OnViewModeIndexChanged(object? sender, int index)
    {
        if (_syncingViewMode)
        {
            return;
        }

        using (new WkSyncScope(ref _syncingViewMode))
        {
            SelectedViewModeIndex = index;
        }

        ViewModeChanged?.Invoke(this, index);
    }

    private void SyncSortVisibility()
    {
        _sortField.Items = SortOptions;
        _sortField.SelectedOption = SelectedSortOption;
        SyncTopRowVisibility();
    }

    private void SyncViewModes()
    {
        _viewModeControl.Items = ViewModes;
        _viewModeControl.SelectedIndex = SelectedViewModeIndex;
        SyncTopRowVisibility();
    }

    private void SyncTopRowVisibility()
    {
        bool showSort = SortOptions is { Count: > 0 };
        bool showModes = ViewModes is { Count: > 0 };
        _searchField.IsVisible = ShowSearch;
        _sortField.IsVisible = showSort;
        _viewModeControl.IsVisible = showModes;
        _topRow.IsVisible = ShowSearch || showSort || showModes;
    }

    private void ToggleFilter(string value)
    {
        if (!IsEnabled)
        {
            return;
        }

        List<string> next = ActiveFilters is not null ? [.. ActiveFilters] : [];
        if (!next.Remove(value))
        {
            next.Add(value);
        }

        IReadOnlyList<string> readOnly = next.AsReadOnly();
        using (new WkSyncScope(ref _syncingFilters))
        {
            ActiveFilters = readOnly;
        }

        RebuildFilters();
        ActiveFiltersChanged?.Invoke(this, readOnly);
    }

    private void RebuildFilters()
    {
        _filtersRow.Children.Clear();
        bool hasFilters = Filters is { Count: > 0 };
        if (hasFilters && Filters is { } filters)
        {
            HashSet<string> active = ActiveFilters is { Count: > 0 } current
                ? [with(StringComparer.Ordinal), .. current]
                : [with(StringComparer.Ordinal)];

            for (int i = 0; i < filters.Count; i++)
            {
                WkOption option = filters[i];
                string capturedValue = option.Value;
                WkChip chip = new()
                {
                    Text = option.Label,
                    LeadingGlyph = option.Glyph,
                    IsSelected = active.Contains(capturedValue),
                    IsEnabled = IsEnabled,
                };
                chip.Clicked += (_, _) => ToggleFilter(capturedValue);
                _filtersRow.Children.Add(chip);
            }

            _filtersRow.Children.Add(_clearButton);
        }

        UpdateClearVisibility();
        _filtersRow.IsVisible = hasFilters;
    }

    private void UpdateClearVisibility()
    {
        bool canClear = !string.IsNullOrEmpty(SearchText) || ActiveFilters is { Count: > 0 };
        _clearButton.IsVisible = canClear && Filters is { Count: > 0 };
    }
}
