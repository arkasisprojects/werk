using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Modal quick-search command palette displaying live-filtered <see cref="WkCommandItem"/> entries with optional categories and shortcut hints.
/// Commonly bound to a desktop shortcut such as Ctrl+K; use <see cref="WkActionMenu"/> for anchored contextual lists.
/// </summary>
public sealed partial class WkCommandPalette : ContentView
{
    private const double PreferredWidth = 540.0;
    private const double MaxListHeight = 360.0;
    private const double ShortcutColumnWidth = 64.0;

    private readonly WkPopupHost _popupHost;
    private readonly List<WkCommandItem> _filteredItems = [];
    private WkSearchField? _activeSearch;
    private VerticalStackLayout? _activeResults;
    private WkLabel? _activeEmptyLabel;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCommandPalette"/> class.
    /// </summary>
    public WkCommandPalette()
    {
        SfPopup popup = WkPopupFactory.CreateModalPopup(
            preferredWidth: PreferredWidth,
            cornerRadius: CornerRadii.Large,
            autoSizeHeight: true,
            dismissOnOutsideTap: true
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: _ => HandleClosed(),
            onDetaching: ResetActiveRefs
        );

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs after an enabled command item is selected or submitted and its callbacks have been invoked.
    /// </summary>
    public event EventHandler<WkCommandItem>? CommandExecuted;

    /// <summary>
    /// Occurs when the command palette popup closes.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the searchable list of command items presented in the palette.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkCommandItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the optional placeholder text displayed in the search input; falls back to the localized default when <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the optional message shown when no commands match the current search query; falls back to the localized default when <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the command palette popup is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so outside-tap dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Opens the command palette by setting <see cref="IsOpen"/> to <see langword="true"/>.
    /// </summary>
    public void Open()
    {
        IsOpen = true;
    }

    /// <summary>
    /// Closes the command palette popup if it is open.
    /// </summary>
    public void Close()
    {
        _popupHost.Close();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                RebuildResults(_activeSearch?.Text ?? string.Empty);
                break;
            case nameof(Placeholder):
                _activeSearch?.Placeholder = Placeholder
                    ?? WkUIStrings.Current.CommandPalettePlaceholder;
                break;
            case nameof(EmptyText):
                _activeEmptyLabel?.Text = EmptyText ?? WkUIStrings.Current.NoMatchingCommands;
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static bool MatchesQuery(WkCommandItem item, string query)
    {
        return string.IsNullOrWhiteSpace(query)
            || item.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || (item.Subtitle?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)
            || (item.Category?.Contains(query, StringComparison.OrdinalIgnoreCase) == true);
    }

    private void PresentPopup(SfPopup popup)
    {
        popup.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(PreferredWidth);

        WkSearchField searchField = new()
        {
            Placeholder = Placeholder ?? WkUIStrings.Current.CommandPalettePlaceholder,
        };
        searchField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                RebuildResults(searchField.Text ?? string.Empty);
            }
        };
        searchField.Completed += (_, _) => ExecuteFirstEnabledMatch();
        searchField.Loaded += (_, _) => _ = searchField.Focus();

        VerticalStackLayout resultsStack = new()
        {
            Spacing = 2.0,
            Padding = new Thickness(Spacings.Space100, Spacings.Space100),
        };
        WkLabel emptyLabel = new()
        {
            Text = EmptyText ?? WkUIStrings.Current.NoMatchingCommands,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            IsVisible = false,
            Margin = new Thickness(Spacings.Space200, Spacings.Space300),
        };

        ScrollView scrollView = new()
        {
            MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(
                MaxListHeight,
                verticalMargin: WkPopupFactory.VerticalOverlayMargin
            ),
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children = { resultsStack, emptyLabel },
            },
        };

