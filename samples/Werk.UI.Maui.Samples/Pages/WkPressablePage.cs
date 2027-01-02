using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkPressablePage : ISamplePage
{
    public string PageId => "layout/wkpressable";
    public string Category => "Layout";
    public string Title => "WkPressable";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        Diagnostics["clicks"] = 0;
        WkLabel log = new()
        {
            Text = "Clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkPressable basic = new()
        {
            ContentPadding = new Thickness(Spacings.Space200, Spacings.Space150),
            CornerRadius = new CornerRadius(CornerRadii.Medium),
            BodyContent = new HorizontalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkIcon { Glyph = MaterialGlyphs.Star, Tone = WkTone.Primary },
                    new WkLabel
                    {
                        Text = "Clickable WkPressable region",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                },
            },
        };
        basic.Clicked += (_, _) =>
        {
            clicks++;
            Diagnostics["clicks"] = clicks;
            log.Text = $"Clicks: {clicks}";
        };
        Targets["pressable-basic"] = basic;

        WkPressable nonInteractive = new()
        {
            IsInteractive = false,
            ContentPadding = new Thickness(Spacings.Space200, Spacings.Space150),
            BodyContent = new WkLabel
            {
                Text = "IsInteractive = false",
                Variant = WkLabelVariant.BodyMedium,
                Tone = WkTone.Muted,
            },
        };
        WkPressable disabled = new()
        {
            IsEnabled = false,
            ContentPadding = new Thickness(Spacings.Space200, Spacings.Space150),
            BodyContent = new WkLabel
            {
                Text = "Disabled WkPressable",
                Variant = WkLabelVariant.BodyMedium,
            },
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Variants", basic, nonInteractive, disabled);
        return scroll;
    }
}
