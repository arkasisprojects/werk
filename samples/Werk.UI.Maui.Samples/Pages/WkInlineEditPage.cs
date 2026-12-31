using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkInlineEditPage : ISamplePage
{
    public string PageId => "inputs/wkinlineedit";
    public string Category => "Inputs";
    public string Title => "WkInlineEdit";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int commits = 0;
        Diagnostics["text"] = "North Wing Inspection";
        Diagnostics["commits"] = 0;

        WkLabel log = new()
        {
            Text = "Text: North Wing Inspection | Commits: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkInlineEdit inlineEdit = new()
        {
            Text = "North Wing Inspection",
            LabelVariant = WkLabelVariant.TitleSmall,
            Placeholder = "Click to name mission",
            Validator = value => string.IsNullOrWhiteSpace(value) ? "Title cannot be empty." : null,
        };
        inlineEdit.Committed += (_, value) =>
        {
            commits++;
            Diagnostics["text"] = value;
            Diagnostics["commits"] = commits;
            log.Text = $"Text: {value} | Commits: {commits}";
        };

        WkInlineEdit readOnly = new() { Text = "Locked Identifier", IsReadOnly = true };

        Targets["inline-edit"] = inlineEdit;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Editable Title", inlineEdit);
        SamplePageHelpers.AddSection(body, "Read-Only", readOnly);
        return scroll;
    }
}
