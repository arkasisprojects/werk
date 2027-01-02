using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBackToTopButtonPage : ISamplePage
{
    public string PageId => "buttons/wkbacktotopbutton";
    public string Category => "Buttons";
    public string Title => "WkBackToTopButton";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        VerticalStackLayout list = new()
        {
            Spacing = Spacings.Space150,
            Padding = new Thickness(Spacings.Space300),
        };
        for (int i = 1; i <= 30; i++)
        {
            list.Children.Add(
                new WkCard
                {
                    Variant = WkCardVariant.Outlined,
                    Padding = new Thickness(Spacings.Space200),
                    Content = new WkLabel
                    {
                        Text = $"Scroll item #{i}",
                        Variant = WkLabelVariant.BodyLarge,
                    },
                }
            );
        }

        ScrollView scroll = new() { Content = list };
        PrimaryScrollView = scroll;

        WkBackToTopButton backToTop = new()
        {
            TargetScrollView = scroll,
            VisibilityThreshold = 200.0,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(Spacings.Space300),
        };
        backToTop.ScrolledToTop += (_, _) => Diagnostics["scrolledToTop"] = true;
        scroll.Scrolled += (_, e) => Diagnostics["scrollY"] = e.ScrollY;
        Targets["back-to-top"] = backToTop;

        return new Grid { Children = { scroll, backToTop } };
    }
}
