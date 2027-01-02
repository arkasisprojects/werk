using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Vertical chronological event list rendered from <see cref="WkTimelineItem"/> entries with a connected indicator rail, optional icons, timestamps, and descriptions.
/// Use <see cref="WkStepIndicator"/> for horizontal short wizard progress.
/// </summary>
public sealed partial class WkTimeline : ContentView
{
    private const double RailWidth = 28.0;
    private const double NodeSizeLarge = 28.0;
    private const double NodeSizeDot = 12.0;
    private const double LineThickness = 1.5;

    private readonly VerticalStackLayout _itemsStack = new() { Spacing = 0.0 };
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTimeline"/> class.
    /// </summary>
    public WkTimeline()
    {
        Content = _itemsStack;
        _itemsSubscription = new(this, RebuildItems);
        RebuildItems();
    }

    /// <summary>
    /// Gets or sets the ordered collection of event descriptors rendered vertically along the rail.
    /// </summary>
    /// <remarks>
    /// Rebuilds the timeline rows when replaced or when the underlying collection raises change notifications. Null entries are skipped.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkTimelineItem>? Items { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildItems();
                break;
            case nameof(IsEnabled):
                RebuildItems();
                break;
        }
    }

    private static (string FillKey, string IconKey, string? StrokeKey) ResolveNodeColors(
        WkTimelineItem item,
        bool isEnabled
    )
    {
        if (!isEnabled)
        {
            return (
                ColorKeys.OnSurfaceDisabledContainer,
                ColorKeys.OnSurfaceDisabled,
                ColorKeys.OutlineDisabled
            );
        }

        if (item.Tone is WkTone.Default or WkTone.Muted)
        {
            return item.IsActive
                ? (ColorKeys.OnSurfaceVariant, ColorKeys.Surface, null)
                : (
                    ColorKeys.SurfaceContainerHigh,
                    ColorKeys.OnSurfaceVariant,
                    ColorKeys.OnSurfaceVariant
                );
        }

        WkTone effectiveTone = item.Tone == WkTone.OnPrimary ? WkTone.Primary : item.Tone;
        if (item.IsActive)
        {
            (string activeFill, string activeIcon) = WkToneResources.ResolveFilled(effectiveTone);
            return (activeFill, activeIcon, null);
        }

        (string fgKey, string containerKey, _) = WkToneResources.Resolve(effectiveTone);
        return (containerKey, fgKey, fgKey);
    }

    private void RebuildItems()
    {
        _itemsStack.Children.Clear();
        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } item)
            {
                continue;
            }

            bool isFirst = i == 0;
            bool isLast = i == items.Count - 1;
            _itemsStack.Children.Add(BuildRow(item, isFirst, isLast));
        }
    }

    private Grid BuildRow(WkTimelineItem item, bool isFirst, bool isLast)
    {
        bool hasGlyph = !string.IsNullOrEmpty(item.Glyph);
        double nodeSize = hasGlyph || item.IsActive ? NodeSizeLarge : NodeSizeDot;
        (string fillKey, string iconKey, string? strokeKey) = ResolveNodeColors(item, IsEnabled);

        BoxView topLine = new()
        {
            WidthRequest = LineThickness,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Fill,
            IsVisible = !isFirst,
        };
        topLine.SetDynamicResource(BoxView.ColorProperty, ColorKeys.OutlineVariant);

        BoxView bottomLine = new()
        {
            WidthRequest = LineThickness,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Fill,
            IsVisible = !isLast,
        };
        bottomLine.SetDynamicResource(BoxView.ColorProperty, ColorKeys.OutlineVariant);

        Border nodeFill = new()
        {
            InputTransparent = true,
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
        };
        WkToneResources.SetDynamicBackground(nodeFill, fillKey);

        Grid node = new()
        {
            WidthRequest = nodeSize,
            HeightRequest = nodeSize,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { nodeFill },
        };

        if (strokeKey is not null)
        {
            Border nodeStroke = new()
            {
                InputTransparent = true,
                BackgroundColor = Microsoft.Maui.Graphics.Colors.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
            };
            WkToneResources.SetDynamicStroke(nodeStroke, strokeKey, ControlSizes.StrokeThin);
            node.Children.Add(nodeStroke);
        }

        if (hasGlyph)
        {
            WkIcon icon = new()
            {
                Glyph = item.Glyph ?? string.Empty,
                Size = WkSize.Small,
                CustomColorKey = iconKey,
                InputTransparent = true,
            };
            node.Children.Add(icon.Center());
        }

        Grid rail = new()
        {
            WidthRequest = RailWidth,
            RowDefinitions = GridRowsColumns.Rows.Define(
                new GridLength(Spacings.Space50),
                GridLength.Auto,
                GridLength.Star
            ),
            Children = { topLine.Row(0), node.Row(1), bottomLine.Row(2) },
        };

        Grid headerRow = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                new WkLabel
                {
                    Text = item.Title,
                    Variant = item.IsActive ? WkLabelVariant.TitleSmall : WkLabelVariant.BodyMedium,
                    IsEnabled = IsEnabled,
                }.Column(0),
            },
        };
        if (!string.IsNullOrWhiteSpace(item.Timestamp))
        {
            headerRow.Children.Add(
                new WkLabel
                {
                    Text = item.Timestamp,
                    Variant = WkLabelVariant.LabelMedium,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.End,
                    IsEnabled = IsEnabled,
                }
                    .CenterVertical()
                    .Column(1)
            );
        }

        VerticalStackLayout contentStack = new()
        {
            Spacing = Spacings.Space25,
            Padding = new Thickness(0.0, Spacings.Space25, 0.0, isLast ? 0.0 : Spacings.Space250),
            Children = { headerRow },
        };
        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            contentStack.Children.Add(
                new WkLabel
                {
                    Text = item.Description,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    IsEnabled = IsEnabled,
                }
            );
        }

        return new Grid
        {
            ColumnSpacing = Spacings.Space150,
            ColumnDefinitions = GridRowsColumns.Columns.Define(RailWidth, GridLength.Star),
            Children = { rail.Column(0), contentStack.Column(1) },
        };
    }
}
