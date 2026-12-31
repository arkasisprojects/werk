using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Theme-styled pull-to-refresh container wrapping a scrollable child view.
/// Typically wraps a <see cref="CollectionView"/> or <see cref="ScrollView"/> inside a page or <see cref="WkScreen"/>.
/// </summary>
public sealed partial class WkRefreshView : RefreshView
{
    /// <summary>
    /// Initializes a new instance of <see cref="WkRefreshView"/> with theme-bound refresh and background colors.
    /// </summary>
    public WkRefreshView()
    {
        SetDynamicResource(RefreshColorProperty, ColorKeys.Primary);
        SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);
    }
}
