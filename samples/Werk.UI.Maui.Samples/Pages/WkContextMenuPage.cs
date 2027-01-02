using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkContextMenuPage : ISamplePage
{
    public string PageId => "overlays/wkcontextmenu";
    public string Category => "Overlays";
    public string Title => "WkContextMenu";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int opened = 0;
        Diagnostics["opened"] = 0;
        Diagnostics["lastAction"] = "-";

        WkLabel log = new()
        {
            Text = "Opened: 0 | Last action: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void SetAction(string name)
        {
            Diagnostics["lastAction"] = name;
            log.Text = $"Opened: {opened} | Last action: {name}";
        }

        WkContextMenu menu = new()
        {
            Title = "Mission Actions",
            Items = (WkActionItem[])
                [
                    new()
                    {
                        Label = "Edit Details",
                        Glyph = MaterialGlyphs.Edit,
                        Action = () => SetAction("edit"),
                    },
                    new()
                    {
                        Label = "Duplicate",
                        Glyph = MaterialGlyphs.ContentCopy,
                        Action = () => SetAction("duplicate"),
                    },
                    new()
                    {
                        Label = "Archive",
                        Glyph = MaterialGlyphs.Close,
                        Tone = WkTone.Error,
                        Action = () => SetAction("archive"),
                    },
                ],
            BodyContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space300),
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space75,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = "Right-click anywhere on this card",
                            Variant = WkLabelVariant.TitleSmall,
                        },
                        new WkLabel
                        {
                            Text =
                                "Secondary clicks open WkActionMenu without interfering with primary clicks inside the card.",
                            Variant = WkLabelVariant.BodySmall,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
        };
        menu.Opened += (_, _) =>
        {
            opened++;
            Diagnostics["opened"] = opened;
            log.Text = $"Opened: {opened} | Last action: {Diagnostics["lastAction"]}";
        };

        Targets["context-target"] = menu;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Right-Click Target", menu);
        return scroll;
    }
}
