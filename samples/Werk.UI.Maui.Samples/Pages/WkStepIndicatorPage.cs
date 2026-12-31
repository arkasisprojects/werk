using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkStepIndicatorPage : ISamplePage
{
    public string PageId => "feedback/wkstepindicator";
    public string Category => "Feedback";
    public string Title => "WkStepIndicator";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkStepItem[] steps =
        [
            new()
            {
                Title = "Account",
                Subtitle = "Email",
                Glyph = MaterialGlyphs.Person,
            },
            new()
            {
                Title = "Workspace",
                Subtitle = "Region",
                Glyph = MaterialGlyphs.Folder,
            },
            new()
            {
                Title = "Security",
                Subtitle = "MFA",
                Glyph = MaterialGlyphs.Lock,
            },
            new()
            {
                Title = "Finish",
                Subtitle = "Review",
                Glyph = MaterialGlyphs.CheckCircle,
            },
        ];

        Diagnostics["step"] = 1;
        WkLabel log = new()
        {
            Text = "Current step: 1",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkStepIndicator interactive = new()
        {
            Items = steps,
            CurrentStep = 1,
            AllowStepSelection = true,
        };
        interactive.StepSelected += (_, index) =>
        {
            interactive.CurrentStep = index;
            Diagnostics["step"] = index;
            log.Text = $"Current step: {index}";
        };
        Targets["steps-interactive"] = interactive;

        WkStepIndicator readonlySteps = new()
        {
            Items = steps,
            CurrentStep = 2,
            AllowStepSelection = false,
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive (AllowStepSelection = true)", interactive);
        SamplePageHelpers.AddSection(body, "Read-Only (Step 2)", readonlySteps);

        return scroll;
    }
}
