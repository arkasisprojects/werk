using System;
using System.Text;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Native cross-platform Markdown renderer displaying headings, paragraphs, inline emphasis, code spans, links, blockquotes, lists, horizontal rules, and fenced code blocks via <see cref="WkCodeBlock"/> without a WebView.
/// </summary>
public sealed partial class WkMarkdownView : ContentView
{
    private readonly VerticalStackLayout _stack = new() { Spacing = Spacings.Space100 };

    /// <summary>
    /// Initializes a new instance of <see cref="WkMarkdownView"/>.
    /// </summary>
    public WkMarkdownView()
    {
        Content = _stack;
        HandlerChanged += (_, _) =>
        {
            if (Handler is not null)
            {
                WkToneResources.TrackThemeChanged(this, static el => ((WkMarkdownView)el).Render());
                Render();
            }
        };
        Unloaded += (_, _) => WkToneResources.UntrackThemeChanged(this);
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                WkToneResources.UntrackThemeChanged(this);
            }
        };
        Render();
    }

    /// <summary>
    /// Occurs when an inline Markdown link is tapped while the control is enabled, supplying the link destination URL string.
    /// </summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>
    /// Gets or sets the Markdown text to parse and render.
    /// </summary>
    /// <remarks>
    /// Supports headings (<c>#</c>–<c>######</c>), paragraphs, fenced code blocks, horizontal rules, blockquotes, unordered and ordered lists, inline code spans, bold (<c>**text**</c>), italic (<c>*text*</c>), and links (<c>[label](url)</c>).
    /// </remarks>
    [BindableProperty]
    public partial string? Markdown { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName is nameof(Markdown) or nameof(IsEnabled))
        {
            Render();
        }
    }

    private static bool IsHorizontalRule(string trimmed)
    {
        if (trimmed.Length < 3)
        {
            return false;
        }

        char ch = trimmed[0];
        if (ch is not ('-' or '*' or '_'))
        {
            return false;
        }

        int count = 0;
        for (int i = 0; i < trimmed.Length; i++)
        {
            if (trimmed[i] == ch)
            {
                count++;
            }
            else if (trimmed[i] != ' ')
            {
                return false;
            }
        }

        return count >= 3;
    }

    private static (int Level, string Text) ParseHeading(string trimmed)
    {
        int level = 0;
        while (level < trimmed.Length && level < 6 && trimmed[level] == '#')
        {
            level++;
        }

        if (level == 0 || level >= trimmed.Length || trimmed[level] != ' ')
        {
            return (0, trimmed);
        }

        return (level, trimmed[(level + 1)..].Trim());
    }

    private static bool TryParseOrderedList(string trimmed, out string marker, out string body)
    {
        int i = 0;
        while (i < trimmed.Length && char.IsAsciiDigit(trimmed[i]))
        {
            i++;
        }

        if (i > 0 && i + 1 < trimmed.Length && trimmed[i] == '.' && trimmed[i + 1] == ' ')
        {
            marker = trimmed[..(i + 1)];
            body = trimmed[(i + 2)..];
            return true;
        }

        marker = string.Empty;
        body = string.Empty;
        return false;
    }

    private static void AppendSpan(
        FormattedString formatted,
        string text,
        Color textColor,
        double fontSize,
        FontAttributes attributes = FontAttributes.None,
        string? fontFamily = null,
        Color? backgroundColor = null
    )
    {
        if (text.Length == 0)
        {
            return;
        }

        Span span = new()
        {
            Text = text,
            TextColor = textColor,
            FontSize = fontSize,
            FontAttributes = attributes,
        };
        if (fontFamily is not null)
        {
            span.FontFamily = fontFamily;
        }

        if (backgroundColor is not null)
        {
            span.BackgroundColor = backgroundColor;
        }

        formatted.Spans.Add(span);
    }

    private static bool TryFindClosing(
        string text,
        int startIndex,
        string delimiter,
        out int foundIndex
    )
    {
        foundIndex = text.IndexOf(delimiter, startIndex, StringComparison.Ordinal);
        return foundIndex > startIndex;
    }

    private void Render()
    {
        _stack.Children.Clear();
        string source = (Markdown ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal);
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        string[] lines = source.Split('\n');
        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            string trimmed = line.Trim();

            if (trimmed.Length == 0)
            {
                i++;
                continue;
            }

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                string language = trimmed[3..].Trim();
                StringBuilder codeBuilder = new();
                i++;
                while (
                    i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal)
                )
                {
                    if (codeBuilder.Length > 0)
                    {
                        _ = codeBuilder.Append('\n');
                    }

                    _ = codeBuilder.Append(lines[i]);
                    i++;
                }

                i++;
                _stack.Children.Add(
                    new WkCodeBlock
                    {
                        Code = codeBuilder.ToString(),
                        Language = string.IsNullOrWhiteSpace(language) ? null : language,
                        ShowLineNumbers = false,
                        IsEnabled = IsEnabled,
                    }
                );
                continue;
            }

            if (IsHorizontalRule(trimmed))
            {
                _stack.Children.Add(new WkDivider());
                i++;
                continue;
            }

            (int headingLevel, string headingText) = ParseHeading(trimmed);
            if (headingLevel > 0)
            {
                WkLabelVariant variant = headingLevel switch
                {
                    1 => WkLabelVariant.HeadlineMedium,
                    2 => WkLabelVariant.TitleLarge,
                    3 => WkLabelVariant.TitleMedium,
                    _ => WkLabelVariant.TitleSmall,
                };
                _stack.Children.Add(
                    new WkLabel
                    {
                        Text = headingText,
                        Variant = variant,
                        IsEnabled = IsEnabled,
                        Margin = new Thickness(
                            0.0,
                            _stack.Children.Count > 0 ? Spacings.Space100 : 0.0,
                            0.0,
                            0.0
                        ),
                    }
                );
                i++;
                continue;
            }

            if (trimmed.StartsWith('>'))
            {
                StringBuilder quoteBuilder = new();
                while (i < lines.Length && lines[i].Trim().StartsWith('>'))
                {
                    string qLine = lines[i].Trim()[1..].TrimStart();
                    if (quoteBuilder.Length > 0)
                    {
                        _ = quoteBuilder.Append(' ');
                    }

                    _ = quoteBuilder.Append(qLine);
                    i++;
                }

                _stack.Children.Add(BuildBlockQuote(quoteBuilder.ToString()));
                continue;
            }

            if (
                trimmed.StartsWith("- ", StringComparison.Ordinal)
                || trimmed.StartsWith("* ", StringComparison.Ordinal)
            )
            {
                _stack.Children.Add(BuildListRow("•", trimmed[2..]));
                i++;
                continue;
            }

            if (TryParseOrderedList(trimmed, out string marker, out string body))
            {
                _stack.Children.Add(BuildListRow(marker, body));
                i++;
                continue;
            }

            StringBuilder paragraph = new();
            while (i < lines.Length)
            {
                string nextTrim = lines[i].Trim();
                if (
                    nextTrim.Length == 0
                    || nextTrim.StartsWith("```", StringComparison.Ordinal)
                    || nextTrim.StartsWith('#')
                    || nextTrim.StartsWith('>')
                    || nextTrim.StartsWith("- ", StringComparison.Ordinal)
                    || nextTrim.StartsWith("* ", StringComparison.Ordinal)
                    || IsHorizontalRule(nextTrim)
                    || TryParseOrderedList(nextTrim, out _, out _)
                )
                {
                    break;
                }

                if (paragraph.Length > 0)
                {
                    _ = paragraph.Append(' ');
                }

                _ = paragraph.Append(nextTrim);
                i++;
            }

            _stack.Children.Add(BuildRichLabel(paragraph.ToString()));
        }
    }

    private Border BuildBlockQuote(string text)
    {
        return new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
            },
            Padding = Thickness.Zero,
            Content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(new GridLength(3.0)),
                    new ColumnDefinition(GridLength.Star),
                ],
                Children =
                {
                    new BoxView()
                        .DynamicResource(BoxView.ColorProperty, ColorKeys.Primary)
                        .Column(0),
                    BuildRichLabel(text, muted: true)
                        .Margins(Spacings.Space150, Spacings.Space100)
                        .Column(1),
                },
            },
        }.DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerLow);
    }

    private Grid BuildListRow(string marker, string body)
    {
        WkLabel markerLabel = new()
        {
            Text = marker,
            Variant = WkLabelVariant.BodyMedium,
            Tone = WkTone.Primary,
            HorizontalTextAlignment = TextAlignment.End,
            IsEnabled = IsEnabled,
        };
        Label contentLabel = BuildRichLabel(body);
        Grid.SetColumn(markerLabel, 0);
        Grid.SetColumn(contentLabel, 1);

        return new Grid
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space100, 0.0, 0.0, 0.0),
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(20.0)),
                new ColumnDefinition(GridLength.Star),
            ],
            Children = { markerLabel, contentLabel },
        };
    }

    private Label BuildRichLabel(string text, bool muted = false)
    {
        Color defaultColor = WkToneResources.ResolveColor(
            !IsEnabled ? ColorKeys.OnSurfaceDisabled
                : muted ? ColorKeys.OnSurfaceVariant
                : ColorKeys.OnSurface,
            Colors.Transparent
        );
        Color codeBg = WkToneResources.ResolveColor(
            ColorKeys.SurfaceContainerHigh,
            Colors.Transparent
        );
        Color linkColor = WkToneResources.ResolveColor(
            IsEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabled,
            Colors.Transparent
        );
        double bodySize = Theme.Typography.BodyMedium.FontSize;
        string codeFont = Theme.Typography.CodeMedium.FontFamily;

        FormattedString formatted = new();
        StringBuilder buffer = new();
        int idx = 0;

        void Flush()
        {
            if (buffer.Length > 0)
            {
                AppendSpan(formatted, buffer.ToString(), defaultColor, bodySize);
                _ = buffer.Clear();
            }
        }

        while (idx < text.Length)
        {
            if (text[idx] == '`' && TryFindClosing(text, idx + 1, "`", out int codeEnd))
            {
                Flush();
                AppendSpan(
                    formatted,
                    text[(idx + 1)..codeEnd],
                    defaultColor,
                    Theme.Typography.CodeMedium.FontSize,
                    fontFamily: codeFont,
                    backgroundColor: codeBg
                );
                idx = codeEnd + 1;
                continue;
            }

            if (
                text[idx] == '*'
                && idx + 1 < text.Length
                && text[idx + 1] == '*'
                && TryFindClosing(text, idx + 2, "**", out int boldEnd)
            )
            {
                Flush();
                AppendSpan(
                    formatted,
                    text[(idx + 2)..boldEnd],
                    defaultColor,
                    bodySize,
                    FontAttributes.Bold
                );
                idx = boldEnd + 2;
                continue;
            }

            if (text[idx] == '*' && TryFindClosing(text, idx + 1, "*", out int italicEnd))
            {
                Flush();
                AppendSpan(
                    formatted,
                    text[(idx + 1)..italicEnd],
                    defaultColor,
                    bodySize,
                    FontAttributes.Italic
                );
                idx = italicEnd + 1;
                continue;
            }

            if (
                text[idx] == '['
                && TryFindClosing(text, idx + 1, "](", out int labelEnd)
                && TryFindClosing(text, labelEnd + 2, ")", out int urlEnd)
            )
            {
                Flush();
                string linkLabel = text[(idx + 1)..labelEnd];
                string linkUrl = text[(labelEnd + 2)..urlEnd];
                Span linkSpan = new()
                {
                    Text = linkLabel,
                    TextColor = linkColor,
                    FontSize = bodySize,
                    TextDecorations = TextDecorations.Underline,
                };
                if (IsEnabled)
                {
                    TapGestureRecognizer tap = new();
                    tap.Tapped += (_, _) => LinkClicked?.Invoke(this, linkUrl);
                    linkSpan.GestureRecognizers.Add(tap);
                }

                formatted.Spans.Add(linkSpan);
                idx = urlEnd + 1;
                continue;
            }

            _ = buffer.Append(text[idx++]);
        }

        Flush();
        return new Label
        {
            FormattedText = formatted,
            FontAutoScalingEnabled = true,
            LineBreakMode = LineBreakMode.WordWrap,
        };
    }
}
