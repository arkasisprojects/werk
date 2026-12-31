using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBadgePage : ISamplePage
{
    public string PageId => "feedback/wkbadge";
    public string Category => "Feedback";
    public string Title => "WkBadge";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        FlexLayout textBadges = SamplePageHelpers.WrapRow();
        foreach (WkTone tone in Enum.GetValues<WkTone>())
        {
            textBadges.Children.Add(
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space50,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0.0, 0.0, Spacings.Space150, Spacings.Space100),
                    Children =
                    {
                        new WkBadge { Text = tone.ToString(), Tone = tone },
                        new WkBadge { Text = "99+", Tone = tone },
                    },
                }
            );
        }
        SamplePageHelpers.AddSection(body, "Text Badges (All Tones)", textBadges);

        SamplePageHelpers.AddSection(
            body,
            "Samples",
            SamplePageHelpers.Row(
                new WkBadge { Text = "3", Tone = WkTone.Primary },
                new WkBadge { Text = "New", Tone = WkTone.Success },
                new WkBadge { Text = "Beta", Tone = WkTone.Info },
                new WkBadge { Text = "Due", Tone = WkTone.Warning },
                new WkBadge { Text = "Err", Tone = WkTone.Error }
            )
        );

        FlexLayout dotBadges = SamplePageHelpers.WrapRow();
        foreach (WkTone tone in Enum.GetValues<WkTone>())
        {
            dotBadges.Children.Add(
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space75,
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0.0, 0.0, Spacings.Space200, Spacings.Space100),
                    Children =
                    {
                        new WkBadge { IsDot = true, Tone = tone },
                        new WkLabel
                        {
                            Text = tone.ToString(),
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                        },
                    },
                }
            );
        }
        SamplePageHelpers.AddSection(body, "Dot Badges", dotBadges);

        return scroll;
    }
}
