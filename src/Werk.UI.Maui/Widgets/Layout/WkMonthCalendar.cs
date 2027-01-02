using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Full month agenda calendar displaying toned event badges per day cell, today navigation, and a clickable selected-day event list below.
/// Use <see cref="Inputs.WkDateField"/> for compact popup date picking.
/// </summary>
public sealed partial class WkMonthCalendar : ContentView
{
    private const int Columns = 7;
    private const int Rows = 6;
    private const double MinCellHeight = 72.0;

    private readonly WkLabel _monthLabel;
    private readonly Grid _weekdayRow = new() { ColumnSpacing = 0.0 };
    private readonly Grid _daysGrid = new() { ColumnSpacing = 0.0, RowSpacing = 0.0 };
    private readonly WkLabel _agendaTitleLabel;
    private readonly VerticalStackLayout _agendaStack = new() { Spacing = Spacings.Space75 };
    private readonly WkCollectionSubscription _eventsSubscription;
    private DateOnly _displayMonth;

    /// <summary>
    /// Initializes a new instance of <see cref="WkMonthCalendar"/> positioned on the current local month.
    /// </summary>
    public WkMonthCalendar()
    {
        DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        _displayMonth = new DateOnly(today.Year, today.Month, 1);

        WkIconButton prevButton = new()
        {
            Glyph = MaterialGlyphs.ChevronLeft,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
        };
        WkAccessibility.SetSemantics(prevButton, WkUIStrings.Current.PreviousMonth);
        prevButton.Clicked += (_, _) => NavigateMonth(-1);

        WkIconButton nextButton = new()
        {
            Glyph = MaterialGlyphs.ChevronRight,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
        };
        WkAccessibility.SetSemantics(nextButton, WkUIStrings.Current.NextMonth);
        nextButton.Clicked += (_, _) => NavigateMonth(1);

        WkButton todayButton = new()
        {
            Text = WkUIStrings.Current.Today,
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        todayButton.Clicked += (_, _) => JumpToToday();

        _monthLabel = new WkLabel { Variant = WkLabelVariant.TitleMedium };
        Grid header = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children =
            {
                prevButton.CenterVertical().Column(0),
                _monthLabel.CenterVertical().Column(1),
                todayButton.CenterVertical().Column(2),
                nextButton.CenterVertical().Column(3),
            },
        };

        for (int c = 0; c < Columns; c++)
        {
            _weekdayRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _daysGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (int r = 0; r < Rows; r++)
        {
            _daysGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        _agendaTitleLabel = new WkLabel { Variant = WkLabelVariant.TitleSmall };

        Border calendarBorder = new Border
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
                Children = { _weekdayRow, new WkDivider(), _daysGrid },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children = { header, calendarBorder, _agendaTitleLabel, _agendaStack },
        };

        _eventsSubscription = new(this, Render);
        Render();
    }

    /// <summary>
    /// Occurs when the user taps a day cell or calls <see cref="JumpToToday"/>.
    /// </summary>
    public event EventHandler<DateOnly>? DateSelected;

    /// <summary>
    /// Occurs when the user taps an event row in the selected-day agenda list.
    /// </summary>
    public event EventHandler<WkCalendarEvent>? EventClicked;

    /// <summary>
    /// Gets or sets the calendar events grouped by <see cref="WkCalendarEvent.Date"/> and displayed as day badges and agenda rows.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkCalendarEvent>? Events { get; set; }

    /// <summary>
    /// Gets or sets the currently selected calendar date.
    /// </summary>
    /// <remarks>Setting this property updates the displayed month to match the selected date. Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateOnly? SelectedDate { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of event badges shown inside each day cell before displaying an overflow count. Defaults to <c>2</c>.
    /// </summary>
    /// <remarks>Negative values are clamped to <c>0</c>.</remarks>
    [BindableProperty]
    public partial int MaxEventsPerCell { get; set; } = 2;

    /// <summary>
    /// Navigates to the current local month, sets <see cref="SelectedDate"/> to today, and raises <see cref="DateSelected"/>.
    /// </summary>
    public void JumpToToday()
    {
        DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        _displayMonth = new DateOnly(today.Year, today.Month, 1);
        SelectedDate = today;
        DateSelected?.Invoke(this, today);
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
            case nameof(SelectedDate):
                if (SelectedDate is { } selected)
                {
                    _displayMonth = new DateOnly(selected.Year, selected.Month, 1);
                }

                Render();
                break;
            case nameof(MaxEventsPerCell):
                Render();
                break;
        }
    }

