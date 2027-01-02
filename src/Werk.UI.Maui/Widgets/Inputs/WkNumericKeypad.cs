using System;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Touch-friendly on-screen numeric keypad for tablet, kiosk, warehouse, or PIN entry with optional masked display, decimal key, backspace, clear, and confirm button.
/// </summary>
public sealed partial class WkNumericKeypad : ContentView
{
    private const double KeyHeight = 52.0;
    private const string MaskDot = "\u2022";

    private readonly Border _displayBorder;
    private readonly WkLabel _displayLabel;
    private readonly Border _decimalOrClearBorder;
    private readonly WkLabel _decimalOrClearLabel;
    private readonly WkButton _confirmButton;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkNumericKeypad"/> class.
    /// </summary>
    public WkNumericKeypad()
    {
        _displayLabel = new WkLabel
        {
            Variant = WkLabelVariant.HeadlineMedium,
            HorizontalTextAlignment = TextAlignment.End,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.HeadTruncation,
        };
        _displayBorder = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = new Thickness(Spacings.Space200, Spacings.Space150),
            MinimumHeightRequest = 56.0,
            Content = _displayLabel,
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Grid keysGrid = new()
        {
            ColumnSpacing = Spacings.Space100,
            RowSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
            RowDefinitions = GridRowsColumns.Rows.Define(
                KeyHeight,
                KeyHeight,
                KeyHeight,
                KeyHeight
            ),
        };

        string[] digits = ["1", "2", "3", "4", "5", "6", "7", "8", "9"];
        for (int i = 0; i < digits.Length; i++)
        {
            string digit = digits[i];
            Border key = CreateKey(
                new WkLabel { Text = digit, Variant = WkLabelVariant.TitleLarge }.Center(),
                () => AppendToken(digit)
            );
            Grid.SetRow(key, i / 3);
            Grid.SetColumn(key, i % 3);
            keysGrid.Children.Add(key);
        }

        _decimalOrClearLabel = new WkLabel { Variant = WkLabelVariant.TitleLarge }.Center();
        _decimalOrClearBorder = CreateKey(_decimalOrClearLabel, OnBottomLeftPressed);
        Grid.SetRow(_decimalOrClearBorder, 3);
        Grid.SetColumn(_decimalOrClearBorder, 0);
        keysGrid.Children.Add(_decimalOrClearBorder);

        Border zeroKey = CreateKey(
            new WkLabel { Text = "0", Variant = WkLabelVariant.TitleLarge }.Center(),
            () => AppendToken("0")
        );
        Grid.SetRow(zeroKey, 3);
        Grid.SetColumn(zeroKey, 1);
        keysGrid.Children.Add(zeroKey);

        Border backspaceKey = CreateKey(
            new WkIcon
            {
                Glyph = MaterialGlyphs.Backspace,
                Size = WkSize.Medium,
                InputTransparent = true,
            }.Center(),
            OnBackspacePressed
        );
        WkAccessibility.SetSemantics(backspaceKey, WkUIStrings.Current.Backspace);
        Grid.SetRow(backspaceKey, 3);
        Grid.SetColumn(backspaceKey, 2);
        keysGrid.Children.Add(backspaceKey);

        _confirmButton = new WkButton
        {
            Text = WkUIStrings.Current.Confirm,
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Large,
            HorizontalOptions = LayoutOptions.Fill,
        };
        _confirmButton.Clicked += (_, _) => OnConfirmPressed();

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children = { _displayBorder, keysGrid, _confirmButton },
        };

        UpdateBottomLeftKey();
        UpdateDisplay();
        UpdateChromeVisibility();
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes.
    /// </summary>
    public event EventHandler<string>? ValueChanged;

    /// <summary>
    /// Occurs when the user presses the confirm button, providing the current <see cref="Value"/>.
    /// </summary>
    public event EventHandler<string>? Confirmed;

    /// <summary>
    /// Occurs when the user clears a non-empty value using the clear (<c>C</c>) key.
    /// </summary>
    public event EventHandler? Cleared;

    /// <summary>
    /// Gets or sets the string value accumulated by keypad presses.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the bottom-left key inserts the current culture's decimal separator instead of acting as a clear (<c>C</c>) key.
    /// </summary>
    [BindableProperty]
    public partial bool AllowDecimal { get; set; }

