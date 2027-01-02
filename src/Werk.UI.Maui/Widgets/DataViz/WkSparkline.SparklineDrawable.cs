using System;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkSparkline
{
    private sealed partial class SparklineDrawable : IDrawable
    {
        private const float LineStroke = 2f;
        private const float DotRadius = 3f;
        private const float BarGap = 2f;
        private const float AreaAlpha = 0.18f;
        private const float Pad = 4f;

        public IReadOnlyList<double> Values { get; set; } = [];
        public WkSparklineVariant Variant { get; set; } = WkSparklineVariant.Line;
        public Color StrokeColor { get; set; } = Colors.Transparent;
        public bool ShowEndpointDot { get; set; } = true;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Values.Count == 0 || dirtyRect.Width <= Pad * 2f || dirtyRect.Height <= Pad * 2f)
            {
                return;
            }

            double min = double.PositiveInfinity;
            double max = double.NegativeInfinity;
            for (int i = 0; i < Values.Count; i++)
            {
                double v = double.IsFinite(Values[i]) ? Values[i] : 0.0;
                if (v < min)
                {
                    min = v;
                }

                if (v > max)
                {
                    max = v;
                }
            }

            double span = max - min;
            if (span < 1e-9)
            {
                span = 1.0;
            }

            float left = dirtyRect.Left + Pad;
            float top = dirtyRect.Top + Pad;
            float width = dirtyRect.Width - (Pad * 2f);
            float height = dirtyRect.Height - (Pad * 2f);
            float bottom = top + height;

            canvas.Antialias = true;
            if (Variant == WkSparklineVariant.Bar)
            {
                float barWidth = Math.Max(
                    2f,
                    (width - (BarGap * Math.Max(0, Values.Count - 1))) / Values.Count
                );
                canvas.FillColor = StrokeColor;
                for (int i = 0; i < Values.Count; i++)
                {
                    double raw = double.IsFinite(Values[i]) ? Values[i] : 0.0;
                    float norm = (float)Math.Clamp((raw - min) / span, 0.08, 1.0);
                    float bh = norm * height;
                    float x = left + (i * (barWidth + BarGap));
                    canvas.FillRoundedRectangle(x, bottom - bh, barWidth, bh, 2f);
                }

                return;
            }

            PathF linePath = new();
            PathF areaPath = new();
            float stepX = Values.Count > 1 ? width / (Values.Count - 1) : 0f;
            float lastX = left;
            float lastY = top + (height * 0.5f);

            for (int i = 0; i < Values.Count; i++)
            {
                double raw = double.IsFinite(Values[i]) ? Values[i] : 0.0;
                float norm = (float)(max - min < 1e-9 ? 0.5 : (raw - min) / span);
                float x = Values.Count == 1 ? left + (width * 0.5f) : left + (i * stepX);
                float y = bottom - (norm * height);

                if (i == 0)
                {
                    linePath.MoveTo(x, y);
                    areaPath.MoveTo(x, bottom);
                    areaPath.LineTo(x, y);
                }
                else
                {
                    linePath.LineTo(x, y);
                    areaPath.LineTo(x, y);
                }

                lastX = x;
                lastY = y;
            }

            if (Variant == WkSparklineVariant.Area && Values.Count > 1)
            {
                areaPath.LineTo(lastX, bottom);
                areaPath.Close();
                canvas.FillColor = StrokeColor.WithAlpha(AreaAlpha);
                canvas.FillPath(areaPath);
            }

            canvas.StrokeColor = StrokeColor;
            canvas.StrokeSize = LineStroke;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeLineCap = LineCap.Round;
            if (Values.Count > 1)
            {
                canvas.DrawPath(linePath);
            }

            if (ShowEndpointDot)
            {
                canvas.FillColor = StrokeColor;
                canvas.FillCircle(lastX, lastY, DotRadius);
            }
        }
    }
}
