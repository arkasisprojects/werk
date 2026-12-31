using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Read-only monospace code or log viewer framed in a card with optional header, language tag, line numbers, scrolling, and one-tap clipboard copy.
/// Use <see cref="WkKeyValueList"/> for structured key-value rows.
/// </summary>
public sealed partial class WkCodeBlock : ContentView
{
    private const int CopyFeedbackDurationMs = 1200;

    private readonly Grid _headerRow;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _languageLabel;
    private readonly WkIconButton _copyButton;
    private readonly WkDivider _headerDivider;
    private readonly ScrollView _scrollView;
    private readonly WkLabel _gutterLabel;
    private readonly WkDivider _gutterDivider;
    private readonly WkLabel _codeLabel;
    private int _copyGeneration;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCodeBlock"/> class.
    /// </summary>
    public WkCodeBlock()
    {
        _titleLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelLarge,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
        };
        _languageLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Muted,
            IsVisible = false,
        };
        _copyButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.ContentCopy,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        SemanticProperties.SetDescription(_copyButton, WkUIStrings.Current.CopyCode);
        _copyButton.Clicked += (_, _) => _ = CopyCodeAsync();

        _headerRow = new Grid
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space150, Spacings.Space75),
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto
            ),
            Children =
            {
                _titleLabel.CenterVertical().Column(0),
                _languageLabel.CenterVertical().Column(1),
                _copyButton.CenterVertical().Column(2),
            },
        };
        _headerRow.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);
        _headerDivider = new WkDivider();

        _gutterLabel = new WkLabel
        {
            Variant = WkLabelVariant.Code,
            Tone = WkTone.Muted,
            HorizontalTextAlignment = TextAlignment.End,
            LineBreakMode = LineBreakMode.NoWrap,
        };
        _gutterDivider = new WkDivider { Orientation = WkDividerOrientation.Vertical };
        _codeLabel = new WkLabel
        {
            Variant = WkLabelVariant.Code,
            LineBreakMode = LineBreakMode.NoWrap,
        };

        Grid bodyGrid = new()
        {
            ColumnSpacing = Spacings.Space150,
            Padding = new Thickness(Spacings.Space150, Spacings.Space125),
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Auto,
                GridLength.Star
            ),
            Children = { _gutterLabel.Column(0), _gutterDivider.Column(1), _codeLabel.Column(2) },
        };
        _scrollView = new ScrollView { Orientation = ScrollOrientation.Both, Content = bodyGrid };
        _scrollView.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerLow);

        Content = new WkCard
        {
            Variant = WkCardVariant.Outlined,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children = { _headerRow, _headerDivider, _scrollView },
            },
        }.Padding(0);

        Unloaded += (_, _) => InvalidateCopyFeedback();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                InvalidateCopyFeedback();
            }
        };

        UpdateHeader();
        UpdateCode();
    }

    /// <summary>
    /// Occurs after the copy button is activated while enabled, supplying the raw code payload.
    /// </summary>
    /// <remarks>
    /// Raised even if the platform clipboard operation fails with a non-critical exception.
    /// </remarks>
    public event EventHandler<string>? Copied;

    /// <summary>
    /// Gets or sets the code or log text displayed in the viewer.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="string.Empty"/>. Windows CRLF line endings are normalized to LF for display and line-number generation.
    /// </remarks>
    [BindableProperty]
    public partial string Code { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional title displayed in the header bar.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the optional language tag displayed in the header bar before the copy button.
    /// </summary>
    [BindableProperty]
    public partial string? Language { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the line-number gutter and its vertical divider are displayed.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowLineNumbers { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the clipboard copy button is displayed in the header bar.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. When <see langword="false"/> and both <see cref="Title"/> and <see cref="Language"/> are blank, the entire header bar is hidden.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowCopyButton { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum height, in device-independent units, of the scrollable code viewport.
    /// </summary>
    /// <remarks>
    /// Non-positive or non-finite values clear the maximum height constraint.
    /// </remarks>
    [BindableProperty]
    public partial double MaxHeight { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Code):
            case nameof(ShowLineNumbers):
                UpdateCode();
                break;
            case nameof(Title):
            case nameof(Language):
            case nameof(ShowCopyButton):
                UpdateHeader();
                break;
            case nameof(MaxHeight):
                if (double.IsFinite(MaxHeight) && MaxHeight > 0.0)
                {
                    _scrollView.MaximumHeightRequest = MaxHeight;
                }
                else
                {
                    _scrollView.ClearValue(MaximumHeightRequestProperty);
                }

                break;
            case nameof(IsEnabled):
                _titleLabel.IsEnabled = IsEnabled;
                _languageLabel.IsEnabled = IsEnabled;
                _copyButton.IsEnabled = IsEnabled;
                _gutterLabel.IsEnabled = IsEnabled;
                _codeLabel.IsEnabled = IsEnabled;
                break;
        }
    }

    private void UpdateHeader()
    {
        bool hasTitle = !string.IsNullOrWhiteSpace(Title);
        bool hasLanguage = !string.IsNullOrWhiteSpace(Language);
        _titleLabel.Text = Title ?? string.Empty;
        _titleLabel.IsVisible = hasTitle;
        _languageLabel.Text = Language ?? string.Empty;
        _languageLabel.IsVisible = hasLanguage;
        _copyButton.IsVisible = ShowCopyButton;

        bool showHeader = hasTitle || hasLanguage || ShowCopyButton;
        _headerRow.IsVisible = showHeader;
        _headerDivider.IsVisible = showHeader;
    }

    private void UpdateCode()
    {
        string normalized = (Code ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal);
        _codeLabel.Text = normalized;
        _gutterLabel.IsVisible = ShowLineNumbers;
        _gutterDivider.IsVisible = ShowLineNumbers;

        if (!ShowLineNumbers)
        {
            _gutterLabel.Text = string.Empty;
            return;
        }

        int lineCount = 1;
        for (int i = 0; i < normalized.Length; i++)
        {
            if (normalized[i] == '\n')
            {
                lineCount++;
            }
        }

        List<string> numbers = [];
        for (int line = 1; line <= lineCount; line++)
        {
            numbers.Add(line.ToString(System.Globalization.CultureInfo.CurrentCulture));
        }

        _gutterLabel.Text = string.Join('\n', numbers);
    }

    private async Task CopyCodeAsync()
    {
        if (!IsEnabled)
        {
            return;
        }

        int generation = ++_copyGeneration;
        string payload = Code ?? string.Empty;
        try
        {
            await Clipboard.Default.SetTextAsync(payload);
        }
        catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex)) { }

        Copied?.Invoke(this, payload);
        if (generation != _copyGeneration)
        {
            return;
        }

        _copyButton.Glyph = MaterialGlyphs.Check;
        _copyButton.Tone = WkTone.Success;

        await Task.Delay(CopyFeedbackDurationMs);
        if (generation != _copyGeneration)
        {
            return;
        }

        _copyButton.Glyph = MaterialGlyphs.ContentCopy;
        _copyButton.Tone = WkTone.Muted;
    }

    private void InvalidateCopyFeedback()
    {
        _copyGeneration++;
        _copyButton.Glyph = MaterialGlyphs.ContentCopy;
        _copyButton.Tone = WkTone.Muted;
    }
}
