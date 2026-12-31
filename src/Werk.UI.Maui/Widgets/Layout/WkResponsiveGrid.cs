using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Responsive grid that reflows <see cref="Items"/> in place across <see cref="WkBreakpoints"/> without recreating child views, preserving input focus and state during rotation or window resize.
/// </summary>
[ContentProperty(nameof(Items))]
public sealed partial class WkResponsiveGrid : ContentView
{
    private readonly ObservableCollection<View> _items = [];
    private readonly Grid _grid;
    private bool _hasInitializedBreakpoint;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkResponsiveGrid"/> class and resolves the initial breakpoint from the current viewport width.
    /// </summary>
    public WkResponsiveGrid()
    {
        _grid = new Grid { ColumnSpacing = ColumnSpacing, RowSpacing = RowSpacing };
        Content = _grid;

        _items.CollectionChanged += OnItemsCollectionChanged;
        SizeChanged += OnContainerSizeChanged;
        UpdateForWidth(WkPopupFactory.GetViewportSize(this).Width, notify: false);
    }

    /// <summary>
    /// Occurs when the resolved <see cref="CurrentBreakpoint"/> changes due to a container resize or breakpoint threshold update.
    /// </summary>
    public event EventHandler<WkBreakpoint>? BreakpointChanged;

    /// <summary>
    /// Gets the mutable collection of child views arranged by the grid.
    /// </summary>
    public IList<View> Items => _items;

    /// <summary>
    /// Gets or sets the number of equal-width columns used at <see cref="WkBreakpoint.Compact"/> when <see cref="CompactColumnDefinitions"/> is empty or <see langword="null"/>.
    /// </summary>
    /// <remarks>Values less than 1 are clamped to 1 during layout.</remarks>
    [BindableProperty]
    public partial int CompactColumns { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of equal-width columns used at <see cref="WkBreakpoint.Medium"/> when <see cref="MediumColumnDefinitions"/> is empty or <see langword="null"/>.
    /// </summary>
    /// <remarks>Values less than 1 are clamped to 1 during layout.</remarks>
    [BindableProperty]
    public partial int MediumColumns { get; set; } = 2;

    /// <summary>
    /// Gets or sets the number of equal-width columns used at <see cref="WkBreakpoint.Expanded"/> (and larger breakpoints without overrides) when <see cref="ExpandedColumnDefinitions"/> is empty or <see langword="null"/>.
    /// </summary>
    /// <remarks>Values less than 1 are clamped to 1 during layout.</remarks>
    [BindableProperty]
    public partial int ExpandedColumns { get; set; } = 3;

    /// <summary>
    /// Gets or sets the optional column count override used at <see cref="WkBreakpoint.Large"/> (and <see cref="WkBreakpoint.ExtraLarge"/> when no extra-large override is set).
    /// </summary>
    /// <remarks>Falls back to <see cref="ExpandedColumns"/> when <see langword="null"/>. Values less than 1 are clamped to 1 during layout.</remarks>
    [BindableProperty]
    public partial int? LargeColumns { get; set; }

    /// <summary>
    /// Gets or sets the optional column count override used at <see cref="WkBreakpoint.ExtraLarge"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="LargeColumns"/> and then <see cref="ExpandedColumns"/> when <see langword="null"/>. Values less than 1 are clamped to 1 during layout.</remarks>
    [BindableProperty]
    public partial int? ExtraLargeColumns { get; set; }

    /// <summary>
    /// Gets or sets optional explicit column widths used at <see cref="WkBreakpoint.Compact"/>, overriding <see cref="CompactColumns"/> when non-empty.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<GridLength>? CompactColumnDefinitions { get; set; }

    /// <summary>
    /// Gets or sets optional explicit column widths used at <see cref="WkBreakpoint.Medium"/>, overriding <see cref="MediumColumns"/> when non-empty.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<GridLength>? MediumColumnDefinitions { get; set; }

    /// <summary>
    /// Gets or sets optional explicit column widths used at <see cref="WkBreakpoint.Expanded"/> (and larger breakpoints without overrides), overriding <see cref="ExpandedColumns"/> when non-empty.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<GridLength>? ExpandedColumnDefinitions { get; set; }

    /// <summary>
    /// Gets or sets optional explicit column widths used at <see cref="WkBreakpoint.Large"/> (and <see cref="WkBreakpoint.ExtraLarge"/> when no extra-large override is set), overriding <see cref="LargeColumns"/> when non-empty.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<GridLength>? LargeColumnDefinitions { get; set; }

    /// <summary>
    /// Gets or sets optional explicit column widths used at <see cref="WkBreakpoint.ExtraLarge"/>, overriding <see cref="ExtraLargeColumns"/> when non-empty.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<GridLength>? ExtraLargeColumnDefinitions { get; set; }

    /// <summary>
    /// Gets or sets the horizontal spacing, in device-independent units, between columns.
    /// </summary>
    /// <remarks>Defaults to <see cref="Spacings.Space150"/>.</remarks>
    [BindableProperty]
    public partial double ColumnSpacing { get; set; } = Spacings.Space150;

    /// <summary>
    /// Gets or sets the vertical spacing, in device-independent units, between rows.
    /// </summary>
    /// <remarks>Defaults to <see cref="Spacings.Space150"/>.</remarks>
    [BindableProperty]
    public partial double RowSpacing { get; set; } = Spacings.Space150;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Medium"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Medium"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double MediumBreakpoint { get; set; } = WkBreakpoints.Medium;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Expanded"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Expanded"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double ExpandedBreakpoint { get; set; } = WkBreakpoints.Expanded;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Large"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Large"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double LargeBreakpoint { get; set; } = WkBreakpoints.Large;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.ExtraLarge"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.ExtraLarge"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double ExtraLargeBreakpoint { get; set; } = WkBreakpoints.ExtraLarge;

    /// <summary>
    /// Gets the currently active <see cref="WkBreakpoint"/> resolved from the grid width.
    /// </summary>
    public WkBreakpoint CurrentBreakpoint { get; private set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(CompactColumns):
            case nameof(MediumColumns):
            case nameof(ExpandedColumns):
            case nameof(LargeColumns):
            case nameof(ExtraLargeColumns):
            case nameof(CompactColumnDefinitions):
            case nameof(MediumColumnDefinitions):
            case nameof(ExpandedColumnDefinitions):
            case nameof(LargeColumnDefinitions):
            case nameof(ExtraLargeColumnDefinitions):
            case nameof(ColumnSpacing):
            case nameof(RowSpacing):
                ApplyGridLayout();
                break;
            case nameof(MediumBreakpoint):
            case nameof(ExpandedBreakpoint):
            case nameof(LargeBreakpoint):
            case nameof(ExtraLargeBreakpoint):
                double width = Width > 0.0 ? Width : WkPopupFactory.GetViewportSize(this).Width;
                UpdateForWidth(width, notify: true);
                break;
        }
    }

