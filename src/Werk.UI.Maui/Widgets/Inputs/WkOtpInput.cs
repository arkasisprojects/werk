using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Segmented one-time-password (OTP) or PIN input rendering fixed-length rounded character cells backed by a single hidden <see cref="WkBorderlessEntry"/>.
/// Supports numeric filtering, masked dot display, completion callbacks, and validation messaging; use <see cref="WkTextField"/> for standard single-line text.
/// </summary>
public sealed partial class WkOtpInput : ContentView
{
    private const int MinLength = 2;
    private const int MaxLength = 10;
    private const int DefaultLength = 6;
    private const double CellWidth = 44.0;
    private const double CellHeight = 48.0;
    private const double CaretWidth = 2.0;
    private const double CaretHeight = 20.0;
    private const double HiddenEntryOpacity = 0.01;
    private const double HiddenEntrySize = 1.0;
    private const string MaskGlyph = "\u2022";

    private readonly WkLabel _headerLabel;
    private readonly WkBorderlessEntry _entry;
    private readonly HorizontalStackLayout _cellsRow;
    private readonly WkLabel _assistiveLabel;
    private readonly List<OtpCell> _cells = [];
    private readonly WkPointerState _pointer;
    private string _requestedValue = string.Empty;
    private bool _syncingText;

