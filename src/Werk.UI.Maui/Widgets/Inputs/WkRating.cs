using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Interactive or read-only star rating control supporting whole or half steps, hover preview, clearing, and validation messaging.
/// Use <see cref="WkSlider"/> for continuous numeric scales and <see cref="WkNumericField"/> for exact keyboard entry.
/// </summary>
public sealed partial class WkRating : ContentView
{
    private const int MinMaxRating = 1;
    private const int MaxMaxRating = 10;
    private const int DefaultMaxRating = 5;
    private const double ComparisonEpsilon = 1e-6;
    private const double SmallHitSize = 28.0;
    private const double MediumHitSize = 36.0;
    private const double LargeHitSize = 44.0;

    private readonly Grid _headerRow;
    private readonly WkLabel _headerLabel;
    private readonly WkLabel _valueLabel;
    private readonly HorizontalStackLayout _starsRow;
    private readonly WkLabel _assistiveLabel;
    private readonly List<(WkIcon Empty, WkIcon Filled, RectangleGeometry HalfClip)> _starIcons =
    [];
    private double? _hoverPreviewValue;
    private double _requestedValue;
    private bool _syncingValue;

    /// <summary>
    /// Initializes a new instance of <see cref="WkRating"/> with five stars and default warning tone.
    /// </summary>
    public WkRating()
    {
        _starsRow = new HorizontalStackLayout
        {
            Spacing = Spacings.Space50,
            HorizontalOptions = LayoutOptions.Start,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Auto,
                        GridLength.Auto
                    ),
                    HorizontalOptions = LayoutOptions.Start,
                    Children =
                    {
                        new WkLabel { Variant = WkLabelVariant.LabelLarge }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _headerLabel)
                            .Column(0),
                        new WkLabel { Variant = WkLabelVariant.LabelLarge, Tone = WkTone.Muted }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _valueLabel)
                            .Column(1),
                    },
                }.Assign(out _headerRow),
                _starsRow,
                new WkLabel { Variant = WkLabelVariant.BodySmall }
                    .Margins(left: Spacings.Space50)
                    .IsVisible(false)
                    .Assign(out _assistiveLabel),
            },
        };

        Loaded += OnRatingLoaded;
        Unloaded += (_, _) => ClearHoverPreview();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                ClearHoverPreview();
            }
        };
        RebuildStars();
        UpdateHeaderVisibility();
        UpdateSupportingText();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes to a normalized value while loaded.
    /// </summary>
    public event EventHandler<double>? ValueChanged;

    /// <summary>
    /// Gets or sets the optional label displayed above the star row.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the current rating value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Once loaded, non-finite values normalize to <c>0</c>, and finite values are clamped to <c>[0, MaxRating]</c> and rounded away from zero to the nearest <c>0.5</c> (when <see cref="AllowHalfSteps"/> is <see langword="true"/>) or whole integer.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial double Value { get; set; }

    /// <summary>
    /// Gets or sets the total number of stars displayed.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>5</c> and is clamped to the inclusive range <c>[1, 10]</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MaxRating { get; set; } = DefaultMaxRating;

    /// <summary>
    /// Gets or sets a value indicating whether half-star increments are allowed for display, hover preview, and tap selection.
    /// </summary>
    [BindableProperty]
    public partial bool AllowHalfSteps { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether tapping the position matching the current <see cref="Value"/> resets it to <c>0</c>.
    /// </summary>
    [BindableProperty]
    public partial bool AllowClear { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether interaction and hover preview are disabled while retaining non-disabled visual styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a numeric readout (<c>"value / max"</c>) is displayed in the header row.
    /// </summary>
    [BindableProperty]
    public partial bool ShowValue { get; set; }

    /// <summary>
    /// Gets or sets the size preset controlling star icon and interactive hit-target dimensions.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkSize.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the color tone applied to filled stars when enabled.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Warning"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Warning;

    /// <summary>
    /// Gets or sets optional helper text displayed below the stars when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the stars when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="ErrorText"/> is displayed in place of <see cref="HelperText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when a star is tapped while interactive.
    /// </summary>
    /// <remarks>
    /// Receives <see cref="CommandParameter"/> when set, or the resulting <see cref="Value"/> otherwise.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="Command"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, the resulting <see cref="Value"/> is passed instead.
    /// </remarks>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _headerLabel.Text = Label ?? string.Empty;
                _headerLabel.IsVisible = !string.IsNullOrWhiteSpace(Label);
                UpdateHeaderVisibility();
                UpdateAccessibility();
                break;
            case nameof(Value):
            {
                if (_syncingValue)
                {
                    break;
                }

                _requestedValue = Value;
                if (!IsLoaded)
                {
                    RefreshStars();
                    UpdateValueDisplay();
                    UpdateAccessibility();
                    break;
                }

                double normalized = NormalizeValue(Value);
                if (Math.Abs(normalized - Value) > ComparisonEpsilon)
                {
                    Value = normalized;
                    break;
                }

                RefreshStars();
                UpdateValueDisplay();
                UpdateAccessibility();
                ValueChanged?.Invoke(this, Value);
                break;
            }
            case nameof(MaxRating):
            {
                int clamped = Math.Clamp(MaxRating, MinMaxRating, MaxMaxRating);
                if (clamped != MaxRating)
                {
                    MaxRating = clamped;
                    break;
                }

                if (IsLoaded)
                {
                    ReconcileValue(fireEvent: true);
                }

                RebuildStars();
                UpdateValueDisplay();
                UpdateAccessibility();
                break;
            }
            case nameof(AllowHalfSteps):
                if (IsLoaded)
                {
                    ReconcileValue(fireEvent: true);
                }

                RefreshStars();
                UpdateValueDisplay();
                break;
            case nameof(ShowValue):
                UpdateHeaderVisibility();
                UpdateValueDisplay();
                break;
            case nameof(IsReadOnly):
                _hoverPreviewValue = null;
                RebuildStars();
                break;
            case nameof(Size):
                RebuildStars();
                break;
            case nameof(Tone):
                RefreshStars();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateSupportingText();
                UpdateAccessibility();
                break;
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _valueLabel.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    _hoverPreviewValue = null;
                }

                RefreshStars();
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

    private double NormalizeValue(double raw)
    {
        if (!double.IsFinite(raw))
        {
            return 0.0;
        }

        int max = Math.Clamp(MaxRating, MinMaxRating, MaxMaxRating);
        double clamped = Math.Clamp(raw, 0.0, max);
        return AllowHalfSteps
            ? Math.Round(clamped * 2.0, MidpointRounding.AwayFromZero) / 2.0
            : Math.Round(clamped, MidpointRounding.AwayFromZero);
    }

    private void OnRatingLoaded(object? sender, EventArgs e)
    {
        ReconcileValue(fireEvent: false);
        RefreshStars();
        UpdateValueDisplay();
        UpdateAccessibility();
    }

    private void ReconcileValue(bool fireEvent)
    {
        double normalized = NormalizeValue(_requestedValue);
        bool changed = Math.Abs(normalized - Value) > ComparisonEpsilon;
        _requestedValue = normalized;
        if (!changed)
        {
            return;
        }

        using (new WkSyncScope(ref _syncingValue))
        {
            Value = normalized;
        }

        if (fireEvent)
        {
            ValueChanged?.Invoke(this, Value);
        }
    }

    private double ResolveIconSize()
    {
        return Size switch
        {
            WkSize.Small => ControlSizes.IconSmall,
            WkSize.Large => ControlSizes.IconLarge,
            _ => ControlSizes.IconMedium,
        };
    }

    private double ResolveHitSize()
    {
        double iconSize = ResolveIconSize();
        return IsReadOnly
            ? iconSize
            : Size switch
            {
                WkSize.Small => SmallHitSize,
                WkSize.Large => LargeHitSize,
                _ => MediumHitSize,
            };
    }

    private double ResolveRatingFromPosition(int index, double? x, double cellWidth)
    {
        return AllowHalfSteps && x is double posX && cellWidth > 0.0 && posX < cellWidth * 0.5
            ? index + 0.5
            : index + 1.0;
    }

    private void RebuildStars()
    {
        _starsRow.Children.Clear();
        _starIcons.Clear();

        int count = Math.Clamp(MaxRating, MinMaxRating, MaxMaxRating);
        double iconSize = ResolveIconSize();
        double hitSize = ResolveHitSize();

        for (int i = 0; i < count; i++)
        {
            int capturedIndex = i;
            WkIcon emptyIcon = new()
            {
                Glyph = MaterialGlyphs.Star,
                Filled = false,
                Size = Size,
                WidthRequest = iconSize,
                HeightRequest = iconSize,
                CustomColorKey = IsEnabled ? ColorKeys.Outline : ColorKeys.OnSurfaceDisabled,
                InputTransparent = true,
            };
            RectangleGeometry halfClip = new(new Rect(0.0, 0.0, iconSize * 0.5, iconSize));
            WkIcon filledIcon = new()
            {
                Glyph = MaterialGlyphs.Star,
                Filled = true,
                Size = Size,
                WidthRequest = iconSize,
                HeightRequest = iconSize,
                Tone = Tone,
                InputTransparent = true,
                IsVisible = false,
            };
            Grid cell = new()
            {
                WidthRequest = hitSize,
                HeightRequest = hitSize,
                Children = { emptyIcon.Center(), filledIcon.Center() },
            };

            if (!IsReadOnly)
            {
                TapGestureRecognizer tap = new();
                tap.Tapped += (_, e) =>
                {
                    if (!IsEnabled || IsReadOnly)
                    {
                        return;
                    }

                    Point? pos = e.GetPosition(cell);
                    double next = ResolveRatingFromPosition(capturedIndex, pos?.X, cell.Width);
                    if (AllowClear && Math.Abs(next - Value) <= ComparisonEpsilon)
                    {
                        next = 0.0;
                    }

                    Value = next;
                    object parameter = CommandParameter ?? Value;
                    Command.TryExecute(parameter);
                };
                cell.GestureRecognizers.Add(tap);

                PointerGestureRecognizer pointer = new();
                pointer.PointerEntered += (_, e) =>
                    UpdateHoverPreview(capturedIndex, e.GetPosition(cell), cell.Width);
                pointer.PointerMoved += (_, e) =>
                    UpdateHoverPreview(capturedIndex, e.GetPosition(cell), cell.Width);
                pointer.PointerExited += (_, _) => ClearHoverPreview();
                cell.GestureRecognizers.Add(pointer);
            }

            WkAccessibility.SetDecorative(cell);
            _starIcons.Add((emptyIcon, filledIcon, halfClip));
            _starsRow.Children.Add(cell);
        }

        RefreshStars();
        UpdateValueDisplay();
    }

    private void UpdateHoverPreview(int index, Point? pos, double cellWidth)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        double preview = ResolveRatingFromPosition(index, pos?.X, cellWidth);
        if (
            _hoverPreviewValue is not double current
            || Math.Abs(current - preview) > ComparisonEpsilon
        )
        {
            _hoverPreviewValue = preview;
            RefreshStars();
        }
    }

    private void ClearHoverPreview()
    {
        if (_hoverPreviewValue is null)
        {
            return;
        }

        _hoverPreviewValue = null;
        RefreshStars();
    }

    private void RefreshStars()
    {
        double activeValue =
            _hoverPreviewValue is double preview && IsEnabled && !IsReadOnly ? preview : Value;

        for (int i = 0; i < _starIcons.Count; i++)
        {
            (WkIcon emptyIcon, WkIcon filledIcon, RectangleGeometry halfClip) = _starIcons[i];
            emptyIcon.IsEnabled = IsEnabled;
            emptyIcon.CustomColorKey = IsEnabled ? ColorKeys.Outline : ColorKeys.OnSurfaceDisabled;
            filledIcon.IsEnabled = IsEnabled;
            filledIcon.CustomColorKey = IsEnabled ? null : ColorKeys.OnSurfaceDisabled;
            filledIcon.Tone = Tone;

            double delta = activeValue - i;
            if (delta >= 1.0 - ComparisonEpsilon)
            {
                filledIcon.Clip = null;
                filledIcon.IsVisible = true;
            }
            else if (AllowHalfSteps && delta >= 0.5 - ComparisonEpsilon)
            {
                filledIcon.Clip = halfClip;
                filledIcon.IsVisible = true;
            }
            else
            {
                filledIcon.Clip = null;
                filledIcon.IsVisible = false;
            }
        }
    }

    private void UpdateValueDisplay()
    {
        int max = Math.Clamp(MaxRating, MinMaxRating, MaxMaxRating);
        string formatted = AllowHalfSteps
            ? Value.ToString("0.#", CultureInfo.CurrentCulture)
            : Value.ToString("0", CultureInfo.CurrentCulture);
        _valueLabel.Text = $"{formatted} / {max}";
    }

    private void UpdateHeaderVisibility()
    {
        _valueLabel.IsVisible = ShowValue;
        _headerRow.IsVisible = _headerLabel.IsVisible || ShowValue;
    }

    private void UpdateSupportingText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }

    private void UpdateAccessibility()
    {
        int max = Math.Clamp(MaxRating, MinMaxRating, MaxMaxRating);
        WkAccessibility.ForwardSemantics(
            this,
            _starsRow,
            fallbackDescription: WkAccessibility.JoinParts(
                Label,
                WkUIStrings.Format(
                    WkUIStrings.Current.RatingOutOfFormat,
                    Value.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture),
                    max
                )
            ),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
