using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Conversation or ticket comment feed supporting chat-bubble alignment (<see cref="IsBubbleLayout"/>) or linear audit comments, avatars, reply quotes, image grids with lightbox preview, clickable file attachments, reactions, and status metadata.
/// Pair with <see cref="WkMessageComposer"/> for reply input. Use <see cref="WkChatMessageList"/> for long, virtualized messenger feeds.
/// </summary>
public sealed partial class WkCommentThread : ContentView
{
    private const double BubbleMaxWidth = 460.0;

    private readonly VerticalStackLayout _stack = new() { Spacing = Spacings.Space150 };
    private readonly WkLabel _emptyLabel;
    private readonly WkImageViewer _imageViewer;
    private readonly WkCollectionSubscription _itemsSubscription;
    private IReadOnlyList<WkGalleryImage>? _activeLightboxImages;
    private int _activeLightboxIndex = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCommentThread"/> class.
    /// </summary>
    public WkCommentThread()
    {
        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoComments,
            Variant = WkLabelVariant.BodyMedium,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(Spacings.Space200),
            IsVisible = true,
        };

        _imageViewer = new WkImageViewer { ShowNavigation = true };
        _imageViewer.PreviousRequested += (_, _) => StepLightbox(-1);
        _imageViewer.NextRequested += (_, _) => StepLightbox(1);

