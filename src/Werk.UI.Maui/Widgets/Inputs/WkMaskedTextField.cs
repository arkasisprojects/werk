using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Single-line masked text input enforcing character-by-character patterns (<c>0</c> digit, <c>A</c> letter, <c>*</c> alphanumeric, <c>\</c> escape literal) with synchronized <see cref="Text"/> and <see cref="RawText"/> bindings.
/// Use <see cref="WkTextField"/> for unmasked free-form text and <see cref="WkNumericField"/> for locale-formatted decimal numbers.
/// </summary>
public sealed partial class WkMaskedTextField : ContentView
{
    private readonly WkFieldChrome _chrome;
    private readonly WkBorderlessEntry _entry;
    private readonly List<MaskSlot> _slots = [];
    private string _lastFormatted = string.Empty;
    private bool _syncing;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkMaskedTextField"/> class.
    /// </summary>
    public WkMaskedTextField()
    {
        Content = new WkFieldChrome(
            new WkBorderlessEntry().FillHorizontal().CenterVertical().Assign(out _entry),
            new Thickness(Spacings.Space150, 0.0)
        ).Assign(out _chrome);

        _entry.TextChanged += OnEntryTextChanged;
        _entry.Focused += (_, _) => UpdateBorderState();
        _entry.Unfocused += (_, _) => UpdateBorderState();
        _entry.Completed += (_, _) => Completed?.Invoke(this, EventArgs.Empty);

        UpdateBorderState();
        _chrome.SetSupportingText(HasError, ErrorText, HelperText);
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when the user confirms input via the keyboard return action.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Occurs when <see cref="RawText"/> changes.
    /// </summary>
    public event EventHandler<string>? RawTextChanged;

    /// <summary>
    /// Gets or sets the field label displayed above the input.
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
    /// Gets or sets the input mask pattern.
    /// </summary>
    /// <remarks>
    /// Supported tokens: <c>0</c> (ASCII digit), <c>A</c> (letter), <c>*</c> (letter or digit), and <c>\</c> (escapes the next character as a literal). All other characters are treated as literals.
    /// </remarks>
    [BindableProperty]
    public partial string Mask { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the formatted display text, optionally including literals and prompt characters.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and stays synchronized with <see cref="RawText"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the unmasked input characters captured by non-literal mask slots.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and stays synchronized with <see cref="Text"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string RawText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the placeholder text displayed when the input is empty.
    /// </summary>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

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
    /// Gets or sets a value indicating whether the input prevents editing.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether literal mask characters are included in formatted <see cref="Text"/>. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IncludeLiterals { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether unfilled mask slots render using <see cref="PromptChar"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowPrompt { get; set; }

    /// <summary>
    /// Gets or sets the placeholder character displayed for unfilled mask slots when <see cref="ShowPrompt"/> is <see langword="true"/>. Defaults to <c>'_'</c>.
    /// </summary>
    [BindableProperty]
    public partial char PromptChar { get; set; } = '_';

    /// <summary>
    /// Gets or sets the corner radius applied to the field border chrome.
    /// </summary>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; } = new(CornerRadii.Small);

    /// <summary>
    /// Gets a value indicating whether every non-literal slot in <see cref="Mask"/> is filled, or whether <see cref="RawText"/> is non-empty when <see cref="Mask"/> is empty.
    /// </summary>
    public bool IsComplete
    {
        get
        {
            if (_slots.Count == 0)
            {
                return !string.IsNullOrEmpty(RawText);
            }

            int required = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Kind != MaskSlotKind.Literal)
                {
                    required++;
                }
            }

            return RawText.Length >= required;
        }
    }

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
            case nameof(Mask):
                ParseMask(Mask);
                ReapplyFromRaw(RawText);
                break;
            case nameof(IncludeLiterals):
            case nameof(ShowPrompt):
            case nameof(PromptChar):
                ReapplyFromRaw(RawText);
                break;
            case nameof(RawText):
                if (!_syncing)
                {
                    ReapplyFromRaw(RawText ?? string.Empty);
                }

                break;
            case nameof(Text):
                if (!_syncing)
                {
                    ApplyInput(Text ?? string.Empty, previousFormatted: _lastFormatted);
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
            case nameof(IsReadOnly):
                _entry.IsReadOnly = IsReadOnly;
                UpdateBorderState();
                break;
            case nameof(IsEnabled):
                _entry.IsEnabled = IsEnabled;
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

    private static bool MatchesSlot(MaskSlotKind kind, char ch)
    {
        return kind switch
        {
            MaskSlotKind.Digit => char.IsAsciiDigit(ch),
            MaskSlotKind.Letter => char.IsLetter(ch),
            MaskSlotKind.AlphaNumeric => char.IsLetterOrDigit(ch),
            _ => false,
        };
    }

    private void ParseMask(string? mask)
    {
        _slots.Clear();
        if (string.IsNullOrEmpty(mask))
        {
            return;
        }

        for (int i = 0; i < mask.Length; i++)
        {
            char token = mask[i];
            if (token == '\\' && i + 1 < mask.Length)
            {
                _slots.Add(new MaskSlot(MaskSlotKind.Literal, mask[++i]));
                continue;
            }

            MaskSlotKind kind = token switch
            {
                '0' => MaskSlotKind.Digit,
                'A' => MaskSlotKind.Letter,
                '*' => MaskSlotKind.AlphaNumeric,
                _ => MaskSlotKind.Literal,
            };
            _slots.Add(new MaskSlot(kind, token));
        }

        bool digitsOnly = _slots.Count > 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Kind is MaskSlotKind.Letter or MaskSlotKind.AlphaNumeric)
            {
                digitsOnly = false;
                break;
            }
        }

