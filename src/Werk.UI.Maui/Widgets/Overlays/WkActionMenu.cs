using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Popup menu displaying <see cref="WkActionItem"/> entries anchored to an <see cref="AnchorView"/> or opened imperatively via <see cref="Show"/>; also backs <see cref="Buttons.WkSplitButton"/> and <see cref="Layout.WkBreadcrumbs"/> overflow menus.
/// Use <see cref="WkPopover"/> for arbitrary anchored content, <see cref="WkBottomSheet"/> for bottom sheets, or <see cref="WkDialog"/> for modal confirmations.
/// </summary>
public sealed partial class WkActionMenu : ContentView
{
    private const double EstimatedItemHeight = 44.0;
    private const double EstimatedHeaderHeight = 36.0;
    private const double MenuVerticalPadding = 16.0;

    private readonly WkPopupHost _popupHost;
    private readonly WkCollectionSubscription _itemsSubscription;
    private bool _needsClosedEvent;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkActionMenu"/> class.
    /// </summary>
    public WkActionMenu()
    {
        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: true,
            preferredWidth: WkPopupFactory.ActionMenuWidth
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentOwnedPopup,
            onClosed: HandlePopupClosed
        );
        _itemsSubscription = new(this, RefreshOpenMenu);

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when an open action menu closes, either after item selection or dismissal.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the optional header text displayed above the menu items.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the action items rendered in the menu.
    /// </summary>
    /// <remarks>
    /// Opening is ignored when this collection is <see langword="null"/> or empty; clearing it while open dismisses the menu without raising <see cref="Closed"/>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkActionItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the view to which the menu popup is anchored when opened.
    /// </summary>
    /// <remarks>
    /// When the anchor is <see langword="null"/>, unloaded, hidden, or unmeasured, the menu falls back to unanchored presentation.
    /// </remarks>
    [BindableProperty]
    public partial View? AnchorView { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the popup relative to <see cref="AnchorView"/>. Defaults to <see cref="WkActionMenuPlacement.Auto"/>.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement Placement { get; set; } = WkActionMenuPlacement.Auto;

    /// <summary>
    /// Gets or sets a value indicating whether the menu popup is currently open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so user dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Displays a transient action menu populated with <paramref name="items"/> relative to <paramref name="anchor"/>.
    /// </summary>
    /// <param name="anchor">The view to anchor the popup to, or <see langword="null"/> to present it unanchored.</param>
    /// <param name="items">The actions to display. If <see langword="null"/> or empty, no popup is shown.</param>
    /// <param name="title">Optional header text rendered above the items.</param>
    /// <param name="placement">Preferred placement relative to <paramref name="anchor"/>.</param>
    public static void Show(
        View? anchor,
        IReadOnlyList<WkActionItem>? items,
        string? title = null,
        WkActionMenuPlacement placement = WkActionMenuPlacement.Auto
    )
    {
        if (items is not { Count: > 0 })
        {
            return;
        }

        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: anchor is { Handler: not null, IsLoaded: true, IsVisible: true },
            preferredWidth: WkPopupFactory.ActionMenuWidth
        );
        popup.Closed += (_, _) => WkPopupFactory.DetachPopup(popup, clearContentTemplate: true);
        WkPopupFactory.AttachStaticUnloadHost(popup, anchor);
        popup.ContentTemplate = new DataTemplate(() =>
            BuildMenuContent(popup, title, items, onItemSelected: null)
        );
        WkPopupPlacement.Present(
            popup,
            anchor,
            placement,
            WkPopupFactory.ActionMenuWidth,
            EstimateMenuHeight(title, items.Count)
        );
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                RefreshOpenMenu();
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RefreshOpenMenu();
                break;
            case nameof(IsOpen):
                if (!IsOpen && !_popupHost.IsSyncingOpenState)
                {
                    _needsClosedEvent = false;
                }

                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static double EstimateMenuHeight(string? title, int itemCount)
    {
        double header = string.IsNullOrWhiteSpace(title) ? 0.0 : EstimatedHeaderHeight;
        return MenuVerticalPadding + header + (itemCount * EstimatedItemHeight);
    }

    private static VerticalStackLayout BuildMenuContent(
        SfPopup popup,
        string? title,
        IReadOnlyList<WkActionItem>? items,
        Action? onItemSelected
    )
    {
        bool itemActivated = false;
        VerticalStackLayout stack = new VerticalStackLayout { Spacing = Spacings.Space25 }
            .Padding(Spacings.Space75)
            .DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);

        if (!string.IsNullOrWhiteSpace(title))
        {
            stack.Children.Add(
                new WkLabel
                {
                    Text = title,
                    Variant = WkLabelVariant.LabelMedium,
                    Tone = WkTone.Muted,
                }.Margins(Spacings.Space150, Spacings.Space75, Spacings.Space150, Spacings.Space50)
            );
        }

        if (items is not { Count: > 0 })
        {
            return stack;
        }

        VerticalStackLayout itemsStack = new() { Spacing = Spacings.Space25 };
        foreach (WkActionItem? item in items)
        {
            if (item is null)
            {
                continue;
            }

            itemsStack.Children.Add(BuildMenuItemRow(popup, item, onItemSelected, () =>
                {
                    if (itemActivated)
                    {
                        return false;
                    }

                    itemActivated = true;
                    return true;
                }));
        }

        stack.Children.Add(
            new ScrollView
            {
                MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(
                    WkPopupFactory.ScrollMaxHeight,
                    verticalMargin: WkPopupFactory.VerticalOverlayMargin
                ),
                Content = itemsStack,
            }
        );

        return stack;
    }

