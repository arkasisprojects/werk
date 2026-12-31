using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Virtualized messenger and support chat feed built on <see cref="CollectionView"/> with date headers, consecutive sender grouping, reply quotes, image thumbnail grids opening <see cref="WkImageViewer"/>, clickable files, load-older header, typing footer, and a floating jump-to-latest button.
/// Pair beneath a header and above <see cref="WkMessageComposer"/> inside a <c>Grid(Star, Auto)</c>.
/// </summary>
public sealed partial class WkChatMessageList : ContentView
{
    private const double BubbleMaxWidth = 500.0;
    private const int GroupWindowMinutes = 5;

    private readonly CollectionView _collectionView;
    private readonly WkButton _loadOlderButton;
    private readonly ContentView _headerHost;
    private readonly WkTypingIndicator _typingIndicator;
    private readonly ContentView _footerHost;
    private readonly WkLabel _emptyLabel;
    private readonly Grid _jumpButtonHost;
    private readonly WkBadge _unreadBadge;
    private readonly WkImageViewer _imageViewer;
    private readonly WkCollectionSubscription _itemsSubscription;
    private List<ChatEntry> _entries = [];
    private IReadOnlyList<WkGalleryImage>? _activeLightboxImages;
    private int _activeLightboxIndex = -1;
    private bool _isScrolledUp;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkChatMessageList"/> class.
    /// </summary>
    public WkChatMessageList()
    {
        _loadOlderButton = new WkButton
        {
            Text = WkUIStrings.Current.LoadOlderMessages,
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0.0, Spacings.Space100),
        };
        _loadOlderButton.Clicked += (_, _) =>
        {
            if (IsEnabled && !IsLoadingOlder)
            {
                LoadOlderCommand.TryExecute(null);
                LoadOlderRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        _headerHost = new ContentView { Content = _loadOlderButton, IsVisible = false };

        _typingIndicator = new WkTypingIndicator
        {
            ShowBubble = true,
            Margin = new Thickness(Spacings.Space150, Spacings.Space75, 0.0, Spacings.Space100),
        };
        _footerHost = new ContentView { Content = _typingIndicator, IsVisible = false };

        _collectionView = new CollectionView
        {
            SelectionMode = SelectionMode.None,
            ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepLastItemInView,
            Header = _headerHost,
            Footer = _footerHost,
            ItemTemplate = new DataTemplate(BuildItemView),
        };
        _collectionView.Scrolled += OnCollectionScrolled;

        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoMessages,
            Variant = WkLabelVariant.BodyMedium,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            IsVisible = true,
        };

        WkIconButton jumpButton = new()
        {
            Glyph = MaterialGlyphs.ArrowDownward,
            Size = WkSize.Medium,
            Variant = WkIconButtonVariant.Tonal,
            Tone = WkTone.Primary,
            CornerRadius = new CornerRadius(CornerRadii.Full),
        };
        WkAccessibility.SetSemantics(jumpButton, WkUIStrings.Current.JumpToLatest);
        jumpButton.Clicked += (_, _) => ScrollToLatest();

        _unreadBadge = new WkBadge
        {
            Tone = WkTone.Primary,
            IsVisible = false,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true,
        };
        _jumpButtonHost = new Grid
        {
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0.0, 0.0, Spacings.Space200, Spacings.Space150),
            IsVisible = false,
            Children = { jumpButton, _unreadBadge },
        };

        _imageViewer = new WkImageViewer { ShowNavigation = true };
        _imageViewer.PreviousRequested += (_, _) => StepLightbox(-1);
        _imageViewer.NextRequested += (_, _) => StepLightbox(1);

        Content = new Grid
        {
            Children = { _collectionView, _emptyLabel, _jumpButtonHost, _imageViewer },
        };

