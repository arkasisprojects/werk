using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Single comment or chat message rendered inside <see cref="WkCommentThread"/> and <see cref="WkChatMessageList"/>.
/// </summary>
public sealed partial record class WkCommentItem
{
    /// <summary>
    /// Gets the unique identifier for this comment or message.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the display name of the author.
    /// </summary>
    public required string Author { get; init; }

    /// <summary>
    /// Gets the message body text.
    /// </summary>
    public required string Body { get; init; }

    /// <summary>
    /// Gets the timestamp when the comment or message was created.
    /// </summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>
    /// Gets the optional explicit avatar initials.
    /// </summary>
    /// <remarks>
    /// When null or whitespace, initials are derived from <see cref="Author"/> via <see cref="WkCommentVisuals.ResolveInitials(WkCommentItem)"/>.
    /// </remarks>
    public string? Initials { get; init; }

    /// <summary>
    /// Gets the optional avatar image displayed instead of initials.
    /// </summary>
    public ImageSource? AvatarSource { get; init; }

    /// <summary>
    /// Gets a value indicating whether this entry was authored by the current user.
    /// </summary>
    /// <remarks>
    /// Controls bubble alignment, shape, and color scheme in bubble layouts.
    /// </remarks>
    public bool IsOwn { get; init; }

    /// <summary>
    /// Gets the semantic tone used for the avatar fallback background.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    public WkTone AvatarTone { get; init; } = WkTone.Primary;

    /// <summary>
    /// Gets the optional delivery or moderation status text appended to message metadata in bubble layouts.
    /// </summary>
    public string? Status { get; init; }

    /// <summary>
    /// Gets the optional list of named attachment badges rendered below the message body.
    /// </summary>
    public IReadOnlyList<string>? Attachments { get; init; }

    /// <summary>
    /// Gets the optional list of inline images rendered in a thumbnail grid supporting lightbox preview.
    /// </summary>
    public IReadOnlyList<WkGalleryImage>? Images { get; init; }

    /// <summary>
    /// Gets the optional list of downloadable or inspectable file attachment chips.
    /// </summary>
    public IReadOnlyList<WkAttachmentItem>? Files { get; init; }

    /// <summary>
    /// Gets the optional author name shown in the quoted reply header.
    /// </summary>
    public string? ReplyToAuthor { get; init; }

    /// <summary>
    /// Gets the optional text excerpt shown in the quoted reply header.
    /// </summary>
    public string? ReplyToPreview { get; init; }

    /// <summary>
    /// Gets the optional list of reaction badges displayed beneath the message content.
    /// </summary>
    public IReadOnlyList<string>? Reactions { get; init; }
}
