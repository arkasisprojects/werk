using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Vertical list whose rows can be reordered via a dedicated drag handle (so parent scrolling is never hijacked) and accessible move up/down buttons.
/// Use <see cref="WkTransferList"/> when moving items between two collections.
/// </summary>
public sealed partial class WkReorderableList : ContentView
{
    private const double RowSpacing = Spacings.Space75;
    private const double FallbackRowHeight = 60.0;

    private readonly VerticalStackLayout _stack;
    private readonly List<(WkReorderItem Item, Border Card, BoxView DragOverlay)> _rows = [];
    private readonly WkCollectionSubscription _itemsSubscription;
    private int _dragStartIndex = -1;
    private int _dragTargetIndex = -1;

    /// <summary>
    /// Initializes a new instance of <see cref="WkReorderableList"/>.
    /// </summary>
    public WkReorderableList()
    {
        _stack = new() { Spacing = RowSpacing };
        Content = _stack;
        _itemsSubscription = new(this, RebuildRows);
        Unloaded += (_, _) => CancelDrag();
    }

    /// <summary>
    /// Occurs after an item is moved via drag-and-drop, the move buttons, or <see cref="MoveItem"/>.
    /// </summary>
    public event EventHandler<WkReorderEventArgs>? ItemReordered;

    /// <summary>
    /// Gets or sets the ordered collection of items displayed in the list.
    /// </summary>
    /// <remarks>
    /// When the collection implements <see cref="ObservableCollection{T}"/> of <see cref="WkReorderItem"/>, reordering calls <see cref="ObservableCollection{T}.Move(int, int)"/> in place; otherwise, <see cref="Items"/> is replaced with a new list instance.
    /// Uses <see cref="BindingMode.TwoWay"/> by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkReorderItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether drag handles and move buttons allow reordering. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsReorderEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether accessible move-up and move-down buttons are rendered on each row when <see cref="IsReorderEnabled"/> is <see langword="true"/>. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowMoveButtons { get; set; } = true;

