using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Day, work-week, or week time-grid schedule displaying positioned <see cref="WkScheduleEvent"/> blocks across configurable hourly rows with clickable empty slots and responsive <see cref="WkScheduleViewMode.Auto"/> switching.
/// Use <see cref="WkMonthCalendar"/> for monthly agenda overviews.
/// </summary>
public sealed partial class WkDayWeekSchedule : ContentView
{
    private const double GutterWidth = 52.0;

    private readonly WkLabel _rangeLabel;
    private readonly WkSegmentedControl _modeToggle;
    private readonly Grid _dayHeadersGrid = new() { ColumnSpacing = 0.0 };
    private readonly Grid _timeGrid = new() { ColumnSpacing = 0.0, RowSpacing = 0.0 };
    private readonly WkCollectionSubscription _eventsSubscription;
    private DateOnly _anchorDate;
    private bool _syncingToggle;
    private bool _lastCompact;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDayWeekSchedule"/> class.
    /// </summary>
    public WkDayWeekSchedule()
    {
        _anchorDate = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);

        WkIconButton prevButton = new()
        {
            Glyph = MaterialGlyphs.ChevronLeft,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
        };
        prevButton.Clicked += (_, _) => Navigate(-1);

        WkIconButton nextButton = new()
        {
            Glyph = MaterialGlyphs.ChevronRight,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
        };
        nextButton.Clicked += (_, _) => Navigate(1);

        WkButton todayButton = new()
        {
            Text = WkUIStrings.Current.Today,
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        todayButton.Clicked += (_, _) => JumpToToday();

        _rangeLabel = new WkLabel
        {
            Variant = WkLabelVariant.TitleMedium,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };

        _modeToggle = new WkSegmentedControl
        {
            Items = (WkSegmentItem[])
                [
                    new WkSegmentItem { Title = WkUIStrings.Current.Day },
                    new WkSegmentItem { Title = WkUIStrings.Current.WorkWeek },
                    new WkSegmentItem { Title = WkUIStrings.Current.Week },
                ],
            SelectedIndex = 1,
        };
        _modeToggle.SelectedIndexChanged += (_, idx) =>
        {
            if (!_syncingToggle)
            {
                ViewMode = idx switch
                {
                    0 => WkScheduleViewMode.Day,
                    2 => WkScheduleViewMode.Week,
                    _ => WkScheduleViewMode.WorkWeek,
                };
            }
        };

        Grid header = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children =
            {
                prevButton.CenterVertical().Column(0),
                _rangeLabel.CenterVertical().Column(1),
                todayButton.CenterVertical().Column(2),
                _modeToggle.CenterVertical().Column(3),
                nextButton.CenterVertical().Column(4),
            },
        };

