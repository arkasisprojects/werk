namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Active display range mode for <see cref="WkDayWeekSchedule"/>.
/// </summary>
public enum WkScheduleViewMode
{
    /// <summary>Selects <see cref="Day"/> when narrower than <see cref="Theme.WkBreakpoints.Medium"/>, and <see cref="WorkWeek"/> otherwise.</summary>
    Auto = 0,

    /// <summary>Displays a single day.</summary>
    Day = 1,

    /// <summary>Displays the five-day work week starting on Monday.</summary>
    WorkWeek = 2,

    /// <summary>Displays the full seven-day week starting on Monday.</summary>
    Week = 3,
}