        _entry.Keyboard = digitsOnly ? Keyboard.Numeric : Keyboard.Default;
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_syncing)
        {
            return;
        }

        ApplyInput(
            e.NewTextValue ?? string.Empty,
            previousFormatted: e.OldTextValue ?? string.Empty
        );
    }

    private void ReapplyFromRaw(string rawInput)
    {
        string raw = FilterRaw(rawInput);
        string formatted = FormatFromRaw(raw);
        Commit(raw, formatted);
    }

    private void ApplyInput(string incoming, string previousFormatted)
    {
        if (_slots.Count == 0)
        {
            Commit(incoming, incoming);
            return;
        }

        string oldRaw = RawText;
        string raw = ExtractRawFromFormatted(incoming);
        bool shrank = incoming.Length < previousFormatted.Length;
        if (shrank && raw.Length == oldRaw.Length && raw.Length > 0 && !ShowPrompt)
        {
            raw = raw[..^1];
        }

        string formatted = FormatFromRaw(raw);
        Commit(raw, formatted);
    }

    private string FilterRaw(string input)
    {
        if (_slots.Count == 0)
        {
            return input;
        }

        StringBuilder sb = new(input.Length);
        int slotIndex = 0;
        for (int i = 0; i < input.Length && slotIndex < _slots.Count; i++)
        {
            while (slotIndex < _slots.Count && _slots[slotIndex].Kind == MaskSlotKind.Literal)
            {
                slotIndex++;
            }

            if (slotIndex >= _slots.Count)
            {
                break;
            }

            char ch = input[i];
            if (MatchesSlot(_slots[slotIndex].Kind, ch))
            {
                _ = sb.Append(ch);
                slotIndex++;
            }
        }

        return sb.ToString();
    }

    private string ExtractRawFromFormatted(string formatted)
    {
        StringBuilder sb = new(formatted.Length);
        int slotIndex = 0;
        for (int i = 0; i < formatted.Length && slotIndex < _slots.Count; i++)
        {
            char ch = formatted[i];
            if (ShowPrompt && ch == PromptChar)
            {
                continue;
            }

            if (_slots[slotIndex].Kind == MaskSlotKind.Literal)
            {
                if (ch == _slots[slotIndex].Literal)
                {
                    slotIndex++;
                    continue;
                }

                while (slotIndex < _slots.Count && _slots[slotIndex].Kind == MaskSlotKind.Literal)
                {
                    slotIndex++;
                }
            }

            if (slotIndex < _slots.Count && MatchesSlot(_slots[slotIndex].Kind, ch))
            {
                _ = sb.Append(ch);
                slotIndex++;
            }
        }

        return sb.ToString();
    }

    private string FormatFromRaw(string raw)
    {
        if (_slots.Count == 0)
        {
            return raw;
        }

        StringBuilder sb = new(_slots.Count);
        int rawIndex = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            MaskSlot slot = _slots[i];
            if (slot.Kind == MaskSlotKind.Literal)
            {
                if (IncludeLiterals && (rawIndex < raw.Length || ShowPrompt))
                {
                    _ = sb.Append(slot.Literal);
                }

                continue;
            }

            if (rawIndex < raw.Length)
            {
                _ = sb.Append(raw[rawIndex++]);
            }
            else if (ShowPrompt)
            {
                _ = sb.Append(PromptChar);
            }
            else
            {
                break;
            }
        }

        return sb.ToString();
    }

    private void Commit(string raw, string formatted)
    {
        bool rawChanged = !string.Equals(RawText, raw, StringComparison.Ordinal);
        bool textChanged = !string.Equals(Text, formatted, StringComparison.Ordinal);
        bool wasComplete = IsComplete;
        _lastFormatted = formatted;

        using (new WkSyncScope(ref _syncing))
        {
            if (rawChanged)
            {
                RawText = raw;
            }

            if (textChanged)
            {
                Text = formatted;
            }

            if (!string.Equals(_entry.Text, formatted, StringComparison.Ordinal))
            {
                _entry.Text = formatted;
                _entry.CursorPosition = ShowPrompt
                    ? FindFirstPromptIndex(formatted)
                    : formatted.Length;
            }
        }

        if (wasComplete != IsComplete)
        {
            OnPropertyChanged(nameof(IsComplete));
        }

        if (rawChanged)
        {
            RawTextChanged?.Invoke(this, raw);
        }
    }

    private int FindFirstPromptIndex(string formatted)
    {
        int index = formatted.IndexOf(PromptChar, StringComparison.Ordinal);
        return index >= 0 ? index : formatted.Length;
    }

    private void UpdateBorderState()
    {
        _chrome.ApplyVisualState(IsEnabled, _entry.IsFocused, HasError, IsReadOnly);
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
