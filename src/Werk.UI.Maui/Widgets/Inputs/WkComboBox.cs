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
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Editable autocomplete input built on <see cref="Primitives.WkBorderlessEntry"/> with an inline floating <see cref="Layout.WkCard"/> suggestion list of <see cref="WkOption"/> items that preserves soft-keyboard focus while typing.
/// Use <see cref="WkTextField"/> for free-form text, <see cref="WkSelectField"/> for modal option picking, and <see cref="WkSearchField"/> for list search bars.
/// </summary>
public sealed partial class WkComboBox : ContentView
{
    private const double DropdownMaxHeight = 220.0;
    private const int QueryDebounceMs = 150;
    private const int BlurCloseDelayMs = 180;

    private readonly WkFieldChrome _chrome;
    private readonly WkIcon _leadingIcon;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _clearButton;
    private readonly WkIconButton _toggleButton;
    private readonly WkCard _dropdownCard;
    private readonly VerticalStackLayout _dropdownStack;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkPointerState _dropdownPointer;
    private CancellationTokenSource? _queryCts;
    private CancellationTokenSource? _blurCloseCts;
    private bool _syncingEntryText;
    private bool _syncingFromText;
    private bool _syncingFromSelection;
    private bool _suppressDropdownRefresh;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkComboBox"/> class.
    /// </summary>
    public WkComboBox()
    {
        Content = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children =
            {
                new WkFieldChrome(
                    new Grid
                    {
                        ColumnSpacing = Spacings.Space100,
                        ColumnDefinitions = GridRowsColumns.Columns.Define(
                            GridLength.Auto,
                            GridLength.Star,
                            GridLength.Auto,
                            GridLength.Auto
                        ),
                        Children =
                        {
                            new WkIcon { Size = WkSize.Small, Tone = WkTone.Muted }
                                .CenterVertical()
                                .IsVisible(false)
                                .Assign(out _leadingIcon)
                                .Column(0),
                            new WkBorderlessEntry()
                                .FillHorizontal()
                                .CenterVertical()
                                .Assign(out _entry)
                                .Column(1),
                            new WkIconButton
                            {
                                Glyph = MaterialGlyphs.Close,
                                Size = WkSize.Small,
                                Variant = WkIconButtonVariant.Standard,
                                Tone = WkTone.Muted,
                            }
                                .CenterVertical()
                                .IsVisible(false)
                                .Assign(out _clearButton)
                                .Column(2),
                            new WkIconButton
                            {
                                Glyph = MaterialGlyphs.KeyboardArrowDown,
                                Size = WkSize.Small,
                                Variant = WkIconButtonVariant.Standard,
                                Tone = WkTone.Muted,
                            }
                                .CenterVertical()
                                .Assign(out _toggleButton)
                                .Column(3),
                        },
                    },
                    new Thickness(Spacings.Space150, 0.0)
                ).Assign(out _chrome),
                new WkCard
                {
                    Variant = WkCardVariant.Outlined,
                    IsVisible = false,
                    Margin = new Thickness(0.0, Spacings.Space50, 0.0, 0.0),
                    Content = new ScrollView
                    {
                        MaximumHeightRequest = DropdownMaxHeight,
                        Content = new VerticalStackLayout { Spacing = 0.0 }.Assign(
                            out _dropdownStack
                        ),
                    },
                }
                    .Padding(0)
                    .Assign(out _dropdownCard),
            },
        };

