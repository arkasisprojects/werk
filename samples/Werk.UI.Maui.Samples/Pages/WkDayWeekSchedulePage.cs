using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDayWeekSchedulePage : ISamplePage
{
    public string PageId => "layout/wkdayweekschedule";
    public string Category => "Layout";
    public string Title => "WkDayWeekSchedule";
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
        DateOnly monday = today.AddDays(-(((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));
        WkScheduleEvent[] events =
        [
            new WkScheduleEvent
            {
                Id = "1",
                Start = monday.ToDateTime(new TimeOnly(9, 0)),
                End = monday.ToDateTime(new TimeOnly(10, 30)),
                Title = "Site Inspection",
                Location = "Building A",
                Tone = WkTone.Primary,
            },
            new WkScheduleEvent
            {
                Id = "2",
                Start = monday.AddDays(1).ToDateTime(new TimeOnly(13, 0)),
                End = monday.AddDays(1).ToDateTime(new TimeOnly(15, 0)),
                Title = "Design Workshop",
                Location = "Room 302",
                Tone = WkTone.Success,
            },
            new WkScheduleEvent
            {
                Id = "3",
                Start = monday.AddDays(2).ToDateTime(new TimeOnly(10, 0)),
                End = monday.AddDays(2).ToDateTime(new TimeOnly(11, 30)),
                Title = "Safety Audit",
                Location = "Sector East",
                Tone = WkTone.Warning,
            },
            new WkScheduleEvent
            {
                Id = "4",
                Start = monday.AddDays(3).ToDateTime(new TimeOnly(14, 0)),
                End = monday.AddDays(3).ToDateTime(new TimeOnly(16, 0)),
                Title = "Release Prep",
                Location = "Online",
                Tone = WkTone.Info,
            },
        ];

        WkLabel status = new()
        {
            Text = "Tap an event or slot.",
            Variant = WkLabelVariant.BodySmall,
        };
        WkDayWeekSchedule schedule = new()
        {
            Events = events,
            ViewMode = WkScheduleViewMode.WorkWeek,
        };
        schedule.EventClicked += (_, ev) =>
        {
            Diagnostics["lastEvent"] = ev.Id;
            status.Text = $"Event: {ev.Title}";
        };
        schedule.SlotClicked += (_, dt) =>
        {
            Diagnostics["lastSlot"] = dt.ToString("O");
            status.Text = $"Slot: {dt:ddd HH:mm}";
        };
        Targets["schedule-main"] = schedule;

        SamplePageHelpers.AddSection(body, "Day / WorkWeek / Week Grid", status, schedule);
        return scroll;
    }
}
