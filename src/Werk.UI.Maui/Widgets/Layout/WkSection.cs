using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Grouped settings or list section with an optional header, footer, and a <see cref="WkCard"/> framing stacked rows separated by <see cref="WkDivider"/>.
/// Typically populated with <see cref="WkListRow"/> or input rows.
/// </summary>
public sealed partial class WkSection : ContentView
{
    private readonly ObservableCollection<View> _rows = [];
    private readonly VerticalStackLayout _rowsStack;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _footerLabel;
    private readonly WkCard _card;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSection"/> class.
    /// </summary>
    public WkSection()
    {
        _rows.CollectionChanged += OnRowsCollectionChanged;

        Content = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children =
            {
                new WkLabel { Variant = WkLabelVariant.LabelLarge, Tone = WkTone.Muted }
                    .Margins(
                        left: Spacings.Space100,
                        right: Spacings.Space100,
                        bottom: Spacings.Space50
                    )
                    .IsVisible(false)
                    .Assign(out _titleLabel),
                new WkCard
                {
                    Variant = WkCardVariant.Outlined,
                    IsVisible = false,
                    Content = new VerticalStackLayout { Spacing = 0.0 }.Assign(out _rowsStack),
                }
                    .Padding(0)
                    .Assign(out _card),
                new WkLabel { Variant = WkLabelVariant.BodySmall, Tone = WkTone.Muted }
                    .Margins(
                        left: Spacings.Space100,
                        top: Spacings.Space50,
                        right: Spacings.Space100
                    )
                    .IsVisible(false)
                    .Assign(out _footerLabel),
            },
        };

        SemanticProperties.SetHeadingLevel(_titleLabel, SemanticHeadingLevel.Level3);
    }

    /// <summary>
    /// Gets the mutable collection of row views displayed inside the section card.
    /// </summary>
    public IList<View> Rows => _rows;

    /// <summary>
    /// Gets or sets the optional header title displayed above the section card.
    /// </summary>
    /// <remarks>The header label is hidden when <see langword="null"/> or whitespace.</remarks>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the optional footer text displayed below the section card.
    /// </summary>
    /// <remarks>The footer label is hidden when <see langword="null"/> or whitespace.</remarks>
    [BindableProperty]
    public partial string? Footer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a <see cref="WkDivider"/> is inserted between adjacent rows.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>.</remarks>
    [BindableProperty]
    public partial bool ShowDividers { get; set; } = true;

    /// <summary>
    /// Gets or sets the visual variant applied to the wrapping <see cref="WkCard"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkCardVariant.Outlined"/>.</remarks>
    [BindableProperty]
    public partial WkCardVariant CardVariant { get; set; } = WkCardVariant.Outlined;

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
            case nameof(Footer):
                _footerLabel.Text = Footer ?? string.Empty;
                _footerLabel.IsVisible = !string.IsNullOrWhiteSpace(Footer);
                break;
            case nameof(ShowDividers):
                RebuildRows();
                break;
            case nameof(CardVariant):
                _card.Variant = CardVariant;
                break;
            case nameof(IsEnabled):
                _titleLabel.IsEnabled = IsEnabled;
                _footerLabel.IsEnabled = IsEnabled;
                _card.IsEnabled = IsEnabled;
                _rowsStack.IsEnabled = IsEnabled;
                break;
        }
    }

    private void OnRowsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (
            e.Action == NotifyCollectionChangedAction.Add
            && e.NewItems is { Count: 1 } added
            && added[0] is View newRow
            && e.NewStartingIndex == _rows.Count - 1
        )
        {
            if (_rowsStack.Children.Count > 0 && ShowDividers)
            {
                _rowsStack.Children.Add(new WkDivider());
            }

            _rowsStack.Children.Add(newRow);
            _card.IsVisible = _rowsStack.Children.Count > 0;
            return;
        }

        RebuildRows();
    }

    private void RebuildRows()
    {
        _rowsStack.Children.Clear();

        for (int index = 0; index < _rows.Count; index++)
        {
            if (_rows[index] is not { } row)
            {
                continue;
            }

            if (_rowsStack.Children.Count > 0 && ShowDividers)
            {
                _rowsStack.Children.Add(new WkDivider());
            }

            _rowsStack.Children.Add(row);
        }

        _rowsStack.IsEnabled = IsEnabled;
        _card.IsVisible = _rowsStack.Children.Count > 0;
    }
}
