using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkEmptyStatePage : ISamplePage
{
    public string PageId => "feedback/wkemptystate";
    public string Category => "Feedback";
    public string Title => "WkEmptyState";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int clicks = 0;
        Diagnostics["actionClicks"] = 0;
        WkLabel log = new()
        {
            Text = "Action clicks: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkEmptyState withAction = new()
        {
            Title = "No submissions yet",
            Description = "Create a new form submission or sync pending entries from the server.",
            ActionText = "Create Submission",
            ActionCommand = new Command(() =>
            {
                clicks++;
                Diagnostics["actionClicks"] = clicks;
                log.Text = $"Action clicks: {clicks}";
            }),
        };
        Targets["empty-action"] = withAction;

        WkEmptyState noAction = new()
        {
            Glyph = MaterialGlyphs.Search,
            Title = "No results",
            Description = "Adjust your filters and try searching again.",
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "With Action", withAction);
        SamplePageHelpers.AddSection(body, "Custom Glyph, No Action", noAction);

        return scroll;
    }
}
