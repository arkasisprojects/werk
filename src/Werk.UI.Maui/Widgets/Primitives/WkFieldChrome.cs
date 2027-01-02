using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Shared visual chrome for form fields, comprising an optional header label, required marker, tooltip trigger, bordered content container, and supporting message line.
/// </summary>
public sealed partial class WkFieldChrome : VerticalStackLayout
{
    private const double SingleLineFieldDesktop = ControlSizes.DefaultControlHeight;
    private const double SingleLineFieldMobile = ControlSizes.TouchTargetMin;

    private readonly HorizontalStackLayout _headerRow;
    private readonly WkLabel _headerLabel;
    private readonly WkLabel _requiredLabel;
    private readonly WkIconButton _tooltipButton;
    private readonly WkLabel _assistiveLabel;
    private readonly RoundRectangle _strokeShape;
    private readonly WkPointerState _pointer;
    private string? _labelTooltip;
    private bool _isEnabled = true;
    private bool _isFocused;
    private bool _hasError;
    private bool _isReadOnly;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkFieldChrome"/> class wrapping <paramref name="fieldContent"/>.
    /// </summary>
    /// <param name="fieldContent">The inner control placed inside <see cref="Container"/>.</param>
    /// <param name="containerPadding">Optional padding applied to <see cref="Container"/>; defaults to <see cref="Thickness.Zero"/>.</param>
    /// <param name="containerMinHeight">Optional minimum height for <see cref="Container"/>; defaults to <see cref="DefaultSingleLineHeight"/>.</param>
    public WkFieldChrome(
        View fieldContent,
        Thickness? containerPadding = null,
        double? containerMinHeight = null
    )
    {
        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) };
        _headerLabel = new WkLabel { Variant = WkLabelVariant.LabelLarge }.CenterVertical();
        _requiredLabel = new WkLabel
        {
            Text = "*",
            Variant = WkLabelVariant.LabelLarge,
            Tone = WkTone.Error,
            IsVisible = false,
        }.CenterVertical();
        WkAccessibility.SetSemantics(_requiredLabel, WkUIStrings.Current.Required);
        _tooltipButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.HelpOutline,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
            IsVisible = false,
        }.CenterVertical();
        WkAccessibility.SetSemantics(_tooltipButton, WkUIStrings.Current.LabelInfo);
        _tooltipButton.Clicked += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_labelTooltip))
            {
                WkTooltip.Show(_tooltipButton, _labelTooltip);
            }
        };
        _headerRow = new HorizontalStackLayout
        {
            Spacing = Spacings.Space50,
            IsVisible = false,
            Children = { _headerLabel, _requiredLabel, _tooltipButton },
        };

        Spacing = Spacings.Space50;
        Children.Add(_headerRow);
        Children.Add(
            Container = new Border { StrokeShape = _strokeShape, Content = fieldContent }
                .MinHeight(containerMinHeight ?? DefaultSingleLineHeight)
                .Padding(containerPadding ?? Thickness.Zero)
        );
        Children.Add(
            new WkLabel { Variant = WkLabelVariant.BodySmall }
                .Margins(left: Spacings.Space50)
                .IsVisible(false)
                .Assign(out _assistiveLabel)
        );
        _pointer = new(Container, RefreshVisualState);
        RefreshVisualState();
    }

    /// <summary>
    /// Gets the platform-default minimum height for single-line field containers.
    /// </summary>
    /// <remarks>Uses <see cref="ControlSizes.DefaultControlHeight"/> on Windows and Mac Catalyst, and <see cref="ControlSizes.TouchTargetMin"/> on mobile platforms.</remarks>
    public static double DefaultSingleLineHeight { get; } =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst()
            ? SingleLineFieldDesktop
            : SingleLineFieldMobile;

    /// <summary>
    /// Gets the bordered container wrapping the field content.
    /// </summary>
    public Border Container { get; }

    /// <summary>
    /// Gets or sets the corner radius applied to <see cref="Container"/>.
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => _strokeShape.CornerRadius;
        set => _strokeShape.CornerRadius = value;
    }

    /// <summary>
    /// Updates <paramref name="assistiveLabel"/> to display error text when <paramref name="hasError"/> is <see langword="true"/> and <paramref name="errorText"/> is non-empty, otherwise helper text, or hides it when neither applies.
    /// </summary>
    /// <param name="assistiveLabel">The label displaying supporting text.</param>
    /// <param name="hasError">Whether the field is currently in an error state.</param>
    /// <param name="errorText">Error message shown with <see cref="WkTone.Error"/> when <paramref name="hasError"/> is <see langword="true"/>.</param>
    /// <param name="helperText">Helper message shown with <see cref="WkTone.Muted"/> when no error message is displayed.</param>
    public static void ApplySupportingText(
        WkLabel assistiveLabel,
        bool hasError,
        string? errorText,
        string? helperText
    )
    {
        if (hasError && !string.IsNullOrWhiteSpace(errorText))
        {
            assistiveLabel.Text = errorText;
            assistiveLabel.Tone = WkTone.Error;
            assistiveLabel.IsVisible = true;
            return;
        }

        if (!string.IsNullOrWhiteSpace(helperText))
        {
            assistiveLabel.Text = helperText;
            assistiveLabel.Tone = WkTone.Muted;
            assistiveLabel.IsVisible = true;
            return;
        }

        assistiveLabel.Text = string.Empty;
        assistiveLabel.IsVisible = false;
    }

    /// <summary>
    /// Configures the header row with label text, required indicator, and optional tooltip button.
    /// </summary>
    /// <param name="label">The field label text; hidden when <see langword="null"/> or whitespace.</param>
    /// <param name="isRequired">When <see langword="true"/> and <paramref name="label"/> is non-empty, displays a required asterisk marker.</param>
    /// <param name="labelTooltip">Optional tooltip text displayed in a tooltip popover when the info icon is clicked.</param>
    public void SetLabel(string? label, bool isRequired = false, string? labelTooltip = null)
    {
        bool hasLabel = !string.IsNullOrWhiteSpace(label);
        bool hasTooltip = !string.IsNullOrWhiteSpace(labelTooltip);
        _labelTooltip = hasTooltip ? labelTooltip : null;
        _headerLabel.Text = label ?? string.Empty;
        _headerLabel.IsVisible = hasLabel;
        _requiredLabel.IsVisible = isRequired && hasLabel;
        _tooltipButton.IsVisible = hasTooltip;
        _headerRow.IsVisible = hasLabel || hasTooltip;
        if (hasTooltip)
        {
            WkAccessibility.SetSemantics(_tooltipButton, labelTooltip);
        }
    }

    /// <summary>
    /// Updates the built-in supporting text line beneath <see cref="Container"/>.
    /// </summary>
    /// <param name="hasError">Whether the field is currently in an error state.</param>
    /// <param name="errorText">Error message shown when <paramref name="hasError"/> is <see langword="true"/>.</param>
    /// <param name="helperText">Helper message shown when no error message is displayed.</param>
    public void SetSupportingText(bool hasError, string? errorText, string? helperText)
    {
        ApplySupportingText(_assistiveLabel, hasError, errorText, helperText);
    }

    /// <summary>
    /// Updates container background, stroke color, stroke thickness, and child enabled states to reflect interaction state.
    /// </summary>
    /// <param name="isEnabled">Whether the field accepts user interaction.</param>
    /// <param name="isFocused">Whether the field currently holds focus or an open popup.</param>
    /// <param name="hasError">Whether the field displays validation error styling.</param>
    /// <param name="isReadOnly">Whether the field renders with read-only surface styling and suppresses hover and focus emphasis.</param>
    public void ApplyVisualState(
        bool isEnabled,
        bool isFocused,
        bool hasError,
        bool isReadOnly = false
    )
    {
        _isEnabled = isEnabled;
        _isFocused = isFocused;
        _hasError = hasError;
        _isReadOnly = isReadOnly;
        if (!isEnabled || isReadOnly)
        {
            _pointer.Reset();
        }

        RefreshVisualState();
    }

    private void RefreshVisualState()
    {
        _headerLabel.IsEnabled = _isEnabled;
        _requiredLabel.IsEnabled = _isEnabled;
        _tooltipButton.IsEnabled = _isEnabled;
        _assistiveLabel.IsEnabled = _isEnabled;

        if (!_isEnabled)
        {
            WkToneResources.SetDynamicBackground(Container, ColorKeys.OnSurfaceDisabledSubtle);
            WkToneResources.SetDynamicStroke(Container, ColorKeys.OutlineDisabled);
            return;
        }

        WkToneResources.SetDynamicBackground(
            Container,
            _isReadOnly ? ColorKeys.SurfaceContainerLow : ColorKeys.SurfaceContainerLowest
        );

        if (_hasError)
        {
            WkToneResources.SetDynamicStroke(
                Container,
                ColorKeys.Error,
                _isFocused && !_isReadOnly ? ControlSizes.StrokeMedium : ControlSizes.StrokeThin
            );
            return;
        }

        if (_isFocused && !_isReadOnly)
        {
            WkToneResources.SetDynamicStroke(
                Container,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
            return;
        }

        WkToneResources.SetDynamicStroke(
            Container,
            _pointer.IsHovered && !_isReadOnly ? ColorKeys.Outline : ColorKeys.OutlineVariant
        );
    }
}