    private void OnContainerSizeChanged(object? sender, EventArgs e)
    {
        if (Width > 0.0)
        {
            UpdateForWidth(Width, notify: true);
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncChildren();
        ApplyGridLayout();
    }

    private void SyncChildren()
    {
        for (int index = _grid.Children.Count - 1; index >= 0; index--)
        {
            if (_grid.Children[index] is View existing && !_items.Contains(existing))
            {
                _grid.Children.RemoveAt(index);
            }
        }

        for (int index = 0; index < _items.Count; index++)
        {
            if (_items[index] is { } item && !_grid.Children.Contains(item))
            {
                _grid.Children.Add(item);
            }
        }
    }

    private void UpdateForWidth(double width, bool notify)
    {
        double medium = Math.Min(MediumBreakpoint, ExpandedBreakpoint);
        double expanded = Math.Max(MediumBreakpoint, ExpandedBreakpoint);
        double large = Math.Max(expanded, Math.Min(LargeBreakpoint, ExtraLargeBreakpoint));
        double extraLarge = Math.Max(large, Math.Max(LargeBreakpoint, ExtraLargeBreakpoint));
        WkBreakpoint next = WkBreakpoints.Resolve(width, medium, expanded, large, extraLarge);
        bool changed = !_hasInitializedBreakpoint || CurrentBreakpoint != next;
        _hasInitializedBreakpoint = true;
        if (!changed)
        {
            return;
        }

        CurrentBreakpoint = next;
        OnPropertyChanged(nameof(CurrentBreakpoint));
        ApplyGridLayout();

        if (notify)
        {
            BreakpointChanged?.Invoke(this, next);
        }
    }

    private void ApplyGridLayout()
    {
        _grid.ColumnSpacing = ColumnSpacing;
        _grid.RowSpacing = RowSpacing;

        (IReadOnlyList<GridLength>? customDefs, int fallbackColumns) = CurrentBreakpoint switch
        {
            WkBreakpoint.ExtraLarge
                when ExtraLargeColumnDefinitions is { Count: > 0 } || ExtraLargeColumns.HasValue =>
                (ExtraLargeColumnDefinitions, ExtraLargeColumns ?? LargeColumns ?? ExpandedColumns),
            WkBreakpoint.ExtraLarge
            or WkBreakpoint.Large
                when LargeColumnDefinitions is { Count: > 0 } || LargeColumns.HasValue => (
                LargeColumnDefinitions,
                LargeColumns ?? ExpandedColumns
            ),
            WkBreakpoint.ExtraLarge or WkBreakpoint.Large or WkBreakpoint.Expanded => (
                ExpandedColumnDefinitions,
                ExpandedColumns
            ),
            WkBreakpoint.Medium => (MediumColumnDefinitions, MediumColumns),
            _ => (CompactColumnDefinitions, CompactColumns),
        };

        ColumnDefinitionCollection columns = [];
        if (customDefs is { Count: > 0 })
        {
            foreach (GridLength length in customDefs)
            {
                columns.Add(new ColumnDefinition(length));
            }
        }
        else
        {
            int count = Math.Max(1, fallbackColumns);
            for (int col = 0; col < count; col++)
            {
                columns.Add(new ColumnDefinition(GridLength.Star));
            }
        }

        int columnCount = columns.Count;
        int rowCount = _items.Count == 0 ? 0 : (_items.Count + columnCount - 1) / columnCount;

        RowDefinitionCollection rows = [];
        for (int row = 0; row < rowCount; row++)
        {
            rows.Add(new RowDefinition(GridLength.Auto));
        }

        _grid.ColumnDefinitions = columns;
        _grid.RowDefinitions = rows;

        for (int index = 0; index < _items.Count; index++)
        {
            if (_items[index] is { } item)
            {
                Grid.SetRow(item, index / columnCount);
                Grid.SetColumn(item, index % columnCount);
            }
        }

        _grid.InvalidateMeasure();
    }
}
