using System;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Combined form date-and-time picker field opening a single popup containing a <see cref="WkCalendarView"/> above inline hour/minute steppers for a <see cref="DateTime"/> value.
/// Use <see cref="WkDateField"/> or <see cref="WkTimeField"/> when date and time are captured separately.
/// </summary>
public sealed partial class WkDateTimeField : ContentView
{
    private const double PopupWidth = 340.0;
    private const double TimeBoxWidth = 56.0;
    private const double TimeBoxHeight = 44.0;
    private const double MaxPopupBodyHeight = 520.0;
    private const int DefaultInitialHour = 9;
    private const int MaxTimeDigits = 2;

    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDateTimeField"/> class.
    /// </summary>
    public WkDateTimeField()
    {
        _shell = new(
            this,
            MaterialGlyphs.CalendarMonth,
            onTapped: () => IsPickerOpen = true,
            onClear: () => SelectedDateTime = null
        );
        _popupHost = WkPopupHost.CreatePicker(
            this,
            _shell,
            () => IsPickerOpen,
            value => IsPickerOpen = value,
            BuildPopupContent,
            preferredWidth: PopupWidth
        );

        Content = _shell;

        Loaded += (_, _) => _ = ClampSelectedIfOutOfBounds();
        UpdateDisplay();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs when <see cref="SelectedDateTime"/> changes.
    /// </summary>
    public event EventHandler<DateTime?>? DateTimeChanged;

    /// <summary>
    /// Gets or sets the field label displayed above the picker and used as the popup title when non-empty.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text associated with <see cref="Label"/>.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="SelectedDateTime"/> is <see langword="null"/>, and used as the popup title if <see cref="Label"/> is blank.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the selected date and time value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Clamped to the normalized range between <see cref="MinimumDateTime"/> and <see cref="MaximumDateTime"/> once loaded.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateTime? SelectedDateTime { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive minimum date and time bound.
    /// </summary>
    [BindableProperty]
    public partial DateTime? MinimumDateTime { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive maximum date and time bound.
    /// </summary>
    [BindableProperty]
    public partial DateTime? MaximumDateTime { get; set; }

    /// <summary>
    /// Gets or sets the format string used to display <see cref="SelectedDateTime"/> and infer 12-hour versus 24-hour clock mode. Defaults to <c>"g"</c>.
    /// </summary>
    /// <remarks>
    /// Invalid format strings fall back to <c>"g"</c>. Standard formats <c>"g"</c>, <c>"G"</c>, <c>"f"</c>, and <c>"F"</c> defer clock mode to the current culture's short time pattern.
    /// </remarks>
    [BindableProperty]
    public partial string Format { get; set; } = "g";

    /// <summary>
    /// Gets or sets the minute increment used by the minute stepper buttons. Defaults to <c>1</c>.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to <c>0</c> are treated as <c>1</c>; values are clamped to the range <c>1</c> through <c>59</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MinuteInterval { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether a clear button is displayed when a date and time value is selected.
    /// </summary>
    [BindableProperty]
    public partial bool IsClearable { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed beneath the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets validation error text displayed beneath the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays an error state.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the combined calendar and time popup is currently open.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Automatically closed when <see cref="VisualElement.IsEnabled"/> becomes <see langword="false"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsPickerOpen { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
            case nameof(IsRequired):
            case nameof(LabelTooltip):
                _shell.SetLabel(Label, IsRequired, LabelTooltip);
                break;
            case nameof(Placeholder):
            case nameof(Format):
            case nameof(IsClearable):
                UpdateDisplay();
                break;
            case nameof(SelectedDateTime):
                if (ClampSelectedIfOutOfBounds())
                {
                    break;
                }

                UpdateDisplay();
                _popupHost.Refresh();
                DateTimeChanged?.Invoke(this, SelectedDateTime);
                break;
            case nameof(MinimumDateTime):
            case nameof(MaximumDateTime):
                _ = ClampSelectedIfOutOfBounds();
                _popupHost.Refresh();
                break;
            case nameof(MinuteInterval):
                _popupHost.Refresh();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                _shell.SetSupportingText(HasError, ErrorText, HelperText);
                break;
            case nameof(HasError):
                UpdateBorderState();
                _shell.SetSupportingText(HasError, ErrorText, HelperText);
                break;
            case nameof(IsPickerOpen):
                _popupHost.HandleOpenChanged(IsPickerOpen);
                break;
            case nameof(IsEnabled):
                UpdateBorderState();
                if (!IsEnabled && IsPickerOpen)
                {
                    _popupHost.Close();
                }

                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    _shell.RefreshSemantics();
                }

                break;
        }
    }

    private static (DateTime? Min, DateTime? Max) NormalizeBounds(DateTime? min, DateTime? max)
    {
        return min is { } lo && max is { } hi && lo > hi ? (hi, lo) : (min, max);
    }

    private static DateTime Clamp(DateTime value, DateTime? min, DateTime? max)
    {
        return min is { } lo && value < lo ? lo
            : max is { } hi && value > hi ? hi
            : value;
    }

    private static (int Hour12, bool IsPm) To12Hour(int hour24)
    {
        bool isPm = hour24 >= 12;
        int hour12 = hour24 % 12;
        return (hour12 == 0 ? 12 : hour12, isPm);
    }

    private static int To24Hour(int hour12, bool isPm)
    {
        int normalized = hour12 % 12;
        return isPm ? normalized + 12 : normalized;
    }

    private static bool ResolveUse24Hour(string? format, DateTimeFormatInfo formatInfo)
    {
        if (!string.IsNullOrWhiteSpace(format) && format is not ("g" or "G" or "f" or "F"))
        {
            if (format.Contains('H', StringComparison.Ordinal))
            {
                return true;
            }

            if (format.Contains('h', StringComparison.Ordinal))
            {
                return false;
            }
        }

        return formatInfo.ShortTimePattern.Contains('H', StringComparison.Ordinal);
    }

    private static Grid CreateNumberBox(WkBorderlessEntry entry)
    {
        Border strokeBorder = new Border
        {
            InputTransparent = true,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            StrokeThickness = ControlSizes.StrokeThin,
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        WkAccessibility.SetDecorative(strokeBorder);
        entry.Focused += (_, _) =>
            WkToneResources.SetDynamicStroke(
                strokeBorder,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
        entry.Unfocused += (_, _) =>
            WkToneResources.SetDynamicStroke(strokeBorder, ColorKeys.OutlineVariant);
        return new Grid { Children = { strokeBorder, entry } }.Size(TimeBoxWidth, TimeBoxHeight);
    }

    private static WkBorderlessEntry CreateTimeEntry(int initialValue, string semantics)
    {
        WkBorderlessEntry entry = new WkBorderlessEntry
        {
            Text = initialValue.ToString("00", CultureInfo.InvariantCulture),
            MaxLength = MaxTimeDigits,
            Keyboard = Keyboard.Numeric,
            ClearButtonVisibility = ClearButtonVisibility.Never,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
        }.Fill();
        Theme.Typography.TitleLarge.ApplyTo(entry);
        WkAccessibility.SetSemantics(entry, semantics);
        return entry;
    }

    private static VerticalStackLayout BuildStepperColumn(
        WkBorderlessEntry entry,
        string upSemantics,
        string downSemantics,
        Action onStepUp,
        Action onStepDown
    )
    {
        WkIconButton upButton = new()
        {
            Glyph = MaterialGlyphs.KeyboardArrowUp,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkIconButton downButton = new()
        {
            Glyph = MaterialGlyphs.KeyboardArrowDown,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkAccessibility.SetSemantics(upButton, upSemantics);
        WkAccessibility.SetSemantics(downButton, downSemantics);
        upButton.Clicked += (_, _) => onStepUp();
        downButton.Clicked += (_, _) => onStepDown();

        return new VerticalStackLayout
        {
            Spacing = Spacings.Space25,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                upButton.CenterHorizontal(),
                CreateNumberBox(entry),
                downButton.CenterHorizontal(),
            },
        }.CenterVertical();
    }

    private static void SyncEntryText(WkBorderlessEntry entry, int value, Action<bool> setSyncing)
    {
        string formatted = value.ToString("00", CultureInfo.InvariantCulture);
        if (entry.Text == formatted)
        {
            return;
        }

        setSyncing(true);
        try
        {
            entry.Text = formatted;
        }
        finally
        {
            setSyncing(false);
        }
    }

    private bool ClampSelectedIfOutOfBounds()
    {
        if (!IsLoaded || SelectedDateTime is not { } current)
        {
            return false;
        }

        (DateTime? min, DateTime? max) = NormalizeBounds(MinimumDateTime, MaximumDateTime);
        DateTime clamped = Clamp(current, min, max);
        if (clamped == current)
        {
            return false;
        }

        SelectedDateTime = clamped;
        return true;
    }

    private VerticalStackLayout BuildPopupContent()
    {
        (DateTime? minDt, DateTime? maxDt) = NormalizeBounds(MinimumDateTime, MaximumDateTime);
        DateTime now = TimeProvider.System.GetLocalNow().DateTime;
        DateTime seed = Clamp(
            SelectedDateTime
                ?? new DateTime(now.Year, now.Month, now.Day, DefaultInitialHour, 0, 0),
            minDt,
            maxDt
        );
        DateOnly draftDate = DateOnly.FromDateTime(seed);

        DateTimeFormatInfo formatInfo = CultureInfo.CurrentCulture.DateTimeFormat;
        bool use24Hour = ResolveUse24Hour(Format, formatInfo);
        int step = Math.Clamp(MinuteInterval <= 0 ? 1 : MinuteInterval, 1, 59);
        (int displayHour, bool isPm) = use24Hour ? (seed.Hour, false) : To12Hour(seed.Hour);
        int minute = seed.Minute;
        bool syncingEntries = false;

        int minHour = use24Hour ? 0 : 1;
        int maxHour = use24Hour ? 23 : 12;

        WkCalendarView calendar = new()
        {
            IsRangeMode = false,
            MinimumDate = minDt is { } lo ? DateOnly.FromDateTime(lo) : null,
            MaximumDate = maxDt is { } hi ? DateOnly.FromDateTime(hi) : null,
            SelectedDate = draftDate,
        };
        calendar.DateSelected += (_, picked) => draftDate = picked;

        WkBorderlessEntry hourEntry = CreateTimeEntry(displayHour, WkUIStrings.Current.Hours);
        WkBorderlessEntry minuteEntry = CreateTimeEntry(minute, WkUIStrings.Current.Minutes);

        int ClampEntryValue(WkBorderlessEntry entry, int current, int min, int max)
        {
            if (
                int.TryParse(
                    entry.Text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int parsed
                )
            )
            {
                current = Math.Clamp(parsed, min, max);
            }

            SyncEntryText(entry, current, value => syncingEntries = value);
            return current;
        }

        void CommitAndClose()
        {
            if (!IsEnabled)
            {
                _popupHost.Close();
                return;
            }

            displayHour = ClampEntryValue(hourEntry, displayHour, minHour, maxHour);
            minute = ClampEntryValue(minuteEntry, minute, 0, 59);
            int hour24 = use24Hour ? displayHour : To24Hour(displayHour, isPm);
            DateTime candidate = draftDate.ToDateTime(new TimeOnly(hour24, minute));
            SelectedDateTime = Clamp(candidate, minDt, maxDt);
            _popupHost.Close();
        }

        void WireSegment(
            WkBorderlessEntry entry,
            int min,
            int max,
            Func<int> getValue,
            Action<int> setValue
        )
        {
            entry.TextChanged += (_, args) =>
            {
                if (
                    !syncingEntries
                    && !string.IsNullOrEmpty(args.NewTextValue)
                    && int.TryParse(
                        args.NewTextValue,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out int parsed
                    )
                    && parsed >= min
                    && parsed <= max
                )
                {
                    setValue(parsed);
                }
            };
            entry.Unfocused += (_, _) => setValue(ClampEntryValue(entry, getValue(), min, max));
            entry.Completed += (_, _) => CommitAndClose();
        }

        WireSegment(hourEntry, minHour, maxHour, () => displayHour, v => displayHour = v);
        WireSegment(minuteEntry, 0, 59, () => minute, v => minute = v);

        VerticalStackLayout hourCol = BuildStepperColumn(
            hourEntry,
            WkUIStrings.Current.IncreaseHour,
            WkUIStrings.Current.DecreaseHour,
            () =>
            {
                displayHour = use24Hour ? (displayHour + 1) % 24 : (displayHour % 12) + 1;
                SyncEntryText(hourEntry, displayHour, v => syncingEntries = v);
            },
            () =>
            {
                displayHour = use24Hour ? (displayHour + 23) % 24 : ((displayHour + 10) % 12) + 1;
                SyncEntryText(hourEntry, displayHour, v => syncingEntries = v);
            }
        );

        VerticalStackLayout minuteCol = BuildStepperColumn(
            minuteEntry,
            WkUIStrings.Current.IncreaseMinute,
            WkUIStrings.Current.DecreaseMinute,
            () =>
            {
                minute = (minute + step) % 60;
                SyncEntryText(minuteEntry, minute, v => syncingEntries = v);
            },
            () =>
            {
                minute = (minute - step + 60) % 60;
                SyncEntryText(minuteEntry, minute, v => syncingEntries = v);
            }
        );

        WkLabel colon = new WkLabel
        {
            Text = ":",
            Variant = WkLabelVariant.TitleLarge,
            HorizontalTextAlignment = TextAlignment.Center,
        }.CenterVertical();
        WkAccessibility.SetDecorative(colon);

        HorizontalStackLayout timeRow = new()
        {
            Spacing = Spacings.Space100,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { hourCol, colon, minuteCol },
        };

        if (!use24Hour)
        {
            string amText = string.IsNullOrWhiteSpace(formatInfo.AMDesignator)
                ? WkUIStrings.Current.Am
                : formatInfo.AMDesignator;
            string pmText = string.IsNullOrWhiteSpace(formatInfo.PMDesignator)
                ? WkUIStrings.Current.Pm
                : formatInfo.PMDesignator;

            WkSegmentedControl periodControl = new()
            {
                Items = (WkSegmentItem[])
                    [new WkSegmentItem { Title = amText }, new WkSegmentItem { Title = pmText }],
                SelectedIndex = isPm ? 1 : 0,
                VerticalOptions = LayoutOptions.Center,
            };
            periodControl.SelectedIndexChanged += (_, idx) => isPm = idx == 1;
            timeRow.Children.Add(periodControl);
        }

        VerticalStackLayout timeSection = new()
        {
            Spacing = Spacings.Space75,
            Children =
            {
                new WkLabel
                {
                    Text = WkUIStrings.Current.Time,
                    Variant = WkLabelVariant.LabelMedium,
                    Tone = WkTone.Muted,
                },
                timeRow,
            },
        };

        ScrollView bodyScroll = new()
        {
            MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(MaxPopupBodyHeight),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space150,
                Children = { calendar, new WkDivider(), timeSection },
            },
        };

        WkIconButton confirmButton = WkPopupFactory.CreateConfirmButton(CommitAndClose);
        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? Placeholder : Label,
            bodyScroll,
            _popupHost.Close,
            extraHeaderAction: confirmButton
        );
    }

    private string FormatDateTime(DateTime value)
    {
        string format = string.IsNullOrWhiteSpace(Format) ? "g" : Format;
        try
        {
            return value.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString("g", CultureInfo.CurrentCulture);
        }
    }

    private void UpdateDisplay()
    {
        string? text = SelectedDateTime is { } selected ? FormatDateTime(selected) : null;
        _shell.SetDisplay(text, Placeholder, showClear: IsClearable);
    }

    private void UpdateBorderState()
    {
        _shell.ApplyState(IsEnabled, HasError);
    }
}
