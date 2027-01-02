using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkWizardPage : ISamplePage
{
    public string PageId => "layout/wkwizard";
    public string Category => "Layout";
    public string Title => "WkWizard";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int completedCount = 0;
        Diagnostics["step"] = 0;
        Diagnostics["completed"] = 0;

        WkLabel log = new()
        {
            Text = "Step: 0 | Completed: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkTextField nameField = new()
        {
            Label = "Mission Name",
            Placeholder = "Enter a name to proceed...",
        };

        WkWizard wizard = new()
        {
            HeightRequest = 320.0,
            ShowCancelButton = true,
            Steps = (WkWizardStep[])
                [
                    new()
                    {
                        Title = "Details",
                        Subtitle = "Basic info",
                        Glyph = MaterialGlyphs.Description,
                        Content = new VerticalStackLayout
                        {
                            Spacing = Spacings.Space150,
                            Children = { nameField },
                        },
                        Validate = () =>
                        {
                            bool valid = !string.IsNullOrWhiteSpace(nameField.Text);
                            nameField.HasError = !valid;
                            nameField.ErrorText = valid ? null : "Mission name is required.";
                            return valid;
                        },
                    },
                    new()
                    {
                        Title = "Review",
                        Subtitle = "Confirm",
                        Glyph = MaterialGlyphs.Check,
                        Content = new WkLabel
                        {
                            Text = "Everything looks ready. Tap Finish to create the mission.",
                            Variant = WkLabelVariant.BodyMedium,
                        },
                    },
                ],
        };

        void SyncLog()
        {
            Diagnostics["step"] = wizard.CurrentStepIndex;
            Diagnostics["completed"] = completedCount;
            log.Text = $"Step: {wizard.CurrentStepIndex} | Completed: {completedCount}";
        }

        wizard.StepChanged += (_, _) => SyncLog();
        wizard.Completed += (_, _) =>
        {
            completedCount++;
            SyncLog();
        };

        Targets["wizard"] = wizard;
        Targets["wizard-name"] = nameField;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Two-Step Validated Wizard", wizard);
        return scroll;
    }
}