        _itemsSubscription = new(this, RebuildEntries);
        RebuildEntries();
    }

    /// <summary>
    /// Occurs when an enabled message bubble is tapped.
    /// </summary>
    public event EventHandler<WkCommentItem>? MessageClicked;

    /// <summary>
    /// Occurs when the reply button beside an enabled message bubble is clicked.
    /// </summary>
    public event EventHandler<WkCommentItem>? ReplyRequested;

    /// <summary>
    /// Occurs when a named attachment badge on a message is tapped while the control is enabled.
    /// </summary>
    public event EventHandler<string>? AttachmentClicked;

    /// <summary>
    /// Occurs when a file attachment chip on a message is tapped while the control is enabled.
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
    /// Occurs when the load-older button in the header is clicked while enabled and <see cref="IsLoadingOlder"/> is <see langword="false"/>.
    /// </summary>
    public event EventHandler? LoadOlderRequested;

    /// <summary>
    /// Gets or sets the ordered collection of <see cref="WkCommentItem"/> messages to render.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. <see langword="null"/> entries are ignored.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkCommentItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether localized date separator pills are inserted when the local calendar date changes between messages.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowDateHeaders { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether consecutive messages from the same sender on the same day within 5 minutes are visually grouped.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Grouped follow-up messages hide the avatar and author name.
    /// </remarks>
    [BindableProperty]
    public partial bool GroupConsecutiveMessages { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the load-older messages header button is visible.
    /// </summary>
    [BindableProperty]
    public partial bool CanLoadOlder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether older messages are currently loading.
    /// </summary>
    /// <remarks>
    /// Displays the loading indicator on the header button and suppresses duplicate <see cref="LoadOlderCommand"/> and <see cref="LoadOlderRequested"/> invocations.
    /// </remarks>
    [BindableProperty]
    public partial bool IsLoadingOlder { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the user clicks the load-older messages button.
    /// </summary>
    [BindableProperty]
    public partial ICommand? LoadOlderCommand { get; set; }

    /// <summary>
    /// Gets or sets the status label shown inside the typing indicator footer.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values hide the typing indicator footer.
    /// </remarks>
    [BindableProperty]
    public partial string? TypingText { get; set; }

    /// <summary>
    /// Gets or sets the unread message count displayed on the floating jump-to-latest button.
    /// </summary>
    /// <remarks>
    /// Values greater than zero show the jump button and badge; counts above <c>99</c> display as <c>99+</c>.
    /// </remarks>
    [BindableProperty]
    public partial int UnreadCount { get; set; }

    /// <summary>
    /// Gets or sets the message displayed when <see cref="Items"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.NoMessages"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Scrolls the message list to the most recent entry and clears the scrolled-up indicator state.
    /// </summary>
    /// <param name="animate"><see langword="true"/> to animate scrolling; <see langword="false"/> to jump immediately.</param>
    public void ScrollToLatest(bool animate = true)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        _collectionView.ScrollTo(
            _entries.Count - 1,
            position: ScrollToPosition.End,
            animate: animate
        );
        _isScrolledUp = false;
        UpdateJumpButton();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildEntries();
                break;
            case nameof(ShowDateHeaders):
            case nameof(GroupConsecutiveMessages):
                RebuildEntries();
                break;
            case nameof(CanLoadOlder):
            case nameof(IsLoadingOlder):
                _headerHost.IsVisible = CanLoadOlder;
                _loadOlderButton.IsLoading = IsLoadingOlder;
                break;
            case nameof(TypingText):
                UpdateTypingFooter();
                break;
            case nameof(UnreadCount):
                UpdateJumpButton();
                break;
            case nameof(EmptyText):
                _emptyLabel.Text = string.IsNullOrWhiteSpace(EmptyText)
                    ? WkUIStrings.Current.NoMessages
                    : EmptyText;
                break;
            case nameof(IsEnabled):
                _loadOlderButton.IsEnabled = IsEnabled;
                _typingIndicator.IsEnabled = IsEnabled;
                RebuildEntries();
                break;
        }
    }

    private static string FormatDateHeader(DateOnly date, DateOnly today)
    {
        return date == today ? WkUIStrings.Current.Today
            : date == today.AddDays(-1) ? WkUIStrings.Current.Yesterday
            : date.ToString("D", CultureInfo.CurrentCulture);
    }

    private void OnCollectionScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        _isScrolledUp = _entries.Count > 2 && e.LastVisibleItemIndex < _entries.Count - 2;
        UpdateJumpButton();
    }

    private void UpdateTypingFooter()
    {
        bool show = !string.IsNullOrWhiteSpace(TypingText);
        _typingIndicator.Label = TypingText;
        _typingIndicator.IsActive = show;
        _footerHost.IsVisible = show;
    }

    private void UpdateJumpButton()
    {
        bool showUnread = UnreadCount > 0;
        _unreadBadge.Text =
            UnreadCount > 99 ? "99+" : UnreadCount.ToString(CultureInfo.InvariantCulture);
        _unreadBadge.IsVisible = showUnread;
        _jumpButtonHost.IsVisible = _isScrolledUp || showUnread;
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

    private void RebuildEntries()
    {
        List<ChatEntry> built = [];
        if (Items is { Count: > 0 } items)
        {
            DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
            DateOnly? lastDate = null;
            WkCommentItem? prevMessage = null;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is not { } msg)
                {
                    continue;
                }

                DateTime local = msg.Timestamp.ToLocalTime().DateTime;
                DateOnly date = DateOnly.FromDateTime(local);
                bool newDay = lastDate != date;

                if (ShowDateHeaders && newDay)
                {
                    built.Add(
                        new ChatEntry
                        {
                            IsDateHeader = true,
                            DateText = FormatDateHeader(date, today),
                        }
                    );
                    lastDate = date;
                }

                bool grouped =
                    GroupConsecutiveMessages
                    && !newDay
                    && prevMessage is not null
                    && prevMessage.IsOwn == msg.IsOwn
                    && string.Equals(prevMessage.Author, msg.Author, StringComparison.Ordinal)
                    && Math.Abs((msg.Timestamp - prevMessage.Timestamp).TotalMinutes)
                        <= GroupWindowMinutes;

                built.Add(new ChatEntry { Message = msg, IsGroupedWithPrevious = grouped });
                prevMessage = msg;
            }
        }

        _entries = built;
        _collectionView.ItemsSource = _entries;
        bool hasItems = _entries.Count > 0;
        _collectionView.IsVisible = hasItems;
        _emptyLabel.IsVisible = !hasItems;
        UpdateJumpButton();
    }

    private Grid BuildItemView()
    {
        WkLabel dateLabel = new()
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
        };
        Border datePill = new Border
        {
            HorizontalOptions = LayoutOptions.Center,
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = new Thickness(Spacings.Space150, Spacings.Space50),
            Margin = new Thickness(0.0, Spacings.Space150, 0.0, Spacings.Space75),
            Content = dateLabel,
            IsVisible = false,
        }.DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);

        WkAvatar avatar = new() { Size = WkSize.Small, VerticalOptions = LayoutOptions.End };
        ContentView avatarSlot = new()
        {
            WidthRequest = 32.0,
            VerticalOptions = LayoutOptions.End,
            Content = avatar,
        };

        WkLabel replyAuthorLabel = new()
        {
            Variant = WkLabelVariant.LabelSmall,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        WkLabel replyPreviewLabel = new()
        {
            Variant = WkLabelVariant.BodySmall,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.TailTruncation,
            Opacity = 0.85,
        };
        BoxView replyBar = new();
        Border replyQuote = new()
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = new Thickness(Spacings.Space75, Spacings.Space50),
            IsVisible = false,
            Content = new Grid
            {
                ColumnSpacing = Spacings.Space75,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    new GridLength(3.0),
                    GridLength.Star
                ),
                Children =
                {
                    replyBar.Column(0),
                    new VerticalStackLayout
                    {
                        Spacing = 0.0,
                        Children = { replyAuthorLabel, replyPreviewLabel },
                    }.Column(1),
                },
            },
        };

        WkLabel metaLabel = new() { Variant = WkLabelVariant.LabelSmall };
        WkLabel bodyLabel = new() { Variant = WkLabelVariant.BodyMedium };
        VerticalStackLayout imagesHost = new() { Spacing = Spacings.Space50, IsVisible = false };
        WkWrapLayout filesWrap = new()
        {
            HorizontalSpacing = Spacings.Space50,
            VerticalSpacing = Spacings.Space50,
            IsVisible = false,
        };
        WkWrapLayout attachmentsWrap = new()
        {
            HorizontalSpacing = Spacings.Space50,
            VerticalSpacing = Spacings.Space50,
            IsVisible = false,
        };
        WkWrapLayout reactionsWrap = new()
        {
            HorizontalSpacing = Spacings.Space50,
            VerticalSpacing = Spacings.Space50,
            IsVisible = false,
        };

        Border bubble = new()
        {
            MaximumWidthRequest = BubbleMaxWidth,
            StrokeThickness = ControlSizes.StrokeNone,
            Padding = new Thickness(Spacings.Space150, Spacings.Space100),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space50,
                Children =
                {
                    replyQuote,
                    metaLabel,
                    bodyLabel,
                    imagesHost,
                    filesWrap,
                    attachmentsWrap,
                    reactionsWrap,
                },
            },
        };

        WkIconButton replyButton = new()
        {
            Glyph = MaterialGlyphs.Reply,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
            VerticalOptions = LayoutOptions.Center,
        };
        WkAccessibility.SetSemantics(replyButton, WkUIStrings.Current.Reply);

        Grid messageRow = new()
        {
            ColumnSpacing = Spacings.Space75,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto
            ),
            IsVisible = false,
        };
        messageRow.Children.Add(avatarSlot);
        messageRow.Children.Add(bubble);
        messageRow.Children.Add(replyButton);

        Grid root = new()
        {
            Padding = new Thickness(Spacings.Space150, 0.0),
            Children = { datePill, messageRow },
        };

        WkCommentItem? currentMessage = null;
        TapGestureRecognizer bubbleTap = new();
        bubbleTap.Tapped += (_, _) =>
        {
            if (IsEnabled && currentMessage is not null)
            {
                MessageClicked?.Invoke(this, currentMessage);
            }
        };
        bubble.GestureRecognizers.Add(bubbleTap);
        replyButton.Clicked += (_, _) =>
        {
            if (IsEnabled && currentMessage is not null)
            {
                ReplyRequested?.Invoke(this, currentMessage);
            }
        };

        root.BindingContextChanged += (_, _) =>
        {
            imagesHost.Children.Clear();
            filesWrap.Children.Clear();
            attachmentsWrap.Children.Clear();
            reactionsWrap.Children.Clear();
            imagesHost.IsVisible = false;
            filesWrap.IsVisible = false;
            attachmentsWrap.IsVisible = false;
            reactionsWrap.IsVisible = false;
            replyQuote.IsVisible = false;

            if (root.BindingContext is not ChatEntry entry)
            {
                currentMessage = null;
                datePill.IsVisible = false;
                messageRow.IsVisible = false;
                return;
            }

            if (entry.IsDateHeader)
            {
                currentMessage = null;
                dateLabel.Text = entry.DateText ?? string.Empty;
                datePill.IsVisible = true;
                messageRow.IsVisible = false;
                return;
            }

            if (entry.Message is not { } item)
            {
                currentMessage = null;
                datePill.IsVisible = false;
                messageRow.IsVisible = false;
                return;
            }

            currentMessage = item;
            datePill.IsVisible = false;
            messageRow.IsVisible = true;

            bool own = item.IsOwn;
            bool grouped = entry.IsGroupedWithPrevious;
            messageRow.HorizontalOptions = own ? LayoutOptions.End : LayoutOptions.Start;
            messageRow.Margin = new Thickness(
                0.0,
                grouped ? Spacings.Space25 : Spacings.Space125,
                0.0,
                0.0
            );

            if (own)
            {
                Grid.SetColumn(replyButton, 0);
                Grid.SetColumn(bubble, 1);
                Grid.SetColumn(avatarSlot, 2);
            }
            else
            {
                Grid.SetColumn(avatarSlot, 0);
                Grid.SetColumn(bubble, 1);
                Grid.SetColumn(replyButton, 2);
            }

            avatar.IsVisible = !grouped;
            if (!grouped)
            {
                avatar.Initials = WkCommentVisuals.ResolveInitials(item);
                avatar.ImageSource = item.AvatarSource;
                avatar.Tone = item.AvatarTone;
                avatar.IsEnabled = IsEnabled;
            }

            bubble.StrokeShape = WkCommentVisuals.CreateBubbleShape(own);
            WkToneResources.SetDynamicBackground(
                bubble,
                own ? ColorKeys.PrimaryContainer : ColorKeys.SurfaceContainerLow
            );

            string timeText = item
                .Timestamp.ToLocalTime()
                .ToString("t", CultureInfo.CurrentCulture);
            metaLabel.Text = grouped
                ? string.IsNullOrWhiteSpace(item.Status)
                    ? timeText
                    : $"{timeText} · {item.Status}"
                : string.IsNullOrWhiteSpace(item.Status)
                    ? $"{item.Author} · {timeText}"
                    : $"{item.Author} · {timeText} · {item.Status}";
            metaLabel.CustomColorKey = own
                ? ColorKeys.OnPrimaryContainer
                : ColorKeys.OnSurfaceVariant;
            metaLabel.IsEnabled = IsEnabled;

            bodyLabel.Text = item.Body;
            bodyLabel.IsVisible = !string.IsNullOrWhiteSpace(item.Body);
            bodyLabel.CustomColorKey = own ? ColorKeys.OnPrimaryContainer : ColorKeys.OnSurface;
            bodyLabel.IsEnabled = IsEnabled;

            replyButton.IsEnabled = IsEnabled;

            if (
                !string.IsNullOrWhiteSpace(item.ReplyToAuthor)
                || !string.IsNullOrWhiteSpace(item.ReplyToPreview)
            )
            {
                replyQuote.IsVisible = true;
                WkToneResources.SetDynamicBackground(
                    replyQuote,
                    own ? ColorKeys.SurfaceContainerLowest : ColorKeys.SurfaceContainerHigh
                );
                replyBar.SetDynamicResource(
                    BoxView.ColorProperty,
                    own ? ColorKeys.OnPrimaryContainer : ColorKeys.Primary
                );
                replyAuthorLabel.Text = item.ReplyToAuthor ?? string.Empty;
                replyAuthorLabel.IsVisible = !string.IsNullOrWhiteSpace(item.ReplyToAuthor);
                replyAuthorLabel.CustomColorKey = own
                    ? ColorKeys.OnPrimaryContainer
                    : ColorKeys.Primary;
                replyPreviewLabel.Text = item.ReplyToPreview ?? string.Empty;
                replyPreviewLabel.IsVisible = !string.IsNullOrWhiteSpace(item.ReplyToPreview);
                replyPreviewLabel.CustomColorKey = own
                    ? ColorKeys.OnPrimaryContainer
                    : ColorKeys.OnSurfaceVariant;
            }

            if (item.Images is { Count: > 0 } images)
            {
                imagesHost.IsVisible = true;
                imagesHost.Children.Add(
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
                filesWrap.IsVisible = true;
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
            }

            if (item.Attachments is { Count: > 0 } attachments)
            {
                attachmentsWrap.IsVisible = true;
                for (int a = 0; a < attachments.Count; a++)
                {
                    attachmentsWrap.Children.Add(
                        WkCommentVisuals.BuildAttachmentBadge(
                            attachments[a],
                            own,
                            () => IsEnabled,
                            name => AttachmentClicked?.Invoke(this, name)
                        )
                    );
                }
            }

            if (item.Reactions is { Count: > 0 } reactions)
            {
                reactionsWrap.IsVisible = true;
                for (int r = 0; r < reactions.Count; r++)
                {
                    reactionsWrap.Children.Add(WkCommentVisuals.BuildReactionBadge(reactions[r]));
                }
            }
        };

        return root;
    }
}
