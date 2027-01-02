using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.DataViz;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkGanttChartPage : ISamplePage
{
    public string PageId => "dataviz/wkganttchart";
    public string Category => "DataViz";
    public string Title => "WkGanttChart";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        WkGanttTask[] tasks =
        [
            new WkGanttTask
            {
                Id = "t1",
                Title = "Site Survey",
                Start = today.AddDays(-8),
                End = today.AddDays(-4),
                Progress = 1.0,
                Tone = WkTone.Success,
            },
            new WkGanttTask
            {
                Id = "t2",
                Title = "Electrical Design",
                Start = today.AddDays(-5),
                End = today.AddDays(1),
                Progress = 0.72,
                Tone = WkTone.Primary,
            },
            new WkGanttTask
            {
                Id = "t3",
                Title = "Safety Sign-off",
                Start = today.AddDays(2),
                End = today.AddDays(2),
                IsMilestone = true,
                Tone = WkTone.Warning,
            },
            new WkGanttTask
            {
                Id = "t4",
                Title = "Hardware Install",
                Start = today.AddDays(3),
                End = today.AddDays(9),
                Progress = 0.35,
                Tone = WkTone.Info,
            },
            new WkGanttTask
            {
                Id = "t5",
                Title = "QA & Commissioning",
                Start = today.AddDays(8),
                End = today.AddDays(12),
                Progress = 0.0,
                Tone = WkTone.Secondary,
            },
        ];

        WkLabel status = new()
        {
            Text = "Tap a task row to inspect.",
            Variant = WkLabelVariant.BodySmall,
        };
        WkGanttChart gantt = new()
        {
            Tasks = tasks,
            ShowTodayLine = true,
            TodayDate = today,
        };
        gantt.TaskClicked += (_, task) =>
        {
            Diagnostics["selectedTask"] = task.Id;
            status.Text = $"Selected: {task.Title}";
        };
        Targets["gantt-main"] = gantt;

        SamplePageHelpers.AddSection(
            body,
            "Project Timeline",
            status,
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space150),
                Content = gantt,
            }
        );
        return scroll;
    }
}
