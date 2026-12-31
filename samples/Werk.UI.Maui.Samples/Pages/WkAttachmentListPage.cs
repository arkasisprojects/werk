using System.Collections.Generic;
using System.IO;
using Microsoft.Maui.Controls;
using SkiaSharp;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkAttachmentListPage : ISamplePage
{
    public string PageId => "layout/wkattachmentlist";
    public string Category => "Layout";
    public string Title => "WkAttachmentList";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        byte[] thumb1 = CreateThumbPng(
            "IMG 1",
            new SKColor(22, 58, 84),
            new SKColor(186, 230, 253)
        );
        byte[] thumb2 = CreateThumbPng(
            "IMG 2",
            new SKColor(24, 81, 34),
            new SKColor(180, 242, 178)
        );

        WkAttachmentItem[] items =
        [
            new WkAttachmentItem
            {
                FileName = "site_photo_01.png",
                SizeBytes = 412800,
                ContentType = "image/png",
                Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumb1)),
            },
            new WkAttachmentItem
            {
                FileName = "inspection_report.pdf",
                SizeBytes = 1580000,
                ContentType = "application/pdf",
            },
            new WkAttachmentItem
            {
                FileName = "sensor_readings.csv",
                SizeBytes = 28400,
                ContentType = "text/csv",
            },
            new WkAttachmentItem
            {
                FileName = "roof_overview.png",
                SizeBytes = 528900,
                ContentType = "image/png",
                Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumb2)),
            },
        ];

        WkLabel status = new()
        {
            Text = "Tap an item or download icon.",
            Variant = WkLabelVariant.BodySmall,
        };
        int downloads = 0;

        WkAttachmentList list = new() { Items = items, ShowDownloadAction = true };
        list.DownloadRequested += (_, item) =>
        {
            downloads++;
            Diagnostics["downloadCount"] = downloads;
            status.Text = $"Download #{downloads}: {item.FileName}";
        };
        list.ImageOpened += (_, item) =>
        {
            Diagnostics["openedImage"] = item.FileName;
            status.Text = $"Preview: {item.FileName}";
        };
        list.ItemClicked += (_, item) =>
        {
            Diagnostics["clicked"] = item.FileName;
        };
        Targets["attach-list"] = list;

        WkAttachmentList grid = new() { Items = items, IsCompactGrid = true };

        SamplePageHelpers.AddSection(body, "Read-Only List Mode", status, list);
        SamplePageHelpers.AddSection(body, "Compact Grid Mode", grid);
        return scroll;
    }

    private static byte[] CreateThumbPng(string label, SKColor bg, SKColor fg)
    {
        using SKBitmap bmp = new(240, 180);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(bg);
        using SKPaint textPaint = new() { Color = fg, IsAntialias = true };
        using SKFont font = new() { Size = 28 };
        canvas.DrawText(label, 120, 100, SKTextAlign.Center, font, textPaint);
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
