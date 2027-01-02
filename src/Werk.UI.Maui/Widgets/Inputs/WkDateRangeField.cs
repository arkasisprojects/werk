using System;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Form date-range input field that opens a range-selection calendar popup to pick <see cref="StartDate"/> and <see cref="EndDate"/> <see cref="DateOnly"/> values with optional bounds and clearing.
/// Pair with <see cref="WkDateField"/> for single dates and <see cref="WkTimeField"/> when capturing times.
/// </summary>
public sealed partial class WkDateRangeField : ContentView
{
    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;
    private bool _suppressRangeEvent;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDateRangeField"/> class.
    /// </summary>
    public WkDateRangeField()
    {
        _shell = new(
            this,
            MaterialGlyphs.DateRange,
            onTapped: () => IsPickerOpen = true,
            onClear: ClearRange
        );
        _popupHost = WkPopupHost.CreatePicker(
            this,
            _shell,
            () => IsPickerOpen,
            value => IsPickerOpen = value,
            BuildPopupContent
        );

        Content = _shell;

        UpdateDisplay();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs when the selected date range changes, providing the current <see cref="StartDate"/> and <see cref="EndDate"/> tuple.
    /// </summary>
    public event EventHandler<(DateOnly? Start, DateOnly? End)>? RangeChanged;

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
    /// Gets or sets the placeholder text displayed when both <see cref="StartDate"/> and <see cref="EndDate"/> are <see langword="null"/>, and used as the popup title if <see cref="Label"/> is blank.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the start date of the selected range.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. If greater than <see cref="EndDate"/>, the two endpoints are ordered when displayed and when opening the popup.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateOnly? StartDate { get; set; }

    /// <summary>
    /// Gets or sets the end date of the selected range.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateOnly? EndDate { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive minimum selectable date applied in the calendar popup.
    /// </summary>
    [BindableProperty]
    public partial DateOnly? MinimumDate { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive maximum selectable date applied in the calendar popup.
    /// </summary>
    [BindableProperty]
    public partial DateOnly? MaximumDate { get; set; }

    /// <summary>
    /// Gets or sets the date format string used to render <see cref="StartDate"/> and <see cref="EndDate"/>. Defaults to <c>"d"</c>.
    /// </summary>
    [BindableProperty]
    public partial string Format { get; set; } = "d";

    /// <summary>
    /// Gets or sets a value indicating whether a clear button is displayed when a range value is set.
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
    /// Gets or sets a value indicating whether the range calendar popup is currently open.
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
            case nameof(StartDate):
            case nameof(EndDate):
                if (!_suppressRangeEvent)
                {
                    UpdateDisplay();
                    _popupHost.Refresh();
                    RangeChanged?.Invoke(this, (StartDate, EndDate));
                }

                break;
            case nameof(MinimumDate):
            case nameof(MaximumDate):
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

    private VerticalStackLayout BuildPopupContent()
    {
        (DateOnly? normalizedMin, DateOnly? normalizedMax) = WkCalendarView.NormalizeBounds(
            MinimumDate,
            MaximumDate
        );
        DateOnly? draftStart = StartDate;
        DateOnly? draftEnd = EndDate;
        if (draftStart is { } s && draftEnd is { } e && s > e)
        {
            (draftStart, draftEnd) = (e, s);
        }

        WkCalendarView calendar = new()
        {
            IsRangeMode = true,
            MinimumDate = normalizedMin,
            MaximumDate = normalizedMax,
            StartDate = draftStart,
            EndDate = draftEnd,
        };
        calendar.RangeSelected += (_, range) =>
        {
            draftStart = range.Start;
            draftEnd = range.End;
        };

        WkIconButton confirmButton = WkPopupFactory.CreateConfirmButton(() =>
        {
            if (IsEnabled)
            {
                ApplyRangeSelection(draftStart, draftEnd);
            }

            _popupHost.Close();
        });

        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? Placeholder : Label,
            calendar,
            _popupHost.Close,
            extraHeaderAction: confirmButton
        );
    }

    private void ClearRange()
    {
        if (StartDate is null && EndDate is null)
        {
            return;
        }

        ApplyRangeSelection(null, null);
    }

    private void ApplyRangeSelection(DateOnly? nextStart, DateOnly? nextEnd)
    {
        if (StartDate == nextStart && EndDate == nextEnd)
        {
            return;
        }

        using (new WkSyncScope(ref _suppressRangeEvent))
        {
            StartDate = nextStart;
            EndDate = nextEnd;
        }

        UpdateDisplay();
        RangeChanged?.Invoke(this, (StartDate, EndDate));
    }

    private void UpdateDisplay()
    {
        string? text = null;
        if (StartDate is { } start && EndDate is { } end)
        {
            if (start > end)
            {
                (start, end) = (end, start);
            }

            text = $"{FormatDate(start)} – {FormatDate(end)}";
        }
        else if (StartDate is { } onlyStart)
        {
            text = FormatDate(onlyStart);
        }
        else if (EndDate is { } onlyEnd)
        {
            text = FormatDate(onlyEnd);
        }

        _shell.SetDisplay(text, Placeholder, showClear: IsClearable);
    }

    private string FormatDate(DateOnly date)
    {
        return WkCalendarView.FormatDateSafe(date, Format);
    }

    private void UpdateBorderState()
    {
        _shell.ApplyState(IsEnabled, HasError);
    }
}
