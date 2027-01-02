using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class FocusScrollDiagnosticsPage : ISamplePage
{
    public string PageId => "diagnostics/focus-scroll";
    public string Category => "Diagnostics";
    public string Title => "Focus & Scroll";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int bottomClicks = 0;
        Diagnostics["bottomClicks"] = 0;

        WkTextField topField = new()
        {
            Label = "Top Focused Field",
            Placeholder = "Click here, type, then scroll down...",
        };
        Targets["top-field"] = topField;

        WkButton bottomBtn = new()
        {
            Text = "Bottom Button (Should NOT jump scroll)",
            Variant = WkButtonVariant.Primary,
        };
        bottomBtn.Clicked += (_, _) =>
        {
            bottomClicks++;
            Diagnostics["bottomClicks"] = bottomClicks;
            Diagnostics["lastClicked"] = "bottom-btn";
        };
        Targets["bottom-btn"] = bottomBtn;

        WkIconButton bottomIconBtn = new()
        {
            Glyph = MaterialGlyphs.Star,
            Variant = WkIconButtonVariant.Tonal,
        };
        Targets["bottom-icon-btn"] = bottomIconBtn;

        WkSplitButton bottomSplitBtn = new()
        {
            Text = "Bottom Split",
            Variant = WkButtonVariant.Outlined,
            MenuItems = (WkActionItem[])
                [
                    new() { Label = "Item 1", Glyph = MaterialGlyphs.Check },
                    new() { Label = "Item 2", Glyph = MaterialGlyphs.Edit },
                ],
        };
        Targets["bottom-split-btn"] = bottomSplitBtn;

        WkTextField bottomField = new()
        {
            Label = "Bottom Field",
            Placeholder = "Tab target at bottom",
        };
        Targets["bottom-field"] = bottomField;

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space200,
            Padding = new Thickness(Spacings.Space300),
            Children =
            {
                new WkLabel { Text = "Section A — Top", Variant = WkLabelVariant.TitleSmall },
                topField,
                new BoxView
                {
                    HeightRequest = 350,
                    Color = Microsoft.Maui.Graphics.Colors.Transparent,
                },
                new WkLabel
                {
                    Text = "Spacer 350px",
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                },
                new BoxView
                {
                    HeightRequest = 350,
                    Color = Microsoft.Maui.Graphics.Colors.Transparent,
                },
                new WkLabel
                {
                    Text = "Spacer 700px",
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                },
                new BoxView
                {
                    HeightRequest = 400,
                    Color = Microsoft.Maui.Graphics.Colors.Transparent,
                },
                new WkLabel
                {
                    Text = "Section B — Bottom (y ≈ 1200+)",
                    Variant = WkLabelVariant.TitleSmall,
                },
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space200,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { bottomBtn, bottomIconBtn, bottomSplitBtn },
                },
                bottomField,
                new BoxView
                {
                    HeightRequest = 300,
                    Color = Microsoft.Maui.Graphics.Colors.Transparent,
                },
            },
        };

        ScrollView scroll = new() { Content = body };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
