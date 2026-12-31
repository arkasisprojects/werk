using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMultiComboBoxPage : ISamplePage
{
    public string PageId => "inputs/wkmulticombobox";
    public string Category => "Inputs";
    public string Title => "WkMultiComboBox";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkOption[] allRoles =
        [
            new WkOption
            {
                Value = "admin",
                Label = "Admin",
                Subtitle = "Full access",
            },
            new WkOption
            {
                Value = "editor",
                Label = "Editor",
                Subtitle = "Edit content",
            },
            new WkOption
            {
                Value = "reviewer",
                Label = "Reviewer",
                Subtitle = "Approve changes",
            },
            new WkOption
            {
                Value = "viewer",
                Label = "Viewer",
                Subtitle = "Read only",
            },
        ];

        WkLabel status = new()
        {
            Text = "Selected: Admin, Reviewer",
            Variant = WkLabelVariant.BodySmall,
        };
        WkMultiComboBox multi = new()
        {
            Label = "Assigned roles",
            IsRequired = true,
            LabelTooltip = "Pick one or more team roles.",
            Items = allRoles,
            SelectedOptions = (WkOption[])[allRoles[0], allRoles[2]],
            AllowCustomValues = true,
            HelperText = "Tap chips to remove or search to add.",
        };
        multi.SelectionChanged += (_, selected) =>
        {
            Diagnostics["count"] = selected.Count;
            status.Text = $"Selected: {string.Join(", ", selected.Select(o => o.Label))}";
        };
        Targets["multi-combo"] = multi;

        SamplePageHelpers.AddSection(body, "Interactive", status, multi);
        return scroll;
    }
}
