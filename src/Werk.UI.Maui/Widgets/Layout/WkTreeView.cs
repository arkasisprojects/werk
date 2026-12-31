using System;
using System.Collections.Generic;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Expandable hierarchical tree view built from <see cref="WkTreeNode"/> entries with independent chevron toggle, single-node selection, icons, and optional badges.
/// Use <see cref="WkExpander"/> for single collapsible cards and <see cref="WkListRow"/> for flat lists.
/// </summary>
public sealed partial class WkTreeView : ContentView
{
    private const double DefaultIndentWidth = Spacings.Space300;
    private const double RowMinHeight = 40.0;
    private const double ChevronSlotSize = 28.0;
    private const double RowSpacing = 2.0;

    private readonly VerticalStackLayout _rowsStack = new() { Spacing = RowSpacing };
    private readonly WkCard _card;
    private readonly ContentView _listHost = new();
    private readonly WkCollectionSubscription _nodesSubscription;
    private readonly HashSet<string> _expandedIds = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, WkTreeNode> _nodesById = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTreeView"/> class.
    /// </summary>
    public WkTreeView()
    {
        _card = new WkCard { Variant = WkCardVariant.Outlined, Content = null }.Padding(0);
        Content = _listHost;

        _nodesSubscription = new(this, OnNodesCollectionChanged);
        UpdateContainerChrome();
        IndexNodes(seedExpansion: true);
        RebuildRows();
    }

    /// <summary>
    /// Occurs when <see cref="SelectedNodeId"/> changes; the argument is the matching <see cref="WkTreeNode"/>, or <see langword="null"/> if cleared or not found.
    /// </summary>
    public event EventHandler<WkTreeNode?>? SelectionChanged;

    /// <summary>
    /// Occurs when an enabled node row is tapped.
    /// </summary>
    public event EventHandler<WkTreeNode>? NodeInvoked;

    /// <summary>
    /// Occurs when an individual node is expanded or collapsed via <see cref="Expand(string)"/>, <see cref="Collapse(string)"/>, <see cref="ToggleExpand(string)"/>, or chevron interaction.
    /// </summary>
    /// <remarks>Not raised by <see cref="ExpandAll"/> or <see cref="CollapseAll"/>.</remarks>
    public event EventHandler<(WkTreeNode Node, bool IsExpanded)>? NodeExpandedChanged;

