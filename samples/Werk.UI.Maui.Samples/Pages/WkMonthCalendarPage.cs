using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMonthCalendarPage : ISamplePage
{
    public string PageId => "layout/wkmonthcalendar";
    public string Category => "Layout";
    public string Title => "WkMonthCalendar";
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
        WkCalendarEvent[] events =
        [
            new WkCalendarEvent
            {
                Id = "1",
                Date = today,
                Title = "Design Review",
                TimeLabel = "09:30",
                Tone = WkTone.Primary,
            },
            new WkCalendarEvent
            {
                Id = "2",
                Date = today,
                Title = "Release Sync",
                TimeLabel = "14:00",
                Tone = WkTone.Success,
            },
            new WkCalendarEvent
            {
                Id = "3",
                Date = today,
                Title = "Hotfix Triage",
                TimeLabel = "16:15",
                Tone = WkTone.Warning,
            },
            new WkCalendarEvent
            {
                Id = "4",
                Date = today.AddDays(2),
                Title = "Sprint Demo",
                TimeLabel = "11:00",
                Tone = WkTone.Info,
            },
        ];

        WkLabel status = new()
        {
            Text = $"Selected: {today:yyyy-MM-dd}",
            Variant = WkLabelVariant.BodySmall,
        };
        WkMonthCalendar calendar = new()
        {
            Events = events,
            SelectedDate = today,
            MaxEventsPerCell = 2,
        };
        calendar.DateSelected += (_, d) =>
        {
            Diagnostics["selectedDate"] = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            status.Text = $"Selected: {d:yyyy-MM-dd}";
        };
        calendar.EventClicked += (_, ev) =>
        {
            Diagnostics["lastEvent"] = ev.Id;
            status.Text = $"Event clicked: {ev.Title}";
        };
        Targets["month-calendar"] = calendar;

        SamplePageHelpers.AddSection(body, "Agenda Calendar", status, calendar);
        return scroll;
    }
}
