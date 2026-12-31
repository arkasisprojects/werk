using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkSplitView
{
    private sealed partial class SplitterDrawable : IDrawable
    {
        private const float LineThickness = 1f;
        private const float PillThickness = 4f;
        private const float PillLength = 28f;
        private const float PillRadius = 2f;

        public bool IsHorizontal { get; set; } = true;

        public bool ShowGrip { get; set; } = true;

        public Color LineColor { get; set; } = Colors.Transparent;

        public Color GripColor { get; set; } = Colors.Transparent;

        public Color StateLayerColor { get; set; } = Colors.Transparent;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0f || dirtyRect.Height <= 0f)
            {
                return;
            }

            if (StateLayerColor.Alpha > 0f)
            {
                canvas.FillColor = StateLayerColor;
                canvas.FillRectangle(dirtyRect);
            }

            if (IsHorizontal)
            {
                float centerX = dirtyRect.Center.X;
                canvas.FillColor = LineColor;
                canvas.FillRectangle(
                    centerX - (LineThickness * 0.5f),
                    dirtyRect.Top,
                    LineThickness,
                    dirtyRect.Height
                );

                if (ShowGrip)
                {
                    canvas.FillColor = GripColor;
                    canvas.FillRoundedRectangle(
                        centerX - (PillThickness * 0.5f),
                        dirtyRect.Center.Y - (PillLength * 0.5f),
                        PillThickness,
                        PillLength,
                        PillRadius
                    );
                }
            }
            else
            {
                float centerY = dirtyRect.Center.Y;
                canvas.FillColor = LineColor;
                canvas.FillRectangle(
                    dirtyRect.Left,
                    centerY - (LineThickness * 0.5f),
                    dirtyRect.Width,
                    LineThickness
                );

                if (ShowGrip)
                {
                    canvas.FillColor = GripColor;
                    canvas.FillRoundedRectangle(
                        dirtyRect.Center.X - (PillLength * 0.5f),
                        centerY - (PillThickness * 0.5f),
                        PillLength,
                        PillThickness,
                        PillRadius
                    );
                }
            }
        }
    }
}
