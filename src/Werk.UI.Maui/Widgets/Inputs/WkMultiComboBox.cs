using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Multi-select autocomplete token input combining removable <see cref="WkChip"/> pills inside field chrome with an inline collapsible <see cref="WkCard"/> dropdown of <see cref="WkOption"/> suggestions.
/// Use <see cref="WkComboBox"/> for single-select autocomplete and <see cref="WkTagInput"/> for free-text tags without a suggestion list.
/// </summary>
public sealed partial class WkMultiComboBox : ContentView
{
    private const double MinEntryWidth = 110.0;
    private const double DropdownMaxHeight = 220.0;
    private const int BlurCloseDelayMs = 180;

    private readonly WkFieldChrome _chrome;
    private readonly WkWrapLayout _tokensWrap;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _toggleButton;
    private readonly WkCard _dropdownCard;
    private readonly VerticalStackLayout _dropdownStack = new() { Spacing = 0.0 };
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedSubscription;
    private CancellationTokenSource? _blurCloseCts;
    private bool _syncingEntry;
    private bool _isDropdownOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkMultiComboBox"/> class.
    /// </summary>
    public WkMultiComboBox()
    {
        _tokensWrap = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space75,
            VerticalSpacing = Spacings.Space75,
        };
        _entry = new WkBorderlessEntry
        {
            Placeholder = WkUIStrings.Current.AddOptionPlaceholder,
            MinimumWidthRequest = MinEntryWidth,
            ReturnType = ReturnType.Done,
        }.CenterVertical();
        _entry.TextChanged += OnEntryTextChanged;
        _entry.Focused += OnEntryFocused;
        _entry.Unfocused += OnEntryUnfocused;
        _entry.Completed += OnEntryCompleted;

        _toggleButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.KeyboardArrowDown,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkAccessibility.SetSemantics(_toggleButton, WkUIStrings.Current.ToggleOptions);
        _toggleButton.Clicked += OnToggleClicked;

