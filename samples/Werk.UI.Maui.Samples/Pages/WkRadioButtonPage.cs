using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRadioButtonPage : ISamplePage
{
    public string PageId => "inputs/wkradiobutton";
    public string Category => "Inputs";
    public string Title => "WkRadioButton";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["selected"] = "b";
        WkLabel log = new()
        {
            Text = "Selected: b",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkRadioButton a = new()
        {
            Label = "Option A",
            Subtitle = "Standard delivery",
            LeadingGlyph = MaterialGlyphs.Inbox,
        };
        WkRadioButton b = new()
        {
            Label = "Option B",
            Subtitle = "Express delivery",
            LeadingGlyph = MaterialGlyphs.Upload,
            IsSelected = true,
        };
        a.Selected += (_, _) =>
        {
            a.IsSelected = true;
            b.IsSelected = false;
            Diagnostics["selected"] = "a";
            log.Text = "Selected: a";
        };
        b.Selected += (_, _) =>
        {
            b.IsSelected = true;
            a.IsSelected = false;
            Diagnostics["selected"] = "b";
            log.Text = "Selected: b";
        };

        WkRadioButton disabledOff = new() { Label = "Disabled unselected", IsEnabled = false };
        WkRadioButton disabledOn = new()
        {
            Label = "Disabled selected",
            IsSelected = true,
            IsEnabled = false,
        };

        Targets["radio-a"] = a;
        Targets["radio-b"] = b;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", a, b);
        SamplePageHelpers.AddSection(body, "Disabled", disabledOff, disabledOn);
        return scroll;
    }
}
