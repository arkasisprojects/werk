using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkRefreshViewPage : ISamplePage
{
    public string PageId => "layout/wkrefreshview";
    public string Category => "Layout";
    public string Title => "WkRefreshView";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkRefreshView refreshView = new()
        {
            HeightRequest = 280.0,
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Spacing = Spacings.Space100,
                    Children =
                    {
                        new WkListRow
                        {
                            Title = "Item 1",
                            Subtitle = "Pull down or toggle refresh",
                        },
                        new WkDivider(),
                        new WkListRow { Title = "Item 2", Subtitle = "Sample content row" },
                        new WkDivider(),
                        new WkListRow { Title = "Item 3", Subtitle = "Sample content row" },
                    },
                },
            },
        };
        Diagnostics["isRefreshing"] = false;

        WkButton toggle = new()
        {
            Text = "Toggle IsRefreshing",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        toggle.Clicked += (_, _) =>
        {
            refreshView.IsRefreshing = !refreshView.IsRefreshing;
            Diagnostics["isRefreshing"] = refreshView.IsRefreshing;
        };
        Targets["refresh-toggle"] = toggle;
        Targets["refresh-view"] = refreshView;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Controls", toggle);
        SamplePageHelpers.AddSection(body, "WkRefreshView", refreshView);
        return scroll;
    }
}
