using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Form color input field displaying a live swatch preview and hex value that opens a modal swatch palette and optional custom hex editor.
/// Use <see cref="WkSelectField"/> when selecting from named color presets or <see cref="WkTextField"/> for raw unvalidated text.
/// </summary>
public sealed partial class WkColorPicker : ContentView
{
    private const double PreviewSwatchSize = 22.0;
    private const double PopupSwatchSize = 36.0;
    private const int SwatchColumns = 6;
    private const int ShortHexDigitLength = 3;
    private const int HexDigitLength = 6;
    private const int MaxHexInputLength = 12;
    private const double LightLuminanceThreshold = 0.179;

    private static readonly Color[] _defaultPalette =
    [
        Color.FromRgb(0x25, 0x64, 0x89),
        Color.FromRgb(0x0D, 0x94, 0x88),
        Color.FromRgb(0x10, 0xB9, 0x81),
        Color.FromRgb(0x2E, 0x7D, 0x32),
        Color.FromRgb(0xD9, 0x77, 0x06),
        Color.FromRgb(0xEA, 0x58, 0x0C),
        Color.FromRgb(0xF9, 0x70, 0x66),
        Color.FromRgb(0xDC, 0x26, 0x26),
        Color.FromRgb(0x9F, 0x12, 0x39),
        Color.FromRgb(0x7C, 0x3A, 0xED),
        Color.FromRgb(0x4F, 0x46, 0xE5),
        Color.FromRgb(0x47, 0x55, 0x69),
        Color.FromRgb(0xF8, 0xFA, 0xFC),
        Color.FromRgb(0xE2, 0xE8, 0xF0),
        Color.FromRgb(0x94, 0xA3, 0xB8),
        Color.FromRgb(0x64, 0x74, 0x8B),
        Color.FromRgb(0x33, 0x41, 0x55),
        Color.FromRgb(0x0F, 0x17, 0x2A),
    ];

