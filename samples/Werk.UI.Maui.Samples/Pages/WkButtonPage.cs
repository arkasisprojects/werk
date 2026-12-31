using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkButtonPage : ISamplePage
{
    public string PageId => "buttons/wkbutton";
    public string Category => "Buttons";
    public string Title => "WkButton";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int totalClicks = 0;
        WkLabel logLabel = new()
        {
            Text = "Clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        Diagnostics["totalClicks"] = 0;

        void Wire(WkButton btn, string id)
        {
            Targets[id] = btn;
            Diagnostics[$"clicks.{id}"] = 0;
            btn.Clicked += (_, _) =>
            {
                totalClicks++;
                int count = (int)(Diagnostics[$"clicks.{id}"] ?? 0) + 1;
                Diagnostics[$"clicks.{id}"] = count;
                Diagnostics["totalClicks"] = totalClicks;
                Diagnostics["lastClicked"] = id;
                logLabel.Text = $"Clicks: {totalClicks} (last: {id} = {count})";
            };
        }

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space200,
            Padding = new Thickness(Spacings.Space300),
            Children = { logLabel, new WkDivider() },
        };

        foreach (WkButtonVariant variant in Enum.GetValues<WkButtonVariant>())
        {
            string key = variant.ToString().ToLowerInvariant();
            WkButton normal = new() { Text = $"{variant}", Variant = variant };
            WkButton withIcon = new()
            {
                Text = "With Icon",
                Glyph = MaterialGlyphs.Add,
                Variant = variant,
            };
            WkButton loading = new()
            {
                Text = "Loading",
                Variant = variant,
                IsLoading = true,
            };
            WkButton disabled = new()
            {
                Text = "Disabled",
                Variant = variant,
                IsEnabled = false,
            };

            Wire(normal, $"btn-{key}");
            Wire(withIcon, $"btn-icon-{key}");
            Wire(loading, $"btn-loading-{key}");
            Wire(disabled, $"btn-disabled-{key}");

            body.Children.Add(
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space75,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = variant.ToString(),
                            Variant = WkLabelVariant.LabelSmall,
                            Tone = WkTone.Muted,
                        },
                        new HorizontalStackLayout
                        {
                            Spacing = Spacings.Space150,
                            Children = { normal, withIcon, loading, disabled },
                        },
                    },
                }
            );
        }

        WkButton smallBtn = new()
        {
            Text = "Small",
            Size = WkSize.Small,
            Variant = WkButtonVariant.Primary,
        };
        WkButton medBtn = new()
        {
            Text = "Medium",
            Size = WkSize.Medium,
            Variant = WkButtonVariant.Primary,
        };
        WkButton largeBtn = new()
        {
            Text = "Large",
            Size = WkSize.Large,
            Variant = WkButtonVariant.Primary,
        };
        WkButton pillBtn = new()
        {
            Text = "Pill",
            CornerRadius = new CornerRadius(999),
            Variant = WkButtonVariant.Secondary,
        };
        Wire(smallBtn, "btn-size-small");
        Wire(medBtn, "btn-size-medium");
        Wire(largeBtn, "btn-size-large");
        Wire(pillBtn, "btn-pill");

        body.Children.Add(new WkDivider());
        body.Children.Add(
            new WkLabel
            {
                Text = "Sizes & CornerRadius",
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
            }
        );
        body.Children.Add(
            new HorizontalStackLayout
            {
                Spacing = Spacings.Space150,
                VerticalOptions = LayoutOptions.Center,
                Children = { smallBtn, medBtn, largeBtn, pillBtn },
            }
        );

        ScrollView scroll = new() { Content = body };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
