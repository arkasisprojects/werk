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

public sealed partial class WkIconButtonPage : ISamplePage
{
    public string PageId => "buttons/wkiconbutton";
    public string Category => "Buttons";
    public string Title => "WkIconButton";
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

        void Wire(WkIconButton btn, string id)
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

        foreach (WkIconButtonVariant variant in Enum.GetValues<WkIconButtonVariant>())
        {
            string vKey = variant.ToString().ToLowerInvariant();
            WkIconButton small = new()
            {
                Glyph = MaterialGlyphs.Edit,
                Variant = variant,
                Size = WkSize.Small,
            };
            WkIconButton medium = new()
            {
                Glyph = MaterialGlyphs.Edit,
                Variant = variant,
                Size = WkSize.Medium,
            };
            WkIconButton large = new()
            {
                Glyph = MaterialGlyphs.Edit,
                Variant = variant,
                Size = WkSize.Large,
            };
            WkIconButton error = new()
            {
                Glyph = MaterialGlyphs.Delete,
                Variant = variant,
                Tone = WkTone.Error,
            };
            WkIconButton success = new()
            {
                Glyph = MaterialGlyphs.Check,
                Variant = variant,
                Tone = WkTone.Success,
                Filled = true,
            };
            WkIconButton warning = new()
            {
                Glyph = MaterialGlyphs.Warning,
                Variant = variant,
                Tone = WkTone.Warning,
            };
            WkIconButton info = new()
            {
                Glyph = MaterialGlyphs.Info,
                Variant = variant,
                Tone = WkTone.Info,
            };
            WkIconButton disabled = new()
            {
                Glyph = MaterialGlyphs.Edit,
                Variant = variant,
                IsEnabled = false,
            };

            Wire(small, $"icon-{vKey}-small");
            Wire(medium, $"icon-{vKey}");
            Wire(large, $"icon-{vKey}-large");
            Wire(error, $"icon-{vKey}-error");
            Wire(success, $"icon-{vKey}-success");
            Wire(warning, $"icon-{vKey}-warning");
            Wire(info, $"icon-{vKey}-info");
            Wire(disabled, $"icon-{vKey}-disabled");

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
                            VerticalOptions = LayoutOptions.Center,
                            Children =
                            {
                                small,
                                medium,
                                large,
                                error,
                                success,
                                warning,
                                info,
                                disabled,
                            },
                        },
                    },
                }
            );
        }

        ScrollView scroll = new() { Content = body };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
