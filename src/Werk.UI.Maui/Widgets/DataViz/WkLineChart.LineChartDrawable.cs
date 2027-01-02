using System;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkLineChart
{
    private sealed partial class LineChartDrawable : IDrawable
    {
        private const float LabelFontSize = 11f;
        private const float LineStroke = 2.2f;
        private const float PointRadius = 3.5f;
        private const float ActivePointRadius = 5f;
        private const float AreaAlpha = 0.14f;
        private const float LeftPad = 42f;
        private const float RightPad = 14f;
        private const float TopPad = 12f;
        private const float BottomPad = 24f;

        private float _lastLeft;
        private float _lastWidth;
        private int _lastPointCount;

        public IReadOnlyList<string> Labels { get; set; } = [];
        public IReadOnlyList<WkChartSeries> Series { get; set; } = [];
        public List<Color> SeriesColors { get; } = [];
        public Color GridColor { get; set; } = Colors.Transparent;
        public Color LabelColor { get; set; } = Colors.Transparent;
        public Color CrosshairColor { get; set; } = Colors.Transparent;
        public bool ShowAreaFill { get; set; }
        public bool ShowPoints { get; set; } = true;
        public bool ShowGridLines { get; set; } = true;
        public int SelectedIndex { get; set; } = -1;

        public int HitTestIndex(PointF point)
        {
            if (_lastPointCount <= 0 || _lastWidth <= 0f)
            {
                return -1;
            }

            if (_lastPointCount == 1)
            {
                return 0;
            }

            float step = _lastWidth / (_lastPointCount - 1);
            int idx = (int)Math.Round((point.X - _lastLeft) / step);
            return Math.Clamp(idx, 0, _lastPointCount - 1);
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            int maxPoints = Labels.Count;
            double min = 0.0;
            double max = double.NegativeInfinity;

            for (int s = 0; s < Series.Count; s++)
            {
                IReadOnlyList<double> vals = Series[s].Values;
                if (vals.Count > maxPoints)
                {
                    maxPoints = vals.Count;
                }

                for (int i = 0; i < vals.Count; i++)
                {
                    double v = double.IsFinite(vals[i]) ? vals[i] : 0.0;
                    if (v < min)
                    {
                        min = v;
                    }

                    if (v > max)
                    {
                        max = v;
                    }
                }
            }

            _lastPointCount = maxPoints;
            if (
                maxPoints == 0
                || Series.Count == 0
                || dirtyRect.Width <= 60f
                || dirtyRect.Height <= 50f
            )
            {
                return;
            }

            if (!double.IsFinite(max) || max - min < 1e-9)
            {
                max = min + 1.0;
            }

            double span = max - min;
            float left = dirtyRect.Left + LeftPad;
            float right = dirtyRect.Right - RightPad;
            float top = dirtyRect.Top + TopPad;
            float bottom = dirtyRect.Bottom - BottomPad;
            float width = Math.Max(1f, right - left);
            float height = Math.Max(1f, bottom - top);
            _lastLeft = left;
            _lastWidth = width;

            canvas.Antialias = true;
            canvas.FontSize = LabelFontSize;

            if (ShowGridLines)
            {
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                for (int step = 0; step <= 4; step++)
                {
                    float frac = step / 4f;
                    float y = bottom - (frac * height);
                    canvas.DrawLine(left, y, right, y);
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        WkChartPalette.FormatCompactNumber(min + (span * frac)),
                        dirtyRect.Left,
                        y - 8f,
                        LeftPad - 6f,
                        16f,
                        HorizontalAlignment.Right,
                        VerticalAlignment.Center
                    );
                }
            }

            float stepX = maxPoints > 1 ? width / (maxPoints - 1) : 0f;
            if (Labels.Count > 0)
            {
                canvas.FontColor = LabelColor;
                int stride = Math.Max(1, (int)Math.Ceiling(Labels.Count / 6.0));
                for (int i = 0; i < Labels.Count; i += stride)
                {
                    float x = maxPoints == 1 ? left + (width * 0.5f) : left + (i * stepX);
                    canvas.DrawString(
                        Labels[i],
                        x - 28f,
                        bottom + 4f,
                        56f,
                        18f,
                        HorizontalAlignment.Center,
                        VerticalAlignment.Center
                    );
                }
            }

            if (SelectedIndex >= 0 && SelectedIndex < maxPoints)
            {
                float cx = maxPoints == 1 ? left + (width * 0.5f) : left + (SelectedIndex * stepX);
                canvas.StrokeColor = CrosshairColor;
                canvas.StrokeSize = 1f;
                canvas.DrawLine(cx, top, cx, bottom);
            }

            for (int s = 0; s < Series.Count; s++)
            {
                IReadOnlyList<double> vals = Series[s].Values;
                if (vals.Count == 0)
                {
                    continue;
                }

                Color color = s < SeriesColors.Count ? SeriesColors[s] : Colors.Transparent;
                PathF linePath = new();
                PathF areaPath = new();
                float lastX = left;

                for (int i = 0; i < vals.Count; i++)
                {
                    double v = double.IsFinite(vals[i]) ? vals[i] : 0.0;
                    float x = maxPoints == 1 ? left + (width * 0.5f) : left + (i * stepX);
                    float y = bottom - ((float)((v - min) / span) * height);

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
                }

                if (ShowAreaFill && vals.Count > 1)
                {
                    areaPath.LineTo(lastX, bottom);
                    areaPath.Close();
                    canvas.FillColor = color.WithAlpha(AreaAlpha);
                    canvas.FillPath(areaPath);
                }

                canvas.StrokeColor = color;
                canvas.StrokeSize = LineStroke;
                canvas.StrokeLineCap = LineCap.Round;
                canvas.StrokeLineJoin = LineJoin.Round;
                if (vals.Count > 1)
                {
                    canvas.DrawPath(linePath);
                }

                if (ShowPoints || SelectedIndex >= 0)
                {
                    canvas.FillColor = color;
                    for (int i = 0; i < vals.Count; i++)
                    {
                        bool isActive = i == SelectedIndex;
                        if (!ShowPoints && !isActive)
                        {
                            continue;
                        }

                        double v = double.IsFinite(vals[i]) ? vals[i] : 0.0;
                        float x = maxPoints == 1 ? left + (width * 0.5f) : left + (i * stepX);
                        float y = bottom - ((float)((v - min) / span) * height);
                        canvas.FillCircle(x, y, isActive ? ActivePointRadius : PointRadius);
                    }
                }
            }
        }
    }
}