    private void NavigateMonth(int offset)
    {
        _displayMonth = _displayMonth.AddMonths(offset);
        Render();
    }

    private Dictionary<DateOnly, List<WkCalendarEvent>> GroupEvents()
    {
        Dictionary<DateOnly, List<WkCalendarEvent>> map = [];
        if (Events is not { Count: > 0 } events)
        {
            return map;
        }

        for (int i = 0; i < events.Count; i++)
        {
            WkCalendarEvent ev = events[i];
            if (!map.TryGetValue(ev.Date, out List<WkCalendarEvent>? list))
            {
                list = [];
                map[ev.Date] = list;
            }

            list.Add(ev);
        }

        return map;
    }

    private void Render()
    {
        DateTimeFormatInfo formatInfo = CultureInfo.CurrentCulture.DateTimeFormat;
        _monthLabel.Text = _displayMonth.ToString("MMMM yyyy", CultureInfo.CurrentCulture);

        int firstDow = (int)formatInfo.FirstDayOfWeek;
        _weekdayRow.Children.Clear();
        for (int c = 0; c < Columns; c++)
        {
            int dow = (firstDow + c) % 7;
            WkLabel dayHeader = new()
            {
                Text = formatInfo.AbbreviatedDayNames[dow],
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0.0, Spacings.Space75),
            };
            Grid.SetColumn(dayHeader, c);
            _weekdayRow.Children.Add(dayHeader);
        }

        DateOnly today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        int leadingOffset = ((int)_displayMonth.DayOfWeek - firstDow + 7) % 7;
        DateOnly startDate = _displayMonth.AddDays(-leadingOffset);
        Dictionary<DateOnly, List<WkCalendarEvent>> eventsByDate = GroupEvents();
        int maxChips = Math.Max(0, MaxEventsPerCell);