    /// <summary>
    /// Moves the item at <paramref name="oldIndex"/> to <paramref name="newIndex"/> and raises <see cref="ItemReordered"/>.
    /// </summary>
    /// <param name="oldIndex">Zero-based index of the item to move.</param>
    /// <param name="newIndex">Zero-based destination index.</param>
    /// <remarks>Does nothing if the control or reordering is disabled, if <see cref="Items"/> contains fewer than two elements, or if either index is out of range or equal.</remarks>
    public void MoveItem(int oldIndex, int newIndex)
    {
        if (Items is not { Count: > 1 } items || !IsEnabled || !IsReorderEnabled)
        {
            return;
        }

        if (oldIndex < 0 || oldIndex >= items.Count || newIndex < 0 || newIndex >= items.Count)
        {
            return;
        }

        if (oldIndex == newIndex)
        {
            return;
        }

        WkReorderItem moved = items[oldIndex];
        if (items is ObservableCollection<WkReorderItem> observable)
        {
            observable.Move(oldIndex, newIndex);
        }
        else
        {
            List<WkReorderItem> updated = [.. items];
            updated.RemoveAt(oldIndex);
            updated.Insert(newIndex, moved);
            Items = updated;
        }

        ItemReordered?.Invoke(
            this,
            new WkReorderEventArgs
            {
                Item = moved,
                OldIndex = oldIndex,
                NewIndex = newIndex,
            }
        );
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                CancelDrag();
                RebuildRows();
                break;
            case nameof(IsReorderEnabled):
            case nameof(ShowMoveButtons):
            case nameof(IsEnabled):
                CancelDrag();
                RebuildRows();
                break;
        }
    }

    private void RebuildRows()
    {
        _stack.Children.Clear();
        _rows.Clear();

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        bool canReorder = IsEnabled && IsReorderEnabled && items.Count > 1;
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index] is not { } item)
            {
                continue;
            }

            int capturedIndex = index;
            BoxView dragOverlay = new BoxView { InputTransparent = true, Opacity = 0.0 }
                .Fill()
                .DynamicResource(BoxView.ColorProperty, ColorKeys.OnSurface);
            WkAccessibility.SetDecorative(dragOverlay);

            Grid rowGrid = new()
            {
                ColumnSpacing = Spacings.Space100,
                Padding = new Thickness(Spacings.Space75, Spacings.Space50),
                MinimumHeightRequest = ControlSizes.TouchTargetMin,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Auto,
                    GridLength.Auto,
                    GridLength.Star,
                    GridLength.Auto
                ),
            };

            ContentView dragHandle = new ContentView
            {
                WidthRequest = ControlSizes.TouchTargetMin,
                HeightRequest = ControlSizes.TouchTargetMin,
                Content = new WkIcon
                {
                    Glyph = MaterialGlyphs.DragIndicator,
                    Size = WkSize.Medium,
                    Tone = canReorder ? WkTone.Muted : WkTone.Default,
                    IsEnabled = canReorder,
                }.Center(),
            }
                .CenterVertical()
                .Column(0);
            WkAccessibility.SetSemantics(dragHandle, WkUIStrings.Current.DragToReorder);

            if (canReorder)
            {
                PanGestureRecognizer pan = new();
                pan.PanUpdated += (_, e) => OnHandlePanUpdated(capturedIndex, e);
                dragHandle.GestureRecognizers.Add(pan);
            }
            else
            {
                dragHandle.Opacity = StateOpacities.DisabledContent;
            }

            rowGrid.Children.Add(dragHandle);

            if (!string.IsNullOrEmpty(item.Glyph))
            {
                rowGrid.Children.Add(
                    new WkIcon
                    {
                        Glyph = item.Glyph,
                        Size = WkSize.Medium,
                        Tone = WkTone.Primary,
                        IsEnabled = IsEnabled,
                    }
                        .CenterVertical()
                        .Column(1)
                );
            }

            VerticalStackLayout textStack = new()
            {
                Spacing = Spacings.Space25,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new WkLabel
                    {
                        Text = item.Title,
                        Variant = WkLabelVariant.BodyLarge,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        IsEnabled = IsEnabled,
                    },
                },
            };
            if (!string.IsNullOrWhiteSpace(item.Subtitle))
            {
                textStack.Children.Add(
                    new WkLabel
                    {
                        Text = item.Subtitle,
                        Variant = WkLabelVariant.BodySmall,
                        Tone = WkTone.Muted,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        IsEnabled = IsEnabled,
                    }
                );
            }

            rowGrid.Children.Add(textStack.Column(2));

            if (ShowMoveButtons && IsReorderEnabled)
            {
                WkIconButton upButton = new()
                {
                    Glyph = MaterialGlyphs.ArrowUpward,
                    Size = WkSize.Small,
                    Variant = WkIconButtonVariant.Standard,
                    Tone = WkTone.Muted,
                    IsEnabled = IsEnabled && index > 0,
                };
                WkIconButton downButton = new()
                {
                    Glyph = MaterialGlyphs.ArrowDownward,
                    Size = WkSize.Small,
                    Variant = WkIconButtonVariant.Standard,
                    Tone = WkTone.Muted,
                    IsEnabled = IsEnabled && index < items.Count - 1,
                };
                WkAccessibility.SetSemantics(
                    upButton,
                    $"{WkUIStrings.Current.MoveUp}, {item.Title}"
                );
                WkAccessibility.SetSemantics(
                    downButton,
                    $"{WkUIStrings.Current.MoveDown}, {item.Title}"
                );
                upButton.Clicked += (_, _) => MoveItem(capturedIndex, capturedIndex - 1);
                downButton.Clicked += (_, _) => MoveItem(capturedIndex, capturedIndex + 1);

                rowGrid.Children.Add(
                    new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space25,
                        VerticalOptions = LayoutOptions.Center,
                        Children = { upButton, downButton },
                    }.Column(3)
                );
            }

            Border card = new Border
            {
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Medium),
                },
                StrokeThickness = ControlSizes.StrokeThin,
                Content = new Grid { Children = { rowGrid, dragOverlay } },
            }
                .Padding(0)
                .DynamicResources(
                    (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
                    (Border.StrokeProperty, ColorKeys.OutlineVariant)
                );

            _rows.Add((item, card, dragOverlay));
            _stack.Children.Add(card);
        }
    }

    private void OnHandlePanUpdated(int rowIndex, PanUpdatedEventArgs e)
    {
        if (!IsEnabled || !IsReorderEnabled || rowIndex < 0 || rowIndex >= _rows.Count)
        {
            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                CancelDrag();
                _dragStartIndex = rowIndex;
                _dragTargetIndex = rowIndex;
                (_, Border startCard, BoxView startOverlay) = _rows[rowIndex];
                startCard.ZIndex = 10;
                startOverlay.Opacity = StateOpacities.Dragged;
                WkElevation.SetLevel(startCard, 2);
                WkToneResources.SetDynamicStroke(startCard, ColorKeys.Primary);
                break;

            case GestureStatus.Running:
                if (_dragStartIndex != rowIndex)
                {
                    return;
                }

                Border activeCard = _rows[rowIndex].Card;
                double rowHeight = activeCard.Height > 0.0 ? activeCard.Height : FallbackRowHeight;
                double stride = rowHeight + RowSpacing;
                activeCard.TranslationY = e.TotalY;

                int deltaSlots = (int)Math.Round(e.TotalY / stride);
                int nextTarget = Math.Clamp(_dragStartIndex + deltaSlots, 0, _rows.Count - 1);
                if (nextTarget != _dragTargetIndex)
                {
                    _dragTargetIndex = nextTarget;
                    ApplyPreviewOffsets(stride);
                }

                break;

            case GestureStatus.Completed:
                if (_dragStartIndex != rowIndex)
                {
                    return;
                }

                int oldIndex = _dragStartIndex;
                int newIndex = _dragTargetIndex;
                CancelDrag();
                if (oldIndex != newIndex)
                {
                    MoveItem(oldIndex, newIndex);
                }

                break;

            case GestureStatus.Canceled:
                CancelDrag();
                break;
        }
    }

    private void ApplyPreviewOffsets(double stride)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (i == _dragStartIndex)
            {
                continue;
            }

            double shift = 0.0;
            if (_dragStartIndex < _dragTargetIndex && i > _dragStartIndex && i <= _dragTargetIndex)
            {
                shift = -stride;
            }
            else if (
                _dragStartIndex > _dragTargetIndex
                && i >= _dragTargetIndex
                && i < _dragStartIndex
            )
            {
                shift = stride;
            }

            _rows[i].Card.TranslationY = shift;
        }
    }

    private void CancelDrag()
    {
        _dragStartIndex = -1;
        _dragTargetIndex = -1;
        for (int i = 0; i < _rows.Count; i++)
        {
            Border card = _rows[i].Card;
            card.ZIndex = 0;
            card.TranslationY = 0.0;
            _rows[i].DragOverlay.Opacity = 0.0;
            WkElevation.SetLevel(card, 0);
            WkToneResources.SetDynamicStroke(card, ColorKeys.OutlineVariant);
        }
    }
}
