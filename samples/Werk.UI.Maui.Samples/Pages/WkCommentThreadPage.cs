using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Maui.Controls;
using SkiaSharp;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCommentThreadPage : ISamplePage
{
    public string PageId => "layout/wkcommentthread";
    public string Category => "Layout";
    public string Title => "WkCommentThread";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        byte[] img1 = CreateSamplePng(
            "Valve #4",
            new SKColor(22, 58, 84),
            new SKColor(186, 230, 253)
        );
        byte[] img2 = CreateSamplePng(
            "Gauge OK",
            new SKColor(24, 81, 34),
            new SKColor(180, 242, 178)
        );
        byte[] img3 = CreateSamplePng(
            "Panel B",
            new SKColor(94, 66, 0),
            new SKColor(255, 222, 167)
        );
        byte[] img4 = CreateSamplePng("Seal", new SKColor(0, 78, 91), new SKColor(167, 237, 255));
        byte[] img5 = CreateSamplePng(
            "Overview",
            new SKColor(72, 42, 88),
            new SKColor(235, 200, 255)
        );
        byte[] avatarBytes = CreateAvatarPng(
            "AM",
            new SKColor(34, 84, 61),
            new SKColor(210, 255, 220)
        );

        DateTimeOffset now = TimeProvider.System.GetLocalNow();
        WkCommentItem[] comments =
        [
            new WkCommentItem
            {
                Id = "1",
                Author = "Alice Meyer",
                Body = "Uploaded the revised floor plan and photo pack for Sector North.",
                Timestamp = now.AddMinutes(-45),
                AvatarTone = WkTone.Secondary,
                AvatarSource = ImageSource.FromStream(() => new MemoryStream(avatarBytes)),
                Attachments = (string[])["floorplan_v2.pdf"],
                Files = (WkAttachmentItem[])
                    [new WkAttachmentItem { FileName = "inspection_log.csv", SizeBytes = 14820 }],
                Images = (WkGalleryImage[])
                    [
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(img1)),
                            Title = "Valve #4",
                        },
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(img2)),
                            Title = "Gauge OK",
                        },
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(img3)),
                            Title = "Panel B",
                        },
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(img4)),
                            Title = "Seal",
                        },
                        new WkGalleryImage
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(img5)),
                            Title = "Overview",
                        },
                    ],
                Reactions = (string[])["✓ 2", "+1"],
            },
            new WkCommentItem
            {
                Id = "2",
                Author = "You",
                Body = "Looks good. Starting inspection now.",
                Timestamp = now.AddMinutes(-12),
                IsOwn = true,
                Status = "Read",
                ReplyToAuthor = "Alice Meyer",
                ReplyToPreview = "Uploaded the revised floor plan and photo pack for Sector North.",
            },
            new WkCommentItem
            {
                Id = "3",
                Author = "Bob Klein",
                Body = "Reminder: gate valve #4 needs a photo confirmation.",
                Timestamp = now.AddMinutes(-3),
                AvatarTone = WkTone.Tertiary,
            },
        ];

        WkLabel status = new()
        {
            Text = "Tap an image, file, or badge.",
            Variant = WkLabelVariant.BodySmall,
        };
        WkCommentThread bubble = new() { Items = comments, IsBubbleLayout = true };
        bubble.ImageOpened += (_, args) =>
        {
            Diagnostics["openedImage"] = args.ImageIndex;
            status.Text = $"Opened image #{args.ImageIndex} on {args.Item.Author}";
        };
        bubble.AttachmentClicked += (_, name) =>
        {
            Diagnostics["attachmentClicked"] = name;
            status.Text = $"Attachment: {name}";
        };
        bubble.FileClicked += (_, file) =>
        {
            Diagnostics["attachmentClicked"] = file.FileName;
            status.Text = $"File: {file.FileName}";
        };
        Targets["comment-bubble"] = bubble;

        SamplePageHelpers.AddSection(body, "Bubble Chat Layout", status, bubble);
        SamplePageHelpers.AddSection(
            body,
            "Linear Audit Layout",
            new WkCommentThread { Items = comments, IsBubbleLayout = false }
        );
        return scroll;
    }

    private static byte[] CreateSamplePng(string label, SKColor bg, SKColor fg)
    {
        using SKBitmap bmp = new(320, 220);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(bg);
        using SKPaint stroke = new()
        {
            Color = fg,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4,
            IsAntialias = true,
        };
        canvas.DrawRoundRect(16, 16, 288, 188, 12, 12, stroke);
        using SKPaint textPaint = new() { Color = fg, IsAntialias = true };
        using SKFont font = new() { Size = 28 };
        canvas.DrawText(label, 160, 118, SKTextAlign.Center, font, textPaint);
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] CreateAvatarPng(string initials, SKColor bg, SKColor fg)
    {
        using SKBitmap bmp = new(128, 128);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(bg);
        using SKPaint textPaint = new() { Color = fg, IsAntialias = true };
        using SKFont font = new() { Size = 54 };
        canvas.DrawText(initials, 64, 82, SKTextAlign.Center, font, textPaint);
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
