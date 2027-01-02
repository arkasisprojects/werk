using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkWrapLayoutPage : ISamplePage
{
    public string PageId => "layout/wkwraplayout";
    public string Category => "Layout";
    public string Title => "WkWrapLayout";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        string[] tags =
        [
            "Offline Sync",
            "Inspection",
            "Priority: High",
            "Field Team North",
            "PDF Attached",
            "Draft",
            "Requires Review",
            "GPS Verified",
            "Schema v4",
            "Ready to Ship",
        ];

        WkWrapLayout chips = new()
        {
            HorizontalSpacing = Spacings.Space100,
            VerticalSpacing = Spacings.Space100,
        };
        for (int i = 0; i < tags.Length; i++)
        {
            chips.Children.Add(new WkChip { Text = tags[i], IsSelected = i is 0 or 2 });
        }

        WkWrapLayout narrowButtons = new()
        {
            WidthRequest = 340.0,
            HorizontalOptions = LayoutOptions.Start,
            HorizontalSpacing = Spacings.Space100,
            VerticalSpacing = Spacings.Space100,
        };
        narrowButtons.Children.Add(new WkButton { Text = "Create Mission", Size = WkSize.Small });
        narrowButtons.Children.Add(
            new WkButton
            {
                Text = "Export CSV",
                Variant = WkButtonVariant.Outlined,
                Size = WkSize.Small,
            }
        );
        narrowButtons.Children.Add(
            new WkButton
            {
                Text = "Assign Team",
                Variant = WkButtonVariant.Secondary,
                Size = WkSize.Small,
            }
        );
        narrowButtons.Children.Add(
            new WkButton
            {
                Text = "Archive",
                Variant = WkButtonVariant.Ghost,
                Size = WkSize.Small,
            }
        );

        WkWrapLayout badges = new()
        {
            HorizontalSpacing = Spacings.Space100,
            VerticalSpacing = Spacings.Space75,
        };
        badges.Children.Add(new WkBadge { Text = "Synced", Tone = WkTone.Success });
        badges.Children.Add(new WkBadge { Text = "3 Pending", Tone = WkTone.Warning });
        badges.Children.Add(new WkBadge { Text = "1 Error", Tone = WkTone.Error });
        badges.Children.Add(new WkBadge { Text = "Info", Tone = WkTone.Info });

        Targets["wrap-chips"] = chips;
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Filter Tags (Full Width)", chips);
        SamplePageHelpers.AddSection(
            body,
            "Buttons (340dp Constrained)",
            new WkCard { Variant = WkCardVariant.Outlined, Content = narrowButtons }
        );
        SamplePageHelpers.AddSection(body, "Badges", badges);
        return scroll;
    }
}
