using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Horizontal scrollable breadcrumb navigation bar built from <see cref="WkBreadcrumbItem"/> segments, collapsing overflow middle segments into a <see cref="Overlays.WkActionMenu"/>.
/// </summary>
public sealed partial class WkBreadcrumbs : ContentView
{
    private const int MinCollapsibleLimit = 2;

    private readonly HorizontalStackLayout _stack;
    private readonly WkActionMenu _overflowMenu;
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBreadcrumbs"/> class.
    /// </summary>
    public WkBreadcrumbs()
    {
        _overflowMenu = new WkActionMenu();
        Content = new Grid
        {
            Children =
            {
                new ScrollView
                {
                    Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
                    Content = new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space25,
                        VerticalOptions = LayoutOptions.Center,
                    }.Assign(out _stack),
                },
                _overflowMenu,
            },
        };

        _itemsSubscription = new(this, RebuildBreadcrumbs);
    }

    /// <summary>
    /// Occurs when a non-final breadcrumb segment or an overflow menu item is selected.
    /// </summary>
    public event EventHandler<WkBreadcrumbItem>? ItemSelected;

    /// <summary>
    /// Gets or sets the ordered breadcrumb segments to display.
    /// </summary>
    /// <remarks>
    /// Observes collection change notifications when the assigned instance supports them. <see langword="null"/> entries are ignored, and the final segment is rendered as non-interactive text.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkBreadcrumbItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of breadcrumb segments shown before middle segments collapse into an overflow menu.
    /// </summary>
    /// <remarks>
    /// Values below <c>2</c> disable collapsing. When collapsing is active, the first segment, an overflow button, and at least one trailing segment are shown.
    /// </remarks>
    [BindableProperty]
    public partial int MaxVisibleItems { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildBreadcrumbs();
                break;
            case nameof(MaxVisibleItems):
            case nameof(IsEnabled):
                RebuildBreadcrumbs();
                break;
        }
    }

    private static HorizontalStackLayout BuildSegmentContent(
        WkBreadcrumbItem item,
        bool isFinal,
        bool isEnabled
    )
    {
        HorizontalStackLayout content = new()
        {
            Spacing = Spacings.Space50,
            VerticalOptions = LayoutOptions.Center,
        };

        if (!string.IsNullOrEmpty(item.Glyph))
        {
            WkIcon icon = new()
            {
                Glyph = item.Glyph,
                Size = WkSize.Small,
                Tone = isFinal ? WkTone.Default : WkTone.Muted,
                IsEnabled = isEnabled,
                VerticalOptions = LayoutOptions.Center,
            };
            WkAccessibility.SetDecorative(icon);
            content.Children.Add(icon);
        }

        WkLabel textLabel = new()
        {
            Text = item.Text,
            Variant = isFinal ? WkLabelVariant.TitleSmall : WkLabelVariant.BodyMedium,
            Tone = isFinal ? WkTone.Default : WkTone.Muted,
            IsEnabled = isEnabled,
            VerticalOptions = LayoutOptions.Center,
            VerticalTextAlignment = TextAlignment.Center,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        if (!isFinal)
        {
            WkAccessibility.SetDecorative(textLabel);
        }

        content.Children.Add(textLabel);
        return content;
    }

    private void RebuildBreadcrumbs()
    {
        _overflowMenu.IsOpen = false;
        _stack.Children.Clear();

        if (Items is not { Count: > 0 } rawItems)
        {
            return;
        }

        List<WkBreadcrumbItem> items = [];
        for (int i = 0; i < rawItems.Count; i++)
        {
            if (rawItems[i] is { } valid)
            {
                items.Add(valid);
            }
        }

        if (items.Count == 0)
        {
            return;
        }

        bool collapseOverflow =
            MaxVisibleItems >= MinCollapsibleLimit && items.Count > MaxVisibleItems;
        if (!collapseOverflow)
        {
            for (int index = 0; index < items.Count; index++)
            {
                if (index > 0)
                {
                    _stack.Children.Add(CreateSeparator());
                }

                bool isFinal = index == items.Count - 1;
                _stack.Children.Add(CreateSegmentView(items[index], isFinal));
            }

            return;
        }

        int trailingCount = Math.Max(1, MaxVisibleItems - 2);
        int trailingStartIndex = items.Count - trailingCount;
        List<WkActionItem> hiddenActionItems = [];
        List<string?> hiddenLabels = [];
        for (int hiddenIndex = 1; hiddenIndex < trailingStartIndex; hiddenIndex++)
        {
            WkBreadcrumbItem hiddenItem = items[hiddenIndex];
            hiddenLabels.Add(hiddenItem.Text);
            hiddenActionItems.Add(
                new WkActionItem
                {
                    Label = hiddenItem.Text,
                    Glyph = hiddenItem.Glyph,
                    Command = hiddenItem.Command,
                    CommandParameter = hiddenItem.CommandParameter,
                    Action = () => ItemSelected?.Invoke(this, hiddenItem),
                }
            );
        }

        _stack.Children.Add(CreateSegmentView(items[0], isFinal: false));
        _stack.Children.Add(CreateSeparator());
        _stack.Children.Add(CreateOverflowButton(hiddenActionItems, hiddenLabels));

        for (int index = trailingStartIndex; index < items.Count; index++)
        {
            _stack.Children.Add(CreateSeparator());
            bool isFinal = index == items.Count - 1;
            _stack.Children.Add(CreateSegmentView(items[index], isFinal));
        }
    }

    private View CreateSegmentView(WkBreadcrumbItem item, bool isFinal)
    {
        Thickness padding = new(Spacings.Space75, Spacings.Space50);
        bool itemEnabled =
            IsEnabled && (item.Command is null || item.Command.CanExecute(item.CommandParameter));
        HorizontalStackLayout body = BuildSegmentContent(item, isFinal, itemEnabled);

        if (isFinal)
        {
            return new ContentView
            {
                Padding = padding,
                VerticalOptions = LayoutOptions.Center,
                Content = body,
            };
        }

        WkPressable pressable = new()
        {
            CornerRadius = new CornerRadius(CornerRadii.Small),
            ContentPadding = padding,
            VerticalOptions = LayoutOptions.Center,
            IsEnabled = IsEnabled,
            Command = item.Command,
            CommandParameter = item.CommandParameter,
            BodyContent = body,
        };
        pressable.Clicked += (_, _) => ItemSelected?.Invoke(this, item);
        WkAccessibility.SetSemantics(pressable, item.Text);
        return pressable;
    }

    private WkPressable CreateOverflowButton(
        IReadOnlyList<WkActionItem> hiddenActionItems,
        List<string?> hiddenLabels
    )
    {
        WkIcon ellipsisIcon = new()
        {
            Glyph = MaterialGlyphs.MoreHoriz,
            Size = WkSize.Small,
            Tone = WkTone.Muted,
            IsEnabled = IsEnabled,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        WkAccessibility.SetDecorative(ellipsisIcon);

        WkPressable overflowButton = new()
        {
            CornerRadius = new CornerRadius(CornerRadii.Small),
            ContentPadding = new Thickness(Spacings.Space75, Spacings.Space50),
            VerticalOptions = LayoutOptions.Center,
            IsEnabled = IsEnabled,
            BodyContent = ellipsisIcon,
        };
        overflowButton.Clicked += (_, _) =>
        {
            if (IsEnabled)
            {
                _overflowMenu.AnchorView = overflowButton;
                _overflowMenu.Items = hiddenActionItems;
                _overflowMenu.IsOpen = true;
            }
        };
        WkAccessibility.SetSemantics(overflowButton, WkAccessibility.JoinParts([.. hiddenLabels]));
        return overflowButton;
    }

    private WkIcon CreateSeparator()
    {
        WkIcon separator = new()
        {
            Glyph = MaterialGlyphs.ChevronRight,
            Size = WkSize.Small,
            Tone = WkTone.Muted,
            IsEnabled = IsEnabled,
            VerticalOptions = LayoutOptions.Center,
        };
        WkAccessibility.SetDecorative(separator);
        return separator;
    }
}
