using System;
using System.Globalization;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Interactive month and year calendar grid supporting single-date and date-range selection with optional min/max bounds.
/// Low-level control backing <see cref="Inputs.WkDateField"/> and <see cref="Inputs.WkDateRangeField"/>; embed directly only when an inline calendar is needed.
/// </summary>
public sealed partial class WkCalendarView : ContentView
{
    private const int ColumnsCount = 7;
    private const int DayRowsCount = 6;
    private const int DayCellsCount = ColumnsCount * DayRowsCount;
    private const int YearColumnsCount = 3;
    private const int YearRowsCount = 4;
    private const int YearsPerPage = YearColumnsCount * YearRowsCount;
    private const double DayCellHeight = 38.0;
    private const double DayCircleSize = 34.0;
    private const double YearCellHeight = 44.0;
    private const double HeaderToggleHeight = 36.0;
    private const int MinYear = 1;
    private const int MaxYear = 9999;

    private readonly WkIconButton _prevButton;
    private readonly WkIconButton _nextButton;
    private readonly SfEffectsView _headerEffects;
    private readonly WkLabel _headerTitleLabel;
    private readonly WkIcon _headerChevron;
    private readonly VerticalStackLayout _dayViewContainer;
    private readonly Grid _yearViewGrid;
    private readonly WkLabel[] _weekdayLabels = new WkLabel[ColumnsCount];
    private readonly BoxView[] _rangeLeftHalves = new BoxView[DayCellsCount];
    private readonly BoxView[] _rangeRightHalves = new BoxView[DayCellsCount];
    private readonly Border[] _dayFills = new Border[DayCellsCount];
    private readonly Border[] _dayStrokes = new Border[DayCellsCount];
    private readonly SfEffectsView[] _dayEffects = new SfEffectsView[DayCellsCount];
    private readonly Label[] _dayLabels = new Label[DayCellsCount];
    private readonly DateOnly[] _cellDates = new DateOnly[DayCellsCount];
    private readonly bool[] _cellEnabled = new bool[DayCellsCount];
    private readonly Border[] _yearFills = new Border[YearsPerPage];
    private readonly Border[] _yearStrokes = new Border[YearsPerPage];
    private readonly SfEffectsView[] _yearEffects = new SfEffectsView[YearsPerPage];
    private readonly Label[] _yearLabels = new Label[YearsPerPage];
    private readonly int[] _cellYears = new int[YearsPerPage];
    private readonly bool[] _yearEnabled = new bool[YearsPerPage];

