using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCheckBoxPage : ISamplePage
{
    public string PageId => "inputs/wkcheckbox";
    public string Category => "Inputs";
    public string Title => "WkCheckBox";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["basic"] = false;
        Diagnostics["indet"] = true;
        WkLabel log = new()
        {
            Text = "Basic: False | Indet: True",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkCheckBox basic = new()
        {
            Label = "Accept terms",
            Subtitle = "Required before submitting.",
        };
        WkCheckBox checkedBox = new() { Label = "Email updates", IsChecked = true };
        WkCheckBox indet = new() { Label = "Select all items", IsIndeterminate = true };
        void UpdateLog()
        {
            Diagnostics["basic"] = basic.IsChecked;
            Diagnostics["indet"] = indet.IsIndeterminate;
            log.Text = $"Basic: {basic.IsChecked} | Indet: {indet.IsIndeterminate}";
        }

        basic.CheckedChanged += (_, _) => UpdateLog();
        indet.CheckedChanged += (_, _) => UpdateLog();

        WkCheckBox disabledOff = new() { Label = "Disabled unchecked", IsEnabled = false };
        WkCheckBox disabledOn = new()
        {
            Label = "Disabled checked",
            IsChecked = true,
            IsEnabled = false,
        };

        Targets["cb-basic"] = basic;
        Targets["cb-checked"] = checkedBox;
        Targets["cb-indet"] = indet;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", basic, checkedBox, indet);
        SamplePageHelpers.AddSection(body, "Disabled", disabledOff, disabledOn);
        return scroll;
    }
}
