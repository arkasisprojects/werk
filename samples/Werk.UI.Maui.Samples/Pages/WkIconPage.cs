using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkIconPage : ISamplePage
{
    public string PageId => "typography/wkicon";
    public string Category => "Typography";
    public string Title => "WkIcon";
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
                        new WkIcon
                        {
                            Glyph = MaterialGlyphs.Star,
                            Size = size,
                            Filled = false,
                        },
                        new WkIcon
                        {
                            Glyph = MaterialGlyphs.Star,
                            Size = size,
                            Filled = true,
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
        SamplePageHelpers.AddSection(body, "Sizes (Outline & Filled)", sizes);

        FlexLayout tones = SamplePageHelpers.WrapRow();
        foreach (WkTone tone in Enum.GetValues<WkTone>())
        {
            View icon = new WkIcon
            {
                Glyph = MaterialGlyphs.Info,
                Size = WkSize.Medium,
                Tone = tone,
            };
            if (tone == WkTone.OnPrimary)
            {
                Border pill = new()
                {
                    Padding = new Thickness(Spacings.Space75),
                    StrokeThickness = 0.0,
                    Content = icon,
                };
                pill.SetDynamicResource(VisualElement.BackgroundColorProperty, ColorKeys.Primary);
                icon = pill;
            }

            VerticalStackLayout cell = new()
            {
                Spacing = Spacings.Space25,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0.0, 0.0, Spacings.Space200, Spacings.Space100),
                Children =
                {
                    icon,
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
            "CustomColorKey & Disabled",
            SamplePageHelpers.Row(
                new WkIcon
                {
                    Glyph = MaterialGlyphs.Palette,
                    Size = WkSize.Large,
                    CustomColorKey = ColorKeys.Warning,
                },
                new WkIcon
                {
                    Glyph = MaterialGlyphs.Settings,
                    Size = WkSize.Large,
                    IsEnabled = false,
                },
                new WkIcon
                {
                    Glyph = MaterialGlyphs.Home,
                    Size = WkSize.Large,
                    Tone = WkTone.Primary,
                    IsEnabled = false,
                }
            )
        );

        return scroll;
    }
}
