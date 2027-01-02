using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Collapsible, syntax-tinted JSON tree inspector backed by <see cref="JsonDocument"/> with expand-all, collapse-all, and copy actions plus safe parse-error display.
/// Use <see cref="WkCodeBlock"/> for raw unparsed text or other languages.
/// </summary>
public sealed partial class WkJsonViewer : ContentView
{
    private const double IndentStep = Spacings.Space200;
    private const int CopyFeedbackDurationMs = 1200;

    private readonly WkIconButton _copyButton;
    private readonly VerticalStackLayout _rowsStack = new() { Spacing = Spacings.Space25 };
    private readonly WkLabel _errorLabel;
    private readonly HashSet<string> _expandedPaths = [];
    private string? _lastParsedJson;
    private int _copyGeneration;

    /// <summary>
    /// Initializes a new instance of <see cref="WkJsonViewer"/>.
    /// </summary>
    public WkJsonViewer()
    {
        WkButton expandAll = new()
        {
            Text = WkUIStrings.Current.ExpandAll,
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        expandAll.Clicked += (_, _) => SetAllExpanded(expanded: true);

        WkButton collapseAll = new()
        {
            Text = WkUIStrings.Current.CollapseAll,
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        collapseAll.Clicked += (_, _) => SetAllExpanded(expanded: false);

        _copyButton = new WkIconButton
        {
            Glyph = MaterialGlyphs.ContentCopy,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        WkAccessibility.SetSemantics(_copyButton, WkUIStrings.Current.CopyCode);
        _copyButton.Clicked += (_, _) => _ = CopyAsync();

        Grid toolbar = new()
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space100, Spacings.Space50),
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space50,
                    Children = { expandAll, collapseAll },
                }
                    .CenterVertical()
                    .Column(0),
                _copyButton.CenterVertical().Column(1),
            },
        };
        toolbar.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);

        Unloaded += (_, _) => InvalidateCopyFeedback();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                InvalidateCopyFeedback();
            }
        };

        _errorLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Error,
            Margin = new Thickness(Spacings.Space150),
            IsVisible = false,
        };

        Content = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children =
                {
                    toolbar,
                    new WkDivider(),
                    _errorLabel,
                    new ScrollView
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Padding = new Thickness(Spacings.Space150),
                        Content = _rowsStack,
                    },
                },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
    }

    /// <summary>
    /// Occurs after the copy action runs, supplying the payload passed to the clipboard (<see cref="string.Empty"/> when <see cref="Json"/> is <see langword="null"/>).
    /// </summary>
    /// <remarks>This event is raised even if writing to the platform clipboard throws a non-critical exception.</remarks>
    public event EventHandler<string>? Copied;

    /// <summary>
    /// Gets or sets the raw JSON text to parse and render.
    /// </summary>
    /// <remarks>Invalid JSON displays a formatted parse error banner instead of throwing.</remarks>
    [BindableProperty]
    public partial string? Json { get; set; }

    /// <summary>
    /// Gets or sets the maximum nesting depth initially expanded when <see cref="Json"/> is loaded. Defaults to <c>2</c>.
    /// </summary>
    /// <remarks>Negative values are treated as <c>0</c>. Changing this property without changing <see cref="Json"/> does not re-seed already expanded paths.</remarks>
    [BindableProperty]
    public partial int MaxInitialDepth { get; set; } = 2;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName is nameof(Json) or nameof(MaxInitialDepth))
        {
            if (
                propertyName == nameof(Json)
                || !string.Equals(_lastParsedJson, Json, StringComparison.Ordinal)
            )
            {
                _lastParsedJson = Json;
                SeedExpandedPaths();
            }

            Render();
        }
    }

    private static string ResolveValueColorKey(JsonValueKind kind)
    {
        return kind switch
        {
            JsonValueKind.String => ColorKeys.Success,
            JsonValueKind.Number => ColorKeys.Info,
            JsonValueKind.True or JsonValueKind.False => ColorKeys.Warning,
            _ => ColorKeys.OnSurfaceVariant,
        };
    }

    private static string FormatPrimitive(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => $"\"{element.GetString()}\"",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "null",
            _ => element.GetRawText(),
        };
    }

    private static int CountObjectProperties(JsonElement obj)
    {
        int count = 0;
        foreach (JsonProperty _ in obj.EnumerateObject())
        {
            count++;
        }

        return count;
    }

    private void SeedExpandedPaths()
    {
        _expandedPaths.Clear();
        if (string.IsNullOrWhiteSpace(Json))
        {
            return;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(Json);
            CollectPaths(doc.RootElement, "$", 0, Math.Max(0, MaxInitialDepth));
        }
        catch (JsonException) { }
    }

    private void CollectPaths(JsonElement element, string path, int depth, int maxDepth)
    {
        if (depth >= maxDepth)
        {
            return;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            _ = _expandedPaths.Add(path);
            foreach (JsonProperty prop in element.EnumerateObject())
            {
                CollectPaths(prop.Value, $"{path}.{prop.Name}", depth + 1, maxDepth);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            _ = _expandedPaths.Add(path);
            int idx = 0;
            foreach (JsonElement item in element.EnumerateArray())
            {
                CollectPaths(
                    item,
                    $"{path}[{idx.ToString(CultureInfo.InvariantCulture)}]",
                    depth + 1,
                    maxDepth
                );
                idx++;
            }
        }
    }

    private void SetAllExpanded(bool expanded)
    {
        if (expanded)
        {
            _expandedPaths.Clear();
            if (!string.IsNullOrWhiteSpace(Json))
            {
                try
                {
                    using JsonDocument doc = JsonDocument.Parse(Json);
                    CollectPaths(doc.RootElement, "$", 0, int.MaxValue);
                }
                catch (JsonException) { }
            }
        }
        else
        {
            _expandedPaths.Clear();
        }

        Render();
    }

    private void Render()
    {
        _rowsStack.Children.Clear();
        if (string.IsNullOrWhiteSpace(Json))
        {
            _errorLabel.IsVisible = false;
            return;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(Json);
            _errorLabel.IsVisible = false;
            RenderElement(doc.RootElement, "$", key: null, depth: 0);
        }
        catch (JsonException ex)
        {
            _errorLabel.Text = $"{WkUIStrings.Current.InvalidJson}: {ex.Message}";
            _errorLabel.IsVisible = true;
        }
    }

    private void RenderElement(JsonElement element, string path, string? key, int depth)
    {
        bool isContainer = element.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        HorizontalStackLayout row = new()
        {
            Spacing = Spacings.Space50,
            Padding = new Thickness(depth * IndentStep, 0.0, 0.0, 0.0),
            VerticalOptions = LayoutOptions.Center,
        };

        if (isContainer)
        {
            bool expanded = _expandedPaths.Contains(path);
            WkIcon chevron = new()
            {
                Glyph = expanded
                    ? MaterialGlyphs.KeyboardArrowDown
                    : MaterialGlyphs.KeyboardArrowRight,
                Size = WkSize.Small,
                Tone = WkTone.Muted,
            };
            row.Children.Add(chevron.CenterVertical());

            if (key is not null)
            {
                row.Children.Add(
                    new WkLabel
                    {
                        Text = $"\"{key}\":",
                        Variant = WkLabelVariant.Code,
                        CustomColorKey = ColorKeys.Primary,
                    }
                );
            }

            int count =
                element.ValueKind == JsonValueKind.Object
                    ? CountObjectProperties(element)
                    : element.GetArrayLength();
            string summary =
                element.ValueKind == JsonValueKind.Object
                    ? (expanded ? "{" : $"{{ {count.ToString(CultureInfo.InvariantCulture)} }}")
                    : (expanded ? "[" : $"[ {count.ToString(CultureInfo.InvariantCulture)} ]");

            row.Children.Add(
                new WkLabel
                {
                    Text = summary,
                    Variant = WkLabelVariant.Code,
                    Tone = WkTone.Muted,
                }
            );

            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                if (!_expandedPaths.Remove(path))
                {
                    _ = _expandedPaths.Add(path);
                }

                Render();
            };
            row.GestureRecognizers.Add(tap);
            _rowsStack.Children.Add(row);

            if (expanded)
            {
                if (element.ValueKind == JsonValueKind.Object)
                {
                    foreach (JsonProperty prop in element.EnumerateObject())
                    {
                        RenderElement(prop.Value, $"{path}.{prop.Name}", prop.Name, depth + 1);
                    }
                }
                else
                {
                    int idx = 0;
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        string indexStr = idx.ToString(CultureInfo.InvariantCulture);
                        RenderElement(item, $"{path}[{indexStr}]", indexStr, depth + 1);
                        idx++;
                    }
                }

                _rowsStack.Children.Add(
                    new WkLabel
                    {
                        Text = element.ValueKind == JsonValueKind.Object ? "}" : "]",
                        Variant = WkLabelVariant.Code,
                        Tone = WkTone.Muted,
                        Padding = new Thickness((depth * IndentStep) + 22.0, 0.0, 0.0, 0.0),
                    }
                );
            }

            return;
        }

        row.Padding = new Thickness((depth * IndentStep) + 22.0, 0.0, 0.0, 0.0);
        if (key is not null)
        {
            row.Children.Add(
                new WkLabel
                {
                    Text = $"\"{key}\":",
                    Variant = WkLabelVariant.Code,
                    CustomColorKey = ColorKeys.Primary,
                }
            );
        }

        row.Children.Add(
            new WkLabel
            {
                Text = FormatPrimitive(element),
                Variant = WkLabelVariant.Code,
                CustomColorKey = ResolveValueColorKey(element.ValueKind),
            }
        );
        _rowsStack.Children.Add(row);
    }

    private async Task CopyAsync()
    {
        if (!IsEnabled)
        {
            return;
        }

        int generation = ++_copyGeneration;
        string payload = Json ?? string.Empty;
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
