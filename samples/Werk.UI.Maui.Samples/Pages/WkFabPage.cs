using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkFabPage : ISamplePage
{
    public string PageId => "buttons/wkfab";
    public string Category => "Buttons";
    public string Title => "WkFab";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        WkLabel log = new()
        {
            Text = "Clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        Diagnostics["clicks"] = 0;

        WkFab small = new()
        {
            Glyph = MaterialGlyphs.Add,
            Variant = WkFabVariant.Standard,
            Size = WkSize.Small,
        };
        WkFab standard = new()
        {
            Glyph = MaterialGlyphs.Add,
            Variant = WkFabVariant.Standard,
            Size = WkSize.Medium,
        };
        WkFab large = new()
        {
            Glyph = MaterialGlyphs.Add,
            Variant = WkFabVariant.Standard,
            Size = WkSize.Large,
        };
        WkFab extended = new()
        {
            Glyph = MaterialGlyphs.Add,
            Text = "Create",
            Variant = WkFabVariant.Extended,
        };
        WkFab disabledStd = new()
        {
            Glyph = MaterialGlyphs.Add,
            Variant = WkFabVariant.Standard,
            IsEnabled = false,
        };
        WkFab disabledExt = new()
        {
            Glyph = MaterialGlyphs.Add,
            Text = "Disabled",
            Variant = WkFabVariant.Extended,
            IsEnabled = false,
        };

        void Wire(WkFab fab, string id)
        {
            Targets[id] = fab;
            fab.Clicked += (_, _) =>
            {
                clicks++;
                Diagnostics["clicks"] = clicks;
                Diagnostics["lastClicked"] = id;
                log.Text = $"Clicks: {clicks} (last: {id})";
            };
        }

        Wire(small, "fab-small");
        Wire(standard, "fab-standard");
        Wire(large, "fab-large");
        Wire(extended, "fab-extended");
        Wire(disabledStd, "fab-disabled-standard");
        Wire(disabledExt, "fab-disabled-extended");

        ScrollView scroll = new()
        {
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space250,
                Padding = new Thickness(Spacings.Space300),
                Children =
                {
                    log,
                    new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space250,
                        Children = { small, standard, large, extended, disabledStd, disabledExt },
                    },
                },
            },
        };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
