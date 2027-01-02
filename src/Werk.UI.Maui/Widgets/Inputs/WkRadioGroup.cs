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
/// Mutually exclusive option list that renders <see cref="WkRadioButton"/> rows from <see cref="WkOption"/> items, optionally framed inside a <see cref="Layout.WkCard"/>.
/// Use <see cref="WkSelectField"/> when the option list is long or space is limited.
/// </summary>
public sealed partial class WkRadioGroup : ContentView
{
    private readonly List<(WkOption Option, WkRadioButton Button)> _buttons = [];
    private readonly WkLabel _headerLabel;
    private readonly VerticalStackLayout _itemsStack;
    private readonly WkCard _card;
    private readonly ContentView _listHost;
    private readonly WkLabel _assistiveLabel;
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of <see cref="WkRadioGroup"/>.
    /// </summary>
    public WkRadioGroup()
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
        UpdateContainerChrome();
        UpdateAssistiveText();
    }

    /// <summary>
    /// Occurs whenever <see cref="SelectedOption"/> changes.
    /// </summary>
    public event EventHandler<WkOption?>? SelectionChanged;

    /// <summary>
    /// Gets or sets the optional header label displayed above the radio list.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the list of options rendered as <see cref="WkRadioButton"/> rows.
    /// </summary>
    /// <remarks>
    /// Observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported by the supplied collection.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Items { get; set; }

    /// <summary>
    /// Gets or sets the currently selected option.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Rows are matched against <see cref="WkOption.Value"/> using <see cref="StringComparison.Ordinal"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial WkOption? SelectedOption { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the options are wrapped inside an outlined <see cref="Layout.WkCard"/> with dividers between rows.
    /// </summary>
    [BindableProperty]
    public partial bool ShowCard { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the group when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the group when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the group displays error styling (when <see cref="ShowCard"/> is enabled) and shows <see cref="ErrorText"/>.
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
            case nameof(SelectedOption):
                SyncSelection();
                SelectionChanged?.Invoke(this, SelectedOption);
                break;
            case nameof(ShowCard):
                UpdateContainerChrome();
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
                foreach ((_, WkRadioButton button) in _buttons)
                {
                    button.IsEnabled = IsEnabled;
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
        _buttons.Clear();

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        _itemsStack.Spacing = ShowCard ? 0.0 : Spacings.Space50;

        for (int index = 0; index < items.Count; index++)
        {
            if (items[index] is not { } option)
            {
                continue;
            }

            if (ShowCard && _itemsStack.Children.Count > 0)
            {
                _itemsStack.Children.Add(new WkDivider());
            }
            WkRadioButton button = new()
            {
                Label = option.Label,
                Subtitle = option.Subtitle,
                LeadingGlyph = option.Glyph,
                IsEnabled = IsEnabled,
            };
            if (ShowCard)
            {
                button.ContentPadding = new Thickness(Spacings.Space200, Spacings.Space150);
            }
            button.Selected += (_, _) =>
            {
                if (IsEnabled)
                {
                    SelectedOption = option;
                }
            };

            _buttons.Add((option, button));
            _itemsStack.Children.Add(button);
        }

        SyncSelection();
    }

    private void SyncSelection()
    {
        string? selectedValue = SelectedOption?.Value;
        foreach ((WkOption option, WkRadioButton button) in _buttons)
        {
            bool match =
                selectedValue is not null
                && string.Equals(option.Value, selectedValue, StringComparison.Ordinal);
            button.IsSelected = match;
        }
    }

    private void UpdateAssistiveText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }
}
