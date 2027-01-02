using System;
using System.Collections.Generic;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Read-only list or compact thumbnail grid displaying <see cref="WkAttachmentItem"/> records with file-type icons, inline image thumbnails opening <see cref="WkImageViewer"/>, and optional download actions.
/// Use <see cref="WkFilePicker"/> when users add or remove attachments.
/// </summary>
public sealed partial class WkAttachmentList : ContentView
{
    private const double ThumbnailSize = 40.0;
    private const double CompactTileWidth = 176.0;

    private readonly View _listHost;
    private readonly VerticalStackLayout _listStack = new() { Spacing = Spacings.Space75 };
    private readonly WkWrapLayout _gridWrap = new()
    {
        HorizontalSpacing = Spacings.Space100,
        VerticalSpacing = Spacings.Space100,
    };
    private readonly WkLabel _emptyLabel;
    private readonly WkImageViewer _imageViewer;
    private readonly WkCollectionSubscription _itemsSubscription;
    private List<WkAttachmentItem> _imageItems = [];
    private int _activeImageIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkAttachmentList"/> class.
    /// </summary>
    public WkAttachmentList()
    {
        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoAttachments,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(Spacings.Space150),
            IsVisible = true,
        };

        _imageViewer = new WkImageViewer { ShowNavigation = true };
        _imageViewer.PreviousRequested += (_, _) => StepLightbox(-1);
        _imageViewer.NextRequested += (_, _) => StepLightbox(1);

