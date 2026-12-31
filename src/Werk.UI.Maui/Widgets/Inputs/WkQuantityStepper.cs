using System;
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

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Compact inline pill stepper (<c>− 3 +</c>) sized to fit inside <see cref="Layout.WkListRow"/> trailing slots or <see cref="Layout.WkDataTable"/> cells.
/// Use <see cref="WkNumericField"/> for full form fields with labels, decimals, and direct text entry.
/// </summary>
public sealed partial class WkQuantityStepper : ContentView
{
    private const double SmallValueMinWidth = 26.0;
    private const double MediumValueMinWidth = 32.0;
    private const double LargeValueMinWidth = 40.0;

    private readonly Border _container;
    private readonly WkIconButton _decrementButton;
    private readonly WkLabel _valueLabel;
    private readonly WkIconButton _incrementButton;

    /// <summary>
    /// Initializes a new instance of <see cref="WkQuantityStepper"/>.
    /// </summary>
    public WkQuantityStepper()
    {
        _decrementButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Remove,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Default,
            CornerRadius = new CornerRadius(CornerRadii.Full),
        };
        WkAccessibility.SetSemantics(_decrementButton, WkUIStrings.Current.Decrease);
        _decrementButton.Clicked += (_, _) => StepBy(-Math.Max(1, Math.Abs(Step)));

        _valueLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelLarge,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            MaxLines = 1,
        }.CenterVertical();

        _incrementButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Add,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Default,
            CornerRadius = new CornerRadius(CornerRadii.Full),
        };
        WkAccessibility.SetSemantics(_incrementButton, WkUIStrings.Current.Increase);
        _incrementButton.Clicked += (_, _) => StepBy(Math.Max(1, Math.Abs(Step)));

        _container = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = new Thickness(Spacings.Space25, 0.0),
            HorizontalOptions = LayoutOptions.Start,
            Content = new HorizontalStackLayout
            {
                Spacing = Spacings.Space25,
                VerticalOptions = LayoutOptions.Center,
                Children = { _decrementButton, _valueLabel, _incrementButton },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Content = _container;
        ApplySize();
        UpdateDisplay();
    }

    /// <summary>
    /// Occurs whenever <see cref="Value"/> changes to a clamped value.
    /// </summary>
    public event EventHandler<int>? ValueChanged;

    /// <summary>
    /// Gets or sets the current integer quantity.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and is clamped between the effective minimum and maximum bounds.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int Value { get; set; }

    /// <summary>
    /// Gets or sets the lower bound for <see cref="Value"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>0</c>. If greater than <see cref="Maximum"/>, the two values are swapped internally when clamping.
    /// </remarks>
    [BindableProperty]
    public partial int Minimum { get; set; }

    /// <summary>
    /// Gets or sets the upper bound for <see cref="Value"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>999</c>. If less than <see cref="Minimum"/>, the two values are swapped internally when clamping.
    /// </remarks>
    [BindableProperty]
    public partial int Maximum { get; set; } = 999;

    /// <summary>
    /// Gets or sets the increment magnitude applied when tapping the decrement or increment button.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>1</c>. Zero or negative values use a minimum magnitude of <c>1</c>.
    /// </remarks>
    [BindableProperty]
    public partial int Step { get; set; } = 1;

    /// <summary>
    /// Gets or sets the visual size preset controlling button dimensions, label typography, and minimum value width.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the numeric format string used to display <see cref="Value"/> in <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"0"</c>. Blank or invalid format strings fall back to <c>"0"</c>.
    /// </remarks>
    [BindableProperty]
    public partial string Format { get; set; } = "0";

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Value):
            {
                int clamped = Clamp(Value);
                if (clamped != Value)
                {
                    Value = clamped;
                    return;
                }

                UpdateDisplay();
                ValueChanged?.Invoke(this, Value);
                break;
            }
            case nameof(Minimum):
            case nameof(Maximum):
            {
                int clamped = Clamp(Value);
                if (clamped != Value)
                {
                    Value = clamped;
                }
                else
                {
                    UpdateDisplay();
                }

                break;
            }
            case nameof(Step):
            case nameof(Format):
            case nameof(IsEnabled):
                UpdateDisplay();
                break;
            case nameof(Size):
                ApplySize();
                break;
        }
    }

    private int Clamp(int candidate)
    {
        int lo = Minimum <= Maximum ? Minimum : Maximum;
        int hi = Minimum <= Maximum ? Maximum : Minimum;
        return Math.Clamp(candidate, lo, hi);
    }

    private void StepBy(int delta)
    {
        if (!IsEnabled)
        {
            return;
        }

        long next = (long)Value + delta;
        int lo = Minimum <= Maximum ? Minimum : Maximum;
        int hi = Minimum <= Maximum ? Maximum : Minimum;
        Value = (int)Math.Clamp(next, lo, hi);
    }

    private void ApplySize()
    {
        (WkSize buttonSize, double valueMinWidth, WkLabelVariant labelVariant) = Size switch
        {
            WkSize.Small => (WkSize.Small, SmallValueMinWidth, WkLabelVariant.LabelMedium),
            WkSize.Large => (WkSize.Large, LargeValueMinWidth, WkLabelVariant.TitleMedium),
            _ => (WkSize.Medium, MediumValueMinWidth, WkLabelVariant.LabelLarge),
        };
        _decrementButton.Size = buttonSize;
        _incrementButton.Size = buttonSize;
        _valueLabel.MinimumWidthRequest = valueMinWidth;
        _valueLabel.Variant = labelVariant;
    }

    private void UpdateDisplay()
    {
        int lo = Minimum <= Maximum ? Minimum : Maximum;
        int hi = Minimum <= Maximum ? Maximum : Minimum;
        string fmt = string.IsNullOrWhiteSpace(Format) ? "0" : Format;
        try
        {
            _valueLabel.Text = Value.ToString(fmt, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            _valueLabel.Text = Value.ToString("0", CultureInfo.CurrentCulture);
        }

        _valueLabel.IsEnabled = IsEnabled;
        _decrementButton.IsEnabled = IsEnabled && Value > lo;
        _incrementButton.IsEnabled = IsEnabled && Value < hi;
        WkToneResources.SetDynamicBackground(
            _container,
            IsEnabled ? ColorKeys.SurfaceContainerLowest : ColorKeys.OnSurfaceDisabledSubtle
        );
        WkToneResources.SetDynamicStroke(
            _container,
            IsEnabled ? ColorKeys.OutlineVariant : ColorKeys.OutlineDisabled
        );
    }
}