    /// <summary>
    /// Gets or sets the maximum character length accepted by the keypad. Defaults to <c>12</c>.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to <c>0</c> impose no length limit.
    /// </remarks>
    [BindableProperty]
    public partial int MaxLength { get; set; } = 12;

    /// <summary>
    /// Gets or sets a value indicating whether the display masks each character in <see cref="Value"/> with a bullet dot (<c>•</c>).
    /// </summary>
    [BindableProperty]
    public partial bool IsMasked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the numeric display box above the keypad is visible. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowDisplay { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the confirm button below the keypad is visible. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowConfirmButton { get; set; } = true;

    /// <summary>
    /// Gets or sets the text label displayed on the confirm button.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default confirm label when <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? ConfirmText { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed with <see cref="Value"/> before <see cref="Confirmed"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ConfirmCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Value):
                UpdateDisplay();
                ValueChanged?.Invoke(this, Value ?? string.Empty);
                break;
            case nameof(AllowDecimal):
                UpdateBottomLeftKey();
                break;
            case nameof(IsMasked):
                UpdateDisplay();
                break;
            case nameof(ShowDisplay):
            case nameof(ShowConfirmButton):
            case nameof(ConfirmText):
                UpdateChromeVisibility();
                break;
            case nameof(IsEnabled):
                _confirmButton.IsEnabled = IsEnabled;
                Opacity = IsEnabled ? 1.0 : StateOpacities.DisabledContent;
                break;
        }
    }

    private Border CreateKey(View content, Action onPressed)
    {
        SfEffectsView effects = WkToneResources.CreateEffectsView(content);
        effects.TouchUp += (_, _) =>
        {
            if (IsEnabled)
            {
                onPressed();
            }
        };
        Border border = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = effects,
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        _ = WkPointerState.AttachHoverBackground(border, () => IsEnabled);
        return border;
    }

    private void AppendToken(string token)
    {
        string current = Value ?? string.Empty;
        int limit = MaxLength > 0 ? MaxLength : int.MaxValue;
        if (current.Length >= limit)
        {
            return;
        }

        string sep = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        if (string.Equals(token, sep, StringComparison.Ordinal))
        {
            if (current.Contains(sep, StringComparison.Ordinal))
            {
                return;
            }

            Value = current.Length == 0 ? $"0{sep}" : current + sep;
            return;
        }

        Value = current + token;
    }

    private void OnBottomLeftPressed()
    {
        if (AllowDecimal)
        {
            AppendToken(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
        }
        else if (!string.IsNullOrEmpty(Value))
        {
            Value = string.Empty;
            Cleared?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnBackspacePressed()
    {
        string current = Value ?? string.Empty;
        if (current.Length > 0)
        {
            Value = current[..^1];
        }
    }

    private void OnConfirmPressed()
    {
        if (!IsEnabled)
        {
            return;
        }

        string val = Value ?? string.Empty;
        ConfirmCommand.TryExecute(val);
        Confirmed?.Invoke(this, val);
    }

    private void UpdateBottomLeftKey()
    {
        if (AllowDecimal)
        {
            _decimalOrClearLabel.Text = CultureInfo
                .CurrentCulture
                .NumberFormat
                .NumberDecimalSeparator;
            WkAccessibility.SetSemantics(
                _decimalOrClearBorder,
                CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator
            );
        }
        else
        {
            _decimalOrClearLabel.Text = "C";
            WkAccessibility.SetSemantics(_decimalOrClearBorder, WkUIStrings.Current.ClearInput);
        }
    }

    private void UpdateDisplay()
    {
        string current = Value ?? string.Empty;
        _displayLabel.Text = IsMasked ? new string(MaskDot[0], current.Length) : current;
    }

    private void UpdateChromeVisibility()
    {
        _displayBorder.IsVisible = ShowDisplay;
        _confirmButton.IsVisible = ShowConfirmButton;
        _confirmButton.Text = string.IsNullOrWhiteSpace(ConfirmText)
            ? WkUIStrings.Current.Confirm
            : ConfirmText;
    }
}
