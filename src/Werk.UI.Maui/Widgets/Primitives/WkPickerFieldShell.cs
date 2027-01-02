using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Interactive field shell combining <see cref="WkFieldChrome"/>, a tappable value display, an optional leading view, a trailing icon, and an optional clear button.
/// </summary>
public sealed partial class WkPickerFieldShell : ContentView
{
    private readonly VisualElement _owner;
    private readonly WkFieldChrome _chrome;
    private readonly SfEffectsView _effectsView;
    private readonly WkIconButton? _clearButton;
    private readonly WkLabel _valueLabel;
    private readonly WkIcon _trailingIcon;
    private string? _label;
    private string? _valueText;
    private string _placeholder = string.Empty;
    private string? _helperText;
    private string? _errorText;
    private bool _hasError;
    private bool _isEnabled = true;
    private bool _isOpen;
    private bool _showClear;
    private bool _canTap = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPickerFieldShell"/> class for <paramref name="owner"/>.
    /// </summary>
    /// <param name="owner">The host control whose semantic properties are forwarded to the tappable surface.</param>
    /// <param name="trailingGlyph">The glyph identifier displayed in the trailing icon slot.</param>
    /// <param name="onTapped">Callback invoked when the shell surface is tapped while enabled and tappable.</param>
    /// <param name="onClear">Optional callback that enables an inline clear button when non-<see langword="null"/>.</param>
    /// <param name="leadingContent">Optional view placed before the displayed value text.</param>
    public WkPickerFieldShell(
        VisualElement owner,
        string trailingGlyph,
        Action onTapped,
        Action? onClear = null,
        View? leadingContent = null
    )
    {
        _owner = owner;

        Grid innerContent = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = leadingContent is null
                ? GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto)
                : GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star, GridLength.Auto),
        };

        int valueColumn = leadingContent is null ? 0 : 1;
        int trailingColumn = leadingContent is null ? 1 : 2;
        if (leadingContent is not null)
        {
            innerContent.Children.Add(leadingContent.CenterVertical().Column(0));
        }

        innerContent.Children.Add(
            new WkLabel
            {
                Variant = WkLabelVariant.BodyMedium,
                Tone = WkTone.Muted,
                LineBreakMode = LineBreakMode.TailTruncation,
            }
                .CenterVertical()
                .Assign(out _valueLabel)
                .Column(valueColumn)
        );
        innerContent.Children.Add(
            new WkIcon
            {
                Glyph = trailingGlyph,
                Size = WkSize.Small,
                Tone = WkTone.Muted,
            }
                .Center()
                .Assign(out _trailingIcon)
                .Column(trailingColumn)
        );
        innerContent.Padding = new Thickness(
            Spacings.Space150,
            0.0,
            onClear is not null ? Spacings.Space50 : Spacings.Space150,
            0.0
        );

        _effectsView = WkToneResources.CreateEffectsView(innerContent);
        _effectsView.TouchUp += (_, _) =>
        {
            if (_isEnabled && _canTap)
            {
                onTapped();
            }
        };

        View shellContent;
        if (onClear is not null)
        {
            WkIconButton clearButton = new()
            {
                Glyph = MaterialGlyphs.Close,
                Size = WkSize.Small,
                Variant = WkIconButtonVariant.Standard,
                Tone = WkTone.Muted,
                IsVisible = false,
            };
            SemanticProperties.SetDescription(clearButton, WkUIStrings.Current.Clear);
            clearButton.Clicked += (_, _) =>
            {
                if (_isEnabled)
                {
                    onClear();
                }
            };
            _clearButton = clearButton;

            shellContent = new Grid
            {
                ColumnSpacing = 0.0,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    _effectsView.Column(0),
                    clearButton.CenterVertical().Margins(right: Spacings.Space50).Column(1),
                },
            };
        }
        else
        {
            shellContent = _effectsView;
        }

        Content = new WkFieldChrome(shellContent).Assign(out _chrome);
        WkAccessibility.SetDecorative(_valueLabel);
        WkAccessibility.SetDecorative(_trailingIcon);
        ApplyState(_isEnabled, _hasError);
    }

    /// <summary>
    /// Configures the field header label, required marker, and optional tooltip, and refreshes semantic descriptions.
    /// </summary>
    /// <param name="label">The field label text; hidden when <see langword="null"/> or whitespace.</param>
    /// <param name="isRequired">When <see langword="true"/> and <paramref name="label"/> is non-empty, displays a required marker.</param>
    /// <param name="labelTooltip">Optional tooltip text shown from the header info icon.</param>
    public void SetLabel(string? label, bool isRequired = false, string? labelTooltip = null)
    {
        _label = label;
        _chrome.SetLabel(label, isRequired, labelTooltip);
        RefreshSemantics();
    }

    /// <summary>
    /// Updates supporting error or helper text and reapplies field visual state and semantics.
    /// </summary>
    /// <param name="hasError">Whether the field is in an error state.</param>
    /// <param name="errorText">Error message shown when <paramref name="hasError"/> is <see langword="true"/>.</param>
    /// <param name="helperText">Helper message shown when no error message is displayed.</param>
    public void SetSupportingText(bool hasError, string? errorText, string? helperText)
    {
        _hasError = hasError;
        _errorText = errorText;
        _helperText = helperText;
        _chrome.SetSupportingText(hasError, errorText, helperText);
        ApplyState(_isEnabled, _hasError, _canTap);
    }

    /// <summary>
    /// Updates the displayed value or placeholder text, clear-button visibility, and accessibility description.
    /// </summary>
    /// <param name="valueText">The formatted selected value, or <see langword="null"/> to show <paramref name="placeholder"/>.</param>
    /// <param name="placeholder">Placeholder text shown with <see cref="WkTone.Muted"/> when <paramref name="valueText"/> is <see langword="null"/>.</param>
    /// <param name="showClear">When <see langword="true"/> and <paramref name="valueText"/> is non-<see langword="null"/>, shows the clear button while enabled.</param>
    public void SetDisplay(string? valueText, string placeholder, bool showClear = false)
    {
        _valueText = valueText;
        _placeholder = placeholder;
        _showClear = valueText is not null && showClear;
        if (valueText is not null)
        {
            _valueLabel.Text = valueText;
            _valueLabel.Tone = WkTone.Default;
        }
        else
        {
            _valueLabel.Text = placeholder;
            _valueLabel.Tone = WkTone.Muted;
        }

        UpdateClearButtonVisibility();
        RefreshSemantics();
    }

    /// <summary>
    /// Updates whether the associated picker popup is open, adjusting focused chrome and trailing icon tone.
    /// </summary>
    /// <param name="isOpen"><see langword="true"/> when the picker popup is open; otherwise, <see langword="false"/>.</param>
    public void SetOpen(bool isOpen)
    {
        _isOpen = isOpen;
        ApplyState(_isEnabled, _hasError, _canTap);
    }

    /// <summary>
    /// Applies enabled, error, and tap-interactivity states across the shell chrome, ripple surface, trailing icon, and clear button.
    /// </summary>
    /// <param name="isEnabled">Whether the field accepts interaction.</param>
    /// <param name="hasError">Whether the field displays validation error styling.</param>
    /// <param name="canTap">Whether tapping the field surface invokes the tap callback while enabled.</param>
    public void ApplyState(bool isEnabled, bool hasError, bool canTap = true)
    {
        _isEnabled = isEnabled;
        _hasError = hasError;
        _canTap = canTap;
        bool interactive = isEnabled && canTap;
        WkToneResources.SetInteractive(_effectsView, interactive);
        _valueLabel.IsEnabled = isEnabled;
        _trailingIcon.IsEnabled = isEnabled;
        _trailingIcon.Tone =
            hasError ? WkTone.Error
            : _isOpen ? WkTone.Primary
            : WkTone.Muted;
        if (_clearButton is not null)
        {
            _clearButton.IsEnabled = isEnabled;
            UpdateClearButtonVisibility();
        }

        _chrome.ApplyVisualState(isEnabled, isFocused: _isOpen, hasError);
        RefreshSemantics();
    }

    /// <summary>
    /// Forwards owner semantic properties to the tappable surface, falling back to combined label/value text and supporting text.
    /// </summary>
    public void RefreshSemantics()
    {
        WkAccessibility.ForwardSemantics(
            _owner,
            _effectsView,
            fallbackDescription: WkAccessibility.JoinParts(_label, _valueText ?? _placeholder),
            fallbackHint: _hasError ? _errorText : _helperText
        );
    }

    private void UpdateClearButtonVisibility()
    {
        _clearButton?.IsVisible = _isEnabled && _showClear;
    }
}
