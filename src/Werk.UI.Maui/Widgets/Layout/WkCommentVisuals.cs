using System;
using System.Collections.Generic;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Shared visual builders for comment and chat message rendering inside <see cref="WkCommentThread"/> and <see cref="WkChatMessageList"/>.
/// </summary>
public static partial class WkCommentVisuals
{
    private const double SingleImageWidth = 220.0;
    private const double SingleImageHeight = 140.0;
    private const double GridImageWidth = 116.0;
    private const double GridImageHeight = 88.0;
    private const int MaxVisibleImages = 4;

    /// <summary>
    /// Resolves uppercase avatar initials for the specified comment or message.
    /// </summary>
    /// <param name="item">The comment item whose initials should be resolved.</param>
    /// <returns>
    /// The trimmed <see cref="WkCommentItem.Initials"/> when non-whitespace; otherwise, the uppercase first letters of the first two space-separated words in <see cref="WkCommentItem.Author"/>, or up to the first two uppercase characters of <see cref="WkCommentItem.Author"/>.
    /// </returns>
    public static string ResolveInitials(WkCommentItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Initials))
        {
            return item.Initials.Trim();
        }

        string[] parts = item.Author.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
                ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}"
            : item.Author.Length >= 2 ? item.Author[..2].ToUpperInvariant()
            : item.Author.ToUpperInvariant();
    }

    /// <summary>
    /// Creates the asymmetric rounded-rectangle bubble border shape for a chat or comment message.
    /// </summary>
    /// <param name="isOwn"><see langword="true"/> to place the small tail corner at the bottom-right; <see langword="false"/> to place it at the bottom-left.</param>
    /// <returns>A <see cref="RoundRectangle"/> configured with <see cref="CornerRadii.Large"/> corners and one <see cref="CornerRadii.ExtraSmall"/> tail corner.</returns>
    public static RoundRectangle CreateBubbleShape(bool isOwn)
    {
        return new RoundRectangle
        {
            CornerRadius = isOwn
                ? new CornerRadius(
                    CornerRadii.Large,
                    CornerRadii.Large,
                    CornerRadii.ExtraSmall,
                    CornerRadii.Large
                )
                : new CornerRadius(
                    CornerRadii.Large,
                    CornerRadii.Large,
                    CornerRadii.Large,
                    CornerRadii.ExtraSmall
                ),
        };
    }

    /// <summary>
    /// Builds a single preview tile or up to a 2x2 thumbnail grid with an overflow count overlay on the fourth tile.
    /// </summary>
    /// <param name="images">The gallery images to display.</param>
    /// <param name="isEnabled">Callback evaluated on tap to determine whether image interaction is currently enabled.</param>
    /// <param name="onImageTapped">Callback invoked with the zero-based image index when an enabled tile is tapped.</param>
    /// <returns>A single image tile when <paramref name="images"/> contains one item; otherwise, a vertical stack of up to two horizontal rows.</returns>
    public static View BuildImagesGrid(
        IReadOnlyList<WkGalleryImage> images,
        Func<bool> isEnabled,
        Action<int> onImageTapped
    )
    {
        if (images.Count == 1)
        {
            return BuildImageTile(
                images[0],
                0,
                SingleImageWidth,
                SingleImageHeight,
                0,
                isEnabled,
                onImageTapped
            );
        }

        int showCount = Math.Min(images.Count, MaxVisibleImages);
        int extra = images.Count - MaxVisibleImages;
        VerticalStackLayout rows = new() { Spacing = Spacings.Space50 };
        for (int rowStart = 0; rowStart < showCount; rowStart += 2)
        {
            HorizontalStackLayout row = new() { Spacing = Spacings.Space50 };
            for (int col = 0; col < 2 && rowStart + col < showCount; col++)
            {
                int index = rowStart + col;
                int overflow = index == showCount - 1 && extra > 0 ? extra : 0;
                row.Children.Add(
                    BuildImageTile(
                        images[index],
                        index,
                        GridImageWidth,
                        GridImageHeight,
                        overflow,
                        isEnabled,
                        onImageTapped
                    )
                );
            }

            rows.Children.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// Builds a tappable bordered chip representing a file attachment.
    /// </summary>
    /// <param name="file">The attachment item supplying the file name, glyph, and optional formatted size.</param>
    /// <param name="isOwn"><see langword="true"/> when rendered inside an own-message bubble, adjusting icon tone accordingly.</param>
    /// <param name="isEnabled">Callback evaluated on tap to determine whether chip interaction is currently enabled.</param>
    /// <param name="onClicked">Callback invoked with <paramref name="file"/> when an enabled chip is tapped.</param>
    /// <returns>A configured <see cref="Border"/> chip displaying the attachment icon and label.</returns>
    public static Border BuildFileChip(
        WkAttachmentItem file,
        bool isOwn,
        Func<bool> isEnabled,
        Action<WkAttachmentItem> onClicked
    )
    {
        string? size = file.FormatSize();
        string caption = size is null ? file.FileName : $"{file.FileName} ({size})";
        Border chip = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = new Thickness(Spacings.Space75, Spacings.Space50),
            Content = new HorizontalStackLayout
            {
                Spacing = Spacings.Space50,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new WkIcon
                    {
                        Glyph = file.ResolveGlyph(),
                        Size = WkSize.Small,
                        Tone = isOwn ? WkTone.Default : WkTone.Primary,
                    }.CenterVertical(),
                    new WkLabel
                    {
                        Text = caption,
                        Variant = WkLabelVariant.LabelSmall,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                    }.CenterVertical(),
                },
            },
        }.DynamicResources(
            (VisualElement.BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) =>
        {
            if (isEnabled())
            {
                onClicked(file);
            }
        };
        chip.GestureRecognizers.Add(tap);
        return chip;
    }

    /// <summary>
    /// Builds a tappable badge representing a named attachment.
    /// </summary>
    /// <param name="name">The attachment display name.</param>
    /// <param name="isOwn"><see langword="true"/> when rendered inside an own-message bubble to use secondary tone; otherwise muted tone.</param>
    /// <param name="isEnabled">Callback evaluated on tap to determine whether badge interaction is currently enabled.</param>
    /// <param name="onClicked">Callback invoked with <paramref name="name"/> when an enabled badge is tapped.</param>
    /// <returns>A configured <see cref="WkBadge"/> with a tap gesture recognizer.</returns>
    public static WkBadge BuildAttachmentBadge(
        string name,
        bool isOwn,
        Func<bool> isEnabled,
        Action<string> onClicked
    )
    {
        WkBadge badge = new() { Text = name, Tone = isOwn ? WkTone.Secondary : WkTone.Muted };
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) =>
        {
            if (isEnabled())
            {
                onClicked(name);
            }
        };
        badge.GestureRecognizers.Add(tap);
        return badge;
    }

    /// <summary>
    /// Builds a non-interactive badge displaying a message reaction.
    /// </summary>
    /// <param name="reaction">The reaction text or emoji label to render.</param>
    /// <returns>A <see cref="WkBadge"/> styled with <see cref="WkTone.Primary"/>.</returns>
    public static WkBadge BuildReactionBadge(string reaction)
    {
        return new WkBadge { Text = reaction, Tone = WkTone.Primary };
    }

    private static Border BuildImageTile(
        WkGalleryImage img,
        int index,
        double width,
        double height,
        int overflowCount,
        Func<bool> isEnabled,
        Action<int> onImageTapped
    )
    {
        Grid host = new()
        {
            WidthRequest = width,
            HeightRequest = height,
            IsClippedToBounds = true,
            Children =
            {
                new Image
                {
                    Source = img.Source,
                    Aspect = Aspect.AspectFill,
                    WidthRequest = width,
                    HeightRequest = height,
                },
            },
        };

        if (overflowCount > 0)
        {
            host.Children.Add(
                new Border
                {
                    StrokeThickness = ControlSizes.StrokeNone,
                    BackgroundColor = Color.FromRgba(0, 0, 0, 0.55),
                    Content = new WkLabel
                    {
                        Text = WkUIStrings.Format(
                            WkUIStrings.Current.MoreImagesFormat,
                            overflowCount
                        ),
                        Variant = WkLabelVariant.TitleMedium,
                        TextColor = Colors.White,
                        HorizontalTextAlignment = TextAlignment.Center,
                        VerticalTextAlignment = TextAlignment.Center,
                    },
                }
            );
        }

        Border tile = new Border
        {
            WidthRequest = width,
            HeightRequest = height,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = Thickness.Zero,
            Content = host,
        }.DynamicResource(Border.StrokeProperty, ColorKeys.OutlineVariant);
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) =>
        {
            if (isEnabled())
            {
                onImageTapped(index);
            }
        };
        tile.GestureRecognizers.Add(tap);
        WkAccessibility.SetSemantics(tile, img.Title ?? img.Caption ?? WkUIStrings.Current.Open);
        return tile;
    }
}
