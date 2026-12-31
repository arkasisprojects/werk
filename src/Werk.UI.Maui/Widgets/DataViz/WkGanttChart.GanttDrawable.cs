using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.DataViz;

public sealed partial class WkGanttChart
{
    private sealed partial class GanttDrawable : IDrawable
    {
        private const float HeaderHeight = 28f;
        private const float BarVerticalInset = 7f;
        private const float BarRadius = 5f;
        private const float MinTickWidth = 56f;
        private const float LabelFontSize = 11f;
        private const float MilestoneHalfSize = 7f;

        private readonly List<(RectF Rect, WkGanttTask Task)> _hitRows = [];

        public IReadOnlyList<WkGanttTask> Tasks { get; set; } = [];
        public DateOnly RangeStart { get; set; }
        public int TotalDays { get; set; } = 1;
        public float RowHeight { get; set; } = 36f;
        public float TaskColumnWidth { get; set; } = 156f;
        public bool ShowTodayLine { get; set; } = true;
        public DateOnly TodayDate { get; set; }
        public string? SelectedTaskId { get; set; }
        public Color LabelColor { get; set; } = Colors.Transparent;
        public Color MutedColor { get; set; } = Colors.Transparent;
        public Color GridColor { get; set; } = Colors.Transparent;
        public Color TodayColor { get; set; } = Colors.Transparent;
        public Color SelectionColor { get; set; } = Colors.Transparent;
        public List<(Color Fill, Color Container)> TaskColors { get; } = [];

        public bool TryHitTest(PointF point, out WkGanttTask? task)
        {
            for (int i = 0; i < _hitRows.Count; i++)
            {
                if (_hitRows[i].Rect.Contains(point))
                {
                    task = _hitRows[i].Task;
                    return true;
                }
            }

            task = null;
            return false;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            _hitRows.Clear();
            if (Tasks.Count == 0 || TotalDays <= 0 || dirtyRect.Width <= TaskColumnWidth + 40f)
            {
                return;
            }

            float chartLeft = dirtyRect.Left + TaskColumnWidth;
            float chartWidth = dirtyRect.Width - TaskColumnWidth - 8f;
            float pixelsPerDay = chartWidth / TotalDays;
            float chartBottom = dirtyRect.Top + HeaderHeight + (Tasks.Count * RowHeight);

            canvas.Antialias = true;
            canvas.FontSize = LabelFontSize;

            int tickStep = Math.Max(
                1,
                (int)Math.Ceiling(MinTickWidth / Math.Max(1f, pixelsPerDay))
            );
            for (int day = 0; day <= TotalDays; day += tickStep)
            {
                float x = chartLeft + (day * pixelsPerDay);
                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 1f;
                canvas.DrawLine(x, dirtyRect.Top + HeaderHeight, x, chartBottom);

                DateOnly tickDate = RangeStart.AddDays(day);
                canvas.FontColor = MutedColor;
                canvas.DrawString(
                    tickDate.ToString("MMM d", CultureInfo.CurrentCulture),
                    x - 24f,
                    dirtyRect.Top,
                    56f,
                    HeaderHeight - 4f,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center
                );
            }

            canvas.StrokeColor = GridColor;
            canvas.StrokeSize = 1f;
            canvas.DrawLine(
                dirtyRect.Left,
                dirtyRect.Top + HeaderHeight,
                dirtyRect.Right,
                dirtyRect.Top + HeaderHeight
            );
            canvas.DrawLine(chartLeft, dirtyRect.Top, chartLeft, chartBottom);

            for (int i = 0; i < Tasks.Count; i++)
            {
                WkGanttTask task = Tasks[i];
                float rowTop = dirtyRect.Top + HeaderHeight + (i * RowHeight);
                float rowCenterY = rowTop + (RowHeight * 0.5f);

                canvas.StrokeColor = GridColor;
                canvas.StrokeSize = 0.75f;
                canvas.DrawLine(
                    dirtyRect.Left,
                    rowTop + RowHeight,
                    dirtyRect.Right,
                    rowTop + RowHeight
                );

                canvas.FontColor = LabelColor;
                canvas.DrawString(
                    task.Title,
                    dirtyRect.Left + 4f,
                    rowTop,
                    TaskColumnWidth - 12f,
                    RowHeight,
                    HorizontalAlignment.Left,
                    VerticalAlignment.Center
                );

                (Color fill, Color container) =
                    i < TaskColors.Count ? TaskColors[i] : (TodayColor, GridColor);
                float startDay = task.Start.DayNumber - RangeStart.DayNumber;
                float endDay =
                    Math.Max(task.End.DayNumber, task.Start.DayNumber) - RangeStart.DayNumber + 1f;
                bool isSelected = string.Equals(task.Id, SelectedTaskId, StringComparison.Ordinal);

                RectF rowHitRect = new(dirtyRect.Left, rowTop, dirtyRect.Width, RowHeight);
                _hitRows.Add((rowHitRect, task));

                if (task.IsMilestone)
                {
                    float cx = chartLeft + ((startDay + 0.5f) * pixelsPerDay);
                    PathF diamond = new();
                    diamond.MoveTo(cx, rowCenterY - MilestoneHalfSize);
                    diamond.LineTo(cx + MilestoneHalfSize, rowCenterY);
                    diamond.LineTo(cx, rowCenterY + MilestoneHalfSize);
                    diamond.LineTo(cx - MilestoneHalfSize, rowCenterY);
                    diamond.Close();
                    canvas.FillColor = fill;
                    canvas.FillPath(diamond);
                    if (isSelected)
                    {
                        canvas.StrokeColor = SelectionColor;
                        canvas.StrokeSize = 1.75f;
                        canvas.DrawPath(diamond);
                    }

                    continue;
                }

                float barX = chartLeft + (startDay * pixelsPerDay);
                float barW = Math.Max(8f, (endDay - startDay) * pixelsPerDay);
                float barY = rowTop + BarVerticalInset;
                float barH = Math.Max(12f, RowHeight - (BarVerticalInset * 2f));

                canvas.FillColor = container;
                canvas.FillRoundedRectangle(barX, barY, barW, barH, BarRadius);

                double progress = double.IsFinite(task.Progress)
                    ? Math.Clamp(task.Progress, 0.0, 1.0)
                    : 0.0;
                if (progress > 0.0)
                {
                    canvas.FillColor = fill;
                    canvas.FillRoundedRectangle(
                        barX,
                        barY,
                        barW * (float)progress,
                        barH,
                        BarRadius
                    );
                }

                if (isSelected)
                {
                    canvas.StrokeColor = SelectionColor;
                    canvas.StrokeSize = 1.75f;
                    canvas.DrawRoundedRectangle(barX, barY, barW, barH, BarRadius);
                }
            }

            if (ShowTodayLine)
            {
                int todayOffset = TodayDate.DayNumber - RangeStart.DayNumber;
                if (todayOffset >= 0 && todayOffset <= TotalDays)
                {
                    float tx = chartLeft + ((todayOffset + 0.5f) * pixelsPerDay);
                    canvas.StrokeColor = TodayColor;
                    canvas.StrokeSize = 1.5f;
                    canvas.StrokeDashPattern = [4f, 3f];
                    canvas.DrawLine(tx, dirtyRect.Top + HeaderHeight, tx, chartBottom);
                    canvas.StrokeDashPattern = null;
                }
            }
        }
    }
}
