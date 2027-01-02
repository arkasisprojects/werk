using System;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkDonutChart
{
    private sealed partial class DonutChartDrawable : IDrawable
    {
        private const float SelectedOffset = 6f;
        private const float SliceGapDeg = 1.8f;
        private const float DimAlpha = 0.50f;

        private readonly List<(float StartAngle, float SweepAngle)> _slices = [];
        private float _lastCenterX;
        private float _lastCenterY;
        private float _lastOuterRadius;
        private float _lastInnerRadius;

        public IReadOnlyList<WkChartPoint> Points { get; set; } = [];
        public List<Color> SliceColors { get; } = [];
        public double InnerRadiusRatio { get; set; } = 0.62;
        public int SelectedIndex { get; set; } = -1;

        public int HitTest(PointF point)
        {
            if (_slices.Count == 0 || _lastOuterRadius <= 0f)
            {
                return -1;
            }

            float dx = point.X - _lastCenterX;
            float dy = point.Y - _lastCenterY;
            float dist = MathF.Sqrt((dx * dx) + (dy * dy));
            if (dist < _lastInnerRadius || dist > _lastOuterRadius + SelectedOffset)
            {
                return -1;
            }

            float angle = (MathF.Atan2(dy, dx) * 180f / MathF.PI) + 90f;
            if (angle < 0f)
            {
                angle += 360f;
            }

            for (int i = 0; i < _slices.Count; i++)
            {
                (float start, float sweep) = _slices[i];
                if (angle >= start && angle <= start + sweep)
                {
                    return i;
                }
            }

            return -1;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            _slices.Clear();
            double total = 0.0;
            for (int i = 0; i < Points.Count; i++)
            {
                double v = double.IsFinite(Points[i].Value) ? Math.Max(0.0, Points[i].Value) : 0.0;
                total += v;
            }

            if (total <= 1e-9 || dirtyRect.Width <= 20f || dirtyRect.Height <= 20f)
            {
                return;
            }

            float cx = dirtyRect.Center.X;
            float cy = dirtyRect.Center.Y;
            float outerRadius =
                (Math.Min(dirtyRect.Width, dirtyRect.Height) * 0.5f) - SelectedOffset - 2f;
            float ratio = (float)Math.Clamp(InnerRadiusRatio, 0.0, 0.85);
            float innerRadius = outerRadius * ratio;
            float strokeWidth = outerRadius - innerRadius;
            float midRadius = innerRadius + (strokeWidth * 0.5f);

            _lastCenterX = cx;
            _lastCenterY = cy;
            _lastOuterRadius = outerRadius;
            _lastInnerRadius = innerRadius;

            canvas.Antialias = true;
            float cursorDeg = 0f;
            float gap = Points.Count > 1 ? SliceGapDeg : 0f;

            for (int i = 0; i < Points.Count; i++)
            {
                double val = double.IsFinite(Points[i].Value)
                    ? Math.Max(0.0, Points[i].Value)
                    : 0.0;
                float sweep = (float)(val / total) * 360f;
                _slices.Add((cursorDeg, sweep));

                if (sweep > 0.2f)
                {
                    Color color = i < SliceColors.Count ? SliceColors[i] : Colors.Transparent;
                    if (SelectedIndex >= 0 && SelectedIndex != i)
                    {
                        color = color.WithAlpha(DimAlpha);
                    }

                    float startDraw = cursorDeg + (gap * 0.5f);
                    float sweepDraw = Math.Max(0.2f, sweep - gap);
                    float midRad = (cursorDeg + (sweep * 0.5f) - 90f) * MathF.PI / 180f;
                    float ox = i == SelectedIndex ? MathF.Cos(midRad) * SelectedOffset : 0f;
                    float oy = i == SelectedIndex ? MathF.Sin(midRad) * SelectedOffset : 0f;

                    float drawRadius = midRadius;
                    float rectLeft = cx + ox - drawRadius;
                    float rectTop = cy + oy - drawRadius;
                    float diameter = drawRadius * 2f;

                    canvas.StrokeColor = color;
                    canvas.StrokeSize = strokeWidth;
                    canvas.StrokeLineCap = LineCap.Butt;
                    if (sweepDraw >= 359.9f)
                    {
                        canvas.DrawCircle(cx + ox, cy + oy, drawRadius);
                    }
                    else
                    {
                        float startArc = 90f - startDraw;
                        float endArc = startArc - sweepDraw;
                        canvas.DrawArc(
                            rectLeft,
                            rectTop,
                            diameter,
                            diameter,
                            startArc,
                            endArc,
                            clockwise: true,
                            closed: false
                        );
                    }
                }

                cursorDeg += sweep;
            }
        }
    }
}
