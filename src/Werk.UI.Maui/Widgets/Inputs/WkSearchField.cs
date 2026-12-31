using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Search input built on <see cref="Primitives.WkBorderlessEntry"/> with a leading search icon, live clear button, and submit command for filtering lists or pages.
/// Use <see cref="WkTextField"/> for labeled form inputs and <see cref="WkComboBox"/> for inline autocomplete suggestions.
/// </summary>
public sealed partial class WkSearchField : ContentView
{
    private readonly WkFieldChrome _chrome;
    private readonly WkIcon _searchIcon;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _clearButton;
    private bool _syncingText;

    /// <summary>
    /// Initializes a new instance of <see cref="WkSearchField"/>.
    /// </summary>
    public WkSearchField()
    {
        Content = new WkFieldChrome(
            new Grid
            {
                ColumnSpacing = Spacings.Space100,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Auto,
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    new WkIcon
                    {
                        Glyph = MaterialGlyphs.Search,
                        Size = WkSize.Small,
                        Tone = WkTone.Muted,
                    }
                        .CenterVertical()
                        .Assign(out _searchIcon)
                        .Column(0),
                    new WkBorderlessEntry
                    {
                        Placeholder = string.Empty,
                        ReturnType = ReturnType.Search,
                    }
                        .FillHorizontal()
                        .CenterVertical()
                        .Assign(out _entry)
                        .Column(1),
                    new WkIconButton
                    {
                        Glyph = MaterialGlyphs.Close,
                        Size = WkSize.Small,
                        Tone = WkTone.Muted,
                    }
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _clearButton)
                        .Column(2),
                },
            },
            new Thickness(Spacings.Space150, 0.0)
        ).Assign(out _chrome);

        _entry.TextChanged += OnInnerTextChanged;
        _entry.Focused += OnInnerFocusChanged;
        _entry.Unfocused += OnInnerFocusChanged;
        _entry.Completed += OnInnerCompleted;
        _clearButton.Clicked += OnClearClicked;

        WkAccessibility.SetDecorative(_searchIcon);
        WkAccessibility.SetSemantics(_clearButton, WkUIStrings.Current.ClearSearch);

        UpdateBorderState();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the user submits the search input via the keyboard return action.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets or sets the current search query text.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. The clear button is shown when enabled and this text is non-empty.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="Text"/> is empty.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the command forwarded to the underlying entry's return command when the user submits the query.
    /// </summary>
    [BindableProperty]
    public partial ICommand? SearchCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter forwarded with <see cref="SearchCommand"/>.
    /// </summary>
    [BindableProperty]
    public partial object? SearchCommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Text):
            {
                string value = Text ?? string.Empty;
                if (!_syncingText)
                {
                    using (new WkSyncScope(ref _syncingText))
                    {
                        _entry.Text = value;
                    }
                }

                _clearButton.IsVisible = IsEnabled && !string.IsNullOrEmpty(value);
                break;
            }
            case nameof(Placeholder):
                _entry.Placeholder = Placeholder ?? string.Empty;
                UpdateAccessibility();
                break;
            case nameof(SearchCommand):
            case nameof(SearchCommandParameter):
                _entry.ReturnCommand = SearchCommand;
                _entry.ReturnCommandParameter = SearchCommandParameter;
                break;
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled;
                _searchIcon.IsEnabled = IsEnabled;
                _clearButton.IsEnabled = IsEnabled;
                _clearButton.IsVisible = IsEnabled && !string.IsNullOrEmpty(Text);
                UpdateBorderState();
                UpdateAccessibility();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void OnInnerTextChanged(object? sender, TextChangedEventArgs e)
    {
        string value = e.NewTextValue ?? string.Empty;
        if (!_syncingText)
        {
            using (new WkSyncScope(ref _syncingText))
            {
                Text = value;
            }
        }

        _clearButton.IsVisible = IsEnabled && !string.IsNullOrEmpty(value);
    }

    private void OnInnerFocusChanged(object? sender, FocusEventArgs e)
    {
        UpdateBorderState();
    }

    private void OnInnerCompleted(object? sender, EventArgs e)
    {
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        Text = string.Empty;
    }

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, hasError: false);
        _searchIcon.Tone = IsEnabled && _entry.IsFocused ? WkTone.Primary : WkTone.Muted;
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(this, _entry, fallbackDescription: Placeholder);
    }
}
