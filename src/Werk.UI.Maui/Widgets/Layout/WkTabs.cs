using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Underlined tab bar built from <see cref="WkTabItem"/> entries supporting optional icons and badges.
/// Use <see cref="WkSegmentedControl"/> for compact mode switching.
/// </summary>
public sealed partial class WkTabs : ContentView
{
    private const double IndicatorHeight = 3.0;
    private const double BadgeVerticalPadding = 1.0;

    private readonly Grid _tabsGrid;
    private readonly List<(
        SfEffectsView Effects,
        WkLabel Label,
        WkIcon? Icon,
        BoxView Indicator,
        Border? BadgeBorder,
        WkLabel? BadgeLabel,
        string? SemanticsBase,
        WkPointerState Pointer
    )> _tabVisuals = [];
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkTabs"/> class.
    /// </summary>
    public WkTabs()
    {
        Content = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children =
            {
                new Grid().MinHeight(ControlSizes.HeaderMinHeight).Assign(out _tabsGrid),
                new WkDivider(),
            },
        };

        _itemsSubscription = new(this, RebuildTabs);
    }

    /// <summary>
    /// Occurs when <see cref="SelectedIndex"/> changes.
    /// </summary>
    public event EventHandler<int>? SelectedIndexChanged;

    /// <summary>
    /// Gets or sets the tab descriptors rendered as equal-width tab headers.
    /// </summary>
    /// <remarks>Supports dynamic updates when the supplied collection implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkTabItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active tab.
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
                RebuildTabs();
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

    private void RebuildTabs()
    {
        _tabsGrid.Children.Clear();
        _tabsGrid.ColumnDefinitions.Clear();
        _tabVisuals.Clear();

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

            _tabsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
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

            HorizontalStackLayout headerContent = new HorizontalStackLayout
            {
                Spacing = Spacings.Space75,
                Children = { label },
            }.Center();

            if (icon is not null)
            {
                WkAccessibility.SetDecorative(icon);
                headerContent.Children.Insert(0, icon);
            }

            BoxView indicator = new BoxView
            {
                CornerRadius = new CornerRadius(IndicatorHeight, IndicatorHeight, 0.0, 0.0),
            }
                .Height(IndicatorHeight)
                .Margin(Spacings.Space200, 0.0)
                .FillHorizontal()
                .Bottom()
                .DynamicResource(
                    BoxView.ColorProperty,
                    IsEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabled
                );
            WkAccessibility.SetDecorative(indicator);

            Border? badgeBorder = null;
            WkLabel? badgeLabel = null;
            if (!string.IsNullOrWhiteSpace(item.BadgeText))
            {
                badgeLabel = new WkLabel
                {
                    Text = item.BadgeText,
                    Variant = WkLabelVariant.LabelSmall,
                    IsEnabled = IsEnabled,
                    CustomColorKey = IsEnabled
                        ? ColorKeys.OnPrimaryContainer
                        : ColorKeys.OnSurfaceDisabled,
                };
                WkAccessibility.SetDecorative(badgeLabel);
                badgeBorder = new Border
                {
                    StrokeThickness = ControlSizes.StrokeNone,
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(CornerRadii.Full),
                    },
                    Content = badgeLabel,
                }
                    .Padding(Spacings.Space75, BadgeVerticalPadding)
                    .CenterVertical()
                    .DynamicResource(
                        BackgroundColorProperty,
                        IsEnabled
                            ? ColorKeys.PrimaryContainer
                            : ColorKeys.OnSurfaceDisabledContainer
                    );
                headerContent.Children.Add(badgeBorder);
            }

            SfEffectsView effects = WkToneResources.CreateEffectsView(
                new Grid
                {
                    RowDefinitions = GridRowsColumns.Rows.Define(GridLength.Star, GridLength.Auto),
                    Children = { headerContent.Row(0), indicator.Row(1) },
                }.Paddings(
                    left: Spacings.Space100,
                    top: Spacings.Space150,
                    right: Spacings.Space100
                ),
                isInteractive: IsEnabled
            );

            WkPointerState tabPointer = new(effects, state =>
                WkToneResources.SetDynamicBackground(
                    effects,
                    IsEnabled && state.IsHovered ? ColorKeys.OnSurfaceStateLayerHover : null
                )
            );

            effects.TouchUp += (_, _) =>
            {
                if (IsEnabled)
                {
                    SelectedIndex = capturedIndex;
                }
            };

            string? semanticsBase = WkAccessibility.JoinParts(item.Title, item.BadgeText);
            _tabVisuals.Add(
                (
                    effects,
                    label,
                    icon,
                    indicator,
                    badgeBorder,
                    badgeLabel,
                    semanticsBase,
                    tabPointer
                )
            );
            _tabsGrid.Children.Add(effects.Column(capturedIndex));
        }

        if (_tabVisuals.Count == 0)
        {
            if (SelectedIndex != 0)
            {
                SelectedIndex = 0;
            }

            return;
        }

        if (SelectedIndex < 0 || SelectedIndex >= _tabVisuals.Count)
        {
            SelectedIndex = Math.Clamp(SelectedIndex, 0, _tabVisuals.Count - 1);
        }
        else
        {
            UpdateSelectionVisuals();
        }
    }

    private void ApplyEnabledState()
    {
        foreach (
            (
                SfEffectsView effects,
                WkLabel label,
                WkIcon? icon,
                BoxView indicator,
                Border? badgeBorder,
                WkLabel? badgeLabel,
                string? _,
                WkPointerState pointer
            ) in _tabVisuals
        )
        {
            if (!IsEnabled)
            {
                pointer.Reset();
            }

            WkToneResources.SetInteractive(effects, IsEnabled);
            if (!IsEnabled)
            {
                WkToneResources.SetDynamicBackground(effects, null);
            }

            label.IsEnabled = IsEnabled;
            icon?.IsEnabled = IsEnabled;
            indicator.SetDynamicResource(
                BoxView.ColorProperty,
                IsEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabled
            );
            badgeBorder?.SetDynamicResource(
                BackgroundColorProperty,
                IsEnabled ? ColorKeys.PrimaryContainer : ColorKeys.OnSurfaceDisabledContainer
            );
            if (badgeLabel is not null)
            {
                badgeLabel.IsEnabled = IsEnabled;
                badgeLabel.CustomColorKey = IsEnabled
                    ? ColorKeys.OnPrimaryContainer
                    : ColorKeys.OnSurfaceDisabled;
            }
        }

        UpdateSelectionVisuals();
    }

    private void UpdateSelectionVisuals()
    {
        for (int index = 0; index < _tabVisuals.Count; index++)
        {
            bool selected = index == SelectedIndex;
            (
                SfEffectsView effects,
                WkLabel label,
                WkIcon? icon,
                BoxView indicator,
                _,
                _,
                string? semanticsBase,
                WkPointerState _
            ) = _tabVisuals[index];

            string fgKey =
                !IsEnabled ? ColorKeys.OnSurfaceDisabled
                : selected ? ColorKeys.Primary
                : ColorKeys.OnSurfaceVariant;
            label.CustomColorKey = fgKey;
            if (icon is not null)
            {
                icon.CustomColorKey = fgKey;
                icon.Filled = selected;
            }

            indicator.IsVisible = selected;
            WkAccessibility.SetSemantics(
                effects,
                selected
                    ? WkAccessibility.JoinParts(semanticsBase, WkUIStrings.Current.Selected)
                    : semanticsBase
            );
        }
    }
}
