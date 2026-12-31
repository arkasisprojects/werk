using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCardPage : ISamplePage
{
    public string PageId => "layout/wkcard";
    public string Category => "Layout";
    public string Title => "WkCard";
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

        HorizontalStackLayout statics = SamplePageHelpers.Row();
        HorizontalStackLayout interactives = SamplePageHelpers.Row();

        foreach (WkCardVariant variant in Enum.GetValues<WkCardVariant>())
        {
            statics.Children.Add(
                new WkCard
                {
                    Variant = variant,
                    WidthRequest = 200.0,
                    Content = new VerticalStackLayout
                    {
                        Spacing = Spacings.Space50,
                        Children =
                        {
                            new WkLabel
                            {
                                Text = variant.ToString(),
                                Variant = WkLabelVariant.TitleSmall,
                            },
                            new WkLabel
                            {
                                Text = "Static surface card.",
                                Variant = WkLabelVariant.BodySmall,
                                Tone = WkTone.Muted,
                            },
                        },
                    },
                }
            );

            string id = $"card-{variant.ToString().ToLowerInvariant()}-tap";
            WkCard tapCard = new()
            {
                Variant = variant,
                WidthRequest = 200.0,
                IsInteractive = true,
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space50,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = $"{variant} (Tap)",
                            Variant = WkLabelVariant.TitleSmall,
                        },
                        new WkLabel
                        {
                            Text = "Click for ripple.",
                            Variant = WkLabelVariant.BodySmall,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            };
            tapCard.Clicked += (_, _) =>
            {
                clicks++;
                Diagnostics["clicks"] = clicks;
                Diagnostics["last"] = id;
                log.Text = $"Clicks: {clicks} ({id})";
            };
            Targets[id] = tapCard;
            interactives.Children.Add(tapCard);
        }

        WkCard disabledCard = new()
        {
            Variant = WkCardVariant.Outlined,
            WidthRequest = 220.0,
            IsInteractive = true,
            IsEnabled = false,
            Content = new WkLabel
            {
                Text = "Disabled Interactive",
                Variant = WkLabelVariant.BodyMedium,
            },
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Static Variants", statics);
        SamplePageHelpers.AddSection(body, "Interactive Variants", interactives);
        SamplePageHelpers.AddSection(body, "Disabled", disabledCard);
        return scroll;
    }
}
