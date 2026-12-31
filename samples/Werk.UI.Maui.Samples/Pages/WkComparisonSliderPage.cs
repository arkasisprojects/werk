using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkComparisonSliderPage : ISamplePage
{
    public string PageId => "layout/wkcomparisonslider";
    public string Category => "Layout";
    public string Title => "WkComparisonSlider";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Position: 50%", Variant = WkLabelVariant.BodySmall };

        Grid before = new()
        {
            HeightRequest = 240.0,
            Children =
            {
                new WkLabel
                {
                    Text = "Original Draft\nMuted Palette",
                    Variant = WkLabelVariant.HeadlineSmall,
                    HorizontalTextAlignment = TextAlignment.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            },
        };
        before.SetDynamicResource(
            VisualElement.BackgroundColorProperty,
            ColorKeys.SurfaceContainerHighest
        );

        Grid after = new()
        {
            HeightRequest = 240.0,
            Children =
            {
                new WkLabel
                {
                    Text = "Material Design 3\nSeed #256489",
                    Variant = WkLabelVariant.HeadlineSmall,
                    CustomColorKey = ColorKeys.OnPrimaryContainer,
                    HorizontalTextAlignment = TextAlignment.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            },
        };
        after.SetDynamicResource(VisualElement.BackgroundColorProperty, ColorKeys.PrimaryContainer);

        WkComparisonSlider slider = new()
        {
            HeightRequest = 240.0,
            BeforeContent = before,
            AfterContent = after,
            Position = 0.5,
            BeforeLabel = "Before",
            AfterLabel = "After",
        };
        slider.PositionChanged += (_, pos) =>
        {
            Diagnostics["position"] = pos;
            status.Text = $"Position: {pos:P0}";
        };
        Targets["comparison-slider"] = slider;

        SamplePageHelpers.AddSection(body, "Drag Handle", status, slider);
        return scroll;
    }
}
