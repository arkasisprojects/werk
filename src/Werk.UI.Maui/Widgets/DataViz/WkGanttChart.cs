using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// Horizontal project timeline (Gantt chart) displaying task bars with completion fill, milestones, auto-stepped date ticks, an optional today marker, and tap-to-inspect selection.
/// Use <see cref="Layout.WkDayWeekSchedule"/> for hourly appointment grids and <see cref="Layout.WkMonthCalendar"/> for monthly agenda views.
/// </summary>
public sealed partial class WkGanttChart : ContentView
{
    private const double HeaderHeight = 28.0;
    private const double DefaultRowHeight = 36.0;
    private const double DefaultTaskColumnWidth = 156.0;

    private readonly GanttDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly WkLabel _emptyLabel;
    private readonly WkLabel _readoutLabel;
    private readonly WkCollectionSubscription _tasksSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkGanttChart"/> class.
    /// </summary>
    public WkGanttChart()
    {
        _canvas = new GraphicsView { Drawable = _drawable, HeightRequest = 140.0 };
        _canvas.StartInteraction += OnCanvasInteraction;

        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoTasks,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = Microsoft.Maui.TextAlignment.Center,
            VerticalTextAlignment = Microsoft.Maui.TextAlignment.Center,
            IsVisible = true,
        };
        _readoutLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelMedium,
            Tone = WkTone.Muted,
            IsVisible = false,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children =
            {
                _readoutLabel,
                new Grid { Children = { _canvas, _emptyLabel } },
            },
        };

        _tasksSubscription = new(this, SyncTasks);
        HandlerChanged += (_, _) =>
        {
            if (Handler is not null)
            {
                WkToneResources.TrackThemeChanged(this, static el =>
                    ((WkGanttChart)el).UpdateColors()
                );
                UpdateColors();
            }
        };
        Unloaded += (_, _) => WkToneResources.UntrackThemeChanged(this);
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                WkToneResources.UntrackThemeChanged(this);
            }
        };

        SyncTasks();
        UpdateColors();
    }

    /// <summary>
    /// Occurs when a task row or milestone is tapped on the timeline.
    /// </summary>
    public event EventHandler<WkGanttTask>? TaskClicked;

    /// <summary>
    /// Gets or sets the task bars and milestones rendered on the timeline.
    /// </summary>
    /// <remarks>
    /// The visible date range spans from one day before the earliest <see cref="WkGanttTask.Start"/> through one day after the latest end date, with a minimum width of three days.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkGanttTask>? Tasks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a vertical dashed marker is drawn at <see cref="TodayDate"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Drawn only when <see cref="TodayDate"/> falls within the rendered date range.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowTodayLine { get; set; } = true;

    /// <summary>
    /// Gets or sets the date highlighted by the today marker line.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, defaults to the current local date from <see cref="TimeProvider.System"/>.
    /// </remarks>
    [BindableProperty]
    public partial DateOnly? TodayDate { get; set; }

    /// <summary>
    /// Gets or sets the height of each task row in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>36</c>. Non-finite values or values less than <c>24</c> fall back to <c>36</c>.
    /// </remarks>
    [BindableProperty]
    public partial double RowHeight { get; set; } = DefaultRowHeight;

    /// <summary>
    /// Gets or sets the width of the leading task title column in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>156</c>. Non-finite values or values less than <c>80</c> fall back to <c>156</c>.
    /// </remarks>
    [BindableProperty]
    public partial double TaskColumnWidth { get; set; } = DefaultTaskColumnWidth;

    /// <summary>
    /// Gets or sets the identifier of the highlighted task, matched using <see cref="StringComparison.Ordinal"/>, or <see langword="null"/> when nothing is selected.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? SelectedTaskId { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Tasks):
                _tasksSubscription.Set(Tasks);
                SyncTasks();
                break;
            case nameof(ShowTodayLine):
            case nameof(TodayDate):
            case nameof(RowHeight):
            case nameof(TaskColumnWidth):
                SyncTasks();
                break;
            case nameof(SelectedTaskId):
                _drawable.SelectedTaskId = SelectedTaskId;
                UpdateReadout();
                _canvas.Invalidate();
                break;
            case nameof(IsEnabled):
                UpdateColors();
                break;
        }
    }

    private void OnCanvasInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || e.Touches.Length == 0)
        {
            return;
        }

        if (_drawable.TryHitTest(e.Touches[0], out WkGanttTask? task) && task is not null)
        {
            SelectedTaskId = task.Id;
            TaskClicked?.Invoke(this, task);
        }
    }

    private void SyncTasks()
    {
        IReadOnlyList<WkGanttTask> tasks = Tasks ?? [];
        _drawable.Tasks = tasks;
        _drawable.ShowTodayLine = ShowTodayLine;
        _drawable.TodayDate = TodayDate
            ?? DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);

        double rowHeight =
            double.IsFinite(RowHeight) && RowHeight >= 24.0 ? RowHeight : DefaultRowHeight;
        double colWidth =
            double.IsFinite(TaskColumnWidth) && TaskColumnWidth >= 80.0
                ? TaskColumnWidth
                : DefaultTaskColumnWidth;
        _drawable.RowHeight = (float)rowHeight;
        _drawable.TaskColumnWidth = (float)colWidth;

        bool hasData = tasks.Count > 0;
        _canvas.IsVisible = hasData;
        _emptyLabel.IsVisible = !hasData;

        if (hasData)
        {
            DateOnly minDate = tasks[0].Start;
            DateOnly maxDate = tasks[0].End >= tasks[0].Start ? tasks[0].End : tasks[0].Start;
            for (int i = 1; i < tasks.Count; i++)
            {
                if (tasks[i].Start < minDate)
                {
                    minDate = tasks[i].Start;
                }

                DateOnly end = tasks[i].End >= tasks[i].Start ? tasks[i].End : tasks[i].Start;
                if (end > maxDate)
                {
                    maxDate = end;
                }
            }

            _drawable.RangeStart = minDate.AddDays(-1);
            DateOnly rangeEnd = maxDate.AddDays(1);
            _drawable.TotalDays = Math.Max(
                3,
                rangeEnd.DayNumber - _drawable.RangeStart.DayNumber + 1
            );
            _canvas.HeightRequest = Math.Max(
                140.0,
                HeaderHeight + (tasks.Count * rowHeight) + 12.0
            );
        }

        UpdateReadout();
        UpdateColors();
    }

    private void UpdateReadout()
    {
        if (string.IsNullOrEmpty(SelectedTaskId) || Tasks is not { Count: > 0 } tasks)
        {
            _readoutLabel.IsVisible = false;
            return;
        }

        for (int i = 0; i < tasks.Count; i++)
        {
            WkGanttTask task = tasks[i];
            if (!string.Equals(task.Id, SelectedTaskId, StringComparison.Ordinal))
            {
                continue;
            }

            string pct = $"{Math.Round(Math.Clamp(task.Progress, 0.0, 1.0) * 100.0)}%";
            _readoutLabel.Text = task.IsMilestone
                ? $"{task.Title} · {task.Start.ToString("d", CultureInfo.CurrentCulture)}"
                : $"{task.Title} · {task.Start.ToString("d", CultureInfo.CurrentCulture)} – {task.End.ToString("d", CultureInfo.CurrentCulture)} ({pct})";
            _readoutLabel.IsVisible = true;
            return;
        }

        _readoutLabel.IsVisible = false;
    }

    private void UpdateColors()
    {
        if (Handler is null)
        {
            return;
        }

        _drawable.TaskColors.Clear();
        IReadOnlyList<WkGanttTask> tasks = Tasks ?? [];
        Color disabledFg = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceDisabled,
            Colors.Transparent
        );
        Color disabledContainer = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceDisabledContainer,
            Colors.Transparent
        );

        for (int i = 0; i < tasks.Count; i++)
        {
            if (!IsEnabled)
            {
                _drawable.TaskColors.Add((disabledFg, disabledContainer));
                continue;
            }

            (string fgKey, string containerKey, _) = WkToneResources.Resolve(tasks[i].Tone);
            _drawable.TaskColors.Add(
                (
                    WkToneResources.ResolveColor(fgKey, Colors.Transparent),
                    WkToneResources.ResolveColor(containerKey, Colors.Transparent)
                )
            );
        }

        _drawable.LabelColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurface,
            Colors.Transparent
        );
        _drawable.MutedColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceVariant,
            Colors.Transparent
        );
        _drawable.GridColor = WkToneResources.ResolveColor(
            ColorKeys.OutlineVariant,
            Colors.Transparent
        );
        _drawable.TodayColor = WkToneResources.ResolveColor(ColorKeys.Error, Colors.Transparent);
        _drawable.SelectionColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurface,
            Colors.Transparent
        );
        _canvas.Invalidate();
    }
}
