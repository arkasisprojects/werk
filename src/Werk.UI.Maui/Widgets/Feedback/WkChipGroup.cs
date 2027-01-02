using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Layouts;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Wrapping container that renders and coordinates a collection of <see cref="WkChip"/> items with single- or multi-selection state.
/// Use <see cref="WkChip"/> directly for standalone action or dismissible chips.
/// </summary>
public sealed partial class WkChipGroup : ContentView
{
    private readonly FlexLayout _flexLayout;
    private readonly List<WkChip> _chips = [];
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedItemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkChipGroup"/> class.
    /// </summary>
    public WkChipGroup()
    {
        Content = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
        }.Assign(out _flexLayout);

        _itemsSubscription = new(this, RebuildChips);
        _selectedItemsSubscription = new(this, SyncChipStates);
    }

    /// <summary>
    /// Occurs when user interaction updates selection or when changing <see cref="AllowMultiple"/> clears the inactive selection property.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Gets or sets the chip labels rendered inside the group.
    /// </summary>
    /// <remarks>
    /// Rebuilds the chip collection when replaced or when the underlying collection raises change notifications.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<string>? Items { get; set; }

    /// <summary>
    /// Gets or sets the selected label when <see cref="AllowMultiple"/> is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and matches items with <see cref="StringComparer.Ordinal"/>. Tapping the currently selected chip clears it to <see langword="null"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? SelectedItem { get; set; }

    /// <summary>
    /// Gets or sets the selected labels when <see cref="AllowMultiple"/> is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and matches items with <see cref="StringComparer.Ordinal"/>. On tap, stale entries absent from <see cref="Items"/> are dropped and the property is replaced with a read-only snapshot.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<string>? SelectedItems { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple chips can be selected simultaneously.
    /// </summary>
    /// <remarks>
    /// Changing this value clears <see cref="SelectedItems"/> (when switching to <see langword="false"/>) or <see cref="SelectedItem"/> (when switching to <see langword="true"/>) if populated, and raises <see cref="SelectionChanged"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowMultiple { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildChips();
                break;
            case nameof(AllowMultiple):
                if (!AllowMultiple && SelectedItems is { Count: > 0 })
                {
                    SelectedItems = null;
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    break;
                }

                if (AllowMultiple && SelectedItem is not null)
                {
                    SelectedItem = null;
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    break;
                }

                SyncChipStates();
                break;
            case nameof(SelectedItems):
                _selectedItemsSubscription.Set(SelectedItems);
                SyncChipStates();
                break;
            case nameof(SelectedItem):
                SyncChipStates();
                break;
            case nameof(IsEnabled):
                ApplyEnabledState();
                break;
        }
    }

    private void RebuildChips()
    {
        _flexLayout.Children.Clear();
        _chips.Clear();

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        foreach (string item in items)
        {
            string captured = item;
            WkChip chip = new WkChip { Text = captured, IsEnabled = IsEnabled }.Margins(
                right: Spacings.Space100,
                bottom: Spacings.Space100
            );
            chip.Clicked += (_, _) => HandleChipClicked(captured);

            _chips.Add(chip);
            _flexLayout.Children.Add(chip);
        }

        SyncChipStates();
    }

    private void ApplyEnabledState()
    {
        foreach (WkChip chip in _chips)
        {
            chip.IsEnabled = IsEnabled;
        }
    }

    private void HandleChipClicked(string item)
    {
        if (!IsEnabled)
        {
            return;
        }

        if (AllowMultiple)
        {
            HashSet<string> validItems = Items is { Count: > 0 } source
                ? new(source, StringComparer.Ordinal)
                : [];
            List<string> updated = [];
            if (SelectedItems is { Count: > 0 } existing)
            {
                foreach (string entry in existing)
                {
                    if (validItems.Contains(entry))
                    {
                        updated.Add(entry);
                    }
                }
            }

            if (
                updated.RemoveAll(entry => string.Equals(entry, item, StringComparison.Ordinal))
                == 0
            )
            {
                updated.Add(item);
            }

            SelectedItems = updated.AsReadOnly();
        }
        else
        {
            SelectedItem = string.Equals(SelectedItem, item, StringComparison.Ordinal)
                ? null
                : item;
        }

        SyncChipStates();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncChipStates()
    {
        if (AllowMultiple)
        {
            HashSet<string>? selectedSet = SelectedItems is { Count: > 0 } multi
                ? new(multi, StringComparer.Ordinal)
                : null;
            foreach (WkChip chip in _chips)
            {
                chip.IsSelected = selectedSet?.Contains(chip.Text) == true;
            }
        }
        else
        {
            foreach (WkChip chip in _chips)
            {
                chip.IsSelected = string.Equals(SelectedItem, chip.Text, StringComparison.Ordinal);
            }
        }
    }
}
