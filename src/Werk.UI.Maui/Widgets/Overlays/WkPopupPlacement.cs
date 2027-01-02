using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Helper for sizing and presenting an <see cref="SfPopup"/> relative to an anchor view with viewport-aware placement fallback.
/// </summary>
public static partial class WkPopupPlacement
{
    private const double AnchorGap = Spacings.Space100;

    /// <summary>
    /// Applies a responsive width to <paramref name="popup"/> and displays it relative to <paramref name="anchor"/>, falling back to unanchored presentation when the anchor is unavailable or unmeasured.
    /// </summary>
    /// <param name="popup">The popup instance to size and display.</param>
    /// <param name="anchor">The anchor view to position relative to, or <see langword="null"/> to call <see cref="SfPopup.Show(bool)"/>.</param>
    /// <param name="placement">The preferred placement relative to <paramref name="anchor"/>.</param>
    /// <param name="preferredWidth">The desired popup width before responsive clamping.</param>
    /// <param name="estimatedHeight">The estimated popup height used to choose above or below placement when <paramref name="placement"/> is <see cref="WkActionMenuPlacement.Auto"/>.</param>
    /// <param name="minWidth">Optional minimum width applied during responsive clamping; defaults to <c>220.0</c>.</param>
    public static void Present(
        SfPopup popup,
        View? anchor,
        WkActionMenuPlacement placement,
        double preferredWidth,
        double estimatedHeight,
        double? minWidth = null
    )
    {
        double responsiveWidth = WkPopupFactory.ResolveResponsiveWidth(
            preferredWidth,
            minWidth: minWidth ?? 220.0
        );
        popup.WidthRequest = responsiveWidth;

        if (
            anchor is
            { Handler: not null, IsLoaded: true, IsVisible: true, Width: > 0.0, Height: > 0.0 }
        )
        {
            PopupRelativePosition position = ResolveRelativePosition(
                anchor,
                placement,
                responsiveWidth,
                estimatedHeight
            );
            (double offsetX, double offsetY) = ResolveAnchorOffset(position);
            popup.ShowRelativeToView(anchor, position, offsetX, offsetY);
        }
        else
        {
            popup.Show();
        }
    }

    private static (double X, double Y) ResolveAnchorOffset(PopupRelativePosition position)
    {
        return position switch
        {
            PopupRelativePosition.AlignBottom
            or PopupRelativePosition.AlignBottomLeft
            or PopupRelativePosition.AlignBottomRight => (0.0, AnchorGap),
            PopupRelativePosition.AlignTop
            or PopupRelativePosition.AlignTopLeft
            or PopupRelativePosition.AlignTopRight => (0.0, -AnchorGap),
            PopupRelativePosition.AlignToLeftOf => (-AnchorGap, 0.0),
            PopupRelativePosition.AlignToRightOf => (AnchorGap, 0.0),
            _ => (0.0, 0.0),
        };
    }

    private static PopupRelativePosition ResolveRelativePosition(
        View anchor,
        WkActionMenuPlacement placement,
        double menuWidth,
        double estimatedHeight
    )
    {
        return placement switch
        {
            WkActionMenuPlacement.Bottom => PopupRelativePosition.AlignBottom,
            WkActionMenuPlacement.Top => PopupRelativePosition.AlignTop,
            WkActionMenuPlacement.Left => PopupRelativePosition.AlignToLeftOf,
            WkActionMenuPlacement.Right => PopupRelativePosition.AlignToRightOf,
            WkActionMenuPlacement.BottomLeft => PopupRelativePosition.AlignBottomLeft,
            WkActionMenuPlacement.BottomRight => PopupRelativePosition.AlignBottomRight,
            WkActionMenuPlacement.TopLeft => PopupRelativePosition.AlignTopLeft,
            WkActionMenuPlacement.TopRight => PopupRelativePosition.AlignTopRight,
            _ => ResolveAutoPosition(anchor, menuWidth, estimatedHeight),
        };
    }

    private static PopupRelativePosition ResolveAutoPosition(
        View anchor,
        double menuWidth,
        double estimatedHeight
    )
    {
        if (anchor.Height <= 0.0 || anchor.Width <= 0.0)
        {
            return PopupRelativePosition.AlignBottom;
        }

        double anchorLeft = 0.0;
        double anchorTop = 0.0;
        Element? current = anchor;
        while (current is VisualElement visual and not Page)
        {
            anchorLeft += visual.X + visual.TranslationX;
            anchorTop += visual.Y + visual.TranslationY;
            if (visual is ScrollView scroll)
            {
                anchorLeft -= scroll.ScrollX;
                anchorTop -= scroll.ScrollY;
            }

            current = visual.Parent;
        }

        Size viewport =
            current is Page page && page.Width > 0.0 && page.Height > 0.0
                ? new Size(page.Width, page.Height)
                : WkPopupFactory.GetViewportSize(anchor);
        double spaceBelow = viewport.Height - (anchorTop + anchor.Height) - AnchorGap;
        double spaceAbove = anchorTop - AnchorGap;
        double spaceRight = viewport.Width - anchorLeft;
        double spaceLeft = anchorLeft + anchor.Width;

        bool openBelow = spaceBelow >= estimatedHeight || spaceBelow >= spaceAbove;
        bool preferLeft = spaceRight < menuWidth && spaceLeft >= menuWidth;

        return openBelow
            ? preferLeft
                ? PopupRelativePosition.AlignBottomLeft
                : PopupRelativePosition.AlignBottom
            : preferLeft
                ? PopupRelativePosition.AlignTopLeft
                : PopupRelativePosition.AlignTop;
    }
}
