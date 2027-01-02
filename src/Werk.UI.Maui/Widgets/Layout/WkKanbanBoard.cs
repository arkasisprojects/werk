using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Horizontally scrollable multi-column Kanban board with WIP limit badges, card click events, and mobile-friendly column moves via <see cref="WkActionMenu"/>.
/// </summary>
public sealed partial class WkKanbanBoard : ContentView
{
    private const double DefaultColumnWidth = 280.0;
    private const string DragCardKey = "WkKanbanBoard.CardId";
    private const string DragColumnKey = "WkKanbanBoard.ColumnId";

    private readonly HorizontalStackLayout _columnsStack = new()
    {
        Spacing = Spacings.Space150,
        Padding = new Thickness(Spacings.Space50),
    };
    private readonly WkCollectionSubscription _columnsSubscription;

    /// <summary>
    /// Initializes a new instance of <see cref="WkKanbanBoard"/>.
    /// </summary>
    public WkKanbanBoard()
    {
        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = _columnsStack,
        };
        _columnsSubscription = new(this, Rebuild);
    }

    /// <summary>
    /// Occurs when an enabled card is tapped.
    /// </summary>
    public event EventHandler<WkKanbanCard>? CardClicked;

    /// <summary>
    /// Occurs after a card is moved from one column to another via drag-and-drop, the move menu, or <see cref="MoveCard"/>.
    /// </summary>
    public event EventHandler<WkKanbanMoveEventArgs>? CardMoved;

    /// <summary>
    /// Gets or sets the columns displayed from left to right on the board.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkKanbanColumn>? Columns { get; set; }

    /// <summary>
    /// Gets or sets the width of each column container in device-independent units. Defaults to <c>280.0</c>.
    /// </summary>
    /// <remarks>Non-finite values or values less than or equal to <c>160.0</c> fall back to <c>280.0</c>.</remarks>
    [BindableProperty]
    public partial double ColumnWidth { get; set; } = DefaultColumnWidth;

    /// <summary>
    /// Gets or sets a value indicating whether drag-and-drop card movement between columns is enabled. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsDragDropEnabled { get; set; } = true;

    /// <summary>
    /// Moves the card with the specified identifier into the target column and raises <see cref="CardMoved"/>.
    /// </summary>
    /// <param name="cardId">The <see cref="WkKanbanCard.Id"/> of the card to move, matched ordinally.</param>
    /// <param name="targetColumnId">The <see cref="WkKanbanColumn.Id"/> of the destination column, matched ordinally.</param>
    /// <remarks>
    /// Mutates the source and destination <see cref="WkKanbanColumn.Cards"/> lists directly and rebuilds the board.
    /// Does nothing if <see cref="Columns"/> has fewer than two columns, either identifier is not found, or the card is already in the target column.
    /// </remarks>
    public void MoveCard(string cardId, string targetColumnId)
    {
        if (Columns is not { Count: > 1 } columns)
        {
            return;
        }

        WkKanbanColumn? from = null;
        WkKanbanColumn? to = null;
        WkKanbanCard? card = null;
        for (int c = 0; c < columns.Count; c++)
        {
            WkKanbanColumn col = columns[c];
            if (string.Equals(col.Id, targetColumnId, StringComparison.Ordinal))
            {
                to = col;
            }

            if (card is null)
            {
                for (int i = 0; i < col.Cards.Count; i++)
                {
                    if (string.Equals(col.Cards[i].Id, cardId, StringComparison.Ordinal))
                    {
                        from = col;
                        card = col.Cards[i];
                        break;
                    }
                }
            }
        }

        if (from is null || to is null || card is null || ReferenceEquals(from, to))
        {
            return;
        }

        _ = from.Cards.Remove(card);
        to.Cards.Add(card);
        Rebuild();
        CardMoved?.Invoke(
            this,
            new WkKanbanMoveEventArgs
            {
                Card = card,
                FromColumn = from,
                ToColumn = to,
            }
        );
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Columns):
                _columnsSubscription.Set(Columns);
                Rebuild();
                break;
            case nameof(ColumnWidth):
            case nameof(IsDragDropEnabled):
            case nameof(IsEnabled):
                Rebuild();
                break;
        }
    }

    private void Rebuild()
    {
        _columnsStack.Children.Clear();
        if (Columns is not { Count: > 0 } columns)
        {
            return;
        }

        double width =
            double.IsFinite(ColumnWidth) && ColumnWidth > 160.0 ? ColumnWidth : DefaultColumnWidth;

        for (int c = 0; c < columns.Count; c++)
        {
            WkKanbanColumn col = columns[c];
            bool overWip = col.WipLimit is { } limit && col.Cards.Count > limit;
            string countText = col.WipLimit is { } wip
                ? $"{col.Cards.Count.ToString(CultureInfo.InvariantCulture)} / {wip.ToString(CultureInfo.InvariantCulture)}"
                : col.Cards.Count.ToString(CultureInfo.InvariantCulture);

            Grid header = new()
            {
                ColumnSpacing = Spacings.Space100,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
                Children =
                {
                    new WkLabel
                    {
                        Text = col.Title,
                        Variant = WkLabelVariant.TitleSmall,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        MaxLines = 1,
                    }
                        .CenterVertical()
                        .Column(0),
                    new WkBadge
                    {
                        Text = countText,
                        Tone = overWip ? WkTone.Warning : WkTone.Secondary,
                    }
                        .CenterVertical()
                        .Column(1),
                },
            };

            VerticalStackLayout cardsStack = new() { Spacing = Spacings.Space100 };
            for (int i = 0; i < col.Cards.Count; i++)
            {
                cardsStack.Children.Add(BuildCardView(col, col.Cards[i], columns));
            }

            Border columnContainer = new Border
            {
                WidthRequest = width,
                StrokeThickness = ControlSizes.StrokeThin,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Medium),
                },
                Padding = new Thickness(Spacings.Space125),
                VerticalOptions = LayoutOptions.Start,
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space125,
                    Children = { header, new WkDivider(), cardsStack },
                },
            }.DynamicResources(
                (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
                (Border.StrokeProperty, overWip ? ColorKeys.Warning : ColorKeys.OutlineVariant)
            );
            if (IsEnabled && IsDragDropEnabled)
            {
                string targetColId = col.Id;
                string restingStroke = overWip ? ColorKeys.Warning : ColorKeys.OutlineVariant;
                DropGestureRecognizer drop = new() { AllowDrop = true };
                drop.DragOver += (_, e) =>
                {
                    bool valid =
                        e.Data.Properties.TryGetValue(DragColumnKey, out object? fromObj)
                        && fromObj is string fromId
                        && !string.Equals(fromId, targetColId, StringComparison.Ordinal);
                    if (valid)
                    {
                        e.AcceptedOperation = DataPackageOperation.Copy;
                        WkToneResources.SetDynamicStroke(
                            columnContainer,
                            ColorKeys.Primary,
                            ControlSizes.StrokeMedium
                        );
                    }
                    else
                    {
                        e.AcceptedOperation = DataPackageOperation.None;
                    }
                };
                drop.DragLeave += (_, _) =>
                    WkToneResources.SetDynamicStroke(columnContainer, restingStroke);
                drop.Drop += (_, e) =>
                {
                    WkToneResources.SetDynamicStroke(columnContainer, restingStroke);
                    if (
                        e.Data.Properties.TryGetValue(DragCardKey, out object? idObj)
                        && idObj is string cardId
                    )
                    {
                        MoveCard(cardId, targetColId);
                    }
                };
                columnContainer.GestureRecognizers.Add(drop);
            }

            _columnsStack.Children.Add(columnContainer);
        }
    }

    private Border BuildCardView(
        WkKanbanColumn column,
        WkKanbanCard card,
        IReadOnlyList<WkKanbanColumn> allColumns
    )
    {
        VerticalStackLayout body = new() { Spacing = Spacings.Space75 };

        WkIconButton? moveButton = null;
        if (allColumns.Count > 1 && IsEnabled)
        {
            moveButton = new WkIconButton
            {
                Glyph = MaterialGlyphs.MoreVert,
                Size = WkSize.Small,
                Variant = WkIconButtonVariant.Standard,
                Tone = WkTone.Muted,
            };
            WkAccessibility.SetSemantics(moveButton, WkUIStrings.Current.MoveToColumn);
            moveButton.Clicked += (_, _) => OpenMoveMenu(moveButton, column, card, allColumns);
        }

        Grid titleRow = new()
        {
            ColumnSpacing = Spacings.Space50,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                new WkLabel
                {
                    Text = card.Title,
                    Variant = WkLabelVariant.BodyMedium,
                    MaxLines = 2,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                }
                    .CenterVertical()
                    .Column(0),
            },
        };
        if (moveButton is not null)
        {
            titleRow.Children.Add(moveButton.Column(1));
        }

        body.Children.Add(titleRow);

        if (!string.IsNullOrWhiteSpace(card.Subtitle))
        {
            body.Children.Add(
                new WkLabel
                {
                    Text = card.Subtitle,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    MaxLines = 2,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    IsEnabled = IsEnabled,
                }
            );
        }

        if (
            !string.IsNullOrWhiteSpace(card.Tag)
            || !string.IsNullOrWhiteSpace(card.AssigneeInitials)
        )
        {
            Grid footer = new()
            {
                ColumnSpacing = Spacings.Space100,
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    GridLength.Star,
                    GridLength.Auto
                ),
            };
            if (!string.IsNullOrWhiteSpace(card.Tag))
            {
                footer.Children.Add(
                    new WkBadge { Text = card.Tag, Tone = card.TagTone }
                        .CenterVertical()
                        .Column(0)
                );
            }

            if (!string.IsNullOrWhiteSpace(card.AssigneeInitials))
            {
                footer.Children.Add(
                    new WkAvatar
                    {
                        Initials = card.AssigneeInitials,
                        Size = WkSize.Small,
                        Tone = WkTone.Primary,
                        IsEnabled = IsEnabled,
                    }.Column(1)
                );
            }

            body.Children.Add(footer);
        }

        Border cardBorder = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = new Thickness(Spacings.Space125),
            Content = body,
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) =>
        {
            if (IsEnabled)
            {
                CardClicked?.Invoke(this, card);
            }
        };
        cardBorder.GestureRecognizers.Add(tap);
        if (IsEnabled && IsDragDropEnabled && allColumns.Count > 1)
        {
            DragGestureRecognizer drag = new() { CanDrag = true };
            drag.DragStarting += (_, e) =>
            {
                e.Data.Text = card.Id;
                e.Data.Properties[DragCardKey] = card.Id;
                e.Data.Properties[DragColumnKey] = column.Id;
                cardBorder.Opacity = 0.6;
            };
            drag.DropCompleted += (_, _) => cardBorder.Opacity = 1.0;
            cardBorder.GestureRecognizers.Add(drag);
        }

        return cardBorder;
    }

    private void OpenMoveMenu(
        View anchor,
        WkKanbanColumn currentColumn,
        WkKanbanCard card,
        IReadOnlyList<WkKanbanColumn> allColumns
    )
    {
        List<WkActionItem> items = [];
        for (int i = 0; i < allColumns.Count; i++)
        {
            WkKanbanColumn dest = allColumns[i];
            if (ReferenceEquals(dest, currentColumn))
            {
                continue;
            }

            string destId = dest.Id;
            items.Add(
                new WkActionItem
                {
                    Label = dest.Title,
                    Glyph = MaterialGlyphs.ArrowForward,
                    Action = () => MoveCard(card.Id, destId),
                }
            );
        }

        WkActionMenu.Show(anchor, items, title: WkUIStrings.Current.MoveToColumn);
    }
}
