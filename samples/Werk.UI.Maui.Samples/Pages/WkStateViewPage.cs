using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.Primitives.Functional;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkStateViewPage : ISamplePage
{
    public string PageId => "feedback/wkstateview";
    public string Category => "Feedback";
    public string Title => "WkStateView";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkStateView<string> stateView = new()
        {
            HeightRequest = 180.0,
            State = new Progress.Indeterminate(),
            DataContent = new WkCard
            {
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space50,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = "Data State Active",
                            Variant = WkLabelVariant.TitleSmall,
                            Tone = WkTone.Success,
                        },
                        new WkLabel
                        {
                            Text = "Loaded payload rendered inside WkStateView<string>.",
                            Variant = WkLabelVariant.BodyMedium,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
            ErrorContent = new WkBanner
            {
                Title = "Error State Active",
                Message = "Sync failed while fetching records.",
                Tone = WkTone.Error,
            },
        };
        Diagnostics["state"] = "indeterminate";

        WkButton indeterminateBtn = new()
        {
            Text = "Indeterminate",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton ratioBtn = new()
        {
            Text = "Ratio (65%)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton stepsBtn = new()
        {
            Text = "Steps (2/5)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton dataBtn = new()
        {
            Text = "Data",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton errorBtn = new()
        {
            Text = "Error",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };

        indeterminateBtn.Clicked += (_, _) =>
        {
            stateView.State = new Progress.Indeterminate();
            Diagnostics["state"] = "indeterminate";
        };
        ratioBtn.Clicked += (_, _) =>
        {
            stateView.State = new Progress.Ratio(0.65);
            Diagnostics["state"] = "ratio";
        };
        stepsBtn.Clicked += (_, _) =>
        {
            stateView.State = new Progress.Steps(2, 5);
            Diagnostics["state"] = "steps";
        };
        dataBtn.Clicked += (_, _) =>
        {
            stateView.State = "Ready payload";
            Diagnostics["state"] = "data";
        };
        errorBtn.Clicked += (_, _) =>
        {
            stateView.State = new InvalidOperationException("Sync failed");
            Diagnostics["state"] = "error";
        };

        Targets["state-loading"] = indeterminateBtn;
        Targets["state-ratio"] = ratioBtn;
        Targets["state-steps"] = stepsBtn;
        Targets["state-data"] = dataBtn;
        Targets["state-error"] = errorBtn;
        Targets["state-view"] = stateView;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(
            body,
            "State Controls",
            SamplePageHelpers.Row(indeterminateBtn, ratioBtn, stepsBtn, dataBtn, errorBtn)
        );
        SamplePageHelpers.AddSection(body, "WkStateView<string>", stateView);

        return scroll;
    }
}
