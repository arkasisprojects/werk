using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkFabMenuPage : ISamplePage
{
    public string PageId => "buttons/wkfabmenu";
    public string Category => "Buttons";
    public string Title => "WkFabMenu";
    public ScrollView? PrimaryScrollView => null;
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int hostClicks = 0;
        WkLabel log = new()
        {
            Text = "Last action: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        Diagnostics["lastAction"] = "-";
        Diagnostics["isOpen"] = false;
        Diagnostics["showScrim"] = true;
        Diagnostics["hostClicks"] = 0;

        WkActionItem[] defaultItems =
        [
            new()
            {
                Label = "New Form",
                Glyph = MaterialGlyphs.Description,
                Command = new Command(() =>
                {
                    Diagnostics["lastAction"] = "new-form";
                    log.Text = "Last action: New Form";
                }),
            },
            new()
            {
                Label = "Upload File",
                Glyph = MaterialGlyphs.Upload,
                Command = new Command(() =>
                {
                    Diagnostics["lastAction"] = "upload-file";
                    log.Text = "Last action: Upload File";
                }),
            },
            new()
            {
                Label = "Send Mail",
                Glyph = MaterialGlyphs.Mail,
                Command = new Command(() =>
                {
                    Diagnostics["lastAction"] = "send-mail";
                    log.Text = "Last action: Send Mail";
                }),
            },
        ];

        WkButton hostBtn = new() { Text = "Host Click Test", Variant = WkButtonVariant.Outlined };
        hostBtn.Clicked += (_, _) =>
        {
            hostClicks++;
            Diagnostics["hostClicks"] = hostClicks;
        };
        WkButton toggleScrimBtn = new()
        {
            Text = "Toggle Scrim",
            Variant = WkButtonVariant.Secondary,
        };
        WkButton toggleEmptyBtn = new()
        {
            Text = "Toggle Empty",
            Variant = WkButtonVariant.Secondary,
        };
        WkButton toggleEnabledBtn = new()
        {
            Text = "Toggle Enabled",
            Variant = WkButtonVariant.Secondary,
        };

        WkFabMenu fabMenu = new()
        {
            HostContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space150,
                Padding = new Thickness(Spacings.Space300),
                Children =
                {
                    new WkLabel
                    {
                        Text = "WkFabMenu Speed-Dial",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                    log,
                    new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space100,
                        Children = { hostBtn, toggleScrimBtn, toggleEmptyBtn, toggleEnabledBtn },
                    },
                },
            },
            Items = defaultItems,
        };
        fabMenu.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkFabMenu.IsOpen))
            {
                Diagnostics["isOpen"] = fabMenu.IsOpen;
            }
            else if (e.PropertyName == nameof(WkFabMenu.ShowScrim))
            {
                Diagnostics["showScrim"] = fabMenu.ShowScrim;
            }
        };
        toggleScrimBtn.Clicked += (_, _) => fabMenu.ShowScrim = !fabMenu.ShowScrim;
        toggleEmptyBtn.Clicked += (_, _) =>
            fabMenu.Items = fabMenu.Items is { Count: > 0 } ? (WkActionItem[])[] : defaultItems;
        toggleEnabledBtn.Clicked += (_, _) => fabMenu.IsEnabled = !fabMenu.IsEnabled;

        Targets["fab-menu"] = fabMenu;
        Targets["fabmenu-host-btn"] = hostBtn;
        Targets["fabmenu-toggle-scrim"] = toggleScrimBtn;
        Targets["fabmenu-toggle-empty"] = toggleEmptyBtn;
        Targets["fabmenu-toggle-enabled"] = toggleEnabledBtn;
        return fabMenu;
    }
}
