using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Compact read-only key-value list with optional icons, monospace values, <see cref="WkBadge"/> chips, and one-tap clipboard copy buttons.
/// Commonly used on diagnostics, sync detail, and mission inspection screens.
/// </summary>
public sealed partial class WkKeyValueList : ContentView
{
    private const int CopyFeedbackDurationMs = 1200;

    private readonly WkLabel _titleLabel;
    private readonly VerticalStackLayout _rowsStack = new() { Spacing = 0.0 };
    private readonly WkCard _card;
    private readonly ContentView _listHost = new();
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly Dictionary<WkIconButton, int> _rowCopyVersions = [];
    private int _feedbackGeneration;

    /// <summary>
    /// Initializes a new instance of <see cref="WkKeyValueList"/>.
    /// </summary>
    public WkKeyValueList()
    {
        _card = new WkCard { Variant = WkCardVariant.Outlined, Content = null }.Padding(0);
        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new WkLabel { Variant = WkLabelVariant.LabelLarge, Tone = WkTone.Muted }
                    .Margins(left: Spacings.Space100, right: Spacings.Space100)
                    .IsVisible(false)
                    .Assign(out _titleLabel),
                _listHost,
            },
        };

        _itemsSubscription = new(this, RebuildRows);
        Unloaded += (_, _) => InvalidatePendingFeedback();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                InvalidatePendingFeedback();
            }
        };

        UpdateContainerChrome();
        RebuildRows();
    }

    /// <summary>
    /// Occurs after a row's copy action runs, supplying the copied <see cref="WkKeyValueItem"/>.
    /// </summary>
    /// <remarks>This event is raised even if writing to the platform clipboard throws a non-critical exception.</remarks>
    public event EventHandler<WkKeyValueItem>? ItemCopied;

    /// <summary>
    /// Gets or sets the optional heading displayed above the list.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the key-value rows to display.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkKeyValueItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether rows are wrapped in an outlined <see cref="WkCard"/> container. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowCard { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether horizontal <see cref="WkDivider"/> elements are inserted between rows. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowDividers { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                _titleLabel.IsVisible = !string.IsNullOrWhiteSpace(Title);
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildRows();
                break;
            case nameof(ShowCard):
                UpdateContainerChrome();
                RebuildRows();
                break;
            case nameof(ShowDividers):
                RebuildRows();
                break;
            case nameof(IsEnabled):
                _titleLabel.IsEnabled = IsEnabled;
                _card.IsEnabled = IsEnabled;
                RebuildRows();
                break;
        }
    }

    private void UpdateContainerChrome()
    {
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

    private void RebuildRows()
    {
        InvalidatePendingFeedback();
        _rowsStack.Children.Clear();

        if (Items is not { Count: > 0 } items)
        {
            _card.IsVisible = false;
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } item)
            {
                continue;
            }

            if (_rowsStack.Children.Count > 0 && ShowDividers)
            {
                _rowsStack.Children.Add(new WkDivider());
            }

            _rowsStack.Children.Add(BuildRow(item));
        }

        _card.IsVisible = _rowsStack.Children.Count > 0;
    }

    private Grid BuildRow(WkKeyValueItem item)
    {
        HorizontalStackLayout leadingGroup = new()
        {
            Spacing = Spacings.Space100,
            VerticalOptions = LayoutOptions.Center,
        };
        if (!string.IsNullOrEmpty(item.Glyph))
        {
            leadingGroup.Children.Add(
                new WkIcon
                {
                    Glyph = item.Glyph,
                    Size = WkSize.Small,
                    Tone = WkTone.Muted,
                    IsEnabled = IsEnabled,
                }.CenterVertical()
            );
        }

        leadingGroup.Children.Add(
            new WkLabel
            {
                Text = item.Label,
                Variant = WkLabelVariant.BodySmall,
                Tone = WkTone.Muted,
                IsEnabled = IsEnabled,
            }.CenterVertical()
        );

        HorizontalStackLayout trailingGroup = new()
        {
            Spacing = Spacings.Space100,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
        };
        if (!string.IsNullOrWhiteSpace(item.BadgeText))
        {
            trailingGroup.Children.Add(
                new WkBadge { Text = item.BadgeText, Tone = item.BadgeTone }.CenterVertical()
            );
        }

        trailingGroup.Children.Add(
            new WkLabel
            {
                Text = item.Value,
                Variant = item.IsMonospace ? WkLabelVariant.Code : WkLabelVariant.BodySmall,
                HorizontalTextAlignment = TextAlignment.End,
                LineBreakMode = LineBreakMode.MiddleTruncation,
                MaxLines = 2,
                IsEnabled = IsEnabled,
            }.CenterVertical()
        );

        if (item.IsCopyable)
        {
            WkIconButton copyButton = new()
            {
                Glyph = MaterialGlyphs.ContentCopy,
                Size = WkSize.Small,
                Variant = WkIconButtonVariant.Standard,
                Tone = WkTone.Muted,
                IsEnabled = IsEnabled,
            };
            SemanticProperties.SetDescription(
                copyButton,
                WkUIStrings.Format(WkUIStrings.Current.CopyItemFormat, item.Label)
            );
            copyButton.Clicked += (_, _) => _ = CopyItemAsync(item, copyButton);
            trailingGroup.Children.Add(copyButton.CenterVertical());
        }

        Grid row = new()
        {
            ColumnSpacing = Spacings.Space150,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star),
            Padding = ShowCard
                ? new Thickness(Spacings.Space200, Spacings.Space125)
                : new Thickness(0.0, Spacings.Space100),
            Children = { leadingGroup.Column(0), trailingGroup.Column(1) },
        };
        return row;
    }

    private async Task CopyItemAsync(WkKeyValueItem item, WkIconButton button)
    {
        int generation = _feedbackGeneration;
        try
        {
            await Clipboard.Default.SetTextAsync(item.Value);
        }
        catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex)) { }

        ItemCopied?.Invoke(this, item);
        if (generation != _feedbackGeneration)
        {
            return;
        }

        int nextVersion = _rowCopyVersions.GetValueOrDefault(button) + 1;
        _rowCopyVersions[button] = nextVersion;
        button.Glyph = MaterialGlyphs.Check;
        button.Tone = WkTone.Success;

        await Task.Delay(CopyFeedbackDurationMs);
        if (
            generation != _feedbackGeneration
            || !_rowCopyVersions.TryGetValue(button, out int currentVersion)
            || currentVersion != nextVersion
        )
        {
            return;
        }

        button.Glyph = MaterialGlyphs.ContentCopy;
        button.Tone = WkTone.Muted;
    }

    private void InvalidatePendingFeedback()
    {
        _feedbackGeneration++;
        _rowCopyVersions.Clear();
    }
}
