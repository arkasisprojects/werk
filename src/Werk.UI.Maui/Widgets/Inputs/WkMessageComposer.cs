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
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Auto-growing chat or comment composer pairing an optional attachment chip strip and attach button with a <see cref="WkBorderlessEditor"/> and filled send action.
/// Pair beneath <see cref="WkCommentThread"/>.
/// </summary>
public sealed partial class WkMessageComposer : ContentView
{
    private const double DefaultMaxEditorHeight = 120.0;
    private const int MaxMentionSuggestions = 5;

    private readonly WkCard _mentionsCard;
    private readonly VerticalStackLayout _mentionsStack = new() { Spacing = 0.0 };
    private readonly Border _replyBanner;
    private readonly WkLabel _replyAuthorLabel;
    private readonly WkLabel _replyPreviewLabel;
    private readonly Border _container;
    private readonly WkWrapLayout _attachmentsWrap;
    private readonly WkIconButton _attachButton;
    private readonly WkBorderlessEditor _editor;
    private readonly WkIconButton _sendButton;
    private readonly WkCollectionSubscription _attachmentsSubscription;
    private readonly WkCollectionSubscription _mentionsSubscription;
    private bool _syncing;
    private int _activeMentionStart = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkMessageComposer"/> class.
    /// </summary>
    public WkMessageComposer()
    {
        _mentionsCard = new WkCard
        {
            Variant = WkCardVariant.Outlined,
            IsVisible = false,
            Margin = new Thickness(0.0, 0.0, 0.0, Spacings.Space75),
            Content = new ScrollView { MaximumHeightRequest = 200.0, Content = _mentionsStack },
        }.Padding(0);

        _replyAuthorLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Primary,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        _replyPreviewLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        WkIconButton dismissReplyButton = new()
        {
            Glyph = MaterialGlyphs.Close,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkAccessibility.SetSemantics(dismissReplyButton, WkUIStrings.Current.CancelReply);
        dismissReplyButton.Clicked += (_, _) => DismissReply();

        _replyBanner = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = new Thickness(Spacings.Space100, Spacings.Space50),
            IsVisible = false,
            Content = new Grid
            {
                ColumnSpacing = Spacings.Space100,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    new GridLength(3.0),
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    new BoxView()
                        .DynamicResource(BoxView.ColorProperty, ColorKeys.Primary)
                        .Column(0),
                    new VerticalStackLayout
                    {
                        Spacing = 0.0,
                        VerticalOptions = LayoutOptions.Center,
                        Children = { _replyAuthorLabel, _replyPreviewLabel },
                    }.Column(1),
                    dismissReplyButton.CenterVertical().Column(2),
                },
            },
        }.DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);

        _attachmentsWrap = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space75,
            VerticalSpacing = Spacings.Space50,
            IsVisible = false,
        };

        _attachButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.AttachFile,
            Size = WkSize.Medium,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkAccessibility.SetSemantics(_attachButton, WkUIStrings.Current.AttachFile);
        _attachButton.Clicked += (_, _) =>
        {
            if (IsEnabled)
            {
                AttachCommand.TryExecute(null);
                AttachClicked?.Invoke(this, EventArgs.Empty);
            }
        };

        _editor = new WkBorderlessEditor
        {
            Placeholder = WkUIStrings.Current.TypeMessagePlaceholder,
            AutoSize = EditorAutoSizeOption.TextChanges,
            MaximumHeightRequest = DefaultMaxEditorHeight,
            MinimumHeightRequest = 24.0,
        };
        _editor.TextChanged += OnEditorTextChanged;
        _editor.Focused += (_, _) => UpdateBorderState();
        _editor.Unfocused += (_, _) => UpdateBorderState();

        _sendButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Send,
            Size = WkSize.Medium,
            Variant = WkIconButtonVariant.Filled,
            Tone = WkTone.Primary,
        };
        WkAccessibility.SetSemantics(_sendButton, WkUIStrings.Current.Send);
        _sendButton.Clicked += (_, _) => Send();

        Grid inputRow = new()
        {
            ColumnSpacing = Spacings.Space75,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto
            ),
            Children =
            {
                _attachButton.Bottom().Column(0),
                _editor.CenterVertical().Column(1),
                _sendButton.Bottom().Column(2),
            },
        };

        _container = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Large) },
            Padding = new Thickness(Spacings.Space100, Spacings.Space75),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space75,
                Children = { _replyBanner, _attachmentsWrap, inputRow },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Content = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children = { _mentionsCard, _container },
        };
        _attachmentsSubscription = new(this, RebuildAttachments);
        _mentionsSubscription = new(this, RefreshMentions);
        RebuildAttachments();
        UpdateReplyBanner();
        UpdateSendEnabled();
    }

    /// <summary>
    /// Occurs when a message is sent via the send button or <see cref="Send"/>, providing the trimmed message text.
    /// </summary>
    public event EventHandler<string>? MessageSent;

    /// <summary>
    /// Occurs when the user taps the attachment button.
    /// </summary>
    public event EventHandler? AttachClicked;

    /// <summary>
    /// Occurs when the user dismisses an attachment chip, providing the attachment name.
    /// </summary>
    /// <remarks>
    /// The composer does not mutate <see cref="Attachments"/>; callers must update the bound collection.
    /// </remarks>
    public event EventHandler<string>? AttachmentRemoved;

    /// <summary>
    /// Occurs when the user dismisses the reply preview banner.
    /// </summary>
    public event EventHandler? ReplyDismissed;

    /// <summary>
    /// Occurs when the user selects a suggestion from the <c>@</c>-mention popup.
    /// </summary>
    public event EventHandler<WkOption>? MentionSelected;

    /// <summary>
    /// Gets or sets the current draft message text.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Cleared automatically when a message is sent.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text displayed in the empty message editor.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default message placeholder when <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the list of attachment labels rendered as removable chips above the editor.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<string>? Attachments { get; set; }

    /// <summary>
    /// Gets or sets the author name displayed in the reply preview banner.
    /// </summary>
    [BindableProperty]
    public partial string? ReplyToAuthor { get; set; }

    /// <summary>
    /// Gets or sets the quoted message snippet displayed in the reply preview banner.
    /// </summary>
    [BindableProperty]
    public partial string? ReplyToPreview { get; set; }

    /// <summary>
    /// Gets or sets the candidate <see cref="WkOption"/> entries offered in the <c>@</c>-mention suggestion list.
    /// </summary>
    /// <remarks>
    /// Up to 5 suggestions matching the active query by <see cref="WkOption.Label"/> or <see cref="WkOption.Value"/> are displayed.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? MentionCandidates { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the leading attach button is visible. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowAttachButton { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum auto-grown height of the message editor in device-independent units. Defaults to <c>120.0</c>.
    /// </summary>
    /// <remarks>
    /// Non-finite values or values below <c>40.0</c> fall back to <c>120.0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double MaxEditorHeight { get; set; } = DefaultMaxEditorHeight;

    /// <summary>
    /// Gets or sets an optional command executed with the trimmed message text before <see cref="MessageSent"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? SendCommand { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed before <see cref="AttachClicked"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? AttachCommand { get; set; }

    /// <summary>
    /// Sends the current draft if enabled and either trimmed <see cref="Text"/> or <see cref="Attachments"/> is non-empty.
    /// </summary>
    /// <remarks>
    /// Clears <see cref="Text"/>, hides the mention popup, executes <see cref="SendCommand"/> with the trimmed text, and raises <see cref="MessageSent"/>.
    /// </remarks>
    public void Send()
    {
        if (!IsEnabled)
        {
            return;
        }

        string trimmed = (Text ?? string.Empty).Trim();
        bool hasAttachments = Attachments is { Count: > 0 };
        if (string.IsNullOrEmpty(trimmed) && !hasAttachments)
        {
            return;
        }

        using (new WkSyncScope(ref _syncing))
        {
            Text = string.Empty;
            _editor.Text = string.Empty;
        }

        HideMentions();
        UpdateSendEnabled();
        SendCommand.TryExecute(trimmed);
        MessageSent?.Invoke(this, trimmed);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Text):
                if (!_syncing)
                {
                    using WkSyncScope _ = new(ref _syncing);
                    _editor.Text = Text ?? string.Empty;
                }

                RefreshMentions();
                UpdateSendEnabled();
                break;
            case nameof(Placeholder):
                _editor.Placeholder = string.IsNullOrWhiteSpace(Placeholder)
                    ? WkUIStrings.Current.TypeMessagePlaceholder
                    : Placeholder;
                break;
            case nameof(Attachments):
                _attachmentsSubscription.Set(Attachments);
                RebuildAttachments();
                UpdateSendEnabled();
                break;
            case nameof(ReplyToAuthor):
            case nameof(ReplyToPreview):
                UpdateReplyBanner();
                break;
            case nameof(MentionCandidates):
                _mentionsSubscription.Set(MentionCandidates);
                RefreshMentions();
                break;
            case nameof(ShowAttachButton):
                _attachButton.IsVisible = ShowAttachButton;
                break;
            case nameof(MaxEditorHeight):
                _editor.MaximumHeightRequest =
                    double.IsFinite(MaxEditorHeight) && MaxEditorHeight >= 40.0
                        ? MaxEditorHeight
                        : DefaultMaxEditorHeight;
                break;
            case nameof(IsEnabled):
                _editor.IsEnabled = IsEnabled;
                _attachButton.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    HideMentions();
                }

                RebuildAttachments();
                UpdateBorderState();
                UpdateSendEnabled();
                break;
        }
    }

    private static bool TryExtractMentionQuery(string text, out int atIndex, out string query)
    {
        atIndex = -1;
        query = string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        int lastAt = text.LastIndexOf('@');
        if (lastAt < 0)
        {
            return false;
        }

        if (lastAt > 0 && !char.IsWhiteSpace(text[lastAt - 1]))
        {
            return false;
        }

        string tail = text[(lastAt + 1)..];
        for (int i = 0; i < tail.Length; i++)
        {
            if (char.IsWhiteSpace(tail[i]))
            {
                return false;
            }
        }

        atIndex = lastAt;
        query = tail;
        return true;
    }

    private void OnEditorTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncing)
        {
            return;
        }

        using (new WkSyncScope(ref _syncing))
        {
            Text = e.NewTextValue ?? string.Empty;
        }

        RefreshMentions();
        UpdateSendEnabled();
    }

    private void DismissReply()
    {
        ReplyToAuthor = null;
        ReplyToPreview = null;
        UpdateReplyBanner();
        ReplyDismissed?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateReplyBanner()
    {
        bool hasAuthor = !string.IsNullOrWhiteSpace(ReplyToAuthor);
        bool hasPreview = !string.IsNullOrWhiteSpace(ReplyToPreview);
        bool visible = hasAuthor || hasPreview;
        _replyBanner.IsVisible = visible;
        if (!visible)
        {
            return;
        }

        _replyAuthorLabel.Text = hasAuthor
            ? WkUIStrings.Format(
                WkUIStrings.Current.ReplyingToFormat,
                WkUIStrings.Current.ReplyingToFormat,
                ReplyToAuthor
            )
            : WkUIStrings.Current.Reply;
        _replyPreviewLabel.Text = ReplyToPreview ?? string.Empty;
        _replyPreviewLabel.IsVisible = hasPreview;
    }

    private void HideMentions()
    {
        _activeMentionStart = -1;
        _mentionsStack.Children.Clear();
        _mentionsCard.IsVisible = false;
    }

    private void RefreshMentions()
    {
        if (
            !IsEnabled
            || MentionCandidates is not { Count: > 0 } candidates
            || !TryExtractMentionQuery(Text ?? string.Empty, out int atIndex, out string query)
        )
        {
            HideMentions();
            return;
        }

        _activeMentionStart = atIndex;
        _mentionsStack.Children.Clear();
        int added = 0;
        for (int i = 0; i < candidates.Count && added < MaxMentionSuggestions; i++)
        {
            WkOption candidate = candidates[i];
            if (
                !string.IsNullOrEmpty(query)
                && !candidate.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !candidate.Value.Contains(query, StringComparison.OrdinalIgnoreCase)
            )
            {
                continue;
            }

            if (added > 0)
            {
                _mentionsStack.Children.Add(new WkDivider());
            }

            WkListRow row = new()
            {
                Title = candidate.Label,
                Subtitle = candidate.Subtitle,
                LeadingGlyph = candidate.Glyph ?? MaterialGlyphs.AlternateEmail,
                IsInteractive = true,
            };
            WkOption captured = candidate;
            row.Clicked += (_, _) => ApplyMention(captured);
            _mentionsStack.Children.Add(row);
            added++;
        }

        _mentionsCard.IsVisible = added > 0;
    }

    private void ApplyMention(WkOption candidate)
    {
        string current = Text ?? string.Empty;
        int start =
            _activeMentionStart >= 0 && _activeMentionStart <= current.Length
                ? _activeMentionStart
                : current.Length;
        string updated = $"{current[..start]}@{candidate.Label} ";
        using (new WkSyncScope(ref _syncing))
        {
            Text = updated;
            _editor.Text = updated;
            _editor.CursorPosition = updated.Length;
        }

        HideMentions();
        UpdateSendEnabled();
        MentionSelected?.Invoke(this, candidate);
    }

    private void RebuildAttachments()
    {
        _attachmentsWrap.Children.Clear();
        if (Attachments is not { Count: > 0 } attachments)
        {
            _attachmentsWrap.IsVisible = false;
            return;
        }

        _attachmentsWrap.IsVisible = true;
        for (int i = 0; i < attachments.Count; i++)
        {
            string name = attachments[i];
            WkChip chip = new()
            {
                Text = name,
                LeadingGlyph = MaterialGlyphs.AttachFile,
                IsDismissible = IsEnabled,
                IsEnabled = IsEnabled,
            };
            chip.Dismissed += (_, _) => AttachmentRemoved?.Invoke(this, name);
            _attachmentsWrap.Children.Add(chip);
        }
    }

    private void UpdateBorderState()
    {
        if (!IsEnabled)
        {
            WkToneResources.SetDynamicStroke(_container, ColorKeys.OutlineDisabled);
        }
        else if (_editor.IsFocused)
        {
            WkToneResources.SetDynamicStroke(
                _container,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
        }
        else
        {
            WkToneResources.SetDynamicStroke(_container, ColorKeys.OutlineVariant);
        }
    }

    private void UpdateSendEnabled()
    {
        bool canSend =
            IsEnabled && (!string.IsNullOrWhiteSpace(Text) || (Attachments?.Count ?? 0) > 0);
        _sendButton.IsEnabled = canSend;
    }
}