        VerticalStackLayout container = new()
        {
            Spacing = 0.0,
            Children =
            {
                new ContentView
                {
                    Padding = new Thickness(Spacings.Space150, Spacings.Space150),
                    Content = searchField,
                },
                new WkDivider(),
                scrollView,
            },
        };
        container.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);

        _activeSearch = searchField;
        _activeResults = resultsStack;
        _activeEmptyLabel = emptyLabel;

        RebuildResults(string.Empty);
        popup.ContentTemplate = new DataTemplate(() => container);
        popup.Show();
    }

    private void RebuildResults(string query)
    {
        if (_activeResults is null || _activeEmptyLabel is null)
        {
            return;
        }

        _activeResults.Children.Clear();
        _filteredItems.Clear();

        if (Items is { Count: > 0 } items)
        {
            string trimmed = query.Trim();
            bool hasShortcuts = false;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is { } item && MatchesQuery(item, trimmed))
                {
                    _filteredItems.Add(item);
                    if (!string.IsNullOrWhiteSpace(item.Shortcut))
                    {
                        hasShortcuts = true;
                    }
                }
            }

            for (int i = 0; i < _filteredItems.Count; i++)
            {
                _activeResults.Children.Add(BuildCommandRow(_filteredItems[i], hasShortcuts));
            }
        }

        _activeEmptyLabel.IsVisible = _filteredItems.Count == 0;
    }

    private Border BuildCommandRow(WkCommandItem item, bool reserveShortcutColumn)
    {
        Grid rowGrid = new()
        {
            ColumnSpacing = Spacings.Space125,
            Padding = new Thickness(Spacings.Space125, Spacings.Space100),
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto,
                reserveShortcutColumn ? new GridLength(ShortcutColumnWidth) : new GridLength(0.0)
            ),
        };

        if (!string.IsNullOrEmpty(item.Glyph))
        {
            rowGrid.Children.Add(
                new WkIcon
                {
                    Glyph = item.Glyph,
                    Size = WkSize.Small,
                    Tone = item.Tone == WkTone.Default ? WkTone.Muted : item.Tone,
                    IsEnabled = item.IsEnabled,
                    InputTransparent = true,
                }
                    .CenterVertical()
                    .Column(0)
            );
        }

        VerticalStackLayout textStack = new()
        {
            Spacing = 0.0,
            VerticalOptions = LayoutOptions.Center,
        };
        textStack.Children.Add(
            new WkLabel
            {
                Text = item.Title,
                Variant = WkLabelVariant.BodyMedium,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
                IsEnabled = item.IsEnabled,
                InputTransparent = true,
            }
        );
        if (!string.IsNullOrWhiteSpace(item.Subtitle))
        {
            textStack.Children.Add(
                new WkLabel
                {
                    Text = item.Subtitle,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = item.IsEnabled,
                    InputTransparent = true,
                }
            );
        }

        rowGrid.Children.Add(textStack.Column(1));

        if (!string.IsNullOrWhiteSpace(item.Category))
        {
            rowGrid.Children.Add(
                new WkBadge
                {
                    Text = item.Category,
                    Tone = WkTone.Muted,
                    IsEnabled = item.IsEnabled,
                }
                    .CenterVertical()
                    .Column(2)
            );
        }

        if (!string.IsNullOrWhiteSpace(item.Shortcut))
        {
            rowGrid.Children.Add(
                new WkLabel
                {
                    Text = item.Shortcut,
                    Variant = WkLabelVariant.Code,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.End,
                    IsEnabled = item.IsEnabled,
                    InputTransparent = true,
                }
                    .CenterVertical()
                    .Column(3)
            );
        }

        return WkToneResources.CreateHoverSurface(
            rowGrid,
            () => ExecuteItem(item),
            isInteractive: item.IsEnabled,
            semanticsDescription: item.Title
        );
    }

    private void ExecuteFirstEnabledMatch()
    {
        for (int i = 0; i < _filteredItems.Count; i++)
        {
            if (_filteredItems[i].IsEnabled)
            {
                ExecuteItem(_filteredItems[i]);
                return;
            }
        }
    }

    private void ExecuteItem(WkCommandItem item)
    {
        if (!item.IsEnabled)
        {
            return;
        }

        _popupHost.Close();
        item.Action?.Invoke();
        item.Command.TryExecute(item.CommandParameter);

        CommandExecuted?.Invoke(this, item);
    }

    private void HandleClosed()
    {
        ResetActiveRefs();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void ResetActiveRefs()
    {
        _activeSearch = null;
        _activeResults = null;
        _activeEmptyLabel = null;
        _filteredItems.Clear();
    }
}
