using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Inline editable label that switches into a bordered text input with confirm/cancel controls when clicked.
/// Use <see cref="WkTextField"/> for always-editable form fields.
/// </summary>
public sealed partial class WkInlineEdit : ContentView
{
    private readonly Border _readBorder;
    private readonly SfEffectsView _readEffects;
    private readonly WkLabel _displayLabel;
    private readonly WkIcon _editIcon;
    private readonly WkFieldChrome _chrome;
    private readonly WkBorderlessEntry _entry;
    private readonly WkIconButton _confirmButton;
    private readonly WkIconButton _cancelButton;
    private bool _hasError;
    private bool _syncingEditing;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkInlineEdit"/> class.
    /// </summary>
    public WkInlineEdit()
    {
        _displayLabel = new WkLabel
        {
            Variant = LabelVariant,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        _editIcon = new WkIcon
        {
            Glyph = MaterialGlyphs.Edit,
            Size = WkSize.Small,
            Tone = WkTone.Muted,
            InputTransparent = true,
        };
        _readEffects = WkToneResources.CreateEffectsView(
            new Grid
            {
                ColumnSpacing = Spacings.Space100,
                Padding = new Thickness(Spacings.Space100, Spacings.Space75),
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    _displayLabel.CenterVertical().Column(0),
                    _editIcon.CenterVertical().Column(1),
                },
            }
        );
        _readEffects.TouchUp += (_, _) => BeginEdit();

        _readBorder = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            BackgroundColor = Colors.Transparent,
            Padding = Thickness.Zero,
            Content = _readEffects,
        };
        _ = WkPointerState.AttachHoverBackground(_readBorder, () => IsEnabled && !IsReadOnly);

        _entry = new WkBorderlessEntry().FillHorizontal().CenterVertical();
        _entry.TextChanged += OnEntryTextChanged;
        _entry.Focused += (_, _) => UpdateEditBorder();
        _entry.Unfocused += (_, _) => UpdateEditBorder();
        _entry.Completed += (_, _) => _ = CommitEdit();

