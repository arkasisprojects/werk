using System;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkBarChart
{
    private sealed partial class BarChartDrawable : IDrawable
    {
        private const float LabelFontSize = 11f;
        private const float BarCornerRadius = 4f;
        private const float DimAlpha = 0.45f;
        private const float VerticalBottomPad = 24f;
        private const float VerticalTopPad = 20f;
        private const float HorizontalLeftPad = 76f;
        private const float HorizontalRightPad = 42f;
        private const float SidePad = 38f;
        private const float BarGapRatio = 0.28f;

        private readonly List<RectF> _hitRects = [];

        public IReadOnlyList<WkChartPoint> Points { get; set; } = [];
        public IReadOnlyList<string> Labels { get; set; } = [];
        public IReadOnlyList<WkChartSeries> Series { get; set; } = [];
        public List<Color> SeriesColors { get; } = [];
        public bool IsStacked { get; set; }
        public WkBarOrientation Orientation { get; set; } = WkBarOrientation.Vertical;
        public Color DefaultBarColor { get; set; } = Colors.Transparent;
        public Color GridColor { get; set; } = Colors.Transparent;
        public Color LabelColor { get; set; } = Colors.Transparent;
        public Color ValueColor { get; set; } = Colors.Transparent;
        public bool ShowGridLines { get; set; } = true;
        public bool ShowLabels { get; set; } = true;
        public bool ShowValues { get; set; } = true;
        public int SelectedIndex { get; set; } = -1;
        public Func<int, WkTone?, Color> ResolveBarColor { get; set; } =
            (_, _) => Colors.Transparent;

        public int HitTest(PointF point)
        {
            for (int i = 0; i < _hitRects.Count; i++)
            {
                if (_hitRects[i].Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            _hitRects.Clear();
            if (dirtyRect.Width <= 40f || dirtyRect.Height <= 40f)
            {
                return;
            }

            canvas.Antialias = true;
            canvas.FontSize = LabelFontSize;

            if (Series.Count > 0)
            {
                int categoryCount = ResolveCategoryCount();
                if (categoryCount == 0)
                {
                    return;
                }

                double maxMulti = ComputeSeriesMax(categoryCount);
                if (Orientation == WkBarOrientation.Horizontal)
                {
                    DrawMultiHorizontal(canvas, dirtyRect, categoryCount, maxMulti);
                }
                else
                {
                    DrawMultiVertical(canvas, dirtyRect, categoryCount, maxMulti);
                }

                return;
            }

            if (Points.Count == 0)
            {
                return;
            }

            double maxVal = 0.0;
            for (int i = 0; i < Points.Count; i++)
            {
                double v = double.IsFinite(Points[i].Value) ? Math.Max(0.0, Points[i].Value) : 0.0;
                if (v > maxVal)
                {
                    maxVal = v;
                }
            }

            if (maxVal < 1e-9)
            {
                maxVal = 1.0;
            }

            if (Orientation == WkBarOrientation.Horizontal)
            {
                DrawHorizontal(canvas, dirtyRect, maxVal);
            }
            else
            {
                DrawVertical(canvas, dirtyRect, maxVal);
            }
        }

        private int ResolveCategoryCount()
        {
            int count = Labels.Count;
            for (int s = 0; s < Series.Count; s++)
            {
                if (Series[s].Values.Count > count)
                {
                    count = Series[s].Values.Count;
                }
            }

            return count;
        }

        private double ComputeSeriesMax(int categoryCount)
        {
            double maxVal = 0.0;
            if (IsStacked)
            {
                for (int i = 0; i < categoryCount; i++)
                {
                    double sum = 0.0;
                    for (int s = 0; s < Series.Count; s++)
                    {
                        IReadOnlyList<double> vals = Series[s].Values;
                        if (i < vals.Count && double.IsFinite(vals[i]))
                        {
                            sum += Math.Max(0.0, vals[i]);
                        }
                    }

                    if (sum > maxVal)
                    {
                        maxVal = sum;
                    }
                }
            }
            else
            {
                for (int s = 0; s < Series.Count; s++)
                {
                    IReadOnlyList<double> vals = Series[s].Values;
                    for (int i = 0; i < vals.Count; i++)
                    {
                        double v = double.IsFinite(vals[i]) ? Math.Max(0.0, vals[i]) : 0.0;
                        if (v > maxVal)
                        {
                            maxVal = v;
                        }
                    }
                }
            }

            return maxVal < 1e-9 ? 1.0 : maxVal;
        }

        private void DrawMultiVertical(
            ICanvas canvas,
            RectF dirtyRect,
            int categoryCount,
            double maxVal
        )
        {
            float left = dirtyRect.Left + (ShowLabels ? SidePad : 8f);
            float right = dirtyRect.Right - 8f;
            float top = dirtyRect.Top + (ShowValues ? VerticalTopPad : 8f);
            float bottom = dirtyRect.Bottom - (ShowLabels ? VerticalBottomPad : 8f);
            float plotWidth = Math.Max(1f, right - left);
            float plotHeight = Math.Max(1f, bottom - top);

            if (ShowGridLines)
            {
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                for (int step = 0; step <= 4; step++)
                {
                    float frac = step / 4f;
                    float y = bottom - (frac * plotHeight);
                    canvas.DrawLine(left, y, right, y);
                    if (ShowLabels)
                    {
                        canvas.FontColor = LabelColor;
                        canvas.DrawString(
                            WkChartPalette.FormatCompactNumber(maxVal * frac),
                            dirtyRect.Left,
                            y - 8f,
                            SidePad - 6f,
                            16f,
                            HorizontalAlignment.Right,
                            VerticalAlignment.Center
                        );
                    }
                }
            }

            float slotWidth = plotWidth / categoryCount;
            float groupWidth = Math.Max(6f, slotWidth * (1f - BarGapRatio));
            float groupOffset = (slotWidth - groupWidth) * 0.5f;

            for (int i = 0; i < categoryCount; i++)
            {
                float gx = left + (i * slotWidth) + groupOffset;
                _hitRects.Add(new RectF(left + (i * slotWidth), top, slotWidth, plotHeight));

                if (IsStacked)
                {
                    float cursorY = bottom;
                    double total = 0.0;
                    for (int s = 0; s < Series.Count; s++)
                    {
                        IReadOnlyList<double> vals = Series[s].Values;
                        double v =
                            i < vals.Count && double.IsFinite(vals[i])
                                ? Math.Max(0.0, vals[i])
                                : 0.0;
                        total += v;
                        float h = (float)(v / maxVal) * plotHeight;
                        if (h > 0.5f)
                        {
                            Color color =
                                s < SeriesColors.Count ? SeriesColors[s] : DefaultBarColor;
                            if (SelectedIndex >= 0 && SelectedIndex != i)
                            {
                                color = color.WithAlpha(DimAlpha);
                            }

                            canvas.FillColor = color;
                            bool isTop = s == Series.Count - 1;
                            if (isTop)
                            {
                                canvas.FillRoundedRectangle(
                                    gx,
                                    cursorY - h,
                                    groupWidth,
                                    h,
                                    BarCornerRadius,
                                    BarCornerRadius,
                                    0f,
                                    0f
                                );
                            }
                            else
                            {
                                canvas.FillRectangle(gx, cursorY - h, groupWidth, h);
                            }

                            cursorY -= h;
                        }
                    }

                    if (ShowValues)
                    {
                        canvas.FontColor = ValueColor;
                        canvas.DrawString(
                            WkChartPalette.FormatCompactNumber(total),
                            gx - 6f,
                            Math.Max(dirtyRect.Top, cursorY - 16f),
                            groupWidth + 12f,
                            14f,
                            HorizontalAlignment.Center,
                            VerticalAlignment.Center
                        );
                    }
                }
                else
                {
                    float subWidth = Math.Max(3f, groupWidth / Math.Max(1, Series.Count));
                    for (int s = 0; s < Series.Count; s++)
                    {
                        IReadOnlyList<double> vals = Series[s].Values;
                        double v =
                            i < vals.Count && double.IsFinite(vals[i])
                                ? Math.Max(0.0, vals[i])
                                : 0.0;
                        float h = (float)(v / maxVal) * plotHeight;
                        if (h > 0.5f)
                        {
                            Color color =
                                s < SeriesColors.Count ? SeriesColors[s] : DefaultBarColor;
                            if (SelectedIndex >= 0 && SelectedIndex != i)
                            {
                                color = color.WithAlpha(DimAlpha);
                            }

                            canvas.FillColor = color;
                            canvas.FillRoundedRectangle(
                                gx + (s * subWidth),
                                bottom - h,
                                Math.Max(2f, subWidth - 2f),
                                h,
                                BarCornerRadius,
                                BarCornerRadius,
                                0f,
                                0f
                            );
                        }
                    }
                }

                if (ShowLabels && i < Labels.Count)
                {
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        Labels[i],
                        left + (i * slotWidth),
                        bottom + 4f,
                        slotWidth,
                        18f,
                        HorizontalAlignment.Center,
                        VerticalAlignment.Center
                    );
                }
            }
        }

        private void DrawMultiHorizontal(
            ICanvas canvas,
            RectF dirtyRect,
            int categoryCount,
            double maxVal
        )
        {
            float left = dirtyRect.Left + (ShowLabels ? HorizontalLeftPad : 8f);
            float right = dirtyRect.Right - (ShowValues ? HorizontalRightPad : 8f);
            float top = dirtyRect.Top + 8f;
            float bottom = dirtyRect.Bottom - 8f;
            float plotWidth = Math.Max(1f, right - left);
            float plotHeight = Math.Max(1f, bottom - top);

            if (ShowGridLines)
            {
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                for (int step = 0; step <= 4; step++)
                {
                    float frac = step / 4f;
                    float x = left + (frac * plotWidth);
                    canvas.DrawLine(x, top, x, bottom);
                }
            }

            float slotHeight = plotHeight / categoryCount;
            float groupHeight = Math.Max(6f, slotHeight * (1f - BarGapRatio));
            float groupOffset = (slotHeight - groupHeight) * 0.5f;

            for (int i = 0; i < categoryCount; i++)
            {
                float gy = top + (i * slotHeight) + groupOffset;
                _hitRects.Add(new RectF(left, top + (i * slotHeight), plotWidth, slotHeight));

                if (IsStacked)
                {
                    float cursorX = left;
                    double total = 0.0;
                    for (int s = 0; s < Series.Count; s++)
                    {
                        IReadOnlyList<double> vals = Series[s].Values;
                        double v =
                            i < vals.Count && double.IsFinite(vals[i])
                                ? Math.Max(0.0, vals[i])
                                : 0.0;
                        total += v;
                        float w = (float)(v / maxVal) * plotWidth;
                        if (w > 0.5f)
                        {
                            Color color =
                                s < SeriesColors.Count ? SeriesColors[s] : DefaultBarColor;
                            if (SelectedIndex >= 0 && SelectedIndex != i)
                            {
                                color = color.WithAlpha(DimAlpha);
                            }

                            canvas.FillColor = color;
                            bool isLast = s == Series.Count - 1;
                            if (isLast)
                            {
                                canvas.FillRoundedRectangle(
                                    cursorX,
                                    gy,
                                    w,
                                    groupHeight,
                                    0f,
                                    BarCornerRadius,
                                    0f,
                                    BarCornerRadius
                                );
                            }
                            else
                            {
                                canvas.FillRectangle(cursorX, gy, w, groupHeight);
                            }

                            cursorX += w;
                        }
                    }

                    if (ShowValues)
                    {
                        canvas.FontColor = ValueColor;
                        canvas.DrawString(
                            WkChartPalette.FormatCompactNumber(total),
                            cursorX + 6f,
                            gy,
                            HorizontalRightPad - 6f,
                            groupHeight,
                            HorizontalAlignment.Left,
                            VerticalAlignment.Center
                        );
                    }
                }
                else
                {
                    float subHeight = Math.Max(3f, groupHeight / Math.Max(1, Series.Count));
                    for (int s = 0; s < Series.Count; s++)
                    {
                        IReadOnlyList<double> vals = Series[s].Values;
                        double v =
                            i < vals.Count && double.IsFinite(vals[i])
                                ? Math.Max(0.0, vals[i])
                                : 0.0;
                        float w = (float)(v / maxVal) * plotWidth;
                        if (w > 0.5f)
                        {
                            Color color =
                                s < SeriesColors.Count ? SeriesColors[s] : DefaultBarColor;
                            if (SelectedIndex >= 0 && SelectedIndex != i)
                            {
                                color = color.WithAlpha(DimAlpha);
                            }

                            canvas.FillColor = color;
                            canvas.FillRoundedRectangle(
                                left,
                                gy + (s * subHeight),
                                w,
                                Math.Max(2f, subHeight - 2f),
                                0f,
                                BarCornerRadius,
                                0f,
                                BarCornerRadius
                            );
                        }
                    }
                }

                if (ShowLabels && i < Labels.Count)
                {
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        Labels[i],
                        dirtyRect.Left,
                        gy,
                        HorizontalLeftPad - 8f,
                        groupHeight,
                        HorizontalAlignment.Right,
                        VerticalAlignment.Center
                    );
                }
            }
        }

        private void DrawVertical(ICanvas canvas, RectF dirtyRect, double maxVal)
        {
            float left = dirtyRect.Left + (ShowLabels ? SidePad : 8f);
            float right = dirtyRect.Right - 8f;
            float top = dirtyRect.Top + (ShowValues ? VerticalTopPad : 8f);
            float bottom = dirtyRect.Bottom - (ShowLabels ? VerticalBottomPad : 8f);
            float plotWidth = Math.Max(1f, right - left);
            float plotHeight = Math.Max(1f, bottom - top);

            if (ShowGridLines)
            {
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                for (int step = 0; step <= 4; step++)
                {
                    float frac = step / 4f;
                    float y = bottom - (frac * plotHeight);
                    canvas.DrawLine(left, y, right, y);
                    if (ShowLabels)
                    {
                        canvas.FontColor = LabelColor;
                        canvas.DrawString(
                            WkChartPalette.FormatCompactNumber(maxVal * frac),
                            dirtyRect.Left,
                            y - 8f,
                            SidePad - 6f,
                            16f,
                            HorizontalAlignment.Right,
                            VerticalAlignment.Center
                        );
                    }
                }
            }

            float slotWidth = plotWidth / Points.Count;
            float barWidth = Math.Max(4f, slotWidth * (1f - BarGapRatio));
            float barOffset = (slotWidth - barWidth) * 0.5f;

            for (int i = 0; i < Points.Count; i++)
            {
                WkChartPoint pt = Points[i];
                double val = double.IsFinite(pt.Value) ? Math.Max(0.0, pt.Value) : 0.0;
                float barHeight = (float)(val / maxVal) * plotHeight;
                float x = left + (i * slotWidth) + barOffset;
                float y = bottom - barHeight;

                Color color = pt.Tone is not null ? ResolveBarColor(i, pt.Tone) : DefaultBarColor;
                if (SelectedIndex >= 0 && SelectedIndex != i)
                {
                    color = color.WithAlpha(DimAlpha);
                }

                canvas.FillColor = color;
                if (barHeight > 0.5f)
                {
                    canvas.FillRoundedRectangle(
                        x,
                        y,
                        barWidth,
                        barHeight,
                        BarCornerRadius,
                        BarCornerRadius,
                        0f,
                        0f
                    );
                }

                _hitRects.Add(new RectF(left + (i * slotWidth), top, slotWidth, plotHeight));

                if (ShowValues)
                {
                    canvas.FontColor = ValueColor;
                    canvas.DrawString(
                        WkChartPalette.FormatCompactNumber(val),
                        x - 6f,
                        Math.Max(dirtyRect.Top, y - 16f),
                        barWidth + 12f,
                        14f,
                        HorizontalAlignment.Center,
                        VerticalAlignment.Center
                    );
                }

                if (ShowLabels)
                {
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        pt.Label,
                        left + (i * slotWidth),
                        bottom + 4f,
                        slotWidth,
                        18f,
                        HorizontalAlignment.Center,
                        VerticalAlignment.Center
                    );
                }
            }
        }

        private void DrawHorizontal(ICanvas canvas, RectF dirtyRect, double maxVal)
        {
            float left = dirtyRect.Left + (ShowLabels ? HorizontalLeftPad : 8f);
            float right = dirtyRect.Right - (ShowValues ? HorizontalRightPad : 8f);
            float top = dirtyRect.Top + 8f;
            float bottom = dirtyRect.Bottom - 8f;
            float plotWidth = Math.Max(1f, right - left);
            float plotHeight = Math.Max(1f, bottom - top);

            if (ShowGridLines)
            {
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                for (int step = 0; step <= 4; step++)
                {
                    float frac = step / 4f;
                    float x = left + (frac * plotWidth);
                    canvas.DrawLine(x, top, x, bottom);
                }
            }

            float slotHeight = plotHeight / Points.Count;
            float barHeight = Math.Max(6f, slotHeight * (1f - BarGapRatio));
            float barOffset = (slotHeight - barHeight) * 0.5f;

            for (int i = 0; i < Points.Count; i++)
            {
                WkChartPoint pt = Points[i];
                double val = double.IsFinite(pt.Value) ? Math.Max(0.0, pt.Value) : 0.0;
                float barWidth = (float)(val / maxVal) * plotWidth;
                float y = top + (i * slotHeight) + barOffset;

                Color color = pt.Tone is not null ? ResolveBarColor(i, pt.Tone) : DefaultBarColor;
                if (SelectedIndex >= 0 && SelectedIndex != i)
                {
                    color = color.WithAlpha(DimAlpha);
                }

                canvas.FillColor = color;
                if (barWidth > 0.5f)
                {
                    canvas.FillRoundedRectangle(
                        left,
                        y,
                        barWidth,
                        barHeight,
                        0f,
                        BarCornerRadius,
                        0f,
                        BarCornerRadius
                    );
                }

                _hitRects.Add(new RectF(left, top + (i * slotHeight), plotWidth, slotHeight));

                if (ShowLabels)
                {
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        pt.Label,
                        dirtyRect.Left,
                        y,
                        HorizontalLeftPad - 8f,
                        barHeight,
                        HorizontalAlignment.Right,
                        VerticalAlignment.Center
                    );
                }

                if (ShowValues)
                {
                    canvas.FontColor = ValueColor;
                    canvas.DrawString(
                        WkChartPalette.FormatCompactNumber(val),
                        left + barWidth + 6f,
                        y,
                        HorizontalRightPad - 6f,
                        barHeight,
                        HorizontalAlignment.Left,
                        VerticalAlignment.Center
                    );
                }
            }
        }
    }
}
