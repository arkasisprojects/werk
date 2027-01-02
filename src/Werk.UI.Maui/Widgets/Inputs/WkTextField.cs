using System;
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
/// Single-line form text input built on <see cref="Primitives.WkBorderlessEntry"/> with label, optional leading icon, password visibility toggle, and validation error messaging.
/// Use <see cref="WkTextArea"/> for multi-line input, <see cref="WkComboBox"/> for inline autocomplete, and <see cref="WkSearchField"/> for search bars.
/// </summary>
public sealed partial class WkTextField : ContentView
{
    private readonly WkFieldChrome _chrome;
    private readonly WkIcon _leadingIcon;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _passwordToggle;
    private bool _syncingText;
    private bool _passwordVisible;

    /// <summary>
    /// Initializes a new instance of <see cref="WkTextField"/>.
    /// </summary>
    public WkTextField()
    {
        Content = new WkFieldChrome(
            new Grid
            {
                ColumnSpacing = Spacings.Space100,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Auto,
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    new WkIcon { Size = WkSize.Small, Tone = WkTone.Muted }
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _leadingIcon)
                        .Column(0),
                    new WkBorderlessEntry()
                        .FillHorizontal()
                        .CenterVertical()
                        .Assign(out _entry)
                        .Column(1),
                    new WkIconButton
                    {
                        Glyph = MaterialGlyphs.Visibility,
                        Size = WkSize.Small,
                        Tone = WkTone.Muted,
                    }
                        .CenterVertical()
                        .IsVisible(false)
                        .Assign(out _passwordToggle)
                        .Column(2),
                },
            },
            new Thickness(Spacings.Space150, 0.0)
        ).Assign(out _chrome);

        _entry.TextChanged += OnInnerTextChanged;
        _entry.Focused += OnInnerFocusChanged;
        _entry.Unfocused += OnInnerFocusChanged;
        _entry.Completed += OnInnerCompleted;
        _passwordToggle.Clicked += OnPasswordToggleClicked;

        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetSemantics(_passwordToggle, WkUIStrings.Current.ShowPassword);

        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the user submits the input via the keyboard return action.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets or sets the optional field label displayed above the input chrome.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text displayed from the field label chrome.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets the entered text value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional placeholder text displayed when <see cref="Text"/> is empty.
    /// </summary>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays error styling and shows <see cref="ErrorText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether input is masked and a trailing visibility toggle button is displayed.
    /// </summary>
    /// <remarks>
    /// Changing this property resets the visibility toggle to masked.
    /// </remarks>
    [BindableProperty]
    public partial bool IsPassword { get; set; }

    /// <summary>
    /// Gets or sets an optional leading icon glyph rendered inside the field chrome.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets the soft keyboard configuration forwarded to the underlying entry.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Keyboard.Default"/>.
    /// </remarks>
    [BindableProperty]
    public partial Keyboard Keyboard { get; set; } = Keyboard.Default;

    /// <summary>
    /// Gets or sets the keyboard return key label forwarded to the underlying entry.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="ReturnType.Default"/>.
    /// </remarks>
    [BindableProperty]
    public partial ReturnType ReturnType { get; set; } = ReturnType.Default;

    /// <summary>
    /// Gets or sets the command executed when the user presses the keyboard return key.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ReturnCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="ReturnCommand"/>.
    /// </summary>
    [BindableProperty]
    public partial object? ReturnCommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether spell checking is enabled on the underlying entry.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsSpellCheckEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether predictive text is enabled on the underlying entry.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsTextPredictionEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the entry prevents user edits while displaying read-only chrome styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of characters accepted by the underlying entry.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="int.MaxValue"/>.
    /// </remarks>
    [BindableProperty]
    public partial int MaxLength { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets the corner radius applied to the outer field chrome.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>new CornerRadius(CornerRadii.Small)</c>.
    /// </remarks>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; } = new(CornerRadii.Small);

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(CornerRadius):
                _chrome.CornerRadius = CornerRadius;
                break;
            case nameof(Label):
            case nameof(IsRequired):
            case nameof(LabelTooltip):
                _chrome.SetLabel(Label, IsRequired, LabelTooltip);
                UpdateAccessibility();
                break;
            case nameof(Text):
                if (!_syncingText)
                {
                    using WkSyncScope _ = new(ref _syncingText);
                    _entry.Text = Text ?? string.Empty;
                }

                break;
            case nameof(Placeholder):
                _entry.Placeholder = Placeholder ?? string.Empty;
                UpdateAccessibility();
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
            case nameof(IsPassword):
                _passwordVisible = false;
                _passwordToggle.IsVisible = IsPassword;
                _passwordToggle.Glyph = MaterialGlyphs.Visibility;
                WkAccessibility.SetSemantics(_passwordToggle, WkUIStrings.Current.ShowPassword);
                _entry.IsPassword = IsPassword;
                break;
            case nameof(LeadingGlyph):
                _leadingIcon.Glyph = LeadingGlyph ?? string.Empty;
                _leadingIcon.IsVisible = !string.IsNullOrEmpty(LeadingGlyph);
                break;
            case nameof(Keyboard):
                _entry.Keyboard = Keyboard;
                break;
            case nameof(ReturnType):
                _entry.ReturnType = ReturnType;
                break;
            case nameof(ReturnCommand):
                _entry.ReturnCommand = ReturnCommand;
                break;
            case nameof(ReturnCommandParameter):
                _entry.ReturnCommandParameter = ReturnCommandParameter;
                break;
            case nameof(IsSpellCheckEnabled):
                _entry.IsSpellCheckEnabled = IsSpellCheckEnabled;
                break;
            case nameof(IsTextPredictionEnabled):
                _entry.IsTextPredictionEnabled = IsTextPredictionEnabled;
                break;
            case nameof(IsReadOnly):
                _entry.IsReadOnly = IsReadOnly;
                UpdateBorderState();
                break;
            case nameof(MaxLength):
                _entry.MaxLength = MaxLength;
                break;
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled;
                _leadingIcon.IsEnabled = IsEnabled;
                _passwordToggle.IsEnabled = IsEnabled;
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

    private void OnInnerTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncingText)
        {
            return;
        }

        using WkSyncScope _ = new(ref _syncingText);
        Text = e.NewTextValue ?? string.Empty;
    }

    private void OnInnerFocusChanged(object? sender, FocusEventArgs e)
    {
        UpdateBorderState();
    }

    private void OnInnerCompleted(object? sender, EventArgs e)
    {
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void OnPasswordToggleClicked(object? sender, EventArgs e)
    {
        if (!IsEnabled || !IsPassword)
        {
            return;
        }

        _passwordVisible = !_passwordVisible;
        _entry.IsPassword = !_passwordVisible;
        _passwordToggle.Glyph = _passwordVisible
            ? MaterialGlyphs.VisibilityOff
            : MaterialGlyphs.Visibility;
        WkAccessibility.SetSemantics(
            _passwordToggle,
            _passwordVisible ? WkUIStrings.Current.HidePassword : WkUIStrings.Current.ShowPassword
        );
    }

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, HasError, IsReadOnly);
        _leadingIcon.Tone =
            !IsEnabled ? WkTone.Muted
            : HasError ? WkTone.Error
            : _entry.IsFocused && !IsReadOnly ? WkTone.Primary
            : WkTone.Muted;
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _entry,
            fallbackDescription: WkAccessibility.JoinParts(Label, Placeholder),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
