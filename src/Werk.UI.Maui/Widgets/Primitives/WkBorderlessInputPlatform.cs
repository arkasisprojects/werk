using Microsoft.Maui.Handlers;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Platform-specific routines that remove native borders, underlines, and backgrounds from <see cref="WkBorderlessEntry"/> and <see cref="WkBorderlessEditor"/> handlers.
/// </summary>
public static partial class WkBorderlessInputPlatform
{
    /// <summary>
    /// Removes native border and background styling from the given entry handler.
    /// </summary>
    /// <param name="handler">The <see cref="IEntryHandler"/> whose platform view is stripped.</param>
    public static void StripEntry(IEntryHandler handler)
    {
        StripPlatformEntry(handler);
    }

    /// <summary>
    /// Removes native border, inset, and background styling from the given editor handler.
    /// </summary>
    /// <param name="handler">The <see cref="IEditorHandler"/> whose platform view is stripped.</param>
    public static void StripEditor(IEditorHandler handler)
    {
        StripPlatformEditor(handler);
    }

    static partial void StripPlatformEntry(IEntryHandler handler);

    static partial void StripPlatformEditor(IEditorHandler handler);
}