    /// <summary>
    /// Initializes a new instance of <see cref="WkOtpInput"/> with default cell count and numeric filtering.
    /// </summary>
    public WkOtpInput()
    {
        _entry = new WkBorderlessEntry
        {
            Opacity = HiddenEntryOpacity,
            WidthRequest = HiddenEntrySize,
            HeightRequest = HiddenEntrySize,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false,
            Keyboard = Keyboard.Numeric,
        };
        _entry.TextChanged += OnEntryTextChanged;
        _entry.Focused += OnEntryFocusChanged;
        _entry.Unfocused += OnEntryFocusChanged;

        _cellsRow = new HorizontalStackLayout
        {
            Spacing = Spacings.Space100,
            HorizontalOptions = LayoutOptions.Start,
        };
        TapGestureRecognizer tapGesture = new();
        tapGesture.Tapped += (_, _) => FocusInput();
        _cellsRow.GestureRecognizers.Add(tapGesture);

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new WkLabel { Variant = WkLabelVariant.LabelLarge }
                    .IsVisible(false)
                    .Assign(out _headerLabel),
                new Grid { Children = { _entry, _cellsRow } },
                new WkLabel { Variant = WkLabelVariant.BodySmall }
                    .Margins(left: Spacings.Space50)
                    .IsVisible(false)
                    .Assign(out _assistiveLabel),
            },
        };

        _pointer = new(_cellsRow, RefreshCellsVisualState);
        Loaded += OnOtpLoaded;
        RebuildCells();
        UpdateSupportingText();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the sanitized <see cref="Value"/> changes due to user text input.
    /// </summary>
    /// <remarks>
    /// Programmatic updates to <see cref="Value"/>, <see cref="Length"/>, or <see cref="IsNumericOnly"/> do not raise this event.
    /// </remarks>
    public event EventHandler<string>? ValueChanged;

    /// <summary>
    /// Occurs when user text input fills all <see cref="Length"/> cells.
    /// </summary>
    /// <remarks>
    /// The event argument is the sanitized code. Programmatic assignments to <see cref="Value"/> do not raise this event.
    /// </remarks>
    public event EventHandler<string>? Completed;

    /// <summary>
    /// Gets or sets the optional header label displayed above the character cells.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the current code value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Values are sanitized to match <see cref="Length"/> and <see cref="IsNumericOnly"/> once loaded and on user input.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of character cells rendered.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>6</c> and is clamped to the inclusive range <c>[2, 10]</c>.
    /// </remarks>
    [BindableProperty]
    public partial int Length { get; set; } = DefaultLength;

    /// <summary>
    /// Gets or sets a value indicating whether input is restricted to ASCII digits (<c>'0'</c>–<c>'9'</c>).
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. Switches the underlying entry keyboard between <see cref="Keyboard.Numeric"/> and <see cref="Keyboard.Plain"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsNumericOnly { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether entered characters are rendered as bullet glyphs (<c>•</c>) instead of plain text.
    /// </summary>
    [BindableProperty]
    public partial bool IsMasked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the control prevents editing and tap-to-focus while remaining visually distinct from the disabled state.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the cells when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the cells when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cells display error border styling and show <see cref="ErrorText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets the command executed when user text input fills all <see cref="Length"/> cells.
    /// </summary>
    /// <remarks>
    /// Receives <see cref="CompletedCommandParameter"/> when set, or the sanitized code otherwise.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? CompletedCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="CompletedCommand"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, the sanitized code string is passed instead.
    /// </remarks>
    [BindableProperty]
    public partial object? CompletedCommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _headerLabel.Text = Label ?? string.Empty;
                _headerLabel.IsVisible = !string.IsNullOrWhiteSpace(Label);
                UpdateAccessibility();
                break;
            case nameof(Value):
                if (_syncingText)
                {
                    break;
                }

                _requestedValue = Value ?? string.Empty;
                if (!IsLoaded)
                {
                    RefreshCellsVisualState();
                    UpdateAccessibility();
                    break;
                }

                ApplySanitizedValue(Value, fireEvents: false);
                break;
            case nameof(Length):
            {
                int clamped = Math.Clamp(Length, MinLength, MaxLength);
                if (clamped != Length)
                {
                    Length = clamped;
                    break;
                }

                RebuildCells();
                if (IsLoaded)
                {
                    ApplySanitizedValue(Value, fireEvents: false);
                }
                else
                {
                    RefreshCellsVisualState();
                }

                UpdateAccessibility();
                break;
            }
            case nameof(IsNumericOnly):
                _entry.Keyboard = IsNumericOnly ? Keyboard.Numeric : Keyboard.Plain;
                if (IsLoaded)
                {
                    ApplySanitizedValue(Value, fireEvents: false);
                }
                else
                {
                    RefreshCellsVisualState();
                }

                break;
            case nameof(IsMasked):
                RefreshCellsVisualState();
                break;
            case nameof(IsReadOnly):
                _entry.IsReadOnly = IsReadOnly;
                if (IsReadOnly)
                {
                    _pointer.Reset();
                }

                RefreshCellsVisualState();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateSupportingText();
                RefreshCellsVisualState();
                UpdateAccessibility();
                break;
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                _entry.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    _pointer.Reset();
                }

                RefreshCellsVisualState();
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

    private string Sanitize(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        int maxLength = Math.Clamp(Length, MinLength, MaxLength);
        if (!IsNumericOnly)
        {
            return raw.Length <= maxLength ? raw : raw[..maxLength];
        }

        StringBuilder builder = new(Math.Min(raw.Length, maxLength));
        for (int i = 0; i < raw.Length && builder.Length < maxLength; i++)
        {
            char ch = raw[i];
            if (char.IsAsciiDigit(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    private void RebuildCells()
    {
        _cellsRow.Children.Clear();
        _cells.Clear();

        int count = Math.Clamp(Length, MinLength, MaxLength);
        for (int i = 0; i < count; i++)
        {
            Border strokeBorder = new()
            {
                InputTransparent = true,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
            };
            WkLabel charLabel = new()
            {
                Variant = WkLabelVariant.HeadlineSmall,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                InputTransparent = true,
            };
            BoxView caret = new()
            {
                WidthRequest = CaretWidth,
                HeightRequest = CaretHeight,
                IsVisible = false,
                InputTransparent = true,
            };
            caret.SetDynamicResource(BoxView.ColorProperty, ColorKeys.Primary);

            Grid cell = new()
            {
                WidthRequest = CellWidth,
                HeightRequest = CellHeight,
                Children = { strokeBorder, charLabel.Center(), caret.Center() },
            };
            WkAccessibility.SetDecorative(cell);

            _cells.Add(new(strokeBorder, charLabel, caret));
            _cellsRow.Children.Add(cell);
        }

        RefreshCellsVisualState();
    }

    private void FocusInput()
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        _ = _entry.Focus();
        _entry.CursorPosition = _entry.Text?.Length ?? 0;
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingText)
        {
            return;
        }

        ApplySanitizedValue(e.NewTextValue, fireEvents: true);
    }

    private void OnOtpLoaded(object? sender, EventArgs e)
    {
        ApplySanitizedValue(_requestedValue, fireEvents: false);
    }

    private void OnEntryFocusChanged(object? sender, FocusEventArgs e)
    {
        RefreshCellsVisualState();
    }

    private void ApplySanitizedValue(string? raw, bool fireEvents)
    {
        string sanitized = Sanitize(raw);
        string previousValue = Value ?? string.Empty;
        bool valueChanged = !string.Equals(previousValue, sanitized, StringComparison.Ordinal);

        using (new WkSyncScope(ref _syncingText))
        {
            _requestedValue = sanitized;
            if (!string.Equals(_entry.Text ?? string.Empty, sanitized, StringComparison.Ordinal))
            {
                _entry.Text = sanitized;
            }

            _entry.CursorPosition = sanitized.Length;

            if (valueChanged)
            {
                Value = sanitized;
            }
        }

        RefreshCellsVisualState();
        UpdateAccessibility();

        if (!fireEvents || !valueChanged)
        {
            return;
        }

        ValueChanged?.Invoke(this, sanitized);
        int targetLength = Math.Clamp(Length, MinLength, MaxLength);
        if (sanitized.Length == targetLength)
        {
            Completed?.Invoke(this, sanitized);
            object parameter = CompletedCommandParameter ?? sanitized;
            CompletedCommand.TryExecute(parameter);
        }
    }

    private void RefreshCellsVisualState()
    {
        string current = IsLoaded ? (Value ?? string.Empty) : Sanitize(Value);
        int count = _cells.Count;
        bool isFocused = _entry.IsFocused && IsEnabled && !IsReadOnly;
        int activeIndex = Math.Min(current.Length, Math.Max(0, count - 1));

        for (int i = 0; i < count; i++)
        {
            OtpCell cell = _cells[i];
            bool hasChar = i < current.Length;
            bool isActive = isFocused && i == activeIndex;
            bool showCaret = isActive && !hasChar;

            cell.Label.Text = hasChar
                ? (IsMasked ? MaskGlyph : current[i].ToString())
                : string.Empty;
            cell.Label.IsEnabled = IsEnabled;
            cell.Caret.IsVisible = showCaret;

            if (!IsEnabled)
            {
                WkToneResources.SetDynamicBackground(
                    cell.Border,
                    ColorKeys.OnSurfaceDisabledSubtle
                );
                WkToneResources.SetDynamicStroke(cell.Border, ColorKeys.OutlineDisabled);
                continue;
            }

            WkToneResources.SetDynamicBackground(
                cell.Border,
                IsReadOnly ? ColorKeys.SurfaceContainerLow : ColorKeys.SurfaceContainerLowest
            );

            if (HasError)
            {
                WkToneResources.SetDynamicStroke(
                    cell.Border,
                    ColorKeys.Error,
                    isActive ? ControlSizes.StrokeMedium : ControlSizes.StrokeThin
                );
            }
            else if (isActive)
            {
                WkToneResources.SetDynamicStroke(
                    cell.Border,
                    ColorKeys.Primary,
                    ControlSizes.StrokeMedium
                );
            }
            else
            {
                WkToneResources.SetDynamicStroke(
                    cell.Border,
                    _pointer.IsHovered && !IsReadOnly ? ColorKeys.Outline : ColorKeys.OutlineVariant
                );
            }
        }
    }

    private void UpdateSupportingText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }

    private void UpdateAccessibility()
    {
        string current = IsLoaded ? (Value ?? string.Empty) : Sanitize(Value);
        WkAccessibility.ForwardSemantics(
            this,
            _entry,
            fallbackDescription: WkAccessibility.JoinParts(
                Label,
                WkUIStrings.Format(
                    WkUIStrings.Current.OtpCharactersFormat,
                    current.Length,
                    Math.Clamp(Length, MinLength, MaxLength)
                )
            ),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
