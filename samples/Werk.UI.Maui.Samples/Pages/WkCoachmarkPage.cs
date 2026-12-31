using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCoachmarkPage : ISamplePage
{
    public string PageId => "overlays/wkcoachmark";
    public string Category => "Overlays";
    public string Title => "WkCoachmark";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkButton startTour = new()
        {
            Text = "Start Guided Tour",
            Variant = WkButtonVariant.Primary,
        };
        WkCard targetCard = new()
        {
            Variant = WkCardVariant.Outlined,
            Padding = new Thickness(Spacings.Space200),
            Content = new WkLabel
            {
                Text = "Target step 2: Configure your workspace tokens here.",
                Variant = WkLabelVariant.BodyMedium,
            },
        };
        WkLabel status = new() { Text = "Tour: idle", Variant = WkLabelVariant.BodySmall };

        WkCoachmark coachmark = new()
        {
            Steps = (WkCoachmarkStep[])
                [
                    new WkCoachmarkStep
                    {
                        Title = "Start here",
                        Description = "Tap this button to begin or replay the walkthrough.",
                        Target = startTour,
                    },
                    new WkCoachmarkStep
                    {
                        Title = "Workspace Card",
                        Description = "All Material Design 3 tokens apply live inside this panel.",
                        Target = targetCard,
                    },
                ],
        };
        coachmark.StepChanged += (_, idx) =>
        {
            Diagnostics["step"] = idx;
            status.Text = $"Tour step: {idx + 1}";
        };
        coachmark.Completed += (_, _) =>
        {
            Diagnostics["completed"] = true;
            status.Text = "Tour: completed";
        };
        coachmark.Skipped += (_, _) =>
        {
            Diagnostics["skipped"] = true;
            status.Text = "Tour: skipped";
        };
        startTour.Clicked += (_, _) => coachmark.IsOpen = true;
        Targets["tour-start"] = startTour;

        VerticalStackLayout pageContent = new()
        {
            Spacing = Spacings.Space250,
            Padding = new Thickness(Spacings.Space300),
            Children = { status, startTour, targetCard },
        };

        return new Grid { Children = { pageContent, coachmark } };
    }
}
