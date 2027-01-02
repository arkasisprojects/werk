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
/// Form time input field that opens a numeric stepper and direct-entry popup for a <see cref="TimeOnly"/> value with configurable minute intervals and optional clearing.
/// Pair with <see cref="WkDateField"/> or <see cref="WkDateRangeField"/> when capturing dates alongside times.
/// </summary>
public sealed partial class WkTimeField : ContentView
{
    private const double PopupWidth = 320.0;
    private const double SegmentWidth = 68.0;
    private const double SegmentHeight = 56.0;
    private const int DefaultInitialHour = 9;
    private const int MaxTimeDigits = 2;

    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;

    /// <summary>
    /// Initializes a new instance of <see cref="WkTimeField"/>.
    /// </summary>
    public WkTimeField()
    {
        _shell = new(
            this,
            MaterialGlyphs.Schedule,
            onTapped: () => IsPickerOpen = true,
            onClear: () => SelectedTime = null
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

        UpdateDisplay();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs whenever <see cref="SelectedTime"/> changes.
    /// </summary>
    public event EventHandler<TimeOnly?>? TimeChanged;

    /// <summary>
    /// Gets or sets the optional field label displayed above the picker chrome and used as the popup title when non-empty.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text displayed from the field label chrome.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text displayed when <see cref="SelectedTime"/> is <see langword="null"/>, and used as the fallback popup title when <see cref="Label"/> is blank.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the selected time value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Programmatic assignments are not clamped to <see cref="MinimumTime"/> or <see cref="MaximumTime"/>; clamping occurs when initializing and confirming the popup.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial TimeOnly? SelectedTime { get; set; }

    /// <summary>
    /// Gets or sets the optional lower bound enforced by the time picker popup.
    /// </summary>
    /// <remarks>
    /// If greater than <see cref="MaximumTime"/>, the two bounds are swapped inside the popup.
    /// </remarks>
    [BindableProperty]
    public partial TimeOnly? MinimumTime { get; set; }

    /// <summary>
    /// Gets or sets the optional upper bound enforced by the time picker popup.
    /// </summary>
    /// <remarks>
    /// If less than <see cref="MinimumTime"/>, the two bounds are swapped inside the popup.
    /// </remarks>
    [BindableProperty]
    public partial TimeOnly? MaximumTime { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="TimeOnly"/> format string used to display <see cref="SelectedTime"/> and determine 12-hour versus 24-hour popup layout.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"t"</c>. Blank or invalid format strings fall back to <c>"t"</c> in <see cref="CultureInfo.CurrentCulture"/>.
    /// Custom strings containing <c>'H'</c> force 24-hour mode; <c>'h'</c> forces 12-hour mode; standard <c>"t"</c>/<c>"T"</c> follow the current culture's short time pattern.
    /// </remarks>
    [BindableProperty]
    public partial string Format { get; set; } = "t";

    /// <summary>
    /// Gets or sets the step increment used by the popup's minute stepper buttons.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>1</c>. Non-positive values default to <c>1</c>, and values are clamped to <c>[1, 59]</c>. Direct keyboard entry still accepts any minute in <c>[0, 59]</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MinuteInterval { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether a clear button is displayed when <see cref="SelectedTime"/> has a value.
    /// </summary>
    [BindableProperty]
    public partial bool IsClearable { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays error styling and shows <see cref="ErrorText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the time picker popup is currently open.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Automatically closes if the control is disabled.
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
            case nameof(SelectedTime):
                UpdateDisplay();
                _popupHost.Refresh();
                TimeChanged?.Invoke(this, SelectedTime);
                break;
            case nameof(MinimumTime):
            case nameof(MaximumTime):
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
        return new Grid { Children = { strokeBorder, entry } }.Size(SegmentWidth, SegmentHeight);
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
        Theme.Typography.HeadlineMedium.ApplyTo(entry);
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
            Spacing = Spacings.Space50,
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

    private static bool ResolveUse24Hour(string? format, DateTimeFormatInfo formatInfo)
    {
        if (!string.IsNullOrWhiteSpace(format) && format is not ("t" or "T"))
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

    private VerticalStackLayout BuildPopupContent()
    {
        TimeSpan? normalizedMin = MinimumTime?.ToTimeSpan();
        TimeSpan? normalizedMax = MaximumTime?.ToTimeSpan();
        if (normalizedMin is { } minVal && normalizedMax is { } maxVal && minVal > maxVal)
        {
            (normalizedMin, normalizedMax) = (maxVal, minVal);
        }

        int step = Math.Clamp(MinuteInterval <= 0 ? 1 : MinuteInterval, 1, 59);
        TimeSpan initialTime = SelectedTime?.ToTimeSpan() ?? TimeSpan.FromHours(DefaultInitialHour);
        if (normalizedMin is { } min && initialTime < min)
        {
            initialTime = min;
        }

        if (normalizedMax is { } max && initialTime > max)
        {
            initialTime = max;
        }

        DateTimeFormatInfo formatInfo = CultureInfo.CurrentCulture.DateTimeFormat;
        bool use24Hour = ResolveUse24Hour(Format, formatInfo);

        (int displayHour, bool isPm) = use24Hour
            ? (initialTime.Hours, false)
            : To12Hour(initialTime.Hours);
        int minute = initialTime.Minutes;
        bool syncingEntries = false;

        WkBorderlessEntry hourEntry = CreateTimeEntry(displayHour, WkUIStrings.Current.Hours);
        WkBorderlessEntry minuteEntry = CreateTimeEntry(minute, WkUIStrings.Current.Minutes);
        int minHour = use24Hour ? 0 : 1;
        int maxHour = use24Hour ? 23 : 12;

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
            TimeSpan chosen = new(hour24, minute, 0);
            if (normalizedMin is { } minLimit && chosen < minLimit)
            {
                chosen = minLimit;
            }

            if (normalizedMax is { } maxLimit && chosen > maxLimit)
            {
                chosen = maxLimit;
            }

            SelectedTime = TimeOnly.FromTimeSpan(chosen);
            _popupHost.Close();
        }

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

        void WireTimeSegment(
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

        WireTimeSegment(hourEntry, minHour, maxHour, () => displayHour, v => displayHour = v);
        WireTimeSegment(minuteEntry, 0, 59, () => minute, v => minute = v);

        VerticalStackLayout hourColumn = BuildStepperColumn(
            hourEntry,
            WkUIStrings.Current.IncreaseHour,
            WkUIStrings.Current.DecreaseHour,
            () =>
            {
                displayHour = use24Hour ? (displayHour + 1) % 24 : (displayHour % 12) + 1;
                SyncEntryText(hourEntry, displayHour, value => syncingEntries = value);
            },
            () =>
            {
                displayHour = use24Hour ? (displayHour + 23) % 24 : ((displayHour + 10) % 12) + 1;
                SyncEntryText(hourEntry, displayHour, value => syncingEntries = value);
            }
        );

        VerticalStackLayout minuteColumn = BuildStepperColumn(
            minuteEntry,
            WkUIStrings.Current.IncreaseMinute,
            WkUIStrings.Current.DecreaseMinute,
            () =>
            {
                minute = (minute + step) % 60;
                SyncEntryText(minuteEntry, minute, value => syncingEntries = value);
            },
            () =>
            {
                minute = (minute - step + 60) % 60;
                SyncEntryText(minuteEntry, minute, value => syncingEntries = value);
            }
        );

        WkLabel separator = new WkLabel
        {
            Text = ":",
            Variant = WkLabelVariant.HeadlineMedium,
            HorizontalTextAlignment = TextAlignment.Center,
        }.CenterVertical();
        WkAccessibility.SetDecorative(separator);

        Grid pickerGrid = new()
        {
            ColumnSpacing = Spacings.Space100,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children = { hourColumn.Column(0), separator.Column(1), minuteColumn.Column(2) },
        };

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space150,
            Padding = new Thickness(0.0, Spacings.Space100),
            Children = { pickerGrid },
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
                HorizontalOptions = LayoutOptions.Center,
            };
            periodControl.SelectedIndexChanged += (_, index) => isPm = index == 1;
            body.Children.Add(periodControl);
        }

        if (normalizedMin is not null || normalizedMax is not null)
        {
            string minText = normalizedMin is { } lo ? FormatTime(TimeOnly.FromTimeSpan(lo)) : "—";
            string maxText = normalizedMax is { } hi ? FormatTime(TimeOnly.FromTimeSpan(hi)) : "—";
            body.Children.Add(
                new WkLabel
                {
                    Text = $"{minText} – {maxText}",
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                }
            );
        }

        WkIconButton confirmButton = WkPopupFactory.CreateConfirmButton(CommitAndClose);

        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? Placeholder : Label,
            body,
            _popupHost.Close,
            extraHeaderAction: confirmButton
        );
    }

    private string FormatTime(TimeOnly time)
    {
        string format = string.IsNullOrWhiteSpace(Format) ? "t" : Format;
        try
        {
            return time.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return time.ToString("t", CultureInfo.CurrentCulture);
        }
    }

    private void UpdateDisplay()
    {
        string? text = SelectedTime is { } selected ? FormatTime(selected) : null;
        _shell.SetDisplay(text, Placeholder, showClear: IsClearable);
    }

    private void UpdateBorderState()
    {
        _shell.ApplyState(IsEnabled, HasError);
    }
}