        _listHost = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children = { _emptyLabel, _listStack, _gridWrap },
        };

        Content = new Grid { Children = { _listHost, _imageViewer } };
        _itemsSubscription = new(this, Rebuild);
        Rebuild();
    }

    /// <summary>
    /// Occurs when an enabled attachment row or compact tile is tapped.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? ItemClicked;

    /// <summary>
    /// Occurs when the download button on an attachment row is clicked while the control is enabled.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? DownloadRequested;

    /// <summary>
    /// Occurs when an attachment with a <see cref="WkAttachmentItem.Thumbnail"/> is opened in the built-in <see cref="WkImageViewer"/>.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? ImageOpened;

    /// <summary>
    /// Gets or sets the collection of <see cref="WkAttachmentItem"/> entries to display.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkAttachmentItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether attachments render as wrapping compact tiles instead of stacked list rows.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="false"/>. Download buttons are shown only in list mode.
    /// </remarks>
    [BindableProperty]
    public partial bool IsCompactGrid { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether list rows display a trailing download button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Has no effect when <see cref="IsCompactGrid"/> is <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowDownloadAction { get; set; } = true;

    /// <summary>
    /// Gets or sets the message displayed when <see cref="Items"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.NoAttachments"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets the command executed with the tapped <see cref="WkAttachmentItem"/> when an attachment is clicked.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ItemCommand { get; set; }

    /// <summary>
    /// Gets or sets the command executed with the target <see cref="WkAttachmentItem"/> when its download button is clicked.
    /// </summary>
    [BindableProperty]
    public partial ICommand? DownloadCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                Rebuild();
                break;
            case nameof(IsCompactGrid):
            case nameof(ShowDownloadAction):
            case nameof(IsEnabled):
                Rebuild();
                break;
            case nameof(EmptyText):
                _emptyLabel.Text = string.IsNullOrWhiteSpace(EmptyText)
                    ? WkUIStrings.Current.NoAttachments
                    : EmptyText;
                break;
        }
    }

    private void StepLightbox(int delta)
    {
        if (_imageItems.Count == 0 || _activeImageIndex < 0)
        {
            return;
        }

        int next = _activeImageIndex + delta;
        if (next >= 0 && next < _imageItems.Count)
        {
            OpenImageAt(next);
        }
    }

    private void OpenImageAt(int imageIndex)
    {
        WkAttachmentItem item = _imageItems[imageIndex];
        if (item.Thumbnail is not { } source)
        {
            return;
        }

        _activeImageIndex = imageIndex;
        _imageViewer.CanGoPrevious = imageIndex > 0;
        _imageViewer.CanGoNext = imageIndex < _imageItems.Count - 1;
        _imageViewer.Open(source, item.FileName, item.FormatMetadata());
        ImageOpened?.Invoke(this, item);
    }

    private void HandleItemTap(WkAttachmentItem item)
    {
        if (!IsEnabled)
        {
            return;
        }

        if (item.Thumbnail is not null)
        {
            int idx = _imageItems.IndexOf(item);
            if (idx >= 0)
            {
                OpenImageAt(idx);
            }
        }

        ItemCommand.TryExecute(item);
        ItemClicked?.Invoke(this, item);
    }

    private void Rebuild()
    {
        _listStack.Children.Clear();
        _gridWrap.Children.Clear();
        _imageItems = [];

        if (Items is not { Count: > 0 } items)
        {
            _emptyLabel.IsVisible = true;
            _listStack.IsVisible = false;
            _gridWrap.IsVisible = false;
            return;
        }

        _emptyLabel.IsVisible = false;
        _listStack.IsVisible = !IsCompactGrid;
        _gridWrap.IsVisible = IsCompactGrid;

        for (int i = 0; i < items.Count; i++)
        {
            WkAttachmentItem item = items[i];
            if (item.Thumbnail is not null)
            {
                _imageItems.Add(item);
            }

            if (IsCompactGrid)
            {
                _gridWrap.Children.Add(BuildCompactTile(item));
            }
            else
            {
                _listStack.Children.Add(BuildListRowCard(item));
            }
        }
    }

    private Border BuildListRowCard(WkAttachmentItem item)
    {
        View leading = BuildLeadingPreview(item, ThumbnailSize, ThumbnailSize);
        VerticalStackLayout textStack = new()
        {
            Spacing = 0.0,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new WkLabel
                {
                    Text = item.FileName,
                    Variant = WkLabelVariant.LabelLarge,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                },
            },
        };
        if (item.FormatMetadata() is { } meta)
        {
            textStack.Children.Add(
                new WkLabel
                {
                    Text = meta,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                }
            );
        }

        Grid rowGrid = new()
        {
            ColumnSpacing = Spacings.Space125,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto
            ),
            Children = { leading.CenterVertical().Column(0), textStack.Column(1) },
        };

        if (ShowDownloadAction)
        {
            WkIconButton downloadButton = new()
            {
                Glyph = MaterialGlyphs.Download,
                Size = WkSize.Small,
                Variant = WkIconButtonVariant.Standard,
                Tone = WkTone.Muted,
                IsEnabled = IsEnabled,
            };
            WkAccessibility.SetSemantics(downloadButton, WkUIStrings.Current.Download);
            downloadButton.Clicked += (_, _) =>
            {
                if (IsEnabled)
                {
                    DownloadCommand.TryExecute(item);
                    DownloadRequested?.Invoke(this, item);
                }
            };
            rowGrid.Children.Add(downloadButton.CenterVertical().Column(2));
        }

        Border card = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = new Thickness(Spacings.Space125, Spacings.Space100),
            Content = rowGrid,
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) => HandleItemTap(item);
        card.GestureRecognizers.Add(tap);
        WkAccessibility.SetSemantics(card, item.FileName);
        return card;
    }

    private Border BuildCompactTile(WkAttachmentItem item)
    {
        View preview = item.Thumbnail is not null
            ? new Image
            {
                Source = item.Thumbnail,
                Aspect = Aspect.AspectFill,
                HeightRequest = 92.0,
            }
            : new Border
            {
                HeightRequest = 92.0,
                StrokeThickness = ControlSizes.StrokeNone,
                Content = new WkIcon
                {
                    Glyph = item.ResolveGlyph(),
                    Size = WkSize.Large,
                    Tone = WkTone.Primary,
                }.Center(),
            }.DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerLow);

        VerticalStackLayout footer = new()
        {
            Spacing = 0.0,
            Margin = new Thickness(Spacings.Space100, Spacings.Space75),
            Children =
            {
                new WkLabel
                {
                    Text = item.FileName,
                    Variant = WkLabelVariant.LabelMedium,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                },
            },
        };
        if (item.FormatMetadata() is { } meta)
        {
            footer.Children.Add(
                new WkLabel
                {
                    Text = meta,
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                }
            );
        }

        Border tile = new Border
        {
            WidthRequest = CompactTileWidth,
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = new VerticalStackLayout { Spacing = 0.0, Children = { preview, footer } },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) => HandleItemTap(item);
        tile.GestureRecognizers.Add(tap);
        WkAccessibility.SetSemantics(tile, item.FileName);
        return tile;
    }

    private Border BuildLeadingPreview(WkAttachmentItem item, double width, double height)
    {
        return item.Thumbnail is not null
            ? new Border
            {
                WidthRequest = width,
                HeightRequest = height,
                StrokeThickness = ControlSizes.StrokeThin,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Padding = Thickness.Zero,
                Content = new Image { Source = item.Thumbnail, Aspect = Aspect.AspectFill },
            }.DynamicResource(Border.StrokeProperty, ColorKeys.OutlineVariant)
            : new Border
            {
                WidthRequest = width,
                HeightRequest = height,
                StrokeThickness = ControlSizes.StrokeNone,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Content = new WkIcon
                {
                    Glyph = item.ResolveGlyph(),
                    Size = WkSize.Medium,
                    Tone = WkTone.Primary,
                    IsEnabled = IsEnabled,
                }.Center(),
            }.DynamicResource(BackgroundColorProperty, ColorKeys.PrimaryContainer);
    }
}
