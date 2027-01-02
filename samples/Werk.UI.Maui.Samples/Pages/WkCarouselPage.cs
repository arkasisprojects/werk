using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkCarouselPage : ISamplePage
{
    public string PageId => "layout/wkcarousel";
    public string Category => "Layout";
    public string Title => "WkCarousel";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        SlideItem[] slides =
        [
            new("Slide 1 — Capture", "Offline-first field forms", Color.FromArgb("#1E6091")),
            new("Slide 2 — Sync", "Delta conflict resolution", Color.FromArgb("#2A9D8F")),
            new("Slide 3 — Inspect", "High-DPI visual checks", Color.FromArgb("#E76F51")),
            new("Slide 4 — Ship", "Cross-platform MAUI UI", Color.FromArgb("#6D597A")),
        ];

        Diagnostics["position"] = 0;
        WkLabel log = new()
        {
            Text = "Position: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkCarousel carousel = new()
        {
            ItemsSource = slides,
            CarouselHeight = 200.0,
            ShowIndicators = true,
            Loop = false,
            ItemTemplate = new DataTemplate(() =>
            {
                Border card = new()
                {
                    Padding = new Thickness(Spacings.Space300),
                    StrokeThickness = 0.0,
                    Margin = new Thickness(Spacings.Space100),
                };
                Label title = new()
                {
                    FontSize = 22.0,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                };
                Label sub = new() { FontSize = 14.0, TextColor = Colors.White.WithAlpha(0.85f) };
                card.Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space75,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { title, sub },
                };
                card.BindingContextChanged += (_, _) =>
                {
                    if (card.BindingContext is SlideItem s)
                    {
                        card.BackgroundColor = s.Bg;
                        title.Text = s.Title;
                        sub.Text = s.Subtitle;
                    }
                };
                return card;
            }),
        };
        carousel.PositionChanged += (_, pos) =>
        {
            Diagnostics["position"] = pos;
            log.Text = $"Position: {pos}";
        };

        WkButton prev = new()
        {
            Text = "Prev",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton next = new()
        {
            Text = "Next",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        prev.Clicked += (_, _) =>
        {
            if (carousel.Position > 0)
            {
                carousel.Position--;
            }
        };
        next.Clicked += (_, _) =>
        {
            if (carousel.Position + 1 < slides.Length)
            {
                carousel.Position++;
            }
        };

        Targets["carousel-basic"] = carousel;
        Targets["carousel-prev"] = prev;
        Targets["carousel-next"] = next;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log, SamplePageHelpers.Row(prev, next));
        SamplePageHelpers.AddSection(body, "Carousel", carousel);
        return scroll;
    }
}
