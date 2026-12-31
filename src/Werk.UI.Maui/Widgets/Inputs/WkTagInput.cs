using System;
using System.Collections.Generic;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Inline token input inside field chrome that turns entered text into removable <see cref="WkChip"/> tags on comma, Enter, or add-button tap.
/// Use <see cref="WkChipGroup"/> when users pick from a fixed predefined list of tags.
/// </summary>
public sealed partial class WkTagInput : ContentView
{
    private const double MinEntryWidth = 110.0;

    private readonly WkFieldChrome _chrome;
    private readonly WkWrapLayout _tokensWrap;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _addButton;
    private readonly WkCollectionSubscription _tagsSubscription;
    private bool _syncingEntry;

    /// <summary>
    /// Initializes a new instance of <see cref="WkTagInput"/>.
    /// </summary>
    public WkTagInput()
    {
        _tokensWrap = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space75,
            VerticalSpacing = Spacings.Space75,
        };

        _entry = new WkBorderlessEntry
        {
            Placeholder = Placeholder ?? WkUIStrings.Current.TagInputPlaceholder,
            MinimumWidthRequest = MinEntryWidth,
            ReturnType = ReturnType.Done,
        }.CenterVertical();
        _entry.TextChanged += OnEntryTextChanged;
        _entry.Completed += (_, _) => CommitPendingText();
        _entry.Focused += (_, _) => UpdateBorderState();
        _entry.Unfocused += (_, _) => UpdateBorderState();

        _addButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Add,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Primary,
        };
        SemanticProperties.SetDescription(_addButton, WkUIStrings.Current.AddTag);
        _addButton.Clicked += (_, _) => CommitPendingText();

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
                    _addButton.CenterVertical().Column(1),
                },
            },
            new Thickness(Spacings.Space100, Spacings.Space75, Spacings.Space50, Spacings.Space75)
        );
        Content = _chrome;

        _tagsSubscription = new(this, RebuildTokens);
        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        RebuildTokens();
    }

    /// <summary>
    /// Occurs whenever <see cref="Tags"/> changes, passing an empty list when <see cref="Tags"/> is <see langword="null"/>.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? TagsChanged;

    /// <summary>
    /// Occurs once for each newly committed tag after <see cref="Tags"/> has been updated.
    /// </summary>
    public event EventHandler<string>? TagAdded;

    /// <summary>
    /// Occurs when a user dismisses a tag chip after <see cref="Tags"/> has been updated.
    /// </summary>
    public event EventHandler<string>? TagRemoved;

    /// <summary>
    /// Gets or sets the optional field label displayed above the token container.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text displayed from the field label chrome.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets placeholder text displayed in the inline tag entry.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, a localized tag-input placeholder is used.
    /// </remarks>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the list of committed tags displayed as chips.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<string>? Tags { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of tags users may add before the entry and add button are hidden.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to <c>0</c> allow unlimited tags. Existing items in <see cref="Tags"/> are not truncated if the list already exceeds this cap.
    /// </remarks>
    [BindableProperty]
    public partial int MaxTags { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether duplicate tag entries are permitted.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, uniqueness is checked using <see cref="StringComparison.OrdinalIgnoreCase"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowDuplicates { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether adding and removing tags is disabled while retaining read-only chrome styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays error styling and shows <see cref="ErrorText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed whenever <see cref="Tags"/> changes, receiving <see cref="Tags"/> or an empty list when <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial ICommand? TagsChangedCommand { get; set; }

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
                _entry.Placeholder = Placeholder ?? WkUIStrings.Current.TagInputPlaceholder;
                break;
            case nameof(Tags):
                _tagsSubscription.Set(Tags);
                RebuildTokens();
                TagsChanged?.Invoke(this, Tags ?? []);
                TagsChangedCommand.TryExecute(Tags ?? []);

                break;
            case nameof(MaxTags):
                RebuildTokens();
                break;
            case nameof(IsReadOnly):
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled && !IsReadOnly;
                _addButton.IsEnabled = IsEnabled && !IsReadOnly;
                UpdateBorderState();
                RebuildTokens();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateBorderState();
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                break;
        }
    }

    private bool IsAtMaxTags()
    {
        return MaxTags > 0 && (Tags?.Count ?? 0) >= MaxTags;
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingEntry)
        {
            return;
        }

        string text = e.NewTextValue ?? string.Empty;
        if (text.Contains(',', StringComparison.Ordinal))
        {
            CommitText(text);
        }
    }

    private void CommitPendingText()
    {
        CommitText(_entry.Text ?? string.Empty);
    }

    private void CommitText(string raw)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        string[] parts = raw.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
        using (new WkSyncScope(ref _syncingEntry))
        {
            _entry.Text = string.Empty;
        }

        if (parts.Length == 0)
        {
            return;
        }

        List<string> next = Tags is not null ? [.. Tags] : [];
        List<string> added = [];
        for (int i = 0; i < parts.Length; i++)
        {
            if (MaxTags > 0 && next.Count >= MaxTags)
            {
                break;
            }

            string candidate = parts[i];
            if (
                !AllowDuplicates
                && next.Exists(t => string.Equals(t, candidate, StringComparison.OrdinalIgnoreCase))
            )
            {
                continue;
            }

            next.Add(candidate);
            added.Add(candidate);
        }

        if (added.Count == 0)
        {
            return;
        }

        Tags = next.AsReadOnly();
        for (int i = 0; i < added.Count; i++)
        {
            TagAdded?.Invoke(this, added[i]);
        }
    }

    private void RemoveTag(int index)
    {
        if (
            !IsEnabled
            || IsReadOnly
            || Tags is not { Count: > 0 } current
            || index < 0
            || index >= current.Count
        )
        {
            return;
        }

        List<string> next = [.. current];
        string removed = next[index];
        next.RemoveAt(index);
        Tags = next.AsReadOnly();
        TagRemoved?.Invoke(this, removed);
    }

    private void RebuildTokens()
    {
        _tokensWrap.Children.Clear();
        bool canModify = IsEnabled && !IsReadOnly;

        if (Tags is { Count: > 0 } tags)
        {
            for (int i = 0; i < tags.Count; i++)
            {
                int capturedIndex = i;
                WkChip chip = new()
                {
                    Text = tags[i],
                    IsDismissible = canModify,
                    IsEnabled = IsEnabled,
                };
                chip.Dismissed += (_, _) => RemoveTag(capturedIndex);
                _tokensWrap.Children.Add(chip);
            }
        }

        bool showInput = canModify && !IsAtMaxTags();
        _entry.IsVisible = showInput;
        _addButton.IsVisible = showInput;
        if (showInput)
        {
            _tokensWrap.Children.Add(_entry);
        }
    }

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, HasError, IsReadOnly);
    }
}