    private static WkPressable BuildMenuItemRow(
        SfPopup popup,
        WkActionItem item,
        Action? onItemSelected,
        Func<bool> tryActivate
    )
    {
        bool itemEnabled =
            item.IsEnabled
            && (item.Command is null || item.Command.CanExecute(item.CommandParameter));
        bool hasGlyph = !string.IsNullOrEmpty(item.Glyph);

        WkLabel titleLabel = new()
        {
            Text = item.Label,
            Variant = WkLabelVariant.BodyMedium,
            Tone = item.Tone,
            IsEnabled = itemEnabled,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        WkAccessibility.SetDecorative(titleLabel);

        VerticalStackLayout textStack = new VerticalStackLayout
        {
            Spacing = 0.0,
            Children = { titleLabel },
        }.CenterVertical();

        if (!string.IsNullOrWhiteSpace(item.Subtitle))
        {
            WkLabel subtitleLabel = new()
            {
                Text = item.Subtitle,
                Variant = WkLabelVariant.BodySmall,
                Tone = WkTone.Muted,
                IsEnabled = itemEnabled,
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation,
            };
            WkAccessibility.SetDecorative(subtitleLabel);
            textStack.Children.Add(subtitleLabel);
        }

        Grid rowGrid = new Grid
        {
            ColumnSpacing = Spacings.Space125,
            ColumnDefinitions = hasGlyph
                ? GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star)
                : GridRowsColumns.Columns.Define(GridLength.Star),
            Children = { textStack.Column(hasGlyph ? 1 : 0) },
        }
            .MinHeight(ControlSizes.DefaultControlHeight)
            .Padding(Spacings.Space150, Spacings.Space100);

        if (hasGlyph)
        {
            WkIcon itemIcon = new()
            {
                Glyph = item.Glyph ?? string.Empty,
                Size = WkSize.Small,
                Tone = item.Tone == WkTone.Default ? WkTone.Muted : item.Tone,
                IsEnabled = itemEnabled,
            };
            WkAccessibility.SetDecorative(itemIcon);
            rowGrid.Children.Insert(0, itemIcon.CenterVertical().Column(0));
        }

        WkPressable row = new()
        {
            CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
            ContentPadding = Thickness.Zero,
            IsEnabled = itemEnabled,
            BodyContent = rowGrid,
        };
        WkAccessibility.SetSemantics(row, WkAccessibility.JoinParts(item.Label, item.Subtitle));
        row.Clicked += (_, _) =>
        {
            if (
                !item.IsEnabled
                || (item.Command is not null && !item.Command.CanExecute(item.CommandParameter))
                || !tryActivate()
            )
            {
                return;
            }

            if (onItemSelected is not null)
            {
                onItemSelected();
            }
            else
            {
                popup.Dismiss();
            }

            item.Command?.Execute(item.CommandParameter);
            item.Action?.Invoke();
        };
        return row;
    }

    private void RefreshOpenMenu()
    {
        if (!IsOpen)
        {
            return;
        }

        if (Items is not { Count: > 0 } items)
        {
            _needsClosedEvent = false;
            _popupHost.Close();
        }
        else
        {
            _popupHost.Refresh(popup =>
                popup.ContentTemplate = new DataTemplate(() =>
                    BuildMenuContent(popup, Title, items, _popupHost.Close)
                )
            );
        }
    }

    private void PresentOwnedPopup(SfPopup popup)
    {
        if (Items is not { Count: > 0 } items)
        {
            _needsClosedEvent = false;
            _popupHost.SetOpenSilently(false);
            return;
        }

        _needsClosedEvent = true;
        WkPopupFactory.ApplyOverlayMode(
            popup,
            AnchorView is { Handler: not null, IsLoaded: true, IsVisible: true }
        );
        popup.ContentTemplate = new DataTemplate(() =>
            BuildMenuContent(popup, Title, items, _popupHost.Close)
        );
        WkPopupPlacement.Present(
            popup,
            AnchorView,
            Placement,
            WkPopupFactory.ActionMenuWidth,
            EstimateMenuHeight(Title, items.Count)
        );
    }

    private void HandlePopupClosed(bool dismissedByUser)
    {
        bool shouldRaise = _needsClosedEvent || dismissedByUser;
        _needsClosedEvent = false;
        if (shouldRaise)
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
