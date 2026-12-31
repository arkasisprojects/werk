using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Multi-line form text input built on <see cref="Primitives.WkBorderlessEditor"/> with label, helper/error messaging, and auto-sizing height.
/// Use <see cref="WkTextField"/> for single-line text.
/// </summary>
public sealed partial class WkTextArea : ContentView
{
    private const double DefaultMinHeight = 112.0;
    private const double DefaultEditorMinHeight = 96.0;
    private const double EditorMinHeightFloor = 48.0;
    private const double VerticalChromeInset = 20.0;

    private readonly WkFieldChrome _chrome;
    private readonly WkBorderlessEditor _editor;
    private bool _syncingText;

    /// <summary>
    /// Initializes a new instance of <see cref="WkTextArea"/> with auto-sizing enabled.
    /// </summary>
    public WkTextArea()
    {
        Content = new WkFieldChrome(
            new WkBorderlessEditor { AutoSize = EditorAutoSizeOption.TextChanges }
                .MinHeight(DefaultEditorMinHeight)
                .Fill()
                .Assign(out _editor),
            new Thickness(Spacings.Space150, Spacings.Space125),
            containerMinHeight: DefaultMinHeight
        ).Assign(out _chrome);

        _editor.TextChanged += OnInnerTextChanged;
        _editor.Focused += OnInnerFocusChanged;
        _editor.Unfocused += OnInnerFocusChanged;
        _editor.Completed += OnInnerCompleted;

        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the underlying editor raises its completed event.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets or sets the optional field label displayed above the text area chrome.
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
    /// Gets or sets the entered multi-line text.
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
    /// Gets or sets a value indicating whether the editor prevents user edits while displaying read-only chrome styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of characters accepted by the underlying editor.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="int.MaxValue"/>.
    /// </remarks>
    [BindableProperty]
    public partial int MaxLength { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets the auto-sizing behavior forwarded to the underlying editor.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="EditorAutoSizeOption.TextChanges"/>.
    /// </remarks>
    [BindableProperty]
    public partial EditorAutoSizeOption AutoSize { get; set; } = EditorAutoSizeOption.TextChanges;

    /// <summary>
    /// Gets or sets the minimum height of the outer text area container.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>112.0</c>. Non-finite or non-positive values fall back to <c>112.0</c>; the inner editor minimum height is set to at least <c>48.0</c> after accounting for vertical chrome padding (<c>20.0</c>).
    /// </remarks>
    [BindableProperty]
    public partial double MinEditorHeight { get; set; } = DefaultMinHeight;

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
            case nameof(Text):
                if (!_syncingText)
                {
                    using WkSyncScope _ = new(ref _syncingText);
                    _editor.Text = Text ?? string.Empty;
                }

                break;
            case nameof(Placeholder):
                _editor.Placeholder = Placeholder ?? string.Empty;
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
            case nameof(IsReadOnly):
                _editor.IsReadOnly = IsReadOnly;
                UpdateBorderState();
                break;
            case nameof(MaxLength):
                _editor.MaxLength = MaxLength;
                break;
            case nameof(AutoSize):
                _editor.AutoSize = AutoSize;
                break;
            case nameof(MinEditorHeight):
            {
                double safeMin =
                    double.IsFinite(MinEditorHeight) && MinEditorHeight > 0.0
                        ? MinEditorHeight
                        : DefaultMinHeight;
                _chrome.Container.MinimumHeightRequest = safeMin;
                _editor.MinimumHeightRequest = Math.Max(
                    safeMin - VerticalChromeInset,
                    EditorMinHeightFloor
                );
                break;
            }
            case nameof(IsEnabled):
                _editor.IsEnabled = IsEnabled;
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

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _editor.IsFocused, HasError, IsReadOnly);
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _editor,
            fallbackDescription: WkAccessibility.JoinParts(Label, Placeholder),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
