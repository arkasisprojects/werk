using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Multi-select option list rendering <see cref="WkCheckBox"/> rows from <see cref="WkOption"/> items with optional Select All tri-state row and <see cref="WkCard"/> framing.
/// Use <see cref="WkRadioGroup"/> for single mutually exclusive choices and <see cref="WkToggleButtonGroup"/> for compact pill-style option sets.
/// </summary>
public sealed partial class WkCheckBoxGroup : ContentView
{
    private readonly List<(WkOption Option, WkCheckBox CheckBox)> _checkBoxes = [];
    private readonly WkLabel _headerLabel;
    private readonly VerticalStackLayout _itemsStack;
    private readonly WkCard _card;
    private readonly ContentView _listHost;
    private readonly WkLabel _assistiveLabel;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedSubscription;
    private WkCheckBox? _selectAllCheckBox;
    private bool _syncingSelection;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCheckBoxGroup"/> class.
    /// </summary>
    public WkCheckBoxGroup()
    {
        _itemsStack = new() { Spacing = 0.0 };
        _card = new WkCard { Variant = WkCardVariant.Outlined, Content = null }.Padding(0);

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new WkLabel { Variant = WkLabelVariant.LabelLarge }
                    .IsVisible(false)
                    .Assign(out _headerLabel),
                new ContentView().Assign(out _listHost),
                new WkLabel { Variant = WkLabelVariant.BodySmall }
                    .Margins(left: Spacings.Space50)
                    .IsVisible(false)
                    .Assign(out _assistiveLabel),
            },
        };

        _itemsSubscription = new(this, RebuildItems);
        _selectedSubscription = new(this, SyncSelection);
        UpdateContainerChrome();
        UpdateAssistiveText();
    }

    /// <summary>
    /// Occurs when the selected option values change, providing the current list of selected <see cref="WkOption.Value"/> strings.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? SelectionChanged;

    /// <summary>
    /// Gets or sets the group header label displayed above the checkbox list.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the collection of <see cref="WkOption"/> entries rendered as checkboxes.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Items { get; set; }

    /// <summary>
    /// Gets or sets the list of selected <see cref="WkOption.Value"/> strings.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. User toggles rebuild this list in the order of <see cref="Items"/>, retaining only values present in <see cref="Items"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<string>? SelectedValues { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the checkbox list is wrapped in an outlined card with row dividers.
    /// </summary>
    [BindableProperty]
    public partial bool ShowCard { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a tri-state "Select All" row is displayed above the options.
    /// </summary>
    [BindableProperty]
    public partial bool ShowSelectAll { get; set; }

    /// <summary>
    /// Gets or sets optional supporting helper text shown beneath the group when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets validation error text displayed beneath the group when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the group displays an error state on its card border and supporting text.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _headerLabel.Text = Label ?? string.Empty;
                _headerLabel.IsVisible = !string.IsNullOrWhiteSpace(Label);
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildItems();
                break;
            case nameof(SelectedValues):
                _selectedSubscription.Set(SelectedValues);
                SyncSelection();
                if (!_syncingSelection)
                {
                    SelectionChanged?.Invoke(this, SelectedValues ?? []);
                }

                break;
            case nameof(ShowCard):
                UpdateContainerChrome();
                RebuildItems();
                break;
            case nameof(ShowSelectAll):
                RebuildItems();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                UpdateAssistiveText();
                break;
            case nameof(HasError):
                UpdateCardStroke();
                UpdateAssistiveText();
                break;
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _card.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                _selectAllCheckBox?.IsEnabled = IsEnabled;
                foreach ((_, WkCheckBox checkBox) in _checkBoxes)
                {
                    checkBox.IsEnabled = IsEnabled;
                }

                UpdateCardStroke();
                break;
        }
    }

    private void UpdateContainerChrome()
    {
        if (ShowCard)
        {
            _listHost.Content = null;
            _card.Content = _itemsStack;
            _listHost.Content = _card;
            UpdateCardStroke();
        }
        else
        {
            _card.Content = null;
            _listHost.Content = _itemsStack;
        }
    }

    private void UpdateCardStroke()
    {
        if (!ShowCard)
        {
            return;
        }

        if (!IsEnabled)
        {
            WkToneResources.SetDynamicStroke(_card, ColorKeys.OutlineDisabled);
        }
        else if (HasError)
        {
            WkToneResources.SetDynamicStroke(_card, ColorKeys.Error, ControlSizes.StrokeMedium);
        }
        else
        {
            WkToneResources.SetDynamicStroke(_card, ColorKeys.OutlineVariant);
        }
    }

    private void RebuildItems()
    {
        _itemsStack.Children.Clear();
        _checkBoxes.Clear();
        _selectAllCheckBox = null;

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        _itemsStack.Spacing = ShowCard ? 0.0 : Spacings.Space50;
        Thickness rowPadding = ShowCard
            ? new Thickness(Spacings.Space200, Spacings.Space150)
            : new Thickness(Spacings.Space50, Spacings.Space100);

        if (ShowSelectAll)
        {
            WkCheckBox selectAll = new()
            {
                Label = WkUIStrings.Current.SelectAll,
                ContentPadding = rowPadding,
                IsEnabled = IsEnabled,
            };
            selectAll.CheckedChanged += OnSelectAllCheckedChanged;
            _selectAllCheckBox = selectAll;
            _itemsStack.Children.Add(selectAll);
            _itemsStack.Children.Add(new WkDivider());
        }

        for (int index = 0; index < items.Count; index++)
        {
            if (items[index] is not { } option)
            {
                continue;
            }

            if (ShowCard && _checkBoxes.Count > 0)
            {
                _itemsStack.Children.Add(new WkDivider());
            }

            WkCheckBox checkBox = new()
            {
                Label = option.Label,
                Subtitle = option.Subtitle,
                ContentPadding = rowPadding,
                IsEnabled = IsEnabled,
            };
            checkBox.CheckedChanged += (_, isChecked) => OnItemCheckedChanged(option, isChecked);

            _checkBoxes.Add((option, checkBox));
            _itemsStack.Children.Add(checkBox);
        }

        SyncSelection();
    }

    private void OnSelectAllCheckedChanged(object? sender, bool isChecked)
    {
        if (_syncingSelection || !IsEnabled)
        {
            return;
        }

        List<string> next = [];
        if (isChecked)
        {
            foreach ((WkOption option, _) in _checkBoxes)
            {
                next.Add(option.Value);
            }
        }

        ApplySelection(next);
    }

    private void OnItemCheckedChanged(WkOption option, bool isChecked)
    {
        if (_syncingSelection || !IsEnabled)
        {
            return;
        }

        HashSet<string> selected = BuildSelectedSet();
        bool changed = isChecked ? selected.Add(option.Value) : selected.Remove(option.Value);
        if (!changed)
        {
            return;
        }

        List<string> next = [];
        foreach ((WkOption item, _) in _checkBoxes)
        {
            if (selected.Contains(item.Value))
            {
                next.Add(item.Value);
            }
        }

        ApplySelection(next);
    }

    private void ApplySelection(List<string> next)
    {
        using (new WkSyncScope(ref _syncingSelection))
        {
            SelectedValues = next;
        }

        SyncSelection();
        SelectionChanged?.Invoke(this, next);
    }

    private HashSet<string> BuildSelectedSet()
    {
        HashSet<string> set = [];
        if (SelectedValues is not { Count: > 0 } values)
        {
            return set;
        }

        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] is { } value)
            {
                _ = set.Add(value);
            }
        }

        return set;
    }

    private void SyncSelection()
    {
        HashSet<string> selected = BuildSelectedSet();
        int checkedCount = 0;

        using (new WkSyncScope(ref _syncingSelection))
        {
            foreach ((WkOption option, WkCheckBox checkBox) in _checkBoxes)
            {
                bool match = selected.Contains(option.Value);
                if (match)
                {
                    checkedCount++;
                }

                if (checkBox.IsChecked != match)
                {
                    checkBox.IsChecked = match;
                }
            }

            if (_selectAllCheckBox is { } selectAll)
            {
                bool allSelected = _checkBoxes.Count > 0 && checkedCount == _checkBoxes.Count;
                bool partial = checkedCount > 0 && checkedCount < _checkBoxes.Count;
                if (selectAll.IsChecked != allSelected)
                {
                    selectAll.IsChecked = allSelected;
                }

                if (selectAll.IsIndeterminate != partial)
                {
                    selectAll.IsIndeterminate = partial;
                }
            }
        }
    }

    private void UpdateAssistiveText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }
}