        _daysGrid.Children.Clear();
        for (int cell = 0; cell < Columns * Rows; cell++)
        {
            int row = cell / Columns;
            int col = cell % Columns;
            DateOnly cellDate = startDate.AddDays(cell);
            bool inMonth = cellDate.Month == _displayMonth.Month;
            bool isToday = cellDate == today;
            bool isSelected = SelectedDate == cellDate;

            VerticalStackLayout cellStack = new()
            {
                Spacing = 2.0,
                Padding = new Thickness(Spacings.Space50),
            };

            Border numBadge = new()
            {
                WidthRequest = 24.0,
                HeightRequest = 24.0,
                StrokeThickness = isToday && !isSelected ? ControlSizes.StrokeThin : 0.0,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
                Padding = Thickness.Zero,
                HorizontalOptions = LayoutOptions.Start,
                Content = new WkLabel
                {
                    Text = cellDate.Day.ToString(CultureInfo.InvariantCulture),
                    Variant = WkLabelVariant.LabelSmall,
                    CustomColorKey =
                        isSelected ? ColorKeys.OnPrimary
                        : !inMonth ? ColorKeys.OnSurfaceDisabled
                        : ColorKeys.OnSurface,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                }.Center(),
            };
            WkToneResources.SetDynamicBackground(numBadge, isSelected ? ColorKeys.Primary : null);
            if (isToday && !isSelected)
            {
                WkToneResources.SetDynamicStroke(numBadge, ColorKeys.Primary);
            }

            cellStack.Children.Add(numBadge);

            if (eventsByDate.TryGetValue(cellDate, out List<WkCalendarEvent>? dayEvents))
            {
                int showCount = Math.Min(maxChips, dayEvents.Count);
                for (int e = 0; e < showCount; e++)
                {
                    WkCalendarEvent ev = dayEvents[e];
                    (_, string containerKey, string onContainerKey) = WkToneResources.Resolve(
                        ev.Tone
                    );
                    Border chip = new()
                    {
                        StrokeThickness = ControlSizes.StrokeNone,
                        StrokeShape = new RoundRectangle
                        {
                            CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                        },
                        Padding = new Thickness(Spacings.Space50, 1.0),
                        Content = new WkLabel
                        {
                            Text = ev.Title,
                            Variant = WkLabelVariant.LabelSmall,
                            CustomColorKey = onContainerKey,
                            MaxLines = 1,
                            LineBreakMode = LineBreakMode.TailTruncation,
                        },
                    };
                    WkToneResources.SetDynamicBackground(chip, containerKey);
                    cellStack.Children.Add(chip);
                }

                if (dayEvents.Count > showCount)
                {
                    cellStack.Children.Add(
                        new WkLabel
                        {
                            Text = WkUIStrings.Format(
                                WkUIStrings.Current.MoreAvatarsFormat,
                                dayEvents.Count - showCount
                            ),
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                        }
                    );
                }
            }

            Border cellBorder = new()
            {
                MinimumHeightRequest = MinCellHeight,
                StrokeThickness = 0.5,
                StrokeShape = new Rectangle(),
                Padding = Thickness.Zero,
                Content = cellStack,
            };
            cellBorder.SetDynamicResource(Border.StrokeProperty, ColorKeys.OutlineVariant);
            WkToneResources.SetDynamicBackground(
                cellBorder,
                isSelected ? ColorKeys.SecondaryContainer : null
            );

            DateOnly captured = cellDate;
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                SelectedDate = captured;
                DateSelected?.Invoke(this, captured);
            };
            cellBorder.GestureRecognizers.Add(tap);

            Grid.SetRow(cellBorder, row);
            Grid.SetColumn(cellBorder, col);
            _daysGrid.Children.Add(cellBorder);
        }

        RenderAgenda(SelectedDate ?? today, eventsByDate);
    }

    private void RenderAgenda(
        DateOnly date,
        Dictionary<DateOnly, List<WkCalendarEvent>> eventsByDate
    )
    {
        _agendaTitleLabel.Text = date.ToString("D", CultureInfo.CurrentCulture);
        _agendaStack.Children.Clear();

        if (
            !eventsByDate.TryGetValue(date, out List<WkCalendarEvent>? dayEvents)
            || dayEvents.Count == 0
        )
        {
            _agendaStack.Children.Add(
                new WkLabel
                {
                    Text = WkUIStrings.Current.NoEvents,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                }
            );
            return;
        }

        for (int i = 0; i < dayEvents.Count; i++)
        {
            WkCalendarEvent ev = dayEvents[i];
            (string fgKey, _, _) = WkToneResources.Resolve(ev.Tone);
            Border rowBorder = new Border
            {
                StrokeThickness = ControlSizes.StrokeThin,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Padding = new Thickness(Spacings.Space150, Spacings.Space100),
                Content = new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        new GridLength(4.0),
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new BoxView().DynamicResource(BoxView.ColorProperty, fgKey).Column(0),
                        new WkLabel
                        {
                            Text = ev.Title,
                            Variant = WkLabelVariant.BodyMedium,
                            MaxLines = 1,
                            LineBreakMode = LineBreakMode.TailTruncation,
                        }
                            .CenterVertical()
                            .Column(1),
                        new WkLabel
                        {
                            Text = ev.TimeLabel ?? string.Empty,
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                            IsVisible = !string.IsNullOrWhiteSpace(ev.TimeLabel),
                        }
                            .CenterVertical()
                            .Column(2),
                    },
                },
            }.DynamicResources(
                (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
                (Border.StrokeProperty, ColorKeys.OutlineVariant)
            );
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) => EventClicked?.Invoke(this, ev);
            rowBorder.GestureRecognizers.Add(tap);
            _agendaStack.Children.Add(rowBorder);
        }
    }
}
