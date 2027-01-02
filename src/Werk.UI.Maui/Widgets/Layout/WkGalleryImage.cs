using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Image descriptor displayed as a thumbnail tile and lightbox slide inside <see cref="WkImageGallery"/>.
/// </summary>
public sealed partial record class WkGalleryImage
{
    /// <summary>
    /// Gets the image source displayed in the gallery tile and lightbox viewer.
    /// </summary>
    public required ImageSource Source { get; init; }

    /// <summary>
    /// Gets the optional title displayed beneath the thumbnail tile and in the lightbox viewer.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets the optional caption displayed in the lightbox viewer and used as fallback accessibility text when <see cref="Title"/> is <see langword="null"/>.
    /// </summary>
    public string? Caption { get; init; }
}
