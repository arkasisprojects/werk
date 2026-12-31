using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Line-level text diff viewer with bounded LCS alignment, semantic add/remove highlighting, and responsive switching between unified and side-by-side layouts.
/// </summary>
public sealed partial class WkDiffViewer : ContentView
{
    private const int MaxLcsLines = 400;

    private readonly WkSegmentedControl _modeToggle;
    private readonly WkLabel _headerLeft;
    private readonly Grid _headerGrid;
    private readonly VerticalStackLayout _rowsStack = new() { Spacing = 0.0 };
    private readonly WkLabel _emptyLabel;
    private bool _syncingToggle;
    private bool _lastCompact;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDiffViewer"/> class.
    /// </summary>
    public WkDiffViewer()
    {
        _modeToggle = new WkSegmentedControl
        {
            Items = (WkSegmentItem[])
                [
                    new WkSegmentItem { Title = WkUIStrings.Current.Unified },
                    new WkSegmentItem { Title = WkUIStrings.Current.SideBySide },
                ],
            SelectedIndex = 0,
            HorizontalOptions = LayoutOptions.End,
        };
        _modeToggle.SelectedIndexChanged += (_, index) =>
        {
            if (!_syncingToggle)
            {
                Mode = index == 1 ? WkDiffMode.SideBySide : WkDiffMode.Unified;
            }
        };

        _headerLeft = new WkLabel { Variant = WkLabelVariant.LabelMedium, Tone = WkTone.Muted };
        _headerGrid = new Grid
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space150, Spacings.Space75),
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children = { _headerLeft.CenterVertical().Column(0), _modeToggle.Column(1) },
        };
        _headerGrid.SetDynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);

        _emptyLabel = new WkLabel
        {
            Text = WkUIStrings.Current.NoDifferences,
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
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
                    _headerGrid,
                    new WkDivider(),
                    _emptyLabel,
                    new ScrollView
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Content = _rowsStack,
                    },
                },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        SizeChanged += (_, _) =>
        {
            _rowsStack.MinimumWidthRequest = Math.Max(0.0, Width - 2.0);
            bool compact = Width is > 0.0 and < WkBreakpoints.Medium;
            if (Mode == WkDiffMode.Auto && compact != _lastCompact)
            {
                _lastCompact = compact;
                Render();
            }
        };

        Render();
    }

    /// <summary>
    /// Gets or sets the baseline text compared against <see cref="ModifiedText"/>.
    /// </summary>
    /// <remarks>
    /// Windows CRLF line endings are normalized to LF. Inputs exceeding 400 lines on either side use index-based comparison instead of LCS alignment.
    /// </remarks>
    [BindableProperty]
    public partial string? OriginalText { get; set; }

    /// <summary>
    /// Gets or sets the updated text compared against <see cref="OriginalText"/>.
    /// </summary>
    /// <remarks>
    /// Windows CRLF line endings are normalized to LF. Inputs exceeding 400 lines on either side use index-based comparison instead of LCS alignment.
    /// </remarks>
    [BindableProperty]
    public partial string? ModifiedText { get; set; }

    /// <summary>
    /// Gets or sets the diff display layout mode.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkDiffMode.Auto"/>, which resolves to <see cref="WkDiffMode.Unified"/> below <see cref="WkBreakpoints.Medium"/> and <see cref="WkDiffMode.SideBySide"/> otherwise.
    /// </remarks>
    [BindableProperty]
    public partial WkDiffMode Mode { get; set; } = WkDiffMode.Auto;

    /// <summary>
    /// Gets or sets the label representing the original text in the header.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.Before"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? OriginalTitle { get; set; }

    /// <summary>
    /// Gets or sets the label representing the modified text in the header.
    /// </summary>
    /// <remarks>
    /// Null or whitespace values fall back to <see cref="WkUIStrings.After"/> from <see cref="WkUIStrings.Current"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? ModifiedTitle { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the unified/side-by-side mode toggle is shown in the header.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowModeToggle { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(OriginalText):
            case nameof(ModifiedText):
            case nameof(Mode):
            case nameof(OriginalTitle):
            case nameof(ModifiedTitle):
            case nameof(ShowModeToggle):
                Render();
                break;
        }
    }

    private static string[] SplitLines(string? text)
    {
        return string.IsNullOrEmpty(text)
            ? []
            : text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
    }

    private static List<DiffEntry> ComputeDiff(string[] oldLines, string[] newLines)
    {
        if (oldLines.Length > MaxLcsLines || newLines.Length > MaxLcsLines)
        {
            return ComputeLinearFallback(oldLines, newLines);
        }

        int m = oldLines.Length;
        int n = newLines.Length;
        int[,] dp = new int[m + 1, n + 1];
        for (int i = m - 1; i >= 0; i--)
        {
            for (int j = n - 1; j >= 0; j--)
            {
                dp[i, j] = string.Equals(oldLines[i], newLines[j], StringComparison.Ordinal)
                    ? dp[i + 1, j + 1] + 1
                    : Math.Max(dp[i + 1, j], dp[i, j + 1]);
            }
        }

        List<DiffEntry> result = [];
        int x = 0;
        int y = 0;
        while (x < m && y < n)
        {
            if (string.Equals(oldLines[x], newLines[y], StringComparison.Ordinal))
            {
                result.Add(
                    new DiffEntry(DiffKind.Unchanged, x + 1, y + 1, oldLines[x], newLines[y])
                );
                x++;
                y++;
            }
            else if (dp[x + 1, y] >= dp[x, y + 1])
            {
                result.Add(new DiffEntry(DiffKind.Removed, x + 1, null, oldLines[x], string.Empty));
                x++;
            }
            else
            {
                result.Add(new DiffEntry(DiffKind.Added, null, y + 1, string.Empty, newLines[y]));
                y++;
            }
        }

        while (x < m)
        {
            result.Add(new DiffEntry(DiffKind.Removed, x + 1, null, oldLines[x], string.Empty));
            x++;
        }

        while (y < n)
        {
            result.Add(new DiffEntry(DiffKind.Added, null, y + 1, string.Empty, newLines[y]));
            y++;
        }

        return result;
    }

    private static List<DiffEntry> ComputeLinearFallback(string[] oldLines, string[] newLines)
    {
        List<DiffEntry> result = [];
        int max = Math.Max(oldLines.Length, newLines.Length);
        for (int i = 0; i < max; i++)
        {
            bool hasOld = i < oldLines.Length;
            bool hasNew = i < newLines.Length;
            if (
                hasOld
                && hasNew
                && string.Equals(oldLines[i], newLines[i], StringComparison.Ordinal)
            )
            {
                result.Add(
                    new DiffEntry(DiffKind.Unchanged, i + 1, i + 1, oldLines[i], newLines[i])
                );
            }
            else
            {
                if (hasOld)
                {
                    result.Add(
                        new DiffEntry(DiffKind.Removed, i + 1, null, oldLines[i], string.Empty)
                    );
                }

                if (hasNew)
                {
                    result.Add(
                        new DiffEntry(DiffKind.Added, null, i + 1, string.Empty, newLines[i])
                    );
                }
            }
        }

        return result;
    }

    private static (string BgKey, string FgKey, string Prefix) ResolveStyle(DiffKind kind)
    {
        return kind switch
        {
            DiffKind.Added => (ColorKeys.SuccessContainer, ColorKeys.OnSuccessContainer, "+"),
            DiffKind.Removed => (ColorKeys.ErrorContainer, ColorKeys.OnErrorContainer, "−"),
            _ => (ColorKeys.SurfaceContainerLowest, ColorKeys.OnSurface, " "),
        };
    }

    private static Grid BuildUnifiedRow(DiffEntry entry)
    {
        (string bgKey, string fgKey, string prefix) = ResolveStyle(entry.Kind);
        string text = entry.Kind == DiffKind.Removed ? entry.OldLine : entry.NewLine;
        string oldNum = entry.OldNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        string newNum = entry.NewNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

        WkLabel gutterOld = new()
        {
            Text = oldNum,
            Variant = WkLabelVariant.Code,
            CustomColorKey = entry.Kind == DiffKind.Unchanged ? ColorKeys.OnSurfaceVariant : fgKey,
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 30.0,
        };
        WkLabel gutterNew = new()
        {
            Text = newNum,
            Variant = WkLabelVariant.Code,
            CustomColorKey = entry.Kind == DiffKind.Unchanged ? ColorKeys.OnSurfaceVariant : fgKey,
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 30.0,
        };
        WkLabel prefixLabel = new()
        {
            Text = prefix,
            Variant = WkLabelVariant.Code,
            CustomColorKey = fgKey,
            WidthRequest = 14.0,
        };
        WkLabel codeLabel = new()
        {
            Text = text,
            Variant = WkLabelVariant.Code,
            CustomColorKey = fgKey,
            LineBreakMode = LineBreakMode.NoWrap,
        };

        return new Grid
        {
            ColumnSpacing = Spacings.Space75,
            Padding = new Thickness(Spacings.Space100, Spacings.Space25),
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(32.0)),
                new ColumnDefinition(new GridLength(32.0)),
                new ColumnDefinition(new GridLength(16.0)),
                new ColumnDefinition(GridLength.Star),
            ],
            Children =
            {
                gutterOld.Column(0),
                gutterNew.Column(1),
                prefixLabel.Column(2),
                codeLabel.Column(3),
            },
        }.DynamicResource(BackgroundColorProperty, bgKey);
    }

    private static Grid BuildSideBySideRow(DiffEntry entry)
    {
        bool leftChanged = entry.Kind == DiffKind.Removed;
        bool rightChanged = entry.Kind == DiffKind.Added;
        (string leftBg, string leftFg, _) = ResolveStyle(
            leftChanged ? DiffKind.Removed : DiffKind.Unchanged
        );
        (string rightBg, string rightFg, _) = ResolveStyle(
            rightChanged ? DiffKind.Added : DiffKind.Unchanged
        );

        Grid leftCell = BuildCell(entry.OldNumber, entry.OldLine, leftBg, leftFg);
        Grid rightCell = BuildCell(entry.NewNumber, entry.NewLine, rightBg, rightFg);
        WkDivider midDivider = new() { Orientation = WkDividerOrientation.Vertical };

        return new Grid
        {
            ColumnSpacing = 0.0,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Auto,
                GridLength.Star
            ),
            Children = { leftCell.Column(0), midDivider.Column(1), rightCell.Column(2) },
        };
    }

    private static Grid BuildCell(int? lineNum, string content, string bgKey, string fgKey)
    {
        WkLabel numLabel = new()
        {
            Text = lineNum?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            Variant = WkLabelVariant.Code,
            CustomColorKey = ColorKeys.OnSurfaceVariant,
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 30.0,
        };
        WkLabel textLabel = new()
        {
            Text = content,
            Variant = WkLabelVariant.Code,
            CustomColorKey = fgKey,
            LineBreakMode = LineBreakMode.NoWrap,
        };

        return new Grid
        {
            ColumnSpacing = Spacings.Space75,
            Padding = new Thickness(Spacings.Space100, Spacings.Space25),
            MinimumWidthRequest = 240.0,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star),
            Children = { numLabel.Column(0), textLabel.Column(1) },
        }.DynamicResource(BackgroundColorProperty, bgKey);
    }

    private void Render()
    {
        bool useSideBySide = Mode switch
        {
            WkDiffMode.Unified => false,
            WkDiffMode.SideBySide => true,
            _ => Width is not (> 0.0 and < WkBreakpoints.Medium),
        };

        _modeToggle.IsVisible = ShowModeToggle;
        using (new WkSyncScope(ref _syncingToggle))
        {
            _modeToggle.SelectedIndex = useSideBySide ? 1 : 0;
        }

        string origTitle = string.IsNullOrWhiteSpace(OriginalTitle)
            ? WkUIStrings.Current.Before
            : OriginalTitle;
        string modTitle = string.IsNullOrWhiteSpace(ModifiedTitle)
            ? WkUIStrings.Current.After
            : ModifiedTitle;
        _headerLeft.Text = $"{origTitle} → {modTitle}";

        string[] oldLines = SplitLines(OriginalText);
        string[] newLines = SplitLines(ModifiedText);
        List<DiffEntry> entries = ComputeDiff(oldLines, newLines);

        int added = 0;
        int removed = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Kind == DiffKind.Added)
            {
                added++;
            }
            else if (entries[i].Kind == DiffKind.Removed)
            {
                removed++;
            }
        }

        _rowsStack.Children.Clear();
        bool noDiff = added == 0 && removed == 0;
        _emptyLabel.IsVisible = noDiff;
        if (noDiff)
        {
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            _rowsStack.Children.Add(
                useSideBySide ? BuildSideBySideRow(entries[i]) : BuildUnifiedRow(entries[i])
            );
        }
    }
}