        Border frame = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children =
                {
                    _dayHeadersGrid,
                    new WkDivider(),
                    new ScrollView { Content = _timeGrid, MaximumHeightRequest = 480.0 },
                },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children = { header, frame },
        };

        _eventsSubscription = new(this, Render);
        SizeChanged += (_, _) =>
        {
            bool compact = Width is > 0.0 and < WkBreakpoints.Medium;
            if (ViewMode == WkScheduleViewMode.Auto && compact != _lastCompact)
            {
                _lastCompact = compact;
                Render();
            }
        };

        Render();
    }

    /// <summary>
    /// Occurs when an enabled event block is tapped.
    /// </summary>
    public event EventHandler<WkScheduleEvent>? EventClicked;

    /// <summary>
    /// Occurs when an empty hourly time slot is tapped while the control is enabled, supplying the local start <see cref="DateTime"/> of the slot.
    /// </summary>
    public event EventHandler<DateTime>? SlotClicked;

    /// <summary>
    /// Gets or sets the collection of <see cref="WkScheduleEvent"/> entries rendered on the time grid.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. Each event is placed on the column matching <see cref="WkScheduleEvent.Start"/>'s calendar date.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkScheduleEvent>? Events { get; set; }

    /// <summary>
    /// Gets or sets the displayed schedule layout mode.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkScheduleViewMode.Auto"/>, which resolves to <see cref="WkScheduleViewMode.Day"/> below <see cref="WkBreakpoints.Medium"/> and <see cref="WkScheduleViewMode.WorkWeek"/> otherwise.
    /// </remarks>
    [BindableProperty]
    public partial WkScheduleViewMode ViewMode { get; set; } = WkScheduleViewMode.Auto;

    /// <summary>
    /// Gets or sets the first visible hour of the day in 24-hour format.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>8</c>. Clamped to the range <c>[0, 22]</c>.
    /// </remarks>
    [BindableProperty]
    public partial int StartHour { get; set; } = 8;

    /// <summary>
    /// Gets or sets the exclusive ending hour of the day in 24-hour format.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>18</c>. Clamped to the range <c>[StartHour + 1, 24]</c> using the clamped start hour.
    /// </remarks>
    [BindableProperty]
    public partial int EndHour { get; set; } = 18;

    /// <summary>
    /// Gets or sets the height, in device-independent units, of each hourly grid row.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>56</c>. Non-finite values or values below <c>32</c> fall back to <c>56</c>.
    /// </remarks>
    [BindableProperty]
    public partial double HourRowHeight { get; set; } = 56.0;

    /// <summary>
    /// Gets or sets a value indicating whether the day, work-week, and week mode toggle is visible in the header.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowModeToggle { get; set; } = true;

    /// <summary>
    /// Moves the schedule anchor date to today in local time and refreshes the grid.
    /// </summary>
    public void JumpToToday()
    {
        _anchorDate = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        Render();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Events):
                _eventsSubscription.Set(Events);
                Render();
                break;
            case nameof(ViewMode):
            case nameof(StartHour):
            case nameof(EndHour):
            case nameof(HourRowHeight):
            case nameof(ShowModeToggle):
                Render();
                break;
        }
    }

    private static DateOnly StartOfWeek(DateOnly date)
    {
        int offset = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-offset);
    }

    private void Navigate(int direction)
    {
        int stepDays = ResolveEffectiveMode() switch
        {
            WkScheduleViewMode.Day => 1,
            _ => 7,
        };
        _anchorDate = _anchorDate.AddDays(direction * stepDays);
        Render();
    }

    private WkScheduleViewMode ResolveEffectiveMode()
    {
        return ViewMode == WkScheduleViewMode.Auto
            ? Width is > 0.0 and < WkBreakpoints.Medium
                ? WkScheduleViewMode.Day
                : WkScheduleViewMode.WorkWeek
            : ViewMode;
    }

    private void Render()
    {
        WkScheduleViewMode effective = ResolveEffectiveMode();
        _modeToggle.IsVisible = ShowModeToggle;
        using (new WkSyncScope(ref _syncingToggle))
        {
            _modeToggle.SelectedIndex = effective switch
            {
                WkScheduleViewMode.Day => 0,
                WkScheduleViewMode.Week => 2,
                _ => 1,
            };
        }

        int dayCount = effective switch
        {
            WkScheduleViewMode.Day => 1,
            WkScheduleViewMode.Week => 7,
            _ => 5,
        };
        DateOnly firstDay =
            effective == WkScheduleViewMode.Day ? _anchorDate : StartOfWeek(_anchorDate);
        DateOnly lastDay = firstDay.AddDays(dayCount - 1);
        _rangeLabel.Text =
            dayCount == 1
                ? firstDay.ToString("D", CultureInfo.CurrentCulture)
                : $"{firstDay.ToString("MMM d", CultureInfo.CurrentCulture)} – {lastDay.ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}";

        int startHour = Math.Clamp(StartHour, 0, 22);
        int endHour = Math.Clamp(EndHour, startHour + 1, 24);
        int hourCount = endHour - startHour;
        double rowHeight =
            double.IsFinite(HourRowHeight) && HourRowHeight >= 32.0 ? HourRowHeight : 56.0;
        DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);

        _dayHeadersGrid.Children.Clear();
        _dayHeadersGrid.ColumnDefinitions.Clear();
        _dayHeadersGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(GutterWidth)));
        for (int d = 0; d < dayCount; d++)
        {
            _dayHeadersGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            DateOnly day = firstDay.AddDays(d);
            bool isToday = day == today;
            WkLabel headerLabel = new()
            {
                Text = day.ToString("ddd d", CultureInfo.CurrentCulture),
                Variant = WkLabelVariant.LabelMedium,
                Tone = isToday ? WkTone.Primary : WkTone.Muted,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(Spacings.Space50, Spacings.Space100),
            };
            Grid.SetColumn(headerLabel, d + 1);
            _dayHeadersGrid.Children.Add(headerLabel);
        }

        _timeGrid.Children.Clear();
        _timeGrid.ColumnDefinitions.Clear();
        _timeGrid.RowDefinitions.Clear();
        _timeGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(GutterWidth)));
        for (int d = 0; d < dayCount; d++)
        {
            _timeGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (int h = 0; h < hourCount; h++)
        {
            _timeGrid.RowDefinitions.Add(new RowDefinition(new GridLength(rowHeight)));
            int hour = startHour + h;
            WkLabel hourLabel = new()
            {
                Text = $"{hour.ToString("00", CultureInfo.InvariantCulture)}:00",
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
                HorizontalTextAlignment = TextAlignment.End,
                Margin = new Thickness(0.0, Spacings.Space50, Spacings.Space100, 0.0),
            };
            Grid.SetRow(hourLabel, h);
            Grid.SetColumn(hourLabel, 0);
            _timeGrid.Children.Add(hourLabel);

            WkDivider hLine = new() { VerticalOptions = LayoutOptions.Start };
            Grid.SetRow(hLine, h);
            Grid.SetColumn(hLine, 1);
            Grid.SetColumnSpan(hLine, dayCount);
            _timeGrid.Children.Add(hLine);

            for (int d = 0; d < dayCount; d++)
            {
                DateOnly day = firstDay.AddDays(d);
                DateTime slotStart = day.ToDateTime(new TimeOnly(hour, 0));
                BoxView slotHit = new() { Color = Colors.Transparent };
                TapGestureRecognizer tap = new();
                tap.Tapped += (_, _) =>
                {
                    if (IsEnabled)
                    {
                        SlotClicked?.Invoke(this, slotStart);
                    }
                };
                slotHit.GestureRecognizers.Add(tap);
                Grid.SetRow(slotHit, h);
                Grid.SetColumn(slotHit, d + 1);
                _timeGrid.Children.Add(slotHit);
            }
        }

        for (int d = 0; d < dayCount; d++)
        {
            WkDivider vLine = new()
            {
                Orientation = WkDividerOrientation.Vertical,
                HorizontalOptions = LayoutOptions.Start,
            };
            Grid.SetRow(vLine, 0);
            Grid.SetRowSpan(vLine, hourCount);
            Grid.SetColumn(vLine, d + 1);
            _timeGrid.Children.Add(vLine);
        }

        if (Events is not { Count: > 0 } events)
        {
            return;
        }

        double totalMinutes = hourCount * 60.0;
        for (int i = 0; i < events.Count; i++)
        {
            WkScheduleEvent ev = events[i];
            DateOnly evDay = DateOnly.FromDateTime(ev.Start);
            int colOffset = evDay.DayNumber - firstDay.DayNumber;
            if (colOffset < 0 || colOffset >= dayCount)
            {
                continue;
            }

            double startMins = (ev.Start.Hour - startHour) * 60.0 + ev.Start.Minute;
            double endMins = (ev.End.Hour - startHour) * 60.0 + ev.End.Minute;
            double clampedStart = Math.Clamp(startMins, 0.0, totalMinutes);
            double clampedEnd = Math.Clamp(
                Math.Max(endMins, clampedStart + 20.0),
                0.0,
                totalMinutes
            );
            if (clampedEnd <= clampedStart)
            {
                continue;
            }

            double topOffset = clampedStart / 60.0 * rowHeight;
            double cardHeight = Math.Max(
                26.0,
                (clampedEnd - clampedStart) / 60.0 * rowHeight - 2.0
            );
            (string fgKey, string containerKey, string onContainerKey) = WkToneResources.Resolve(
                ev.Tone
            );

            VerticalStackLayout cardBody = new()
            {
                Spacing = 0.0,
                Children =
                {
                    new WkLabel
                    {
                        Text = ev.Title,
                        Variant = WkLabelVariant.LabelMedium,
                        CustomColorKey = onContainerKey,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                    },
                },
            };
            if (!string.IsNullOrWhiteSpace(ev.Location) && cardHeight >= 40.0)
            {
                cardBody.Children.Add(
                    new WkLabel
                    {
                        Text = ev.Location,
                        Variant = WkLabelVariant.LabelSmall,
                        CustomColorKey = onContainerKey,
                        Opacity = 0.85,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                    }
                );
            }

            Border eventCard = new Border
            {
                HeightRequest = cardHeight,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(Spacings.Space50, topOffset, Spacings.Space50, 0.0),
                StrokeThickness = ControlSizes.StrokeNone,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                },
                Padding = Thickness.Zero,
                Content = new Grid
                {
                    ColumnDefinitions =
                    [
                        new ColumnDefinition(new GridLength(3.0)),
                        new ColumnDefinition(GridLength.Star),
                    ],
                    Children =
                    {
                        new BoxView().DynamicResource(BoxView.ColorProperty, fgKey).Column(0),
                        cardBody.Margins(Spacings.Space75, Spacings.Space50).Column(1),
                    },
                },
            }.DynamicResource(BackgroundColorProperty, containerKey);
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                if (IsEnabled)
                {
                    EventClicked?.Invoke(this, ev);
                }
            };
            eventCard.GestureRecognizers.Add(tap);

            Grid.SetRow(eventCard, 0);
            Grid.SetRowSpan(eventCard, hourCount);
            Grid.SetColumn(eventCard, colOffset + 1);
            _timeGrid.Children.Add(eventCard);
        }
    }
}
