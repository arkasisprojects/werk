using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTogglePage : ISamplePage
{
    public string PageId => "inputs/wktoggle";
    public string Category => "Inputs";
    public string Title => "WkToggle";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["off"] = false;
        Diagnostics["on"] = true;
        WkLabel log = new()
        {
            Text = "Off: False | On: True",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkToggle off = new() { Label = "Offline mode", Subtitle = "Pause remote synchronization." };
        WkToggle on = new() { Label = "Auto-save drafts", IsToggled = true };
        void UpdateLog()
        {
            Diagnostics["off"] = off.IsToggled;
            Diagnostics["on"] = on.IsToggled;
            log.Text = $"Off: {off.IsToggled} | On: {on.IsToggled}";
        }

        off.Toggled += (_, _) => UpdateLog();
        on.Toggled += (_, _) => UpdateLog();

        WkToggle disabledOff = new() { Label = "Disabled off", IsEnabled = false };
        WkToggle disabledOn = new()
        {
            Label = "Disabled on",
            IsToggled = true,
            IsEnabled = false,
        };

        Targets["toggle-off"] = off;
        Targets["toggle-on"] = on;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", off, on);
        SamplePageHelpers.AddSection(body, "Disabled", disabledOff, disabledOn);
        return scroll;
    }
}
