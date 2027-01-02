using Microsoft.Maui.Controls;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Person or entity descriptor rendered inside <see cref="WkAvatarGroup"/>.
/// </summary>
public sealed partial record class WkAvatarItem
{
    /// <summary>
    /// Gets the fallback initials displayed when <see cref="ImageSource"/> is <see langword="null"/>.
    /// </summary>
    public required string Initials { get; init; }

    /// <summary>
    /// Gets an optional avatar image that takes precedence over <see cref="Initials"/> when provided.
    /// </summary>
    public ImageSource? ImageSource { get; init; }

    /// <summary>
    /// Gets the semantic tone applied to the avatar's container and initials text.
    /// </summary>
    public WkTone Tone { get; init; } = WkTone.Primary;

    /// <summary>
    /// Gets an optional display name forwarded as the avatar's accessibility description when non-whitespace.
    /// </summary>
    public string? Name { get; init; }
}
