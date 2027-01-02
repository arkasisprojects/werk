using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCommandPalettePage : ISamplePage
{
    public string PageId => "overlays/wkcommandpalette";
    public string Category => "Overlays";
    public string Title => "WkCommandPalette";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["isOpen"] = false;
        Diagnostics["lastExecuted"] = "-";

        WkLabel log = new()
        {
            Text = "Last executed: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkCommandPalette palette = new()
        {
            Items = (WkCommandItem[])
                [
                    new()
                    {
                        Title = "New Mission",
                        Subtitle = "Start an empty inspection form",
                        Category = "Create",
                        Glyph = MaterialGlyphs.Add,
                        Shortcut = "Ctrl+N",
                    },
                    new()
                    {
                        Title = "Sync Now",
                        Subtitle = "Push queued changes to server",
                        Category = "Sync",
                        Glyph = MaterialGlyphs.Sync,
                        Shortcut = "Ctrl+S",
                    },
                    new()
                    {
                        Title = "Open Diagnostics",
                        Subtitle = "Inspect device and schema info",
                        Category = "Tools",
                        Glyph = MaterialGlyphs.Terminal,
                    },
                    new()
                    {
                        Title = "Export JSON",
                        Subtitle = "Save payload to disk",
                        Category = "File",
                        Glyph = MaterialGlyphs.Code,
                        Shortcut = "Ctrl+E",
                    },
                    new()
                    {
                        Title = "Settings",
                        Subtitle = "Theme and offline rules",
                        Category = "App",
                        Glyph = MaterialGlyphs.Settings,
                        Shortcut = "Ctrl+,",
                    },
                ],
        };
        palette.CommandExecuted += (_, item) =>
        {
            Diagnostics["lastExecuted"] = item.Title;
            log.Text = $"Last executed: {item.Title}";
        };
        palette.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkCommandPalette.IsOpen))
            {
                Diagnostics["isOpen"] = palette.IsOpen;
            }
        };

        WkButton openBtn = new()
        {
            Text = "Open Command Palette (Ctrl+K)",
            Glyph = MaterialGlyphs.Search,
            Variant = WkButtonVariant.Primary,
        };
        openBtn.Clicked += (_, _) => palette.Open();

        Targets["palette-open"] = openBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log, openBtn);
        body.Children.Add(palette);
        return scroll;
    }
}