    /// <summary>
    /// Gets or sets the root nodes rendered in the tree.
    /// </summary>
    /// <remarks>Reassigning this property re-seeds expansion state from <see cref="WkTreeNode.IsInitiallyExpanded"/>. Supports collection change notifications when implementing <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkTreeNode>? Nodes { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the currently selected node.
    /// </summary>
    /// <remarks>Defaults to two-way binding. Matching uses ordinal string comparison.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? SelectedNodeId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the tree is framed inside an outlined <see cref="WkCard"/>.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>.</remarks>
    [BindableProperty]
    public partial bool ShowCard { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether tapping a parent node's row body toggles its expansion state in addition to selecting and invoking it.
    /// </summary>
    [BindableProperty]
    public partial bool ToggleExpandOnRowTap { get; set; }

    /// <summary>
    /// Gets or sets the horizontal indentation step, in device-independent units, applied per nesting depth.
    /// </summary>
    /// <remarks>Defaults to <see cref="Spacings.Space300"/>. Non-finite or negative values fall back to <see cref="Spacings.Space300"/>.</remarks>
    [BindableProperty]
    public partial double IndentWidth { get; set; } = DefaultIndentWidth;

    /// <summary>
    /// Gets or sets the optional command executed when <see cref="SelectedNodeId"/> changes, receiving the selected <see cref="WkTreeNode"/> or <see langword="null"/> as its parameter.
    /// </summary>
    [BindableProperty]
    public partial ICommand? SelectionChangedCommand { get; set; }

    /// <summary>
    /// Returns whether the node with the specified identifier is currently expanded.
    /// </summary>
    /// <param name="nodeId">The identifier of the node to inspect.</param>
    /// <returns><see langword="true"/> if <paramref name="nodeId"/> is non-empty and expanded; otherwise, <see langword="false"/>.</returns>
    public bool IsExpanded(string nodeId)
    {
        return !string.IsNullOrEmpty(nodeId) && _expandedIds.Contains(nodeId);
    }

    /// <summary>
    /// Expands the specified node if it exists and has children.
    /// </summary>
    /// <param name="nodeId">The identifier of the node to expand.</param>
    public void Expand(string nodeId)
    {
        SetNodeExpanded(nodeId, expanded: true);
    }

    /// <summary>
    /// Collapses the specified node if it exists, has children, and is currently expanded.
    /// </summary>
    /// <param name="nodeId">The identifier of the node to collapse.</param>
    public void Collapse(string nodeId)
    {
        SetNodeExpanded(nodeId, expanded: false);
    }

    /// <summary>
    /// Toggles the expansion state of the specified node if it exists and has children.
    /// </summary>
    /// <param name="nodeId">The identifier of the node to toggle.</param>
    public void ToggleExpand(string nodeId)
    {
        SetNodeExpanded(nodeId, expanded: !_expandedIds.Contains(nodeId));
    }

    /// <summary>
    /// Expands every indexed node that has children without raising <see cref="NodeExpandedChanged"/>.
    /// </summary>
    public void ExpandAll()
    {
        bool changed = false;
        foreach (WkTreeNode node in _nodesById.Values)
        {
            if (node.Children is { Count: > 0 } && _expandedIds.Add(node.Id))
            {
                changed = true;
            }
        }

        if (changed)
        {
            RebuildRows();
        }
    }

    /// <summary>
    /// Collapses every currently expanded node without raising <see cref="NodeExpandedChanged"/>.
    /// </summary>
    public void CollapseAll()
    {
        if (_expandedIds.Count == 0)
        {
            return;
        }

        _expandedIds.Clear();
        RebuildRows();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Nodes):
                _nodesSubscription.Set(Nodes);
                IndexNodes(seedExpansion: true);
                RebuildRows();
                break;
            case nameof(SelectedNodeId):
                RebuildRows();
                WkTreeNode? selected =
                    SelectedNodeId is not null
                    && _nodesById.TryGetValue(SelectedNodeId, out WkTreeNode? node)
                        ? node
                        : null;
                SelectionChanged?.Invoke(this, selected);
                SelectionChangedCommand.TryExecute(selected);

                break;
            case nameof(ShowCard):
                UpdateContainerChrome();
                RebuildRows();
                break;
            case nameof(IndentWidth):
            case nameof(IsEnabled):
                _card.IsEnabled = IsEnabled;
                RebuildRows();
                break;
        }
    }

    private void OnNodesCollectionChanged()
    {
        IndexNodes(seedExpansion: false);
        RebuildRows();
    }

    private void UpdateContainerChrome()
    {
        _rowsStack.Padding = ShowCard
            ? new Thickness(Spacings.Space50, Spacings.Space75)
            : Thickness.Zero;

        if (ShowCard)
        {
            _listHost.Content = null;
            _card.Content = _rowsStack;
            _listHost.Content = _card;
        }
        else
        {
            _card.Content = null;
            _listHost.Content = _rowsStack;
        }
    }

    private void IndexNodes(bool seedExpansion)
    {
        _nodesById.Clear();
        if (seedExpansion)
        {
            _expandedIds.Clear();
        }

        if (Nodes is not { Count: > 0 } roots)
        {
            _expandedIds.Clear();
            return;
        }

        HashSet<string> visited = [with(StringComparer.Ordinal)];
        void Visit(IReadOnlyList<WkTreeNode> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is not { } node || !visited.Add(node.Id))
                {
                    continue;
                }

                _nodesById[node.Id] = node;
                if (seedExpansion && node.IsInitiallyExpanded && node.Children is { Count: > 0 })
                {
                    _ = _expandedIds.Add(node.Id);
                }

                if (node.Children is { Count: > 0 } children)
                {
                    Visit(children);
                }
            }
        }

        Visit(roots);

        if (!seedExpansion)
        {
            _expandedIds.RemoveWhere(id =>
                !_nodesById.TryGetValue(id, out WkTreeNode? node)
                || node.Children is not { Count: > 0 }
            );
        }
    }

    private void SetNodeExpanded(string nodeId, bool expanded)
    {
        if (
            string.IsNullOrEmpty(nodeId)
            || !_nodesById.TryGetValue(nodeId, out WkTreeNode? node)
            || node.Children is not { Count: > 0 }
        )
        {
            return;
        }

        bool changed = expanded ? _expandedIds.Add(nodeId) : _expandedIds.Remove(nodeId);
        if (!changed)
        {
            return;
        }

        RebuildRows();
        NodeExpandedChanged?.Invoke(this, (node, expanded));
    }

    private void RebuildRows()
    {
        _rowsStack.Children.Clear();
        if (Nodes is not { Count: > 0 } roots)
        {
            _card.IsVisible = false;
            return;
        }

        HashSet<string> visited = [with(StringComparer.Ordinal)];
        void Append(IReadOnlyList<WkTreeNode> list, int depth)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is not { } node || !visited.Add(node.Id))
                {
                    continue;
                }

                _rowsStack.Children.Add(BuildRow(node, depth));
                if (node.Children is { Count: > 0 } children && _expandedIds.Contains(node.Id))
                {
                    Append(children, depth + 1);
                }
            }
        }

        Append(roots, depth: 0);
        _card.IsVisible = _rowsStack.Children.Count > 0;
    }

    private Border BuildRow(WkTreeNode node, int depth)
    {
        bool hasChildren = node.Children is { Count: > 0 };
        bool isExpanded = hasChildren && _expandedIds.Contains(node.Id);
        bool isSelected =
            !string.IsNullOrEmpty(SelectedNodeId)
            && string.Equals(SelectedNodeId, node.Id, StringComparison.Ordinal);
        bool rowEnabled = IsEnabled && node.IsEnabled;
        double safeIndent =
            double.IsFinite(IndentWidth) && IndentWidth >= 0.0 ? IndentWidth : DefaultIndentWidth;

        View chevronSlot = BuildChevronSlot(node, hasChildren, isExpanded, isSelected, rowEnabled);

        HorizontalStackLayout bodyContent = new()
        {
            Spacing = Spacings.Space100,
            VerticalOptions = LayoutOptions.Center,
            Padding = new Thickness(Spacings.Space50, Spacings.Space75),
        };

        string? glyph =
            isExpanded && !string.IsNullOrEmpty(node.ExpandedGlyph)
                ? node.ExpandedGlyph
                : node.Glyph;
        if (!string.IsNullOrEmpty(glyph))
        {
            WkIcon nodeIcon = new()
            {
                Glyph = glyph,
                Size = WkSize.Small,
                IsEnabled = rowEnabled,
                InputTransparent = true,
            };
            if (rowEnabled && isSelected)
            {
                nodeIcon.CustomColorKey = ColorKeys.OnPrimaryContainer;
            }
            else
            {
                nodeIcon.Tone = node.GlyphTone;
            }

            bodyContent.Children.Add(nodeIcon.CenterVertical());
        }

        WkLabel titleLabel = new()
        {
            Text = node.Label,
            Variant = isSelected ? WkLabelVariant.LabelLarge : WkLabelVariant.BodySmall,
            CustomColorKey = rowEnabled && isSelected ? ColorKeys.OnPrimaryContainer : null,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
            IsEnabled = rowEnabled,
            InputTransparent = true,
        };
        bodyContent.Children.Add(titleLabel.CenterVertical());

        Grid bodyGrid = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children = { bodyContent.Column(0) },
        };
        if (!string.IsNullOrWhiteSpace(node.BadgeText))
        {
            bodyGrid.Children.Add(
                new WkBadge
                {
                    Text = node.BadgeText,
                    Tone = node.BadgeTone,
                    IsEnabled = rowEnabled,
                }
                    .CenterVertical()
                    .Column(1)
            );
        }

        SfEffectsView bodyEffects = WkToneResources.CreateEffectsView(
            bodyGrid,
            isSelected ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurface,
            isInteractive: rowEnabled
        );
        bodyEffects.TouchUp += (_, _) =>
        {
            if (!rowEnabled)
            {
                return;
            }

            if (!string.Equals(SelectedNodeId, node.Id, StringComparison.Ordinal))
            {
                SelectedNodeId = node.Id;
            }

            NodeInvoked?.Invoke(this, node);
            if (ToggleExpandOnRowTap && hasChildren)
            {
                ToggleExpand(node.Id);
            }
        };
        WkAccessibility.SetSemantics(bodyEffects, node.Label);

        Grid rowGrid = new()
        {
            MinimumHeightRequest = RowMinHeight,
            ColumnSpacing = Spacings.Space25,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star),
            Padding = new Thickness(
                Spacings.Space75 + (depth * safeIndent),
                0.0,
                Spacings.Space100,
                0.0
            ),
            Children = { chevronSlot.Column(0), bodyEffects.Column(1) },
        };

        Border rowBorder = new()
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = Thickness.Zero,
            Content = rowGrid,
        };
        if (isSelected)
        {
            WkToneResources.SetDynamicBackground(
                rowBorder,
                rowEnabled ? ColorKeys.PrimaryContainer : ColorKeys.OnSurfaceDisabledContainer
            );
        }
        else
        {
            rowBorder.BackgroundColor = Colors.Transparent;
            _ = WkPointerState.AttachHoverBackground(rowBorder, () => rowEnabled);
        }

        return rowBorder;
    }

    private View BuildChevronSlot(
        WkTreeNode node,
        bool hasChildren,
        bool isExpanded,
        bool isSelected,
        bool rowEnabled
    )
    {
        if (!hasChildren)
        {
            return new BoxView
            {
                WidthRequest = ChevronSlotSize,
                HeightRequest = 1.0,
                BackgroundColor = Colors.Transparent,
                InputTransparent = true,
            };
        }

        WkIcon chevronIcon = new()
        {
            Glyph = isExpanded ? MaterialGlyphs.KeyboardArrowDown : MaterialGlyphs.ChevronRight,
            Size = WkSize.Small,
            CustomColorKey = rowEnabled
                ? (isSelected ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurfaceVariant)
                : ColorKeys.OnSurfaceDisabled,
            InputTransparent = true,
        };
        Border chevronBorder = WkToneResources.CreateHoverSurface(
            chevronIcon.Center(),
            () => ToggleExpand(node.Id),
            isInteractive: rowEnabled,
            rippleColorKey: isSelected ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurface,
            cornerRadius: CornerRadii.ExtraSmall,
            semanticsDescription: WkUIStrings.Format(
                isExpanded
                    ? WkUIStrings.Current.CollapseItemFormat
                    : WkUIStrings.Current.ExpandItemFormat,
                node.Label
            )
        );
        chevronBorder.WidthRequest = ChevronSlotSize;
        chevronBorder.HeightRequest = ChevronSlotSize;
        return chevronBorder.CenterVertical();
    }
}