        _confirmButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Check,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Primary,
        };
        SemanticProperties.SetDescription(_confirmButton, WkUIStrings.Current.Save);
        _confirmButton.Clicked += (_, _) => _ = CommitEdit();

        _cancelButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.Close,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        SemanticProperties.SetDescription(_cancelButton, WkUIStrings.Current.Cancel);
        _cancelButton.Clicked += (_, _) => CancelEdit();

        _chrome = new WkFieldChrome(
            new Grid
            {
                ColumnSpacing = Spacings.Space50,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto,
                    GridLength.Auto
                ),
                Children =
                {
                    _entry.Column(0),
                    _confirmButton.CenterVertical().Column(1),
                    _cancelButton.CenterVertical().Column(2),
                },
            },
            new Thickness(Spacings.Space150, 0.0, Spacings.Space50, 0.0)
        )
        {
            IsVisible = false,
        };

        Content = new Grid { Children = { _readBorder, _chrome } };

        UpdateDisplay();
        UpdateMode();
    }

    /// <summary>
    /// Occurs when an edit session is validated and committed, providing the new text value.
    /// </summary>
    public event EventHandler<string>? Committed;

    /// <summary>
    /// Occurs when an active edit session is cancelled without committing changes.
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// Gets or sets the displayed and committed text value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the muted placeholder text displayed in read mode when <see cref="Text"/> is empty.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default inline-edit placeholder when <see langword="null"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the typography variant used for the read-mode display label. Defaults to <see cref="WkLabelVariant.BodyMedium"/>.
    /// </summary>
    [BindableProperty]
    public partial WkLabelVariant LabelVariant { get; set; } = WkLabelVariant.BodyMedium;

    /// <summary>
    /// Gets or sets a value indicating whether the control is currently in edit mode.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Calling <see cref="BeginEdit"/> also focuses the input, whereas setting this property directly only switches modes and resets the draft text.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsEditing { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether editing is disabled and the edit icon is hidden.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets an optional validation delegate invoked on commit and on subsequent edits while invalid.
    /// </summary>
    /// <remarks>
    /// Return a non-empty error message to reject the candidate value, or <see langword="null"/> (or whitespace) when valid.
    /// </remarks>
    [BindableProperty]
    public partial Func<string, string?>? Validator { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed with the committed text after <see cref="Committed"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? CommitCommand { get; set; }

    /// <summary>
    /// Enters edit mode, seeds the input with <see cref="Text"/>, clears any validation error, and focuses the input.
    /// </summary>
    /// <remarks>
    /// Does nothing when disabled, read-only, or already editing.
    /// </remarks>
    public void BeginEdit()
    {
        if (!IsEnabled || IsReadOnly || IsEditing)
        {
            return;
        }

        _entry.Text = Text ?? string.Empty;
        _hasError = false;
        _chrome.SetSupportingText(false, null, null);
        SetEditing(true);
        _ = _entry.Focus();
    }

    /// <summary>
    /// Validates the pending draft text and, if valid, updates <see cref="Text"/>, exits edit mode, raises <see cref="Committed"/>, and executes <see cref="CommitCommand"/>.
    /// </summary>
    /// <returns><see langword="true"/> if the edit was committed; <see langword="false"/> if not editing or validation failed.</returns>
    public bool CommitEdit()
    {
        if (!IsEditing)
        {
            return false;
        }

        string candidate = _entry.Text ?? string.Empty;
        if (!RunValidation(candidate))
        {
            return false;
        }

        Text = candidate;
        SetEditing(false);
        Committed?.Invoke(this, candidate);
        CommitCommand.TryExecute(candidate);

        return true;
    }

    /// <summary>
    /// Discards the pending draft text, clears any validation error, exits edit mode, and raises <see cref="Cancelled"/>.
    /// </summary>
    /// <remarks>
    /// Does nothing when not currently editing.
    /// </remarks>
    public void CancelEdit()
    {
        if (!IsEditing)
        {
            return;
        }

        _hasError = false;
        _chrome.SetSupportingText(false, null, null);
        _entry.Text = Text ?? string.Empty;
        SetEditing(false);
        Cancelled?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Text):
            case nameof(Placeholder):
            case nameof(LabelVariant):
                UpdateDisplay();
                break;
            case nameof(IsEditing):
                if (!_syncingEditing)
                {
                    if (IsEditing)
                    {
                        _entry.Text = Text ?? string.Empty;
                        _hasError = false;
                        _chrome.SetSupportingText(false, null, null);
                    }

                    UpdateMode();
                }

                break;
            case nameof(IsReadOnly):
            case nameof(IsEnabled):
                if ((!IsEnabled || IsReadOnly) && IsEditing)
                {
                    SetEditing(false);
                }

                _displayLabel.IsEnabled = IsEnabled;
                _editIcon.IsEnabled = IsEnabled;
                _entry.IsEnabled = IsEnabled;
                _confirmButton.IsEnabled = IsEnabled;
                _cancelButton.IsEnabled = IsEnabled;
                UpdateMode();
                UpdateDisplay();
                break;
        }
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_hasError)
        {
            _ = RunValidation(e.NewTextValue ?? string.Empty);
        }
    }

    private bool RunValidation(string candidate)
    {
        string? error = Validator?.Invoke(candidate);
        bool valid = string.IsNullOrWhiteSpace(error);
        _hasError = !valid;
        _chrome.SetSupportingText(!valid, valid ? null : error, null);
        UpdateEditBorder();
        return valid;
    }

    private void SetEditing(bool value)
    {
        using (new WkSyncScope(ref _syncingEditing))
        {
            IsEditing = value;
        }

        UpdateMode();
    }

    private void UpdateDisplay()
    {
        bool isEmpty = string.IsNullOrEmpty(Text);
        _displayLabel.Variant = LabelVariant;
        _displayLabel.Text = isEmpty
            ? (Placeholder ?? WkUIStrings.Current.InlineEditPlaceholder)
            : Text;
        _displayLabel.Tone = isEmpty ? WkTone.Muted : WkTone.Default;
    }

    private void UpdateMode()
    {
        bool canEdit = IsEnabled && !IsReadOnly;
        _readBorder.IsVisible = !IsEditing;
        _chrome.IsVisible = IsEditing;
        _editIcon.IsVisible = canEdit;
        WkToneResources.SetInteractive(_readEffects, canEdit);
        UpdateEditBorder();
    }

    private void UpdateEditBorder()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, _hasError, IsReadOnly);
    }
}
