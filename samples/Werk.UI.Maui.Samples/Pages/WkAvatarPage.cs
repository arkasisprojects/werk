using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkAvatarPage : ISamplePage
{
    public string PageId => "typography/wkavatar";
    public string Category => "Typography";
    public string Title => "WkAvatar";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        HorizontalStackLayout sizes = SamplePageHelpers.Row();
        foreach (WkSize size in Enum.GetValues<WkSize>())
        {
            sizes.Children.Add(
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space50,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new WkAvatar
                        {
                            Initials = "TW",
                            Size = size,
                            Tone = WkTone.Primary,
                        },
                        new WkLabel
                        {
                            Text = size.ToString(),
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                        },
                    },
                }
            );
        }
        SamplePageHelpers.AddSection(body, "Sizes", sizes);

        FlexLayout tones = SamplePageHelpers.WrapRow();
        foreach (WkTone tone in Enum.GetValues<WkTone>())
        {
            VerticalStackLayout cell = new()
            {
                Spacing = Spacings.Space25,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0.0, 0.0, Spacings.Space200, Spacings.Space100),
                Children =
                {
                    new WkAvatar
                    {
                        Initials = "AB",
                        Size = WkSize.Medium,
                        Tone = tone,
                    },
                    new WkLabel
                    {
                        Text = tone.ToString(),
                        Variant = WkLabelVariant.LabelSmall,
                        Tone = WkTone.Muted,
                    },
                },
            };
            tones.Children.Add(cell);
        }
        SamplePageHelpers.AddSection(body, "Tones", tones);

        SamplePageHelpers.AddSection(
            body,
            "Initials Variations",
            SamplePageHelpers.Row(
                new WkAvatar
                {
                    Initials = "MK",
                    Size = WkSize.Large,
                    Tone = WkTone.Secondary,
                },
                new WkAvatar
                {
                    Initials = "Z",
                    Size = WkSize.Large,
                    Tone = WkTone.Success,
                },
                new WkAvatar
                {
                    Initials = string.Empty,
                    Size = WkSize.Large,
                    Tone = WkTone.Muted,
                },
                new WkAvatar
                {
                    Initials = "LongName",
                    Size = WkSize.Large,
                    Tone = WkTone.Info,
                }
            )
        );

        return scroll;
    }
}
