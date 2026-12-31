using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkLabelPage : ISamplePage
{
    public string PageId => "typography/wklabel";
    public string Category => "Typography";
    public string Title => "WkLabel";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage(
            Spacings.Space150
        );
        PrimaryScrollView = scroll;

        VerticalStackLayout variants = new() { Spacing = Spacings.Space75 };
        foreach (WkLabelVariant variant in Enum.GetValues<WkLabelVariant>())
        {
            variants.Children.Add(
                new WkLabel { Text = $"{variant} — The quick brown fox 123", Variant = variant }
            );
        }
        SamplePageHelpers.AddSection(body, "Variants", variants);

        FlexLayout tones = SamplePageHelpers.WrapRow();
        foreach (WkTone tone in Enum.GetValues<WkTone>())
        {
            View item = new WkLabel
            {
                Text = tone.ToString(),
                Variant = WkLabelVariant.TitleSmall,
                Tone = tone,
            };
            if (tone == WkTone.OnPrimary)
            {
                Border badge = new()
                {
                    Padding = new Thickness(Spacings.Space100, Spacings.Space50),
                    StrokeThickness = 0.0,
                    Content = item,
                };
                badge.SetDynamicResource(VisualElement.BackgroundColorProperty, ColorKeys.Primary);
                badge.Margin = new Thickness(0.0, 0.0, Spacings.Space150, Spacings.Space100);
                tones.Children.Add(badge);
            }
            else
            {
                item.Margin = new Thickness(0.0, 0.0, Spacings.Space150, Spacings.Space100);
                tones.Children.Add(item);
            }
        }
        SamplePageHelpers.AddSection(body, "Tones", tones);

        SamplePageHelpers.AddSection(
            body,
            "States & Truncation",
            new WkLabel
            {
                Text = "Disabled label text",
                Variant = WkLabelVariant.BodyMedium,
                IsEnabled = false,
            },
            new WkLabel
            {
                Text =
                    "Single-line truncated text that is intentionally much longer than the container width to confirm tail ellipsis works correctly on Windows.",
                Variant = WkLabelVariant.BodyMedium,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
                WidthRequest = 320.0,
                HorizontalOptions = LayoutOptions.Start,
            }
        );

        return scroll;
    }
}
