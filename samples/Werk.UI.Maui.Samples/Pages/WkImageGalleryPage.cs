using System.Collections.Generic;
using System.IO;
using Microsoft.Maui.Controls;
using SkiaSharp;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkImageGalleryPage : ISamplePage
{
    public string PageId => "layout/wkimagegallery";
    public string Category => "Layout";
    public string Title => "WkImageGallery";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        byte[] img1 = CreateCardPng(
            "01 · Blueprint",
            new SKColor(22, 58, 84),
            new SKColor(186, 230, 253)
        );
        byte[] img2 = CreateCardPng(
            "02 · Warehouse",
            new SKColor(24, 81, 34),
            new SKColor(180, 242, 178)
        );
        byte[] img3 = CreateCardPng(
            "03 · Solar Array",
            new SKColor(94, 66, 0),
            new SKColor(255, 222, 167)
        );
        byte[] img4 = CreateCardPng(
            "04 · Control Room",
            new SKColor(0, 78, 91),
            new SKColor(167, 237, 255)
        );

        WkLabel status = new() { Text = "Opened index: none", Variant = WkLabelVariant.BodySmall };
        WkImageGallery gallery = new()
        {
            TileHeight = 140.0,
            Images = (WkGalleryImage[])
                [
                    new WkGalleryImage
                    {
                        Source = ImageSource.FromStream(() => new MemoryStream(img1)),
                        Title = "Blueprint",
                        Caption = "North wing layout",
                    },
                    new WkGalleryImage
                    {
                        Source = ImageSource.FromStream(() => new MemoryStream(img2)),
                        Title = "Warehouse",
                        Caption = "Bay A storage",
                    },
                    new WkGalleryImage
                    {
                        Source = ImageSource.FromStream(() => new MemoryStream(img3)),
                        Title = "Solar Array",
                        Caption = "Rooftop inverters",
                    },
                    new WkGalleryImage
                    {
                        Source = ImageSource.FromStream(() => new MemoryStream(img4)),
                        Title = "Control Room",
                        Caption = "Operations desk",
                    },
                ],
        };
        gallery.ImageOpened += (_, idx) =>
        {
            Diagnostics["openedIndex"] = idx;
            status.Text = $"Opened index: {idx}";
        };
        Targets["image-gallery"] = gallery;

        SamplePageHelpers.AddSection(body, "Responsive Gallery + Lightbox", status, gallery);
        return scroll;
    }

    private static byte[] CreateCardPng(string label, SKColor bg, SKColor fg)
    {
        using SKBitmap bmp = new(480, 320);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(bg);
        using SKPaint stroke = new()
        {
            Color = fg,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4,
            IsAntialias = true,
        };
        canvas.DrawRoundRect(24, 24, 432, 272, 16, 16, stroke);
        using SKPaint textPaint = new() { Color = fg, IsAntialias = true };
        using SKFont font = new() { Size = 28 };
        canvas.DrawText(label, 240, 170, SKTextAlign.Center, font, textPaint);
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
