using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.Overlays;

public sealed partial class WkCoachmark
{
    private sealed partial class OverlayDrawable : IDrawable
    {
        private const float HighlightRadius = 10f;
        private const float HighlightStroke = 2f;

        public RectF? SpotlightRect { get; set; }
        public Color ScrimColor { get; set; } = Colors.Transparent;
        public Color HighlightColor { get; set; } = Colors.Transparent;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0f || dirtyRect.Height <= 0f)
            {
                return;
            }

            canvas.FillColor = ScrimColor;
            if (SpotlightRect is not { Width: > 0f, Height: > 0f } hole)
            {
                canvas.FillRectangle(dirtyRect);
                return;
            }

            float left = System.Math.Max(dirtyRect.Left, hole.Left);
            float top = System.Math.Max(dirtyRect.Top, hole.Top);
            float right = System.Math.Min(dirtyRect.Right, hole.Right);
            float bottom = System.Math.Min(dirtyRect.Bottom, hole.Bottom);

            if (top > dirtyRect.Top)
            {
                canvas.FillRectangle(
                    dirtyRect.Left,
                    dirtyRect.Top,
                    dirtyRect.Width,
                    top - dirtyRect.Top
                );
            }

            if (bottom < dirtyRect.Bottom)
            {
                canvas.FillRectangle(
                    dirtyRect.Left,
                    bottom,
                    dirtyRect.Width,
                    dirtyRect.Bottom - bottom
                );
            }

            if (left > dirtyRect.Left)
            {
                canvas.FillRectangle(dirtyRect.Left, top, left - dirtyRect.Left, bottom - top);
            }

            if (right < dirtyRect.Right)
            {
                canvas.FillRectangle(right, top, dirtyRect.Right - right, bottom - top);
            }

            canvas.StrokeColor = HighlightColor;
            canvas.StrokeSize = HighlightStroke;
            canvas.DrawRoundedRectangle(left, top, right - left, bottom - top, HighlightRadius);
        }
    }
}
