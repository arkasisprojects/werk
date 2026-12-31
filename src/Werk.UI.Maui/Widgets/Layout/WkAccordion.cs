using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Coordinated container for multiple <see cref="WkExpander"/> items supporting optional single-open accordion mode and bound <see cref="ExpandedIndex"/> tracking.
/// Use <see cref="WkExpander"/> directly for standalone collapsible cards.
/// </summary>
public sealed partial class WkAccordion : ContentView
{
    private readonly VerticalStackLayout _stack = new() { Spacing = Spacings.Space100 };
    private readonly List<WkExpander> _attached = [];
    private readonly WkCollectionSubscription _itemsSubscription;
    private bool _syncing;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkAccordion"/> class.
    /// </summary>
    public WkAccordion()
    {
        Content = _stack;
        _itemsSubscription = new(this, RebuildItems);
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                DetachItems();
            }
        };
        RebuildItems();
    }

    /// <summary>
    /// Occurs when <see cref="ExpandedIndex"/> changes from user interaction, item replacement, or programmatic updates.
    /// </summary>
    public event EventHandler<int>? ExpandedIndexChanged;

    /// <summary>
    /// Gets or sets the collection of <see cref="WkExpander"/> items managed by this accordion.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. <see langword="null"/> entries are ignored.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkExpander>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple items may remain expanded simultaneously.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="false"/>. Switching to <see langword="false"/> collapses extra items, preferring <see cref="ExpandedIndex"/> if it is currently expanded or otherwise the first expanded item.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowMultipleExpanded { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the currently expanded item, or <c>-1</c> when no item is expanded.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. When <see cref="AllowMultipleExpanded"/> is <see langword="false"/>, assigning an out-of-range value collapses all items.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int ExpandedIndex { get; set; } = -1;

    /// <summary>
    /// Gets or sets the vertical spacing, in device-independent units, between stacked items.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Spacings.Space100"/>. Negative or non-finite values fall back to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Spacing { get; set; } = Spacings.Space100;

    /// <summary>
    /// Expands all attached items when both <see cref="AllowMultipleExpanded"/> and <see cref="VisualElement.IsEnabled"/> are <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Does not modify <see cref="ExpandedIndex"/> or raise <see cref="ExpandedIndexChanged"/>.
    /// </remarks>
    public void ExpandAll()
    {
        if (!AllowMultipleExpanded || !IsEnabled)
        {
            return;
        }

        using WkSyncScope _ = new(ref _syncing);
        for (int i = 0; i < _attached.Count; i++)
        {
            _attached[i].IsExpanded = true;
        }
    }

    /// <summary>
    /// Collapses all attached items and updates <see cref="ExpandedIndex"/> to <c>-1</c>.
    /// </summary>
    public void CollapseAll()
    {
        using (new WkSyncScope(ref _syncing))
        {
            for (int i = 0; i < _attached.Count; i++)
            {
                _attached[i].IsExpanded = false;
            }
        }

        UpdateExpandedIndex(-1);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildItems();
                break;
            case nameof(AllowMultipleExpanded):
                if (!AllowMultipleExpanded)
                {
                    EnforceSingleExpanded(preferredIndex: ExpandedIndex);
                }

                break;
            case nameof(ExpandedIndex):
                if (!_syncing)
                {
                    ApplyExpandedIndex(ExpandedIndex);
                    ExpandedIndexChanged?.Invoke(this, ExpandedIndex);
                }

                break;
            case nameof(Spacing):
                _stack.Spacing = double.IsFinite(Spacing) && Spacing >= 0.0 ? Spacing : 0.0;
                break;
            case nameof(IsEnabled):
                for (int i = 0; i < _attached.Count; i++)
                {
                    _attached[i].IsEnabled = IsEnabled;
                }

                break;
        }
    }

    private void DetachItems()
    {
        for (int i = 0; i < _attached.Count; i++)
        {
            _attached[i].ExpandedChanged -= OnItemExpandedChanged;
        }

        _attached.Clear();
    }

    private void RebuildItems()
    {
        DetachItems();
        _stack.Children.Clear();

        if (Items is not { Count: > 0 } items)
        {
            UpdateExpandedIndex(-1);
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } expander)
            {
                continue;
            }

            expander.IsEnabled = IsEnabled;
            expander.ExpandedChanged += OnItemExpandedChanged;
            _attached.Add(expander);
            _stack.Children.Add(expander);
        }

        if (ExpandedIndex >= 0 && ExpandedIndex < _attached.Count)
        {
            ApplyExpandedIndex(ExpandedIndex);
        }
        else if (!AllowMultipleExpanded)
        {
            EnforceSingleExpanded(preferredIndex: -1);
        }
        else
        {
            SyncExpandedIndexFromItems();
        }
    }

    private void OnItemExpandedChanged(object? sender, bool isExpanded)
    {
        if (_syncing || sender is not WkExpander source)
        {
            return;
        }

        int index = _attached.IndexOf(source);
        if (index < 0)
        {
            return;
        }

        if (isExpanded && !AllowMultipleExpanded)
        {
            using (new WkSyncScope(ref _syncing))
            {
                for (int i = 0; i < _attached.Count; i++)
                {
                    if (i != index && _attached[i].IsExpanded)
                    {
                        _attached[i].IsExpanded = false;
                    }
                }
            }

            UpdateExpandedIndex(index);
            return;
        }

        if (isExpanded)
        {
            UpdateExpandedIndex(index);
        }
        else if (ExpandedIndex == index)
        {
            SyncExpandedIndexFromItems();
        }
    }

    private void ApplyExpandedIndex(int index)
    {
        using WkSyncScope _ = new(ref _syncing);
        for (int i = 0; i < _attached.Count; i++)
        {
            bool shouldExpand = i == index;
            if (!AllowMultipleExpanded || shouldExpand)
            {
                _attached[i].IsExpanded = shouldExpand;
            }
        }
    }

    private int FindFirstExpandedIndex()
    {
        for (int i = 0; i < _attached.Count; i++)
        {
            if (_attached[i].IsExpanded)
            {
                return i;
            }
        }

        return -1;
    }

    private void EnforceSingleExpanded(int preferredIndex)
    {
        int winner =
            preferredIndex >= 0
            && preferredIndex < _attached.Count
            && _attached[preferredIndex].IsExpanded
                ? preferredIndex
                : FindFirstExpandedIndex();

        using (new WkSyncScope(ref _syncing))
        {
            for (int i = 0; i < _attached.Count; i++)
            {
                _attached[i].IsExpanded = i == winner;
            }
        }

        UpdateExpandedIndex(winner);
    }

    private void SyncExpandedIndexFromItems()
    {
        UpdateExpandedIndex(FindFirstExpandedIndex());
    }

    private void UpdateExpandedIndex(int next)
    {
        if (ExpandedIndex == next)
        {
            return;
        }

        using (new WkSyncScope(ref _syncing))
        {
            ExpandedIndex = next;
        }

        ExpandedIndexChanged?.Invoke(this, next);
    }
}