        _chrome = new WkFieldChrome(
            new Grid
            {
                ColumnSpacing = Spacings.Space50,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    _tokensWrap.CenterVertical().Column(0),
                    _toggleButton.CenterVertical().Column(1),
                },
            },
            new Thickness(Spacings.Space100, Spacings.Space75, Spacings.Space50, Spacings.Space75)
        );

        _dropdownCard = new WkCard
        {
            Variant = WkCardVariant.Outlined,
            IsVisible = false,
            Margin = new Thickness(0.0, Spacings.Space50, 0.0, 0.0),
            Content = new ScrollView
            {
                MaximumHeightRequest = DropdownMaxHeight,
                Content = _dropdownStack,
            },
        }.Padding(0);

        Content = new VerticalStackLayout { Spacing = 0.0, Children = { _chrome, _dropdownCard } };

        _itemsSubscription = new(this, RefreshDropdown);
        _selectedSubscription = new(this, OnSelectedChanged);
        Unloaded += (_, _) => CancelBlurClose();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                CancelBlurClose();
            }
        };

        RebuildTokens();
        UpdateChromeState();
    }

    /// <summary>
    /// Occurs when <see cref="SelectedOptions"/> changes.
    /// </summary>
    public event EventHandler<IReadOnlyList<WkOption>>? SelectionChanged;

    /// <summary>
    /// Gets or sets the field label displayed above the token input.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text associated with <see cref="Label"/>.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text displayed in the inline entry when adding options.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default add-option placeholder when <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the available <see cref="WkOption"/> suggestions displayed in the dropdown list.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Items { get; set; }

    /// <summary>
    /// Gets or sets the currently selected options rendered as removable chips.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Adding or removing options replaces this property with a new read-only list.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkOption>? SelectedOptions { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of selectable options.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to <c>0</c> impose no limit. When the limit is reached, the text entry is hidden and the dropdown closes on selection.
    /// </remarks>
    [BindableProperty]
    public partial int MaxSelections { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether submitting custom text via the keyboard adds a new <see cref="WkOption"/> whose value and label equal the trimmed input.
    /// </summary>
    [BindableProperty]
    public partial bool AllowCustomValues { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether adding and removing options is disabled.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed beneath the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets validation error text displayed beneath the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays an error state.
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
            case nameof(IsRequired):
            case nameof(LabelTooltip):
                _chrome.SetLabel(Label, IsRequired, LabelTooltip);
                break;
            case nameof(Placeholder):
                _entry.Placeholder = string.IsNullOrWhiteSpace(Placeholder)
                    ? WkUIStrings.Current.AddOptionPlaceholder
                    : Placeholder;
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RefreshDropdown();
                break;
            case nameof(SelectedOptions):
                _selectedSubscription.Set(SelectedOptions);
                OnSelectedChanged();
                break;
            case nameof(MaxSelections):
                RebuildTokens();
                RefreshDropdown();
                break;
            case nameof(IsReadOnly):
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled && !IsReadOnly;
                _toggleButton.IsEnabled = IsEnabled && !IsReadOnly;
                if (!IsEnabled || IsReadOnly)
                {
                    SetDropdownOpen(false);
                }

                RebuildTokens();
                UpdateChromeState();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateChromeState();
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                break;
        }
    }

    private static bool ContainsValue(IReadOnlyList<WkOption>? list, string value)
    {
        if (list is null)
        {
            return false;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Value, value, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsAtMax()
    {
        return MaxSelections > 0 && (SelectedOptions?.Count ?? 0) >= MaxSelections;
    }

    private void OnSelectedChanged()
    {
        RebuildTokens();
        RefreshDropdown();
        SelectionChanged?.Invoke(this, SelectedOptions ?? []);
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingEntry || !IsEnabled || IsReadOnly)
        {
            return;
        }

        SetDropdownOpen(true);
        RefreshDropdown();
    }

    private void OnEntryFocused(object? sender, FocusEventArgs e)
    {
        CancelBlurClose();
        if (IsEnabled && !IsReadOnly)
        {
            SetDropdownOpen(true);
            RefreshDropdown();
        }

        UpdateChromeState();
    }

    private void OnEntryUnfocused(object? sender, FocusEventArgs e)
    {
        UpdateChromeState();
        _ = CloseAfterBlurDelayAsync();
    }

    private void OnEntryCompleted(object? sender, EventArgs e)
    {
        if (!AllowCustomValues || !IsEnabled || IsReadOnly || IsAtMax())
        {
            return;
        }

        string raw = (_entry.Text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return;
        }

        AddOption(new WkOption { Value = raw, Label = raw });
    }

    private void OnToggleClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        CancelBlurClose();
        SetDropdownOpen(!_isDropdownOpen);
        if (_isDropdownOpen)
        {
            RefreshDropdown();
        }
    }

    private async Task CloseAfterBlurDelayAsync()
    {
        CancelBlurClose();
        CancellationTokenSource cts = new();
        _blurCloseCts = cts;
        try
        {
            await Task.Delay(BlurCloseDelayMs, cts.Token);
            if (!cts.IsCancellationRequested && !_entry.IsFocused)
            {
                SetDropdownOpen(false);
            }
        }
        catch (OperationCanceledException) { }
    }

    private void CancelBlurClose()
    {
        if (_blurCloseCts is { } cts)
        {
            _blurCloseCts = null;
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void SetDropdownOpen(bool open)
    {
        _isDropdownOpen = open;
        _dropdownCard.IsVisible = open;
        _toggleButton.Glyph = open
            ? MaterialGlyphs.KeyboardArrowUp
            : MaterialGlyphs.KeyboardArrowDown;
        UpdateChromeState();
    }

    private void AddOption(WkOption option)
    {
        if (!IsEnabled || IsReadOnly || IsAtMax())
        {
            return;
        }

        List<WkOption> next = SelectedOptions is not null ? [.. SelectedOptions] : [];
        if (ContainsValue(next, option.Value))
        {
            return;
        }

        next.Add(option);
        using (new WkSyncScope(ref _syncingEntry))
        {
            _entry.Text = string.Empty;
        }

        SelectedOptions = next.AsReadOnly();
    }

    private void RemoveOption(string value)
    {
        if (!IsEnabled || IsReadOnly || SelectedOptions is not { Count: > 0 } current)
        {
            return;
        }

        List<WkOption> next = [];
        for (int i = 0; i < current.Count; i++)
        {
            if (!string.Equals(current[i].Value, value, StringComparison.Ordinal))
            {
                next.Add(current[i]);
            }
        }

        SelectedOptions = next.AsReadOnly();
    }

    private void RebuildTokens()
    {
        _tokensWrap.Children.Clear();
        bool canModify = IsEnabled && !IsReadOnly;

        if (SelectedOptions is { Count: > 0 } selected)
        {
            for (int i = 0; i < selected.Count; i++)
            {
                WkOption opt = selected[i];
                WkChip chip = new()
                {
                    Text = opt.Label,
                    IsDismissible = canModify,
                    IsEnabled = IsEnabled,
                };
                string val = opt.Value;
                chip.Dismissed += (_, _) => RemoveOption(val);
                _tokensWrap.Children.Add(chip);
            }
        }

        bool showEntry = canModify && !IsAtMax();
        _entry.IsVisible = showEntry;
        if (showEntry)
        {
            _tokensWrap.Children.Add(_entry);
        }
    }

    private void RefreshDropdown()
    {
        _dropdownStack.Children.Clear();
        if (!_isDropdownOpen)
        {
            return;
        }

        string query = _entry.Text ?? string.Empty;
        IReadOnlyList<WkOption> items = Items ?? [];
        int added = 0;
        for (int i = 0; i < items.Count; i++)
        {
            WkOption opt = items[i];
            if (ContainsValue(SelectedOptions, opt.Value) || !opt.MatchesQuery(query))
            {
                continue;
            }

            if (added > 0)
            {
                _dropdownStack.Children.Add(new WkDivider());
            }

            WkListRow row = new()
            {
                Title = opt.Label,
                Subtitle = opt.Subtitle,
                LeadingGlyph = opt.Glyph,
                IsInteractive = true,
            };
            WkOption captured = opt;
            row.Clicked += (_, _) =>
            {
                CancelBlurClose();
                AddOption(captured);
                if (IsAtMax())
                {
                    SetDropdownOpen(false);
                }
            };
            _dropdownStack.Children.Add(row);
            added++;
        }

        if (added == 0)
        {
            _dropdownStack.Children.Add(
                new WkLabel
                {
                    Text = WkUIStrings.Current.NoMatchesFound,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    Margin = new Thickness(Spacings.Space150, Spacings.Space100),
                }
            );
        }
    }

    private void UpdateChromeState()
    {
        _chrome.ApplyVisualState(
            IsEnabled,
            _entry.IsFocused || _isDropdownOpen,
            HasError,
            IsReadOnly
        );
    }
}
