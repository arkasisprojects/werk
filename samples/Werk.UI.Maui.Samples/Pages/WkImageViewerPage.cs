using System.Collections.Generic;
using System.IO;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using SkiaSharp;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkImageViewerPage : ISamplePage
{
    public string PageId => "overlays/wkimageviewer";
    public string Category => "Overlays";
    public string Title => "WkImageViewer";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        byte[] pngBytes = CreateSampleBlueprintPng();
        ImageSource sampleImage = ImageSource.FromStream(() => new MemoryStream(pngBytes));

        WkImageViewer viewer = new()
        {
            Title = "site_blueprint.png",
            Caption = "North wing inspection zone · 1600 × 1000 px",
        };
        Diagnostics["isOpen"] = false;
        Diagnostics["zoom"] = 1.0;

        WkLabel log = new()
        {
            Text = "IsOpen: False | Zoom: 100%",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void SyncDiagnostics()
        {
            Diagnostics["isOpen"] = viewer.IsOpen;
            Diagnostics["zoom"] = viewer.ZoomScale;
            log.Text = $"IsOpen: {viewer.IsOpen} | Zoom: {viewer.ZoomScale * 100:0}%";
        }

        viewer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(WkImageViewer.IsOpen) or nameof(WkImageViewer.ZoomScale))
            {
                SyncDiagnostics();
            }
        };

        WkButton openBtn = new()
        {
            Text = "Open Image Viewer",
            Glyph = MaterialGlyphs.ZoomIn,
            Variant = WkButtonVariant.Primary,
        };
        openBtn.Clicked += (_, _) => viewer.Open(sampleImage);

        Image preview = new()
        {
            Source = sampleImage,
            HeightRequest = 200.0,
            Aspect = Aspect.AspectFit,
        };

        Targets["viewer-open"] = openBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log, openBtn);
        SamplePageHelpers.AddSection(body, "Sample Preview", preview);
        body.Children.Add(viewer);
        return scroll;
    }

    private static byte[] CreateSampleBlueprintPng()
    {
        using SKBitmap bmp = new(640, 400);
        using SKCanvas canvas = new(bmp);
        canvas.Clear(new SKColor(22, 58, 84));

        using SKPaint gridPaint = new() { Color = new SKColor(52, 108, 146), StrokeWidth = 1 };
        for (int x = 0; x <= 640; x += 40)
        {
            canvas.DrawLine(x, 0, x, 400, gridPaint);
        }

        for (int y = 0; y <= 400; y += 40)
        {
            canvas.DrawLine(0, y, 640, y, gridPaint);
        }

        using SKPaint boxPaint = new()
        {
            Color = new SKColor(186, 230, 253),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 3,
        };
        canvas.DrawRect(80, 60, 480, 280, boxPaint);
        canvas.DrawRect(120, 100, 180, 120, boxPaint);
        canvas.DrawRect(340, 100, 180, 200, boxPaint);

        using SKPaint accentPaint = new()
        {
            Color = new SKColor(251, 191, 36),
            Style = SKPaintStyle.Fill,
            IsAntialias = true,
        };
        canvas.DrawCircle(210, 160, 18, accentPaint);

        using SKPaint textPaint = new() { Color = SKColors.White, IsAntialias = true };
        using SKFont font = new() { Size = 20 };
        canvas.DrawText(
            "WERK SITE PLAN — SECTOR NORTH",
            130,
            372,
            SKTextAlign.Left,
            font,
            textPaint
        );

        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