        _entry.TextChanged += OnInnerTextChanged;
        _entry.Focused += OnInnerFocusChanged;
        _entry.Unfocused += OnInnerFocusChanged;
        _entry.Completed += OnInnerCompleted;
        _clearButton.Clicked += OnClearClicked;
        _toggleButton.Clicked += OnToggleClicked;
        _dropdownPointer = new(_dropdownCard, static () => { });
        Unloaded += (_, _) => CleanupOnDetach();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                CleanupOnDetach();
            }
        };
        _itemsSubscription = new(this, OnItemsCollectionChanged);

        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetSemantics(_clearButton, WkUIStrings.Current.Clear);
        WkAccessibility.SetSemantics(_toggleButton, WkUIStrings.Current.ToggleOptions);

        UpdateClearButtonState();
        UpdateToggleButtonState();
        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="SelectedOption"/> changes.
    /// </summary>
    public event EventHandler<WkOption?>? SelectionChanged;

    /// <summary>
    /// Occurs when <see cref="Text"/> changes.
    /// </summary>
    public event EventHandler<string>? TextChanged;

    /// <summary>
    /// Occurs when the user confirms input via the keyboard return action.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets or sets the field label displayed above the input.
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
    /// Gets or sets the editable text in the input field.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Editing the text to a value that no longer matches <see cref="SelectedOption"/>'s label clears <see cref="SelectedOption"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="Text"/> is empty.
    /// </summary>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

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

    /// <summary>
    /// Gets or sets an optional Material Symbols glyph shown at the start of the input field.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a clear button is displayed when the input contains text and is editable. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsClearable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the input prevents text entry and dropdown opening.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the static list of candidate <see cref="WkOption"/> items filtered locally when <see cref="QueryProvider"/> is <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Items { get; set; }

    /// <summary>
    /// Gets or sets the currently selected option.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Assigning an option synchronizes <see cref="Text"/> to <see cref="WkOption.Label"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial WkOption? SelectedOption { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the inline suggestion dropdown is open.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Forced closed when disabled or read-only.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsDropdownOpen { get; set; }

    /// <summary>
    /// Gets or sets an optional asynchronous suggestion provider invoked with the current query and cancellation token.
    /// </summary>
    /// <remarks>
    /// Typing debounces provider invocations. Non-critical exceptions clear the suggestion list.
    /// </remarks>
    [BindableProperty]
    public partial Func<
        string,
        CancellationToken,
        Task<IReadOnlyList<WkOption>>
    >? QueryProvider { get; set; }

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
                UpdateAccessibility();
                break;
            case nameof(Text):
            {
                string value = Text ?? string.Empty;
                if (!_syncingEntryText)
                {
                    using (new WkSyncScope(ref _syncingEntryText))
                    {
                        _entry.Text = value;
                    }
                }

                if (
                    !_syncingFromSelection
                    && !_syncingFromText
                    && SelectedOption is not null
                    && !string.Equals(SelectedOption.Label, value, StringComparison.Ordinal)
                )
                {
                    using (new WkSyncScope(ref _syncingFromText))
                    {
                        SelectedOption = null;
                    }
                }

                UpdateClearButtonState();
                TextChanged?.Invoke(this, value);
                if (IsDropdownOpen && !_suppressDropdownRefresh && !_syncingFromSelection)
                {
                    RefreshDropdown(value, debounce: false);
                }

                break;
            }
            case nameof(Placeholder):
                _entry.Placeholder = Placeholder ?? string.Empty;
                UpdateAccessibility();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                UpdateAccessibility();
                break;
            case nameof(HasError):
                UpdateBorderState();
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                UpdateAccessibility();
                break;
            case nameof(LeadingGlyph):
                _leadingIcon.Glyph = LeadingGlyph ?? string.Empty;
                _leadingIcon.IsVisible = !string.IsNullOrEmpty(LeadingGlyph);
                break;
            case nameof(IsClearable):
                UpdateClearButtonState();
                break;
            case nameof(IsReadOnly):
                _entry.IsReadOnly = IsReadOnly;
                UpdateClearButtonState();
                UpdateToggleButtonState();
                if (IsReadOnly && IsDropdownOpen)
                {
                    IsDropdownOpen = false;
                }

                UpdateBorderState();
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                if (IsDropdownOpen && QueryProvider is null)
                {
                    RefreshDropdown(ResolveOpenQuery(), debounce: false);
                }

                break;
            case nameof(SelectedOption):
                if (!_syncingFromText)
                {
                    string targetText = SelectedOption?.Label ?? string.Empty;
                    using (new WkSyncScope(ref _syncingFromSelection))
                    {
                        if (
                            !string.Equals(
                                Text ?? string.Empty,
                                targetText,
                                StringComparison.Ordinal
                            )
                        )
                        {
                            Text = targetText;
                        }
                    }
                }

                if (IsDropdownOpen)
                {
                    RefreshDropdown(ResolveOpenQuery(), debounce: false);
                }

                SelectionChanged?.Invoke(this, SelectedOption);
                break;
            case nameof(IsDropdownOpen):
                _toggleButton.Glyph = IsDropdownOpen
                    ? MaterialGlyphs.KeyboardArrowUp
                    : MaterialGlyphs.KeyboardArrowDown;
                UpdateBorderState();
                if (IsDropdownOpen)
                {
                    if (!IsEnabled || IsReadOnly)
                    {
                        IsDropdownOpen = false;
                        break;
                    }

                    if (!_suppressDropdownRefresh)
                    {
                        RefreshDropdown(ResolveOpenQuery(), debounce: false);
                    }
                    else
                    {
                        UpdateDropdownVisibility();
                    }
                }
                else
                {
                    CancelAndClear(ref _queryCts);
                    _dropdownCard.IsVisible = false;
                }

                break;
            case nameof(QueryProvider):
                CancelAndClear(ref _queryCts);
                if (IsDropdownOpen)
                {
                    RefreshDropdown(ResolveOpenQuery(), debounce: false);
                }

                break;
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled;
                _leadingIcon.IsEnabled = IsEnabled;
                UpdateClearButtonState();
                UpdateToggleButtonState();
                UpdateBorderState();
                UpdateAccessibility();
                if (!IsEnabled && IsDropdownOpen)
                {
                    IsDropdownOpen = false;
                }

                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private static IReadOnlyList<WkOption> FilterItems(IReadOnlyList<WkOption>? items, string query)
    {
        if (items is not { Count: > 0 })
        {
            return [];
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return items;
        }

        List<WkOption> matches = [];
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is { } option && option.MatchesQuery(query))
            {
                matches.Add(option);
            }
        }

        return matches;
    }

    private static void CancelAndClear(ref CancellationTokenSource? slot)
    {
        CancellationTokenSource? pending = Interlocked.Exchange(ref slot, null);
        if (pending is null)
        {
            return;
        }

        try
        {
            pending.Cancel();
        }
        catch (ObjectDisposedException) { }
    }

    private void CleanupOnDetach()
    {
        CancelAndClear(ref _blurCloseCts);
        CancelAndClear(ref _queryCts);
        if (IsDropdownOpen)
        {
            IsDropdownOpen = false;
        }
    }

    private void OnItemsCollectionChanged()
    {
        if (IsDropdownOpen && QueryProvider is null)
        {
            RefreshDropdown(ResolveOpenQuery(), debounce: false);
        }
    }

    private void OnInnerTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingEntryText)
        {
            return;
        }

        string value = e.NewTextValue ?? string.Empty;
        using (new WkSyncScope(ref _syncingEntryText))
        using (new WkSyncScope(ref _suppressDropdownRefresh))
        {
            Text = value;
        }

        if (!IsEnabled || IsReadOnly || _syncingFromSelection)
        {
            return;
        }

        if (!IsDropdownOpen)
        {
            using (new WkSyncScope(ref _suppressDropdownRefresh))
            {
                IsDropdownOpen = true;
            }
        }

        RefreshDropdown(value, debounce: true);
    }

    private void OnInnerFocusChanged(object? sender, FocusEventArgs e)
    {
        UpdateBorderState();
        if (e.IsFocused)
        {
            CancelAndClear(ref _blurCloseCts);
        }
        else if (IsDropdownOpen)
        {
            _ = ScheduleBlurCloseAsync();
        }
    }

    private async Task ScheduleBlurCloseAsync()
    {
        CancelAndClear(ref _blurCloseCts);
        using CancellationTokenSource cts = new();
        _blurCloseCts = cts;
        CancellationToken token = cts.Token;

        try
        {
            await Task.Delay(BlurCloseDelayMs, token);
            if (
                token.IsCancellationRequested
                || !ReferenceEquals(_blurCloseCts, cts)
                || _entry.IsFocused
                || !IsDropdownOpen
                || _dropdownPointer.IsPressed
            )
            {
                return;
            }

            IsDropdownOpen = false;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_blurCloseCts, cts))
            {
                _blurCloseCts = null;
            }
        }
    }

    private void OnInnerCompleted(object? sender, EventArgs e)
    {
        if (IsDropdownOpen)
        {
            IsDropdownOpen = false;
        }

        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        CancelAndClear(ref _blurCloseCts);
        using (new WkSyncScope(ref _syncingFromText))
        using (new WkSyncScope(ref _suppressDropdownRefresh))
        {
            SelectedOption = null;
            Text = string.Empty;
        }

        if (IsDropdownOpen)
        {
            RefreshDropdown(string.Empty, debounce: false);
        }
    }

    private void OnToggleClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        CancelAndClear(ref _blurCloseCts);
        if (_dropdownCard.IsVisible)
        {
            IsDropdownOpen = false;
            return;
        }

        if (IsDropdownOpen)
        {
            RefreshDropdown(string.Empty, debounce: false);
            return;
        }

        if (QueryProvider is null && FilterItems(Items, ResolveOpenQuery()).Count == 0)
        {
            return;
        }

        IsDropdownOpen = true;
    }

    private void OnOptionRowClicked(WkOption option)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        CancelAndClear(ref _blurCloseCts);
        using WkSyncScope _ = new(ref _syncingFromSelection);
        if (IsDropdownOpen)
        {
            IsDropdownOpen = false;
        }

        SelectedOption = option;
    }

    private string ResolveOpenQuery()
    {
        string current = Text ?? string.Empty;
        return
            string.IsNullOrEmpty(current)
            || (
                SelectedOption is not null
                && string.Equals(SelectedOption.Label, current, StringComparison.Ordinal)
            )
            ? string.Empty
            : current;
    }

    private void RefreshDropdown(string query, bool debounce)
    {
        if (QueryProvider is not null)
        {
            _ = RunQueryAsync(query, debounce);
        }
        else
        {
            CancelAndClear(ref _queryCts);
            ApplyDropdownItems(FilterItems(Items, query));
        }
    }

    private async Task RunQueryAsync(string query, bool debounce)
    {
        CancelAndClear(ref _queryCts);

        Func<string, CancellationToken, Task<IReadOnlyList<WkOption>>>? provider = QueryProvider;
        if (provider is null)
        {
            return;
        }

        using CancellationTokenSource cts = new();
        _queryCts = cts;
        CancellationToken token = cts.Token;

        try
        {
            if (debounce)
            {
                await Task.Delay(QueryDebounceMs, token);
            }

            IReadOnlyList<WkOption>? results = await provider(query, token);
            if (
                token.IsCancellationRequested
                || !ReferenceEquals(_queryCts, cts)
                || !IsDropdownOpen
            )
            {
                return;
            }

            ApplyDropdownItems(results ?? []);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex))
        {
            if (ReferenceEquals(_queryCts, cts))
            {
                ApplyDropdownItems([]);
            }
        }
        finally
        {
            if (ReferenceEquals(_queryCts, cts))
            {
                _queryCts = null;
            }
        }
    }

    private void ApplyDropdownItems(IReadOnlyList<WkOption> results)
    {
        _dropdownStack.Children.Clear();

        for (int i = 0; i < results.Count; i++)
        {
            if (results[i] is not { } option)
            {
                continue;
            }

            if (_dropdownStack.Children.Count > 0)
            {
                _dropdownStack.Children.Add(new WkDivider());
            }
            bool isSelected =
                SelectedOption is not null
                && string.Equals(SelectedOption.Value, option.Value, StringComparison.Ordinal);

            View? trailing = null;
            if (isSelected)
            {
                WkIcon checkIcon = new WkIcon
                {
                    Glyph = MaterialGlyphs.Check,
                    Size = WkSize.Small,
                    Tone = WkTone.Primary,
                }.CenterVertical();
                WkAccessibility.SetDecorative(checkIcon);
                trailing = checkIcon;
            }

            WkListRow row = new()
            {
                Title = option.Label,
                Subtitle = option.Subtitle,
                LeadingGlyph = option.Glyph,
                TrailingContent = trailing,
            };
            row.Clicked += (_, _) => OnOptionRowClicked(option);
            _dropdownStack.Children.Add(row);
        }

        UpdateDropdownVisibility();
    }

    private void UpdateDropdownVisibility()
    {
        _dropdownCard.IsVisible =
            IsDropdownOpen && IsEnabled && !IsReadOnly && _dropdownStack.Children.Count > 0;
    }

    private void UpdateClearButtonState()
    {
        bool canClear = IsClearable && IsEnabled && !IsReadOnly && !string.IsNullOrEmpty(Text);
        _clearButton.IsVisible = canClear;
        _clearButton.IsEnabled = IsEnabled && !IsReadOnly;
    }

    private void UpdateToggleButtonState()
    {
        _toggleButton.IsEnabled = IsEnabled && !IsReadOnly;
    }

    private void UpdateBorderState()
    {
        bool active = (_entry.IsFocused || IsDropdownOpen) && !IsReadOnly;
        _chrome.ApplyVisualState(IsEnabled, active, HasError, IsReadOnly);
        _leadingIcon.Tone =
            !IsEnabled ? WkTone.Muted
            : HasError ? WkTone.Error
            : active ? WkTone.Primary
            : WkTone.Muted;
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _entry,
            fallbackDescription: WkAccessibility.JoinParts(Label, Placeholder),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
