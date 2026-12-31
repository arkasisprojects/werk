using System;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Form numeric input with optional decrement and increment stepper buttons, min/max clamping, decimal formatting, and prefix/suffix labels.
/// Use <see cref="WkSlider"/> for single-value visual selection or <see cref="WkRangeSlider"/> for dual-thumb intervals.
/// </summary>
public sealed partial class WkNumericField : ContentView
{
    private const double ComparisonEpsilon = 1e-9;
    private const int MaxDecimalPlaces = 15;
    private const NumberStyles InputNumberStyles =
        NumberStyles.AllowLeadingSign
        | NumberStyles.AllowDecimalPoint
        | NumberStyles.AllowLeadingWhite
        | NumberStyles.AllowTrailingWhite;

    private readonly WkFieldChrome _chrome;
    private readonly WkIconButton _decrementButton;
    private readonly WkLabel _prefixLabel;
    private readonly WkBorderlessEntry _entry;
    private readonly WkLabel _suffixLabel;
    private readonly WkIconButton _incrementButton;
    private bool _syncingText;
    private bool _updatingFromEntry;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkNumericField"/> class.
    /// </summary>
    public WkNumericField()
    {
        Content = new WkFieldChrome(
            new Grid
            {
                ColumnSpacing = Spacings.Space75,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Star,
                    GridLength.Auto,
                    GridLength.Auto
                ),
                Children =
                {
                    new WkIconButton
                    {
                        Glyph = MaterialGlyphs.Remove,
                        Size = WkSize.Small,
                        Variant = WkIconButtonVariant.Standard,
                        Tone = WkTone.Muted,
                    }
                        .CenterVertical()
                        .Assign(out _decrementButton)
                        .Column(0),
                    new WkLabel { Variant = WkLabelVariant.BodyMedium, Tone = WkTone.Muted }
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _prefixLabel)
                        .Column(1),
                    new WkBorderlessEntry
                    {
                        Keyboard = Keyboard.Numeric,
                        HorizontalTextAlignment = TextAlignment.Center,
                    }
                        .FillHorizontal()
                        .CenterVertical()
                        .Assign(out _entry)
                        .Column(2),
                    new WkLabel { Variant = WkLabelVariant.BodyMedium, Tone = WkTone.Muted }
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _suffixLabel)
                        .Column(3),
                    new WkIconButton
                    {
                        Glyph = MaterialGlyphs.Add,
                        Size = WkSize.Small,
                        Variant = WkIconButtonVariant.Standard,
                        Tone = WkTone.Muted,
                    }
                        .CenterVertical()
                        .Assign(out _incrementButton)
                        .Column(4),
                },
            }
        ).Assign(out _chrome);

        _decrementButton.Clicked += (_, _) => AdjustValue(-Math.Abs(Step));
        _entry.TextChanged += OnInnerTextChanged;
        _entry.Focused += OnInnerFocused;
        _entry.Unfocused += OnInnerUnfocused;
        _entry.Completed += OnInnerCompleted;
        _incrementButton.Clicked += (_, _) => AdjustValue(Math.Abs(Step));
        WkAccessibility.SetSemantics(_decrementButton, WkUIStrings.Current.Decrease);
        WkAccessibility.SetSemantics(_incrementButton, WkUIStrings.Current.Increase);

        UpdateStepperVisibility();
        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        UpdateStepperEnabled();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes.
    /// </summary>
    public event EventHandler<double?>? ValueChanged;

    /// <summary>
    /// Occurs when the user commits input via the keyboard return action.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets or sets the field label displayed above the numeric input.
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
    /// Gets or sets the placeholder text displayed when <see cref="Value"/> is <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the numeric value, or <see langword="null"/> when empty.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Non-finite values coerce to <see langword="null"/>, and finite values are clamped to <see cref="Minimum"/> and <see cref="Maximum"/>.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        PropertyChangedMethodName = nameof(OnValuePropertyChanged)
    )]
    public partial double? Value { get; set; }

    /// <summary>
    /// Gets or sets the inclusive minimum allowed value. Defaults to <see cref="double.MinValue"/>.
    /// </summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangeChanged))]
    public partial double Minimum { get; set; } = double.MinValue;

    /// <summary>
    /// Gets or sets the inclusive maximum allowed value. Defaults to <see cref="double.MaxValue"/>.
    /// </summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnRangeChanged))]
    public partial double Maximum { get; set; } = double.MaxValue;

    /// <summary>
    /// Gets or sets the increment and decrement magnitude applied by the stepper buttons. Defaults to <c>1.0</c>.
    /// </summary>
    [BindableProperty]
    public partial double Step { get; set; } = 1.0;

    /// <summary>
    /// Gets or sets the number of fractional digits used when formatting and rounding <see cref="Value"/>. Defaults to <c>0</c>.
    /// </summary>
    /// <remarks>
    /// Clamped to the range <c>0</c> through <c>15</c>.
    /// </remarks>
    [BindableProperty]
    public partial int DecimalPlaces { get; set; }

    /// <summary>
    /// Gets or sets an optional prefix label displayed before the numeric entry.
    /// </summary>
    [BindableProperty]
    public partial string? Prefix { get; set; }

    /// <summary>
    /// Gets or sets an optional suffix label displayed after the numeric entry.
    /// </summary>
    [BindableProperty]
    public partial string? Suffix { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether decrement and increment stepper buttons are displayed when editable. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowStepper { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether text entry and stepper buttons are disabled.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the command executed by the underlying entry when the user submits via the keyboard return key.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ReturnCommand { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ReturnCommand"/>.
    /// </summary>
    [BindableProperty]
    public partial object? ReturnCommandParameter { get; set; }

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

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
            case nameof(IsRequired):
            case nameof(LabelTooltip):
                _chrome.SetLabel(Label, IsRequired, LabelTooltip);
                UpdateAccessibility();
                break;
            case nameof(Placeholder):
                _entry.Placeholder = Placeholder ?? string.Empty;
                UpdateAccessibility();
                break;
            case nameof(DecimalPlaces):
                if (!_entry.IsFocused)
                {
                    FormatEntryText();
                }

                break;
            case nameof(Step):
                UpdateStepperEnabled();
                break;
            case nameof(Prefix):
                _prefixLabel.Text = Prefix ?? string.Empty;
                _prefixLabel.IsVisible = !string.IsNullOrWhiteSpace(Prefix);
                UpdateAccessibility();
                break;
            case nameof(Suffix):
                _suffixLabel.Text = Suffix ?? string.Empty;
                _suffixLabel.IsVisible = !string.IsNullOrWhiteSpace(Suffix);
                UpdateAccessibility();
                break;
            case nameof(ShowStepper):
                UpdateStepperVisibility();
                UpdateStepperEnabled();
                break;
            case nameof(IsReadOnly):
                _entry.IsReadOnly = IsReadOnly;
                UpdateStepperVisibility();
                UpdateStepperEnabled();
                UpdateBorderState();
                break;
            case nameof(ReturnCommand):
                _entry.ReturnCommand = ReturnCommand;
                break;
            case nameof(ReturnCommandParameter):
                _entry.ReturnCommandParameter = ReturnCommandParameter;
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                UpdateAccessibility();
                break;
            case nameof(HasError):
                UpdateBorderState();
                _chrome.SetSupportingText(HasError, ErrorText, HelperText);
                UpdateAccessibility();
                break;
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled;
                _prefixLabel.IsEnabled = IsEnabled;
                _suffixLabel.IsEnabled = IsEnabled;
                UpdateStepperEnabled();
                UpdateBorderState();
                UpdateAccessibility();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private static void OnValuePropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is not WkNumericField field)
        {
            return;
        }

        double? next = newValue as double?;
        if (next is { } value)
        {
            if (!double.IsFinite(value))
            {
                if (oldValue is null)
                {
                    field.SetValueQuietly(null);
                    return;
                }

                field.Value = null;
                return;
            }

            if (field.Minimum <= field.Maximum)
            {
                double clamped = field.Clamp(value);
                if (Math.Abs(clamped - value) > ComparisonEpsilon)
                {
                    field.Value = clamped;
                    return;
                }
            }
        }

        if (!field._updatingFromEntry)
        {
            field.FormatEntryText();
        }

        field.UpdateStepperEnabled();
        field.ValueChanged?.Invoke(field, next);
    }

    private static bool TryParseInput(string raw, out double parsed)
    {
        return double.TryParse(raw, InputNumberStyles, CultureInfo.CurrentCulture, out parsed)
            || double.TryParse(raw, InputNumberStyles, CultureInfo.InvariantCulture, out parsed);
    }

    private static void OnRangeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not WkNumericField field)
        {
            return;
        }

        if (field.Value is { } current)
        {
            double clamped = field.Clamp(current);
            if (Math.Abs(clamped - current) > ComparisonEpsilon)
            {
                field.Value = clamped;
            }
        }

        field.UpdateStepperEnabled();
    }

    private void OnInnerTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingText)
        {
            return;
        }

        string? raw = e.NewTextValue;
        if (string.IsNullOrWhiteSpace(raw))
        {
            SetValueQuietly(null);
            return;
        }

        (double lower, double upper) = GetNormalizedBounds();
        if (
            !TryParseInput(raw, out double parsed)
            || !double.IsFinite(parsed)
            || parsed < lower
            || parsed > upper
        )
        {
            return;
        }

        int decimals = Math.Clamp(DecimalPlaces, 0, MaxDecimalPlaces);
        SetValueQuietly(Math.Round(parsed, decimals, MidpointRounding.AwayFromZero));
    }

    private void OnInnerFocused(object? sender, FocusEventArgs e)
    {
        UpdateBorderState();
    }

    private void OnInnerUnfocused(object? sender, FocusEventArgs e)
    {
        CommitTextInput();
        UpdateBorderState();
    }

    private void OnInnerCompleted(object? sender, EventArgs e)
    {
        CommitTextInput();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void AdjustValue(double delta)
    {
        if (!IsEnabled || IsReadOnly || !double.IsFinite(delta) || Math.Abs(delta) <= 0.0)
        {
            return;
        }

        if (Value is not { } baseline)
        {
            (double lower, double upper) = GetNormalizedBounds();
            double seed =
                lower > double.MinValue / 2.0 ? lower
                : upper < double.MaxValue / 2.0 ? upper
                : 0.0;
            Value = ClampAndRound(seed);
            FormatEntryText();
            return;
        }

        double candidate = baseline + delta;
        if (!double.IsFinite(candidate))
        {
            candidate = delta > 0.0 ? double.MaxValue : double.MinValue;
        }

        Value = ClampAndRound(candidate);
        FormatEntryText();
    }

    private void CommitTextInput()
    {
        string? raw = _entry.Text;
        if (string.IsNullOrWhiteSpace(raw))
        {
            Value = null;
            FormatEntryText();
            return;
        }

        if (TryParseInput(raw, out double parsed) && double.IsFinite(parsed))
        {
            Value = ClampAndRound(parsed);
        }

        FormatEntryText();
    }

    private void SetValueQuietly(double? value)
    {
        using WkSyncScope _ = new(ref _updatingFromEntry);
        Value = value;
    }

    private (double Lower, double Upper) GetNormalizedBounds()
    {
        double min = double.IsFinite(Minimum) ? Minimum : double.MinValue;
        double max = double.IsFinite(Maximum) ? Maximum : double.MaxValue;
        return min <= max ? (min, max) : (max, min);
    }

    private double Clamp(double raw)
    {
        (double lower, double upper) = GetNormalizedBounds();
        return double.IsFinite(raw) ? Math.Clamp(raw, lower, upper) : lower;
    }

    private double ClampAndRound(double raw)
    {
        int decimals = Math.Clamp(DecimalPlaces, 0, MaxDecimalPlaces);
        return Math.Round(Clamp(raw), decimals, MidpointRounding.AwayFromZero);
    }

    private void FormatEntryText()
    {
        using WkSyncScope _ = new(ref _syncingText);
        if (Value is { } numeric && double.IsFinite(numeric))
        {
            int decimals = Math.Clamp(DecimalPlaces, 0, MaxDecimalPlaces);
            string format = string.Create(CultureInfo.InvariantCulture, $"F{decimals}");
            _entry.Text = numeric.ToString(format, CultureInfo.CurrentCulture);
        }
        else
        {
            _entry.Text = string.Empty;
        }
    }

    private void UpdateStepperVisibility()
    {
        bool showButtons = ShowStepper && !IsReadOnly;
        _decrementButton.IsVisible = showButtons;
        _incrementButton.IsVisible = showButtons;
        _entry.HorizontalTextAlignment = showButtons ? TextAlignment.Center : TextAlignment.Start;
        _chrome.Container.Padding = showButtons
            ? new Thickness(Spacings.Space50, 0.0)
            : new Thickness(Spacings.Space150, 0.0);
    }

    private void UpdateStepperEnabled()
    {
        (double lower, double upper) = GetNormalizedBounds();
        bool hasStep = double.IsFinite(Step) && Math.Abs(Step) > 0.0;
        bool active = IsEnabled && ShowStepper && !IsReadOnly && hasStep;
        _decrementButton.IsEnabled =
            active && (Value is not { } decVal || (double.IsFinite(decVal) && decVal > lower));
        _incrementButton.IsEnabled =
            active && (Value is not { } incVal || (double.IsFinite(incVal) && incVal < upper));
    }

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, HasError, IsReadOnly);
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _entry,
            fallbackDescription: WkAccessibility.JoinParts(Label, Prefix, Suffix, Placeholder),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
