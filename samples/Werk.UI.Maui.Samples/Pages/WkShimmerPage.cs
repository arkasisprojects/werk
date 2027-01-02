using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkShimmerPage : ISamplePage
{
    public string PageId => "feedback/wkshimmer";
    public string Category => "Feedback";
    public string Title => "WkShimmer";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkShimmer toggleShimmer = new()
        {
            Shape = WkShimmerShape.Article,
            IsActive = true,
            BodyContent = new WkCard
            {
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space50,
                    Children =
                    {
                        new WkLabel
                        {
                            Text = "Loaded Content Revealed",
                            Variant = WkLabelVariant.TitleSmall,
                        },
                        new WkLabel
                        {
                            Text = "This real view appears once IsActive is false.",
                            Variant = WkLabelVariant.BodyMedium,
                            Tone = WkTone.Muted,
                        },
                    },
                },
            },
        };
        Diagnostics["isActive"] = true;

        WkButton toggleBtn = new()
        {
            Text = "Toggle Shimmer",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        toggleBtn.Clicked += (_, _) =>
        {
            toggleShimmer.IsActive = !toggleShimmer.IsActive;
            Diagnostics["isActive"] = toggleShimmer.IsActive;
        };
        Targets["shimmer-toggle"] = toggleBtn;
        Targets["shimmer-article"] = toggleShimmer;

        WkShimmer rectShimmer = new() { Shape = WkShimmerShape.Rectangle, IsActive = true };
        Targets["shimmer-rect"] = rectShimmer;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(
            body,
            "Interactive Toggle (Article)",
            toggleBtn,
            toggleShimmer
        );
        SamplePageHelpers.AddSection(body, "Rectangle", rectShimmer);
        SamplePageHelpers.AddSection(
            body,
            "Circle",
            new WkShimmer { Shape = WkShimmerShape.Circle, IsActive = true }
        );
        SamplePageHelpers.AddSection(
            body,
            "Profile",
            new WkShimmer { Shape = WkShimmerShape.Profile, IsActive = true }
        );
        SamplePageHelpers.AddSection(
            body,
            "Feed",
            new WkShimmer { Shape = WkShimmerShape.Feed, IsActive = true }
        );

        return scroll;
    }
}