        Content = new Grid
        {
            Children =
            {
                new VerticalStackLayout { Spacing = 0.0, Children = { _emptyLabel, _stack } },
                _imageViewer,
            },
        };
        _itemsSubscription = new(this, Rebuild);
        Rebuild();
    }

    /// <summary>
    /// Occurs when an enabled comment bubble or card is tapped.
    /// </summary>
    public event EventHandler<WkCommentItem>? ItemClicked;

    /// <summary>
    /// Occurs when a named attachment badge on a comment is tapped while the control is enabled.
    /// </summary>
    public event EventHandler<string>? AttachmentClicked;

    /// <summary>
    /// Occurs when a file attachment chip on a comment is tapped while the control is enabled.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? FileClicked;

    /// <summary>
    /// Occurs when an inline image thumbnail is opened in the built-in <see cref="WkImageViewer"/>.
    /// </summary>
    /// <remarks>
    /// The event payload supplies the owning <see cref="WkCommentItem"/> and the zero-based index within its <see cref="WkCommentItem.Images"/> collection.
    /// </remarks>
    public event EventHandler<(WkCommentItem Item, int ImageIndex)>? ImageOpened;

    /// <summary>
    /// Gets or sets the collection of <see cref="WkCommentItem"/> entries to display.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. <see langword="null"/> entries are ignored.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkCommentItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether comments render as aligned chat bubbles instead of full-width cards.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Bubble rows display <see cref="WkCommentItem.Status"/> metadata; linear cards omit it.
    /// </remarks>
    [BindableProperty]
    public partial bool IsBubbleLayout { get; set; } = true;

    /// <summary>
    /// Gets or sets the message displayed when <see cref="Items"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.NoComments"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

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
            case nameof(IsBubbleLayout):
            case nameof(IsEnabled):
                Rebuild();
                break;
            case nameof(EmptyText):
                _emptyLabel.Text = string.IsNullOrWhiteSpace(EmptyText)
                    ? WkUIStrings.Current.NoComments
                    : EmptyText;
                break;
        }
    }

    private static Border BuildReplyQuote(WkCommentItem item, bool own)
    {
        VerticalStackLayout textStack = new() { Spacing = 0.0 };
        if (!string.IsNullOrWhiteSpace(item.ReplyToAuthor))
        {
            textStack.Children.Add(
                new WkLabel
                {
                    Text = item.ReplyToAuthor,
                    Variant = WkLabelVariant.LabelSmall,
                    CustomColorKey = own ? ColorKeys.OnPrimaryContainer : ColorKeys.Primary,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                }
            );
        }

        if (!string.IsNullOrWhiteSpace(item.ReplyToPreview))
        {
            textStack.Children.Add(
                new WkLabel
                {
                    Text = item.ReplyToPreview,
                    Variant = WkLabelVariant.BodySmall,
                    CustomColorKey = own
                        ? ColorKeys.OnPrimaryContainer
                        : ColorKeys.OnSurfaceVariant,
                    Opacity = 0.85,
                    MaxLines = 2,
                    LineBreakMode = LineBreakMode.TailTruncation,
                }
            );
        }

        return new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = new Thickness(Spacings.Space75, Spacings.Space50),
            Content = new Grid
            {
                ColumnSpacing = Spacings.Space75,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    new GridLength(3.0),
                    GridLength.Star
                ),
                Children =
                {
                    new BoxView()
                        .DynamicResource(
                            BoxView.ColorProperty,
                            own ? ColorKeys.OnPrimaryContainer : ColorKeys.Primary
                        )
                        .Column(0),
                    textStack.Column(1),
                },
            },
        }.DynamicResource(
            BackgroundColorProperty,
            own ? ColorKeys.SurfaceContainerLowest : ColorKeys.SurfaceContainerHigh
        );
    }

    private void StepLightbox(int delta)
    {
        if (_activeLightboxImages is not { Count: > 0 } images || _activeLightboxIndex < 0)
        {
            return;
        }

        int next = _activeLightboxIndex + delta;
        if (next >= 0 && next < images.Count)
        {
            OpenLightbox(images, next);
        }
    }

    private void OpenLightbox(IReadOnlyList<WkGalleryImage> images, int index)
    {
        _activeLightboxImages = images;
        _activeLightboxIndex = index;
        WkGalleryImage image = images[index];
        _imageViewer.CanGoPrevious = index > 0;
        _imageViewer.CanGoNext = index < images.Count - 1;
        _imageViewer.Open(image.Source, image.Title, image.Caption);
    }

    private void AppendExtras(VerticalStackLayout body, WkCommentItem item, bool own)
    {
        if (item.Images is { Count: > 0 } images)
        {
            body.Children.Add(
                WkCommentVisuals.BuildImagesGrid(
                    images,
                    () => IsEnabled,
                    index =>
                    {
                        OpenLightbox(images, index);
                        ImageOpened?.Invoke(this, (item, index));
                    }
                )
            );
        }

        if (item.Files is { Count: > 0 } files)
        {
            WkWrapLayout filesWrap = new()
            {
                HorizontalSpacing = Spacings.Space50,
                VerticalSpacing = Spacings.Space50,
            };
            for (int f = 0; f < files.Count; f++)
            {
                filesWrap.Children.Add(
                    WkCommentVisuals.BuildFileChip(
                        files[f],
                        own,
                        () => IsEnabled,
                        file => FileClicked?.Invoke(this, file)
                    )
                );
            }

            body.Children.Add(filesWrap);
        }

        if (item.Attachments is { Count: > 0 } attachments)
        {
            WkWrapLayout attWrap = new()
            {
                HorizontalSpacing = Spacings.Space50,
                VerticalSpacing = Spacings.Space50,
            };
            for (int a = 0; a < attachments.Count; a++)
            {
                attWrap.Children.Add(
                    WkCommentVisuals.BuildAttachmentBadge(
                        attachments[a],
                        own,
                        () => IsEnabled,
                        name => AttachmentClicked?.Invoke(this, name)
                    )
                );
            }

            body.Children.Add(attWrap);
        }

        if (item.Reactions is { Count: > 0 } reactions)
        {
            WkWrapLayout reactWrap = new()
            {
                HorizontalSpacing = Spacings.Space50,
                VerticalSpacing = Spacings.Space50,
            };
            for (int r = 0; r < reactions.Count; r++)
            {
                reactWrap.Children.Add(WkCommentVisuals.BuildReactionBadge(reactions[r]));
            }

            body.Children.Add(reactWrap);
        }
    }

    private void Rebuild()
    {
        _stack.Children.Clear();
        if (Items is not { Count: > 0 } items)
        {
            _emptyLabel.IsVisible = true;
            return;
        }

        _emptyLabel.IsVisible = false;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } item)
            {
                continue;
            }

            _stack.Children.Add(IsBubbleLayout ? BuildBubbleRow(item) : BuildLinearRow(item));
        }
    }

    private Grid BuildBubbleRow(WkCommentItem item)
    {
        bool own = item.IsOwn;
        WkAvatar avatar = new()
        {
            Initials = WkCommentVisuals.ResolveInitials(item),
            ImageSource = item.AvatarSource,
            Size = WkSize.Small,
            Tone = item.AvatarTone,
            IsEnabled = IsEnabled,
            VerticalOptions = LayoutOptions.End,
        };

        VerticalStackLayout bubbleBody = new() { Spacing = Spacings.Space50 };
        if (
            !string.IsNullOrWhiteSpace(item.ReplyToAuthor)
            || !string.IsNullOrWhiteSpace(item.ReplyToPreview)
        )
        {
            bubbleBody.Children.Add(BuildReplyQuote(item, own));
        }

        string timeText = item.Timestamp.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        string meta = string.IsNullOrWhiteSpace(item.Status)
            ? $"{item.Author} · {timeText}"
            : $"{item.Author} · {timeText} · {item.Status}";
        bubbleBody.Children.Add(
            new WkLabel
            {
                Text = meta,
                Variant = WkLabelVariant.LabelSmall,
                CustomColorKey = own ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurfaceVariant,
                IsEnabled = IsEnabled,
            }
        );
        bubbleBody.Children.Add(
            new WkLabel
            {
                Text = item.Body,
                Variant = WkLabelVariant.BodyMedium,
                CustomColorKey = own ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurface,
                IsEnabled = IsEnabled,
            }
        );
        AppendExtras(bubbleBody, item, own);

        Border bubble = new Border
        {
            MaximumWidthRequest = BubbleMaxWidth,
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = WkCommentVisuals.CreateBubbleShape(own),
            Padding = new Thickness(Spacings.Space150, Spacings.Space100),
            Content = bubbleBody,
        }.DynamicResource(
            BackgroundColorProperty,
            own ? ColorKeys.PrimaryContainer : ColorKeys.SurfaceContainerLow
        );
        AttachRowTap(bubble, item);

        Grid row = new()
        {
            ColumnSpacing = Spacings.Space100,
            HorizontalOptions = own ? LayoutOptions.End : LayoutOptions.Start,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Auto),
        };
        row.Children.Add(bubble.Column(own ? 0 : 1));
        row.Children.Add(avatar.Column(own ? 1 : 0));
        return row;
    }

    private Border BuildLinearRow(WkCommentItem item)
    {
        WkAvatar avatar = new()
        {
            Initials = WkCommentVisuals.ResolveInitials(item),
            ImageSource = item.AvatarSource,
            Size = WkSize.Small,
            Tone = item.AvatarTone,
            IsEnabled = IsEnabled,
            VerticalOptions = LayoutOptions.Start,
        };
        string timeText = item.Timestamp.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        VerticalStackLayout textStack = new()
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space100,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = item.Author,
                            Variant = WkLabelVariant.LabelLarge,
                            IsEnabled = IsEnabled,
                        },
                        new WkLabel
                        {
                            Text = timeText,
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                            IsEnabled = IsEnabled,
                        }.CenterVertical(),
                    },
                },
            },
        };
        if (
            !string.IsNullOrWhiteSpace(item.ReplyToAuthor)
            || !string.IsNullOrWhiteSpace(item.ReplyToPreview)
        )
        {
            textStack.Children.Add(BuildReplyQuote(item, own: false));
        }

        textStack.Children.Add(
            new WkLabel
            {
                Text = item.Body,
                Variant = WkLabelVariant.BodyMedium,
                IsEnabled = IsEnabled,
            }
        );
        AppendExtras(textStack, item, own: false);

        Border card = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = new Thickness(Spacings.Space150),
            Content = new Grid
            {
                ColumnSpacing = Spacings.Space125,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Auto,
                    GridLength.Star
                ),
                Children = { avatar.Column(0), textStack.Column(1) },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        AttachRowTap(card, item);
        return card;
    }

    private void AttachRowTap(View view, WkCommentItem item)
    {
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) =>
        {
            if (IsEnabled)
            {
                ItemClicked?.Invoke(this, item);
            }
        };
        view.GestureRecognizers.Add(tap);
    }
}
