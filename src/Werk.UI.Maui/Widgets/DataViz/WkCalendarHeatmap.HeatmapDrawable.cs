using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkCalendarHeatmap
{
    private sealed partial class HeatmapDrawable : IDrawable
    {
        private const int DaysPerWeek = 7;
        private const float CellGap = 3f;
        private const float CornerRadius = 3f;
        private const float MonthHeaderHeight = 16f;
        private const float DayGutterWidth = 28f;
        private const float LabelFontSize = 10f;

        private readonly List<(
            RectF Rect,
            DateOnly Date,
            double Value,
            string? Tooltip
        )> _hitCells = [];

        public int Weeks { get; set; } = 16;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public Dictionary<DateOnly, (double Value, string? Tooltip)> CellMap { get; } = [];
        public double MaxValue { get; set; } = 1.0;
        public Color[] LevelColors { get; set; } = [];
        public Color LabelColor { get; set; } = Colors.Transparent;
        public Color SelectionColor { get; set; } = Colors.Transparent;
        public DateOnly? SelectedDate { get; set; }

        public bool TryHitTest(
            PointF point,
            out DateOnly date,
            out double value,
            out string? tooltip
        )
        {
            for (int i = 0; i < _hitCells.Count; i++)
            {
                (RectF rect, DateOnly d, double v, string? tip) = _hitCells[i];
                if (rect.Contains(point))
                {
                    date = d;
                    value = v;
                    tooltip = tip;
                    return true;
                }
            }

            date = default;
            value = 0.0;
            tooltip = null;
            return false;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            _hitCells.Clear();
            if (
                Weeks <= 0
                || LevelColors.Length < 5
                || dirtyRect.Width <= 40f
                || dirtyRect.Height <= 40f
            )
            {
                return;
            }

            float availW = dirtyRect.Width - DayGutterWidth;
            float availH = dirtyRect.Height - MonthHeaderHeight;
            float cellW = (availW - (CellGap * (Weeks - 1))) / Weeks;
            float cellH = (availH - (CellGap * (DaysPerWeek - 1))) / DaysPerWeek;
            float cellSize = Math.Max(4f, Math.Min(cellW, cellH));
            float stride = cellSize + CellGap;
            float gridTop = dirtyRect.Top + MonthHeaderHeight;
            float gridLeft = dirtyRect.Left + DayGutterWidth;

            canvas.Antialias = true;
            canvas.FontSize = LabelFontSize;
            canvas.FontColor = LabelColor;

            DateTimeFormatInfo fmt = CultureInfo.CurrentCulture.DateTimeFormat;
            for (int row = 0; row < DaysPerWeek; row += 2)
            {
                int dow = ((int)fmt.FirstDayOfWeek + row) % 7;
                string dayShort = fmt.AbbreviatedDayNames[dow];
                if (dayShort.Length > 3)
                {
                    dayShort = dayShort[..3];
                }

                canvas.DrawString(
                    dayShort,
                    dirtyRect.Left,
                    gridTop + (row * stride),
                    DayGutterWidth - 4f,
                    cellSize,
                    HorizontalAlignment.Right,
                    VerticalAlignment.Center
                );
            }

            int lastMonth = -1;
            double denom = MaxValue > 1e-9 ? MaxValue : 1.0;

            for (int w = 0; w < Weeks; w++)
            {
                DateOnly weekStart = StartDate.AddDays(w * DaysPerWeek);
                if (weekStart.Month != lastMonth && weekStart <= EndDate)
                {
                    lastMonth = weekStart.Month;
                    canvas.FontColor = LabelColor;
                    canvas.DrawString(
                        fmt.AbbreviatedMonthNames[weekStart.Month - 1],
                        gridLeft + (w * stride),
                        dirtyRect.Top,
                        stride * 3f,
                        MonthHeaderHeight - 2f,
                        HorizontalAlignment.Left,
                        VerticalAlignment.Center
                    );
                }

                for (int d = 0; d < DaysPerWeek; d++)
                {
                    DateOnly date = weekStart.AddDays(d);
                    if (date > EndDate)
                    {
                        continue;
                    }

                    float x = gridLeft + (w * stride);
                    float y = gridTop + (d * stride);
                    RectF rect = new(x, y, cellSize, cellSize);

                    double value = 0.0;
                    string? tip = null;
                    if (CellMap.TryGetValue(date, out (double Value, string? Tooltip) entry))
                    {
                        value = double.IsFinite(entry.Value) ? Math.Max(0.0, entry.Value) : 0.0;
                        tip = entry.Tooltip;
                    }

                    int level =
                        value <= 0.0 ? 0 : Math.Clamp((int)Math.Ceiling(value / denom * 4.0), 1, 4);
                    canvas.FillColor = LevelColors[level];
                    canvas.FillRoundedRectangle(x, y, cellSize, cellSize, CornerRadius);

                    if (SelectedDate == date)
                    {
                        canvas.StrokeColor = SelectionColor;
                        canvas.StrokeSize = 1.5f;
                        canvas.DrawRoundedRectangle(x, y, cellSize, cellSize, CornerRadius);
                    }

                    _hitCells.Add((rect, date, value, tip));
                }
            }
        }
    }
}