    private readonly Border _previewSwatch;
    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;
    private readonly WkCollectionSubscription _paletteSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkColorPicker"/> class.
    /// </summary>
    public WkColorPicker()
    {
        _previewSwatch = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
            },
        }
            .Size(PreviewSwatchSize)
            .Padding(0)
            .CenterVertical();
        WkAccessibility.SetDecorative(_previewSwatch);

        _shell = new(
            this,
            MaterialGlyphs.Palette,
            onTapped: () => IsPickerOpen = true,
            onClear: null,
            leadingContent: _previewSwatch
        );

        _popupHost = WkPopupHost.CreatePicker(
            this,
            _shell,
            () => IsPickerOpen,
            value => IsPickerOpen = value,
            BuildPopupContent
        );
        _paletteSubscription = new(this, RefreshOpenPopup);

        Content = _shell;

        UpdatePreview();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs when <see cref="SelectedColor"/> changes, providing the effective selected <see cref="Color"/>.
    /// </summary>
    public event EventHandler<Color>? ColorChanged;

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
    /// Gets or sets the currently selected color.
    /// </summary>
    /// <remarks>
    /// Defaults to the active primary theme color. Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(
        DefaultBindingMode = BindingMode.TwoWay,
        DefaultValueCreatorMethodName = nameof(CreateDefaultSelectedColor)
    )]
    public partial Color SelectedColor { get; set; }

    /// <summary>
    /// Gets or sets the swatch palette shown in the picker popup.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or empty, a built-in 18-color palette is displayed.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<Color>? Palette { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the popup displays a hex input accepting <c>#RGB</c> and <c>#RRGGBB</c> values. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool AllowCustomHex { get; set; } = true;

    /// <summary>
    /// Gets or sets the validation message displayed when custom hex input cannot be parsed.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default invalid hex color message when <see langword="null"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? InvalidHexText { get; set; }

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
    /// Gets or sets a value indicating whether the color palette popup is currently open.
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
            case nameof(SelectedColor):
            {
                Color effective = SelectedColor ?? CreateDefaultColor();
                UpdatePreview();
                RefreshOpenPopup();
                ColorChanged?.Invoke(this, effective);
                break;
            }
            case nameof(Palette):
                _paletteSubscription.Set(Palette);
                RefreshOpenPopup();
                break;
            case nameof(AllowCustomHex):
                RefreshOpenPopup();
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

    private static Color CreateDefaultSelectedColor(BindableObject bindable)
    {
        return CreateDefaultColor();
    }

    private static Color CreateDefaultColor()
    {
        return WkToneResources.ResolveColor(ColorKeys.Primary, WkColorPalette.DefaultLight.Primary);
    }

    private static string FormatHex(Color color)
    {
        (byte r, byte g, byte b) = ToRgbBytes(color);
        return string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");
    }

    private static bool TryParseHexColor(string? input, out Color color)
    {
        color = Colors.Transparent;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        ReadOnlySpan<char> span = input.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#')
        {
            span = span[1..];
        }

        if (
            (span.Length != ShortHexDigitLength && span.Length != HexDigitLength)
            || !uint.TryParse(
                span,
                NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture,
                out uint hex
            )
        )
        {
            return false;
        }

        if (span.Length == ShortHexDigitLength)
        {
            color = Color.FromRgb(
                (byte)(((hex >> 8) & 0xF) * 17),
                (byte)(((hex >> 4) & 0xF) * 17),
                (byte)((hex & 0xF) * 17)
            );
            return true;
        }

        color = Color.FromRgb(
            (byte)((hex >> 16) & 0xFF),
            (byte)((hex >> 8) & 0xFF),
            (byte)(hex & 0xFF)
        );
        return true;
    }

    private static bool ColorsEqual(Color first, Color second)
    {
        return ToRgbBytes(first) == ToRgbBytes(second);
    }

    private static (byte R, byte G, byte B) ToRgbBytes(Color color)
    {
        byte r = (byte)Math.Clamp((int)Math.Round(color.Red * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)Math.Round(color.Green * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)Math.Round(color.Blue * 255f), 0, 255);
        return (r, g, b);
    }

    private VerticalStackLayout BuildPopupContent()
    {
        Color draftColor = SelectedColor ?? CreateDefaultColor();
        IReadOnlyList<Color> colors = Palette is { Count: > 0 } custom ? custom : _defaultPalette;
        double popupWidth = WkPopupFactory.ResolveResponsiveWidth(WkPopupFactory.ModalWidth);
        double usableWidth = Math.Max(
            PopupSwatchSize,
            popupWidth - (Spacings.Space200 * 2.0) - (Spacings.Space100 * (SwatchColumns - 1))
        );
        double swatchSize = Math.Min(PopupSwatchSize, Math.Floor(usableWidth / SwatchColumns));
        int rowCount = (colors.Count + SwatchColumns - 1) / SwatchColumns;

        Grid swatchGrid = new()
        {
            ColumnSpacing = Spacings.Space100,
            RowSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
        };
        for (int r = 0; r < rowCount; r++)
        {
            swatchGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        List<(Color Swatch, Border SwatchBorder, Image CheckIcon)> swatchEntries = [];
        WkTextField? hexField = null;
        bool syncingHex = false;

        void SyncPopupSelection(Color color, bool updateHex)
        {
            for (int i = 0; i < swatchEntries.Count; i++)
            {
                (Color swatch, Border border, Image checkIcon) = swatchEntries[i];
                bool selected = ColorsEqual(swatch, color);
                WkToneResources.SetDynamicStroke(
                    border,
                    selected ? ColorKeys.Primary : ColorKeys.OutlineVariant,
                    selected ? ControlSizes.StrokeThick : ControlSizes.StrokeThin
                );
                checkIcon.IsVisible = selected;
            }

            if (updateHex && hexField is not null)
            {
                using WkSyncScope _ = new(ref syncingHex);
                hexField.Text = FormatHex(color);
                hexField.HasError = false;
                hexField.ErrorText = null;
            }
        }

        for (int index = 0; index < colors.Count; index++)
        {
            if (colors[index] is not { } swatch)
            {
                continue;
            }

            bool isSelected = ColorsEqual(swatch, draftColor);

            FontImageSource checkSource = new()
            {
                FontFamily = FontNames.MaterialSymbolsRounded,
                Glyph = MaterialGlyphs.Check,
                Size = ControlSizes.IconSmall,
                FontAutoScalingEnabled = false,
                Color =
                    WkColorMath.RelativeLuminance(swatch) > LightLuminanceThreshold
                        ? Colors.Black
                        : Colors.White,
            };
            Image checkIcon = new Image
            {
                Aspect = Aspect.AspectFit,
                Source = checkSource,
                IsVisible = isSelected,
            }
                .Size(ControlSizes.IconSmall)
                .Center();
            WkAccessibility.SetDecorative(checkIcon);

            WkPressable pressable = new()
            {
                CornerRadius = new CornerRadius(CornerRadii.Small),
                BodyContent = checkIcon,
            };
            SemanticProperties.SetDescription(pressable, FormatHex(swatch));

            Border fillBorder = new Border
            {
                BackgroundColor = swatch,
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Content = pressable,
            }
                .Fill()
                .Padding(0);

            Border strokeOverlay = new Border
            {
                InputTransparent = true,
                BackgroundColor = Colors.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
            }
                .Fill()
                .Padding(0);
            WkToneResources.SetDynamicStroke(
                strokeOverlay,
                isSelected ? ColorKeys.Primary : ColorKeys.OutlineVariant,
                isSelected ? ControlSizes.StrokeThick : ControlSizes.StrokeThin
            );

            Grid swatchHost = new Grid { Children = { fillBorder, strokeOverlay } }
                .Size(swatchSize)
                .Center();

            pressable.Clicked += (_, _) =>
            {
                draftColor = swatch;
                SyncPopupSelection(swatch, updateHex: true);
            };

            swatchGrid.Children.Add(
                swatchHost.Row(index / SwatchColumns).Column(index % SwatchColumns)
            );
            swatchEntries.Add((swatch, strokeOverlay, checkIcon));
        }

        if (AllowCustomHex)
        {
            hexField = new WkTextField
            {
                Placeholder = "#RRGGBB",
                MaxLength = MaxHexInputLength,
                IsSpellCheckEnabled = false,
                IsTextPredictionEnabled = false,
                Text = FormatHex(draftColor),
            };
            hexField.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName != nameof(WkTextField.Text) || syncingHex || !IsEnabled)
                {
                    return;
                }

                string raw = hexField.Text ?? string.Empty;
                if (TryParseHexColor(raw, out Color parsed))
                {
                    draftColor = parsed;
                    hexField.HasError = false;
                    hexField.ErrorText = null;
                    SyncPopupSelection(parsed, updateHex: false);
                }
                else
                {
                    hexField.HasError = !string.IsNullOrWhiteSpace(raw);
                    hexField.ErrorText = hexField.HasError
                        ? (InvalidHexText ?? WkUIStrings.Current.InvalidHexColor)
                        : null;
                }
            };
        }

        VerticalStackLayout body = new() { Spacing = Spacings.Space150, Children = { swatchGrid } };
        if (hexField is not null)
        {
            body.Children.Add(hexField);
        }

        WkIconButton confirmButton = WkPopupFactory.CreateConfirmButton(() =>
        {
            if (IsEnabled && (hexField is null || !hexField.HasError))
            {
                SelectedColor = draftColor;
                _popupHost.Close();
            }
        });
        if (hexField is not null)
        {
            confirmButton.IsEnabled = !hexField.HasError;
            hexField.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(WkTextField.HasError))
                {
                    confirmButton.IsEnabled = !hexField.HasError;
                }
            };
        }

        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? FormatHex(draftColor) : Label,
            body,
            _popupHost.Close,
            Spacings.Space150,
            extraHeaderAction: confirmButton
        );
    }

    private void RefreshOpenPopup()
    {
        if (!IsPickerOpen)
        {
            return;
        }

        _popupHost.Refresh();
    }

    private void UpdatePreview()
    {
        Color effective = SelectedColor ?? CreateDefaultColor();
        _previewSwatch.BackgroundColor = effective;
        _shell.SetDisplay(FormatHex(effective), string.Empty);
    }

    private void UpdateBorderState()
    {
        _previewSwatch.IsEnabled = IsEnabled;
        _previewSwatch.Opacity = IsEnabled ? 1.0 : StateOpacities.DisabledContent;
        WkToneResources.SetDynamicStroke(
            _previewSwatch,
            IsEnabled ? ColorKeys.OutlineVariant : ColorKeys.OutlineDisabled
        );
        _shell.ApplyState(IsEnabled, HasError);
    }
}
