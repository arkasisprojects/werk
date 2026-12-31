using System;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Form date input field that opens a calendar popup to pick a single <see cref="DateOnly"/> value with optional bounds and clearing.
/// Use <see cref="WkDateRangeField"/> for start/end date ranges and pair with <see cref="WkTimeField"/> when date and time are captured separately.
/// </summary>
public sealed partial class WkDateField : ContentView
{
    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDateField"/> class.
    /// </summary>
    public WkDateField()
    {
        _shell = new(
            this,
            MaterialGlyphs.CalendarToday,
            onTapped: () => IsPickerOpen = true,
            onClear: () => SelectedDate = null
        );
        _popupHost = WkPopupHost.CreatePicker(
            this,
            _shell,
            () => IsPickerOpen,
            value => IsPickerOpen = value,
            BuildPopupContent
        );

        Content = _shell;

        Loaded += (_, _) => _ = ClampSelectedDateIfOutOfBounds();
        UpdateDisplay();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs when <see cref="SelectedDate"/> changes.
    /// </summary>
    public event EventHandler<DateOnly?>? DateChanged;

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
    /// Gets or sets the placeholder text displayed when <see cref="SelectedDate"/> is <see langword="null"/>, and used as the popup title if <see cref="Label"/> is blank.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the selected date value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Clamped to <see cref="MinimumDate"/> and <see cref="MaximumDate"/> once loaded when those bounds are ordered.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateOnly? SelectedDate { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive minimum selectable date.
    /// </summary>
    [BindableProperty]
    public partial DateOnly? MinimumDate { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive maximum selectable date.
    /// </summary>
    [BindableProperty]
    public partial DateOnly? MaximumDate { get; set; }

    /// <summary>
    /// Gets or sets the date format string used to display <see cref="SelectedDate"/>. Defaults to <c>"d"</c>.
    /// </summary>
    [BindableProperty]
    public partial string Format { get; set; } = "d";

    /// <summary>
    /// Gets or sets a value indicating whether a clear button is displayed when a date is selected.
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
    /// Gets or sets a value indicating whether the calendar popup is currently open.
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
            case nameof(SelectedDate):
                if (ClampSelectedDateIfOutOfBounds())
                {
                    break;
                }

                UpdateDisplay();
                _popupHost.Refresh();
                DateChanged?.Invoke(this, SelectedDate);
                break;
            case nameof(MinimumDate):
            case nameof(MaximumDate):
                _ = ClampSelectedDateIfOutOfBounds();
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

    private bool ClampSelectedDateIfOutOfBounds()
    {
        if (
            !IsLoaded
            || SelectedDate is not { } current
            || (MinimumDate is { } rawMin && MaximumDate is { } rawMax && rawMin > rawMax)
        )
        {
            return false;
        }

        (DateOnly? min, DateOnly? max) = WkCalendarView.NormalizeBounds(MinimumDate, MaximumDate);
        if (min is { } minDate && current < minDate)
        {
            SelectedDate = minDate;
            return true;
        }

        if (max is { } maxDate && current > maxDate)
        {
            SelectedDate = maxDate;
            return true;
        }

        return false;
    }

    private VerticalStackLayout BuildPopupContent()
    {
        (DateOnly? normalizedMin, DateOnly? normalizedMax) = WkCalendarView.NormalizeBounds(
            MinimumDate,
            MaximumDate
        );
        WkCalendarView calendar = new()
        {
            IsRangeMode = false,
            MinimumDate = normalizedMin,
            MaximumDate = normalizedMax,
            SelectedDate = SelectedDate,
        };
        calendar.DateSelected += (_, picked) =>
        {
            if (!IsEnabled)
            {
                return;
            }

            SelectedDate = picked;
            _popupHost.Close();
        };

        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? Placeholder : Label,
            calendar,
            _popupHost.Close
        );
    }

    private void UpdateDisplay()
    {
        string? text = SelectedDate is { } selected
            ? WkCalendarView.FormatDateSafe(selected, Format)
            : null;
        _shell.SetDisplay(text, Placeholder, showClear: IsClearable);
    }

    private void UpdateBorderState()
    {
        _shell.ApplyState(IsEnabled, HasError);
    }
}
