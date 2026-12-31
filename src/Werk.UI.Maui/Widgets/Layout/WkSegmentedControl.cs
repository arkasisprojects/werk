using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Compact rounded multi-segment selector built from <see cref="WkSegmentItem"/> entries for switching views or modes in place.
/// Use <see cref="WkTabs"/> for full-width underlined tab navigation.
/// </summary>
public sealed partial class WkSegmentedControl : ContentView
{
    private readonly Border _trackBorder;
    private readonly Grid _segmentsGrid;
    private readonly List<(
        Border Pill,
        SfEffectsView Effects,
        WkLabel Label,
        WkIcon? Icon,
        string Title,
        WkPointerState Pointer
    )> _segmentVisuals = [];
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkSegmentedControl"/> class.
    /// </summary>
    public WkSegmentedControl()
    {
        Content = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Content = new Grid { ColumnSpacing = Spacings.Space50 }.Assign(out _segmentsGrid),
        }
            .Padding(Spacings.Space50)
            .DynamicResources(
                (BackgroundColorProperty, ColorKeys.SurfaceContainer),
                (Border.StrokeProperty, ColorKeys.OutlineVariant)
            )
            .Assign(out _trackBorder);

        _itemsSubscription = new(this, RebuildSegments);
    }

    /// <summary>
    /// Occurs when <see cref="SelectedIndex"/> changes.
    /// </summary>
    public event EventHandler<int>? SelectedIndexChanged;

    /// <summary>
    /// Gets or sets the segment descriptors rendered as equal-width options.
    /// </summary>
    /// <remarks>Supports dynamic updates when the supplied collection implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkSegmentItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active segment.
    /// </summary>
    /// <remarks>Defaults to two-way binding. Values outside the bounds of <see cref="Items"/> are clamped to <c>[0, Items.Count - 1]</c>, or <c>0</c> when <see cref="Items"/> is empty.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int SelectedIndex { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildSegments();
                break;
            case nameof(SelectedIndex):
                if (Items is { Count: > 0 } currentItems)
                {
                    int clamped = Math.Clamp(SelectedIndex, 0, currentItems.Count - 1);
                    if (clamped != SelectedIndex)
                    {
                        SelectedIndex = clamped;
                        break;
                    }
                }
                else if (SelectedIndex != 0)
                {
                    SelectedIndex = 0;
                    break;
                }

                UpdateSelectionVisuals();
                SelectedIndexChanged?.Invoke(this, SelectedIndex);
                break;
            case nameof(IsEnabled):
                ApplyEnabledState();
                break;
        }
    }

    private void RebuildSegments()
    {
        _segmentsGrid.Children.Clear();
        _segmentsGrid.ColumnDefinitions.Clear();
        _segmentVisuals.Clear();

        if (Items is not { Count: > 0 } items)
        {
            if (SelectedIndex != 0)
            {
                SelectedIndex = 0;
            }

            return;
        }

        int visualIndex = 0;
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index] is not { } item)
            {
                continue;
            }

            _segmentsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int capturedIndex = visualIndex++;

            WkIcon? icon = string.IsNullOrEmpty(item.Glyph)
                ? null
                : new()
                {
                    Glyph = item.Glyph,
                    Size = WkSize.Small,
                    IsEnabled = IsEnabled,
                };

            WkLabel label = new WkLabel
            {
                Text = item.Title,
                Variant = WkLabelVariant.LabelLarge,
                IsEnabled = IsEnabled,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
            }.CenterVertical();
            WkAccessibility.SetDecorative(label);

            HorizontalStackLayout contentStack = new HorizontalStackLayout
            {
                Spacing = Spacings.Space75,
                Children = { label },
            }
                .Padding(Spacings.Space150, Spacings.Space75)
                .Center();

            if (icon is not null)
            {
                WkAccessibility.SetDecorative(icon);
                contentStack.Children.Insert(0, icon);
            }

            SfEffectsView effects = WkToneResources.CreateEffectsView(
                contentStack,
                isInteractive: IsEnabled
            );
            effects.TouchUp += (_, _) =>
            {
                if (IsEnabled)
                {
                    SelectedIndex = capturedIndex;
                }
            };

            Border pill = new Border
            {
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                },
                Content = effects,
            }
                .MinHeight(ControlSizes.SmallControlHeight)
                .Padding(0);

            WkPointerState pointer = new(pill, () =>
            {
                if (IsEnabled)
                {
                    UpdateSelectionVisuals();
                }
            });
            _segmentVisuals.Add((pill, effects, label, icon, item.Title, pointer));
            _segmentsGrid.Children.Add(pill.Column(capturedIndex));
        }

        if (_segmentVisuals.Count == 0)
        {
            if (SelectedIndex != 0)
            {
                SelectedIndex = 0;
            }

            return;
        }

        if (SelectedIndex < 0 || SelectedIndex >= _segmentVisuals.Count)
        {
            SelectedIndex = Math.Clamp(SelectedIndex, 0, _segmentVisuals.Count - 1);
        }
        else
        {
            UpdateSelectionVisuals();
        }
    }

    private void ApplyEnabledState()
    {
        WkToneResources.SetDynamicStroke(
            _trackBorder,
            IsEnabled ? ColorKeys.OutlineVariant : ColorKeys.OutlineDisabled
        );
        WkToneResources.SetDynamicBackground(
            _trackBorder,
            IsEnabled ? ColorKeys.SurfaceContainer : ColorKeys.OnSurfaceDisabledSubtle
        );

        foreach (
            (
                Border _,
                SfEffectsView effects,
                WkLabel label,
                WkIcon? icon,
                string _,
                WkPointerState pointer
            ) in _segmentVisuals
        )
        {
            if (!IsEnabled)
            {
                pointer.Reset();
            }

            WkToneResources.SetInteractive(effects, IsEnabled);
            label.IsEnabled = IsEnabled;
            icon?.IsEnabled = IsEnabled;
        }

        UpdateSelectionVisuals();
    }

    private void UpdateSelectionVisuals()
    {
        for (int index = 0; index < _segmentVisuals.Count; index++)
        {
            bool selected = index == SelectedIndex;
            (
                Border pill,
                SfEffectsView effects,
                WkLabel label,
                WkIcon? icon,
                string title,
                WkPointerState pointer
            ) = _segmentVisuals[index];
            bool hovered = IsEnabled && pointer.IsHovered;

            string fgKey;
            if (selected)
            {
                WkToneResources.SetDynamicBackground(
                    pill,
                    IsEnabled ? ColorKeys.SecondaryContainer : ColorKeys.OnSurfaceDisabledContainer
                );
                WkElevation.SetLevel(pill, 0);
                fgKey = IsEnabled ? ColorKeys.OnSecondaryContainer : ColorKeys.OnSurfaceDisabled;
            }
            else if (hovered)
            {
                WkToneResources.SetDynamicBackground(pill, ColorKeys.OnSurfaceStateLayerHover);
                WkElevation.SetLevel(pill, 0);
                fgKey = ColorKeys.OnSurface;
            }
            else
            {
                WkToneResources.SetDynamicBackground(pill, null);
                WkElevation.SetLevel(pill, 0);
                fgKey = IsEnabled ? ColorKeys.OnSurfaceVariant : ColorKeys.OnSurfaceDisabled;
            }

            label.CustomColorKey = fgKey;
            icon?.CustomColorKey = fgKey;
            WkAccessibility.SetSemantics(
                effects,
                selected ? WkAccessibility.JoinParts(title, WkUIStrings.Current.Selected) : title
            );
        }
    }
}
