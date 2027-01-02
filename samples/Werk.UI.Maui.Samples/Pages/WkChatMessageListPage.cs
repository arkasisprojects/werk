using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using SkiaSharp;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkChatMessageListPage : ISamplePage
{
    public string PageId => "layout/wkchatmessagelist";
    public string Category => "Layout";
    public string Title => "WkChatMessageList";
    public ScrollView? PrimaryScrollView => null;
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        byte[] photoA = CreatePhotoPng(
            "Roof Unit A",
            new SKColor(20, 62, 92),
            new SKColor(186, 230, 253)
        );
        byte[] photoB = CreatePhotoPng(
            "Inverter OK",
            new SKColor(24, 81, 34),
            new SKColor(180, 242, 178)
        );
        DateTimeOffset now = TimeProvider.System.GetLocalNow();
        DateTimeOffset yesterday = now.AddDays(-1);

        ObservableCollection<WkCommentItem> messages =
        [
            new WkCommentItem
            {
                Id = "m1",
                Author = "Alice Meyer",
                Body = "Morning team — checklist for Building A is ready.",
                Timestamp = yesterday.AddMinutes(-30),
                AvatarTone = WkTone.Secondary,
            },
            new WkCommentItem
            {
                Id = "m2",
                Author = "Alice Meyer",
                Body = "Please attach rooftop photos before closing the ticket.",
                Timestamp = yesterday.AddMinutes(-28),
                AvatarTone = WkTone.Secondary,
            },
            new WkCommentItem
            {
                Id = "m3",
                Author = "Bob Klein",
                Body = "Confirmed! Here are the two inspection captures:",
                Timestamp = now.AddMinutes(-20),
                AvatarTone = WkTone.Tertiary,
                Images = (WkGalleryImage[])
                    [
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(photoA)),
                            Title = "Roof Unit A",
                        },
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(photoB)),
                            Title = "Inverter OK",
                        },
                    ],
                Files = (WkAttachmentItem[])
                    [new WkAttachmentItem { FileName = "report_a.pdf", SizeBytes = 248100 }],
            },
            new WkCommentItem
            {
                Id = "m4",
                Author = "You",
                Body = "Great, marking Sector North complete.",
                Timestamp = now.AddMinutes(-8),
                IsOwn = true,
                Status = "Read",
                ReplyToAuthor = "Bob Klein",
                ReplyToPreview = "Confirmed! Here are the two inspection captures:",
                Reactions = (string[])["✓ 3"],
            },
        ];

        Diagnostics["messageCount"] = messages.Count;
        Diagnostics["olderLoaded"] = 0;

        WkChatMessageList list = new()
        {
            Items = messages,
            CanLoadOlder = true,
            TypingText = "Alice is typing...",
            UnreadCount = 0,
        };
        WkMessageComposer composer = new()
        {
            Text = "All checks passed!",
            MentionCandidates = (WkOption[])
                [
                    new WkOption { Value = "alice", Label = "Alice" },
                    new WkOption { Value = "bob", Label = "Bob" },
                ],
        };

        list.ReplyRequested += (_, msg) =>
        {
            composer.ReplyToAuthor = msg.Author;
            composer.ReplyToPreview = msg.Body;
            Diagnostics["replyTo"] = msg.Id;
        };
        list.LoadOlderRequested += (_, _) =>
        {
            int count = (Diagnostics["olderLoaded"] as int? ?? 0) + 1;
            Diagnostics["olderLoaded"] = count;
            messages.Insert(
                0,
                new WkCommentItem
                {
                    Id = $"old-{count}",
                    Author = "System",
                    Body = $"Loaded archived message #{count}.",
                    Timestamp = yesterday.AddHours(-2 - count),
                    AvatarTone = WkTone.Muted,
                }
            );
            Diagnostics["messageCount"] = messages.Count;
        };
        composer.MessageSent += (_, text) =>
        {
            messages.Add(
                new WkCommentItem
                {
                    Id = $"new-{messages.Count + 1}",
                    Author = "You",
                    Body = text,
                    Timestamp = TimeProvider.System.GetLocalNow(),
                    IsOwn = true,
                    Status = "Sent",
                    ReplyToAuthor = composer.ReplyToAuthor,
                    ReplyToPreview = composer.ReplyToPreview,
                }
            );
            composer.ReplyToAuthor = null;
            composer.ReplyToPreview = null;
            Diagnostics["messageCount"] = messages.Count;
            Diagnostics["lastSent"] = text;
            list.ScrollToLatest(animate: false);
        };

        Targets["chat-list"] = list;
        Targets["chat-composer"] = composer;

        return new Grid
        {
            Padding = new Thickness(Spacings.Space200),
            RowSpacing = Spacings.Space100,
            RowDefinitions = GridRowsColumns.Rows.Define(GridLength.Star, GridLength.Auto),
            Children = { list.Row(0), composer.Row(1) },
        };
    }

    private static byte[] CreatePhotoPng(string label, SKColor bg, SKColor fg)
    {
        using SKBitmap bmp = new(360, 240);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(bg);
        using SKPaint stroke = new()
        {
            Color = fg,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4,
            IsAntialias = true,
        };
        canvas.DrawRoundRect(16, 16, 328, 208, 14, 14, stroke);
        using SKPaint textPaint = new() { Color = fg, IsAntialias = true };
        using SKFont font = new() { Size = 28 };
        canvas.DrawText(label, 180, 128, SKTextAlign.Center, font, textPaint);
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
