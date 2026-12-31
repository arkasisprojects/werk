using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.DataViz;

/// <summary>
/// GitHub-style calendar activity matrix visualizing daily intensities across configurable weeks with tap-to-inspect readout and a theme-tracked 5-level legend.
/// </summary>
public sealed partial class WkCalendarHeatmap : ContentView
{
    private const int DefaultWeeks = 16;
    private const double DefaultChartHeight = 148.0;
    private const double LegendBoxSize = 11.0;

    private readonly HeatmapDrawable _drawable = new();
    private readonly GraphicsView _canvas;
    private readonly WkLabel _readoutLabel;
    private readonly Border[] _legendSwatches = new Border[5];
    private readonly WkCollectionSubscription _cellsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCalendarHeatmap"/> class.
    /// </summary>
    public WkCalendarHeatmap()
    {
        _canvas = new GraphicsView { Drawable = _drawable, HeightRequest = DefaultChartHeight };
        _canvas.StartInteraction += OnCanvasInteraction;

        _readoutLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelMedium,
            Tone = WkTone.Muted,
            IsVisible = false,
        };

        HorizontalStackLayout legend = new()
        {
            Spacing = Spacings.Space50,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new WkLabel
                {
                    Text = WkUIStrings.Current.Less,
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    VerticalOptions = LayoutOptions.Center,
                },
            },
        };
        for (int i = 0; i < 5; i++)
        {
            Border swatch = new()
            {
                WidthRequest = LegendBoxSize,
                HeightRequest = LegendBoxSize,
                StrokeThickness = ControlSizes.StrokeNone,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(2.0) },
                VerticalOptions = LayoutOptions.Center,
            };
            _legendSwatches[i] = swatch;
            legend.Children.Add(swatch);
        }

        legend.Children.Add(
            new WkLabel
            {
                Text = WkUIStrings.Current.More,
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
                VerticalOptions = LayoutOptions.Center,
            }
        );

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children = { _readoutLabel, _canvas, legend },
        };

        _cellsSubscription = new(this, SyncCells);
        HandlerChanged += (_, _) =>
        {
            if (Handler is not null)
            {
                WkToneResources.TrackThemeChanged(this, static el =>
                    ((WkCalendarHeatmap)el).UpdateColors()
                );
                UpdateColors();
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
        SyncCells();
        UpdateColors();
    }

    /// <summary>
    /// Occurs when a day cell is tapped in the heatmap.
    /// </summary>
    public event EventHandler<WkHeatmapCell>? CellSelected;

    /// <summary>
    /// Gets or sets the daily cell entries rendered in the calendar matrix.
    /// </summary>
    /// <remarks>
    /// Duplicate dates use the last entry provided. Non-finite or negative values are clamped to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkHeatmapCell>? Cells { get; set; }

    /// <summary>
    /// Gets or sets the number of week columns displayed in the heatmap.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>16</c> and is clamped to the inclusive range <c>[4, 53]</c>.
    /// </remarks>
    [BindableProperty]
    public partial int Weeks { get; set; } = DefaultWeeks;

    /// <summary>
    /// Gets or sets the last calendar date included in the heatmap.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, defaults to the current local date from <see cref="TimeProvider.System"/>. Week boundaries follow <see cref="CultureInfo.CurrentCulture"/>.
    /// </remarks>
    [BindableProperty]
    public partial DateOnly? EndDate { get; set; }

    /// <summary>
    /// Gets or sets the semantic color tone used to build the 5-level intensity ramp.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. <see cref="WkTone.Default"/> and <see cref="WkTone.OnPrimary"/> fall back to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets the currently highlighted calendar date, or <see langword="null"/> when no cell is selected.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> binding by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial DateOnly? SelectedDate { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Cells):
                _cellsSubscription.Set(Cells);
                SyncCells();
                break;
            case nameof(Weeks):
            case nameof(EndDate):
                SyncCells();
                break;
            case nameof(SelectedDate):
                _drawable.SelectedDate = SelectedDate;
                UpdateReadoutForSelected();
                _canvas.Invalidate();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                UpdateColors();
                break;
        }
    }

    private static Color Blend(Color a, Color b, float t)
    {
        return Color.FromRgba(
            a.Red + ((b.Red - a.Red) * t),
            a.Green + ((b.Green - a.Green) * t),
            a.Blue + ((b.Blue - a.Blue) * t),
            1f
        );
    }

    private void OnCanvasInteraction(object? sender, TouchEventArgs e)
    {
        if (!IsEnabled || e.Touches.Length == 0)
        {
            return;
        }

        if (
            _drawable.TryHitTest(
                e.Touches[0],
                out DateOnly date,
                out double value,
                out string? tooltip
            )
        )
        {
            SelectedDate = date;
            CellSelected?.Invoke(
                this,
                new WkHeatmapCell
                {
                    Date = date,
                    Value = value,
                    Tooltip = tooltip,
                }
            );
        }
    }

    private void SyncCells()
    {
        int weeks = Math.Clamp(Weeks, 4, 53);
        DateOnly endDate = EndDate
            ?? DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        int firstDow = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        int endOffset = ((int)endDate.DayOfWeek - firstDow + 7) % 7;
        DateOnly startOfLastWeek = endDate.AddDays(-endOffset);
        DateOnly startDate = startOfLastWeek.AddDays(-((weeks - 1) * 7));

        _drawable.Weeks = weeks;
        _drawable.StartDate = startDate;
        _drawable.EndDate = endDate;
        _drawable.CellMap.Clear();

        double maxVal = 0.0;
        if (Cells is { Count: > 0 } cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                WkHeatmapCell cell = cells[i];
                double val = double.IsFinite(cell.Value) ? Math.Max(0.0, cell.Value) : 0.0;
                _drawable.CellMap[cell.Date] = (val, cell.Tooltip);
                if (val > maxVal)
                {
                    maxVal = val;
                }
            }
        }

        _drawable.MaxValue = maxVal > 0.0 ? maxVal : 1.0;
        UpdateReadoutForSelected();
        _canvas.Invalidate();
    }

    private void UpdateReadoutForSelected()
    {
        if (SelectedDate is not { } date)
        {
            _readoutLabel.IsVisible = false;
            return;
        }

        _readoutLabel.Text = _drawable.CellMap.TryGetValue(
            date,
            out (double Value, string? Tooltip) entry
        )
            ? !string.IsNullOrWhiteSpace(entry.Tooltip)
                ? entry.Tooltip
                : $"{date.ToString("d", CultureInfo.CurrentCulture)}: {WkChartPalette.FormatCompactNumber(entry.Value)}"
            : $"{date.ToString("d", CultureInfo.CurrentCulture)}: 0";

        _readoutLabel.IsVisible = true;
    }

    private void UpdateColors()
    {
        if (Handler is null)
        {
            return;
        }

        (string fgKey, string containerKey, _) = WkToneResources.Resolve(
            Tone is WkTone.Default or WkTone.OnPrimary ? WkTone.Primary : Tone
        );
        Color empty = WkToneResources.ResolveColor(
            ColorKeys.SurfaceContainerHigh,
            Colors.Transparent
        );
        Color mid = IsEnabled
            ? WkToneResources.ResolveColor(containerKey, Colors.Transparent)
            : WkToneResources.ResolveColor(
                ColorKeys.OnSurfaceDisabledContainer,
                Colors.Transparent
            );
        Color high = IsEnabled
            ? WkToneResources.ResolveColor(fgKey, Colors.Transparent)
            : WkToneResources.ResolveColor(ColorKeys.OnSurfaceDisabled, Colors.Transparent);

        Color[] levels = [empty, Blend(empty, mid, 0.55f), mid, Blend(mid, high, 0.55f), high];
        _drawable.LevelColors = levels;
        _drawable.LabelColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceVariant,
            Colors.Transparent
        );
        _drawable.SelectionColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurface,
            Colors.Transparent
        );

        for (int i = 0; i < 5; i++)
        {
            _legendSwatches[i].BackgroundColor = levels[i];
        }

        _canvas.Invalidate();
    }
}