    private int _displayYear;
    private int _displayMonth;
    private int _yearPageStart;
    private bool _showingYears;
    private bool _suppressPropertySync;
    private CultureInfo? _renderedCulture;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCalendarView"/> class displaying the current local month.
    /// </summary>
    public WkCalendarView()
    {
        DateOnly initial = GetToday();
        _displayYear = initial.Year;
        _displayMonth = initial.Month;
        _yearPageStart = ComputeYearPageStart(_displayYear);

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space100,
            Children =
            {
                new Grid
                {
                    ColumnSpacing = Spacings.Space50,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Auto,
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new WkIconButton
                        {
                            Glyph = MaterialGlyphs.ChevronLeft,
                            Size = WkSize.Small,
                            Variant = WkIconButtonVariant.Standard,
                            Tone = WkTone.Muted,
                        }
                            .CenterVertical()
                            .Assign(out _prevButton)
                            .Column(0),
                        new Border
                        {
                            StrokeThickness = ControlSizes.StrokeNone,
                            Stroke = Brush.Transparent,
                            StrokeShape = new RoundRectangle
                            {
                                CornerRadius = new CornerRadius(CornerRadii.Small),
                            },
                            Content = WkToneResources
                                .CreateEffectsView(
                                    new HorizontalStackLayout
                                    {
                                        Spacing = Spacings.Space50,
                                        HorizontalOptions = LayoutOptions.Center,
                                        VerticalOptions = LayoutOptions.Center,
                                        Children =
                                        {
                                            new WkLabel { Variant = WkLabelVariant.TitleSmall }
                                                .CenterVertical()
                                                .Assign(out _headerTitleLabel),
                                            new WkIcon
                                            {
                                                Glyph = MaterialGlyphs.KeyboardArrowDown,
                                                Size = WkSize.Small,
                                                Tone = WkTone.Muted,
                                            }
                                                .CenterVertical()
                                                .Assign(out _headerChevron),
                                        },
                                    }.Padding(Spacings.Space150, 0.0)
                                )
                                .Assign(out _headerEffects),
                        }
                            .MinHeight(HeaderToggleHeight)
                            .Padding(0)
                            .CenterHorizontal()
                            .CenterVertical()
                            .Column(1),
                        new WkIconButton
                        {
                            Glyph = MaterialGlyphs.ChevronRight,
                            Size = WkSize.Small,
                            Variant = WkIconButtonVariant.Standard,
                            Tone = WkTone.Muted,
                        }
                            .CenterVertical()
                            .Assign(out _nextButton)
                            .Column(2),
                    },
                },
                BuildDayViewContainer().Assign(out _dayViewContainer),
                BuildYearViewGrid().Assign(out _yearViewGrid),
            },
        };

        _headerEffects.TouchUp += OnHeaderToggleTouchUp;
        _prevButton.Clicked += OnPrevClicked;
        _nextButton.Clicked += OnNextClicked;
        WkAccessibility.SetDecorative(_headerTitleLabel);
        WkAccessibility.SetDecorative(_headerChevron);

        Render();
    }

    /// <summary>
    /// Occurs when the user selects a date while <see cref="IsRangeMode"/> is <see langword="false"/>.
    /// </summary>
    public event EventHandler<DateOnly>? DateSelected;

    /// <summary>
    /// Occurs when the user selects a start or end date while <see cref="IsRangeMode"/> is <see langword="true"/>.
    /// </summary>
    public event EventHandler<(DateOnly? Start, DateOnly? End)>? RangeSelected;

    /// <summary>
    /// Gets or sets a value indicating whether cell taps select a date range instead of a single date.
    /// </summary>
    public bool IsRangeMode
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            SyncDisplayMonthToSelection();
            Render();
        }
    }

    /// <summary>
    /// Gets or sets the selected date used in single-date selection mode.
    /// </summary>
    public DateOnly? SelectedDate
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            OnDatePropertyChanged(clampBounds: false);
        }
    }

    /// <summary>
    /// Gets or sets the start date of the selected range when <see cref="IsRangeMode"/> is <see langword="true"/>.
    /// </summary>
    public DateOnly? StartDate
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            OnDatePropertyChanged(clampBounds: false);
        }
    }

    /// <summary>
    /// Gets or sets the end date of the selected range when <see cref="IsRangeMode"/> is <see langword="true"/>.
    /// </summary>
    public DateOnly? EndDate
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            OnDatePropertyChanged(clampBounds: false);
        }
    }

    /// <summary>
    /// Gets or sets the earliest selectable date, or <see langword="null"/> for no lower bound.
    /// </summary>
    /// <remarks>If greater than <see cref="MaximumDate"/>, the effective bounds are swapped via <see cref="NormalizeBounds"/>.</remarks>
    public DateOnly? MinimumDate
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            OnDatePropertyChanged(clampBounds: true);
        }
    }

    /// <summary>
    /// Gets or sets the latest selectable date, or <see langword="null"/> for no upper bound.
    /// </summary>
    /// <remarks>If less than <see cref="MinimumDate"/>, the effective bounds are swapped via <see cref="NormalizeBounds"/>.</remarks>
    public DateOnly? MaximumDate
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            OnDatePropertyChanged(clampBounds: true);
        }
    }

    /// <summary>
    /// Returns <paramref name="minimum"/> and <paramref name="maximum"/> in ascending order, swapping them if both are set and inverted.
    /// </summary>
    /// <param name="minimum">The lower date bound, or <see langword="null"/>.</param>
    /// <param name="maximum">The upper date bound, or <see langword="null"/>.</param>
    /// <returns>A tuple containing the normalized minimum and maximum bounds.</returns>
    public static (DateOnly? Min, DateOnly? Max) NormalizeBounds(
        DateOnly? minimum,
        DateOnly? maximum
    )
    {
        return minimum is { } a && maximum is { } b && a > b ? (b, a) : (minimum, maximum);
    }

    /// <summary>
    /// Formats <paramref name="date"/> using <paramref name="format"/> and <see cref="CultureInfo.CurrentCulture"/>, falling back to <c>"d"</c> and then <see cref="CultureInfo.InvariantCulture"/> on failure.
    /// </summary>
    /// <param name="date">The date value to format.</param>
    /// <param name="format">A standard or custom date format string; defaults to <c>"d"</c> when <see langword="null"/> or whitespace.</param>
    /// <returns>The formatted date string.</returns>
    public static string FormatDateSafe(DateOnly date, string? format)
    {
        string effectiveFormat = string.IsNullOrWhiteSpace(format) ? "d" : format;
        try
        {
            return date.ToString(effectiveFormat, CultureInfo.CurrentCulture);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
        {
            try
            {
                return date.ToString("d", CultureInfo.CurrentCulture);
            }
            catch (ArgumentOutOfRangeException)
            {
                return date.ToString("d", CultureInfo.InvariantCulture);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsEnabled))
        {
            Render();
        }
    }

    private static DateOnly GetToday()
    {
        return DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
    }

    private static int ComputeYearPageStart(int year)
    {
        int clamped = Math.Clamp(year, MinYear, MaxYear);
        return ((clamped - 1) / YearsPerPage * YearsPerPage) + 1;
    }

    private static bool IsDateInBounds(DateOnly date, DateOnly? min, DateOnly? max)
    {
        return (min is null || date >= min.Value) && (max is null || date <= max.Value);
    }

    private (DateOnly? Min, DateOnly? Max) GetNormalizedBounds()
    {
        return NormalizeBounds(MinimumDate, MaximumDate);
    }

    private void OnDatePropertyChanged(bool clampBounds)
    {
        if (_suppressPropertySync)
        {
            return;
        }

        if (clampBounds)
        {
            ClampDisplayMonthToBounds();
        }
        else
        {
            SyncDisplayMonthToSelection();
        }

        Render();
    }

    private static Grid CreateCellChrome(
        Action onTapped,
        out Border fillBorder,
        out Border strokeOverlay,
        out SfEffectsView effects,
        out Label label
    )
    {
        label = new Label
        {
            FontAutoScalingEnabled = true,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
        }.Center();
        Theme.Typography.BodyMedium.ApplyTo(label);
        WkAccessibility.SetDecorative(label);

        effects = WkToneResources.CreateEffectsView(label);
        effects.TouchUp += (_, _) => onTapped();

        fillBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            Content = effects,
        }.Padding(0);

        strokeOverlay = new Border
        {
            InputTransparent = true,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            StrokeThickness = ControlSizes.StrokeThin,
            Stroke = Brush.Transparent,
        }.Padding(0);

        return new Grid { Children = { fillBorder, strokeOverlay } };
    }

    private static void StyleCalendarCell(
        Border fillBorder,
        Border strokeOverlay,
        SfEffectsView effects,
        Label label,
        bool inBounds,
        bool isSelected,
        bool isToday,
        bool isInRange,
        bool isCurrentMonth
    )
    {
        WkToneResources.SetInteractive(effects, inBounds);

        string? bgKey = null;
        string? strokeKey = null;
        string textKey;
        if (!inBounds)
        {
            if (isSelected)
            {
                bgKey = ColorKeys.OnSurfaceDisabledContainer;
                strokeKey = ColorKeys.OnSurfaceDisabledContainer;
            }
            else if (isToday)
            {
                strokeKey = ColorKeys.OutlineDisabled;
            }

            textKey = ColorKeys.OnSurfaceDisabled;
        }
        else if (isSelected)
        {
            bgKey = ColorKeys.Primary;
            strokeKey = ColorKeys.Primary;
            textKey = ColorKeys.OnPrimary;
        }
        else if (isInRange)
        {
            textKey = ColorKeys.OnPrimaryContainer;
        }
        else if (isToday)
        {
            strokeKey = ColorKeys.Primary;
            textKey = ColorKeys.Primary;
        }
        else
        {
            textKey = isCurrentMonth ? ColorKeys.OnSurface : ColorKeys.OnSurfaceVariant;
        }

        WkToneResources.SetDynamicBackground(fillBorder, bgKey);
        if (strokeKey is not null)
        {
            strokeOverlay.ClearValue(Border.StrokeProperty);
            strokeOverlay.SetDynamicResource(Border.StrokeProperty, strokeKey);
        }
        else
        {
            strokeOverlay.RemoveDynamicResource(Border.StrokeProperty);
            strokeOverlay.Stroke = Brush.Transparent;
        }

        label.SetDynamicResource(Label.TextColorProperty, textKey);
        label.FontFamily =
            isSelected || isToday ? FontNames.GoogleSansMedium : FontNames.GoogleSans;
        _ = WkToneResources.ApplyEffectsBrushes(
            effects,
            isSelected && inBounds ? ColorKeys.OnPrimary : ColorKeys.OnSurface
        );
    }

    private VerticalStackLayout BuildDayViewContainer()
    {
        Grid weekdayHeader = new()
        {
            ColumnSpacing = 0.0,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
        };

        for (int col = 0; col < ColumnsCount; col++)
        {
            WkLabel weekdayLabel = new WkLabel
            {
                Variant = WkLabelVariant.LabelMedium,
                Tone = WkTone.Muted,
                HorizontalTextAlignment = TextAlignment.Center,
            }
                .Center()
                .Column(col);
            _weekdayLabels[col] = weekdayLabel;
            weekdayHeader.Children.Add(weekdayLabel);
        }

        Grid dayGrid = new()
        {
            ColumnSpacing = 0.0,
            RowSpacing = Spacings.Space25,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
        };
        for (int row = 0; row < DayRowsCount; row++)
        {
            dayGrid.RowDefinitions.Add(new RowDefinition { Height = DayCellHeight });
        }

        for (int index = 0; index < DayCellsCount; index++)
        {
            int capturedIndex = index;

            BoxView leftHalf = new BoxView { IsVisible = false }.DynamicResource(
                BoxView.ColorProperty,
                ColorKeys.PrimaryContainer
            );
            BoxView rightHalf = new BoxView { IsVisible = false }.DynamicResource(
                BoxView.ColorProperty,
                ColorKeys.PrimaryContainer
            );
            WkAccessibility.SetDecorative(leftHalf);
            WkAccessibility.SetDecorative(rightHalf);

            Grid circle = CreateCellChrome(
                    () => OnDayCellTapped(capturedIndex),
                    out Border fillBorder,
                    out Border strokeOverlay,
                    out SfEffectsView effects,
                    out Label dayLabel
                )
                .Size(DayCircleSize)
                .Center();

            Grid rangeStrip = new()
            {
                ColumnSpacing = 0.0,
                HeightRequest = DayCircleSize,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Star
                ),
                Children = { leftHalf.Column(0), rightHalf.Column(1) },
            };

            Grid cell = new() { Children = { rangeStrip, circle } };

            _rangeLeftHalves[index] = leftHalf;
            _rangeRightHalves[index] = rightHalf;
            _dayFills[index] = fillBorder;
            _dayStrokes[index] = strokeOverlay;
            _dayEffects[index] = effects;
            _dayLabels[index] = dayLabel;

            dayGrid.Children.Add(cell.Row(index / ColumnsCount).Column(index % ColumnsCount));
        }

        return new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children = { weekdayHeader, dayGrid },
        };
    }

    private Grid BuildYearViewGrid()
    {
        Grid grid = new()
        {
            ColumnSpacing = Spacings.Space100,
            RowSpacing = Spacings.Space100,
            IsVisible = false,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
        };
        for (int row = 0; row < YearRowsCount; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = YearCellHeight });
        }

        for (int index = 0; index < YearsPerPage; index++)
        {
            int capturedIndex = index;

            Grid border = CreateCellChrome(
                    () => OnYearCellTapped(capturedIndex),
                    out Border fillBorder,
                    out Border strokeOverlay,
                    out SfEffectsView effects,
                    out Label yearLabel
                )
                .FillHorizontal()
                .CenterVertical()
                .Height(DayCircleSize);

            _yearFills[index] = fillBorder;
            _yearStrokes[index] = strokeOverlay;
            _yearEffects[index] = effects;
            _yearLabels[index] = yearLabel;

            grid.Children.Add(
                border.Row(index / YearColumnsCount).Column(index % YearColumnsCount)
            );
        }

        return grid;
    }

    private void SyncDisplayMonthToSelection()
    {
        DateOnly target = IsRangeMode
            ? (StartDate ?? EndDate ?? GetToday())
            : (SelectedDate ?? GetToday());
        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        if (min is { } minDate && target < minDate)
        {
            target = minDate;
        }

        if (max is { } maxDate && target > maxDate)
        {
            target = maxDate;
        }

        _displayYear = target.Year;
        _displayMonth = target.Month;
        _yearPageStart = ComputeYearPageStart(_displayYear);
    }

    private void OnHeaderToggleTouchUp(object? sender, EventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _showingYears = !_showingYears;
        if (_showingYears)
        {
            _yearPageStart = ComputeYearPageStart(_displayYear);
        }

        Render();
    }

    private static int MonthKey(int year, int month)
    {
        return (year * 12) + month;
    }

    private void OnPrevClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        (DateOnly? min, _) = GetNormalizedBounds();
        if (_showingYears)
        {
            int minPageStart = min is { } minDate ? ComputeYearPageStart(minDate.Year) : MinYear;
            _yearPageStart = Math.Max(minPageStart, _yearPageStart - YearsPerPage);
        }
        else if (
            min is null
            || MonthKey(_displayYear, _displayMonth) > MonthKey(min.Value.Year, min.Value.Month)
        )
        {
            if (_displayMonth > 1)
            {
                _displayMonth--;
            }
            else if (_displayYear > MinYear)
            {
                _displayYear--;
                _displayMonth = 12;
            }
        }

        Render();
    }

    private void OnNextClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        (_, DateOnly? max) = GetNormalizedBounds();
        if (_showingYears)
        {
            int maxPageStart = max is { } maxDate
                ? ComputeYearPageStart(maxDate.Year)
                : ComputeYearPageStart(MaxYear);
            _yearPageStart = Math.Min(maxPageStart, _yearPageStart + YearsPerPage);
        }
        else if (
            max is null
            || MonthKey(_displayYear, _displayMonth) < MonthKey(max.Value.Year, max.Value.Month)
        )
        {
            if (_displayMonth < 12)
            {
                _displayMonth++;
            }
            else if (_displayYear < MaxYear)
            {
                _displayYear++;
                _displayMonth = 1;
            }
        }

        Render();
    }

    private void OnDayCellTapped(int index)
    {
        if (!IsEnabled || !_cellEnabled[index])
        {
            return;
        }

        DateOnly day = _cellDates[index];
        if (day.Year != _displayYear || day.Month != _displayMonth)
        {
            _displayYear = day.Year;
            _displayMonth = day.Month;
        }

        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        if (IsRangeMode)
        {
            using (new WkSyncScope(ref _suppressPropertySync))
            {
                if (
                    StartDate is not { } existingStart
                    || EndDate is not null
                    || !IsDateInBounds(existingStart, min, max)
                )
                {
                    StartDate = day;
                    EndDate = null;
                }
                else
                {
                    (DateOnly nextStart, DateOnly nextEnd) =
                        day < existingStart ? (day, existingStart) : (existingStart, day);
                    StartDate = nextStart;
                    EndDate = nextEnd;
                }
            }

            Render();
            RangeSelected?.Invoke(this, (StartDate, EndDate));
        }
        else
        {
            using (new WkSyncScope(ref _suppressPropertySync))
            {
                SelectedDate = day;
            }

            Render();
            DateSelected?.Invoke(this, day);
        }
    }

    private void OnYearCellTapped(int index)
    {
        if (!IsEnabled || !_yearEnabled[index])
        {
            return;
        }

        _displayYear = _cellYears[index];
        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        if (min is { } minDate && _displayYear == minDate.Year && _displayMonth < minDate.Month)
        {
            _displayMonth = minDate.Month;
        }

        if (max is { } maxDate && _displayYear == maxDate.Year && _displayMonth > maxDate.Month)
        {
            _displayMonth = maxDate.Month;
        }

        _showingYears = false;
        Render();
    }

    private void RefreshWeekdayHeaders(CultureInfo culture)
    {
        if (Equals(_renderedCulture, culture))
        {
            return;
        }

        _renderedCulture = culture;
        DateTimeFormatInfo formatInfo = culture.DateTimeFormat;
        int firstDay = (int)formatInfo.FirstDayOfWeek;
        for (int col = 0; col < ColumnsCount; col++)
        {
            _weekdayLabels[col].Text = formatInfo.AbbreviatedDayNames[
                (firstDay + col) % ColumnsCount
            ];
        }
    }

    private void Render()
    {
        _dayViewContainer.IsVisible = !_showingYears;
        _yearViewGrid.IsVisible = _showingYears;
        _headerChevron.Glyph = _showingYears
            ? MaterialGlyphs.KeyboardArrowUp
            : MaterialGlyphs.KeyboardArrowDown;
        WkToneResources.SetInteractive(_headerEffects, IsEnabled);

        if (_showingYears)
        {
            RenderYearView();
        }
        else
        {
            RenderDayView();
        }
    }

    private void RenderDayView()
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        RefreshWeekdayHeaders(culture);

        DateOnly firstOfMonth = new(_displayYear, _displayMonth, 1);
        string headerTitle = firstOfMonth.ToString("Y", culture);
        _headerTitleLabel.Text = headerTitle;
        WkUIStrings strings = WkUIStrings.Current;
        WkAccessibility.SetSemantics(
            _headerEffects,
            WkUIStrings.Format(strings.SwitchToYearViewFormat, headerTitle)
        );
        WkAccessibility.SetSemantics(_prevButton, strings.PreviousMonth);
        WkAccessibility.SetSemantics(_nextButton, strings.NextMonth);

        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        int currentMonthKey = MonthKey(_displayYear, _displayMonth);
        bool canGoPrev = min is null
            ? currentMonthKey > MonthKey(MinYear, 1)
            : currentMonthKey > MonthKey(min.Value.Year, min.Value.Month);
        bool canGoNext = max is null
            ? currentMonthKey < MonthKey(MaxYear, 12)
            : currentMonthKey < MonthKey(max.Value.Year, max.Value.Month);

        _prevButton.IsEnabled = IsEnabled && canGoPrev;
        _nextButton.IsEnabled = IsEnabled && canGoNext;
        _headerTitleLabel.IsEnabled = IsEnabled;
        _headerChevron.IsEnabled = IsEnabled;

        DateTimeFormatInfo formatInfo = culture.DateTimeFormat;
        int leadingDays = ((int)firstOfMonth.DayOfWeek - (int)formatInfo.FirstDayOfWeek + 7) % 7;
        DateOnly today = GetToday();

        DateOnly? rangeStart = StartDate;
        DateOnly? rangeEnd = EndDate;
        if (rangeStart is { } rs && rangeEnd is { } re && rs > re)
        {
            (rangeStart, rangeEnd) = (re, rs);
        }

        bool hasCompleteRange =
            IsRangeMode && rangeStart is not null && rangeEnd is not null && rangeStart != rangeEnd;

        for (int index = 0; index < DayCellsCount; index++)
        {
            int offset = index - leadingDays;
            int dayNumber = firstOfMonth.DayNumber + offset;
            if (dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber)
            {
                _cellEnabled[index] = false;
                _dayFills[index].IsVisible = false;
                _dayStrokes[index].IsVisible = false;
                _rangeLeftHalves[index].IsVisible = false;
                _rangeRightHalves[index].IsVisible = false;
                continue;
            }

            DateOnly date = DateOnly.FromDayNumber(dayNumber);
            _cellDates[index] = date;

            bool inBounds = IsEnabled && IsDateInBounds(date, min, max);
            _cellEnabled[index] = inBounds;

            bool isCurrentMonth = date.Year == _displayYear && date.Month == _displayMonth;
            bool isToday = date == today;

            bool isEndpoint = IsRangeMode
                ? (rangeStart == date || rangeEnd == date)
                : SelectedDate == date;
            bool isInRange = hasCompleteRange && date > rangeStart && date < rangeEnd;
            bool showLeft = hasCompleteRange && date > rangeStart && date <= rangeEnd;
            bool showRight = hasCompleteRange && date >= rangeStart && date < rangeEnd;

            string rangeBandKey = inBounds
                ? ColorKeys.PrimaryContainer
                : ColorKeys.OnSurfaceDisabledContainer;
            _rangeLeftHalves[index].IsVisible = showLeft;
            _rangeRightHalves[index].IsVisible = showRight;
            _rangeLeftHalves[index].SetDynamicResource(BoxView.ColorProperty, rangeBandKey);
            _rangeRightHalves[index].SetDynamicResource(BoxView.ColorProperty, rangeBandKey);

            Border fillBorder = _dayFills[index];
            Border strokeOverlay = _dayStrokes[index];
            SfEffectsView effects = _dayEffects[index];
            Label label = _dayLabels[index];

            fillBorder.IsVisible = true;
            strokeOverlay.IsVisible = true;
            label.Text = FormatSafe(date, "%d", culture);
            StyleCalendarCell(
                fillBorder,
                strokeOverlay,
                effects,
                label,
                inBounds,
                isEndpoint,
                isToday,
                isInRange,
                isCurrentMonth
            );
            WkAccessibility.SetSemantics(effects, FormatSafe(date, "D", culture));
        }
    }

    private void RenderYearView()
    {
        int endYear = Math.Min(MaxYear, _yearPageStart + YearsPerPage - 1);
        string headerTitle = string.Create(
            CultureInfo.InvariantCulture,
            $"{_yearPageStart} – {endYear}"
        );
        _headerTitleLabel.Text = headerTitle;
        WkUIStrings strings = WkUIStrings.Current;
        WkAccessibility.SetSemantics(
            _headerEffects,
            WkUIStrings.Format(strings.SwitchToDayViewFormat, headerTitle)
        );
        WkAccessibility.SetSemantics(_prevButton, strings.PreviousYears);
        WkAccessibility.SetSemantics(_nextButton, strings.NextYears);

        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        int minYear = min?.Year ?? MinYear;
        int maxYear = max?.Year ?? MaxYear;

        _prevButton.IsEnabled = IsEnabled && _yearPageStart > minYear;
        _nextButton.IsEnabled = IsEnabled && endYear < maxYear;
        _headerTitleLabel.IsEnabled = IsEnabled;
        _headerChevron.IsEnabled = IsEnabled;

        int todayYear = GetToday().Year;

        for (int index = 0; index < YearsPerPage; index++)
        {
            int year = _yearPageStart + index;
            Border fillBorder = _yearFills[index];
            Border strokeOverlay = _yearStrokes[index];
            SfEffectsView effects = _yearEffects[index];
            Label label = _yearLabels[index];

            if (year > MaxYear)
            {
                _yearEnabled[index] = false;
                fillBorder.IsVisible = false;
                strokeOverlay.IsVisible = false;
                continue;
            }

            fillBorder.IsVisible = true;
            strokeOverlay.IsVisible = true;
            _cellYears[index] = year;

            bool inBounds = IsEnabled && year >= minYear && year <= maxYear;
            _yearEnabled[index] = inBounds;

            label.Text = year.ToString(CultureInfo.InvariantCulture);
            StyleCalendarCell(
                fillBorder,
                strokeOverlay,
                effects,
                label,
                inBounds,
                isSelected: year == _displayYear,
                isToday: year == todayYear,
                isInRange: false,
                isCurrentMonth: true
            );
            WkAccessibility.SetSemantics(effects, year.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static string FormatSafe(DateOnly date, string format, CultureInfo culture)
    {
        try
        {
            return date.ToString(format, culture);
        }
        catch (ArgumentOutOfRangeException)
        {
            return date.ToString(format, CultureInfo.InvariantCulture);
        }
    }

    private void ClampDisplayMonthToBounds()
    {
        (DateOnly? min, DateOnly? max) = GetNormalizedBounds();
        DateOnly current = new(_displayYear, _displayMonth, 1);
        if (min is { } minDate)
        {
            DateOnly minMonth = new(minDate.Year, minDate.Month, 1);
            if (current < minMonth)
            {
                current = minMonth;
            }
        }

        if (max is { } maxDate)
        {
            DateOnly maxMonth = new(maxDate.Year, maxDate.Month, 1);
            if (current > maxMonth)
            {
                current = maxMonth;
            }
        }

        _displayYear = current.Year;
        _displayMonth = current.Month;
        _yearPageStart = ComputeYearPageStart(_displayYear);
    }
}
