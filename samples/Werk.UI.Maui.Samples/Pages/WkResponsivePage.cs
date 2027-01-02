using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkResponsivePage : ISamplePage
{
    public string PageId => "layout/wkresponsive";
    public string Category => "Layout";
    public string Title => "WkResponsive";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkLabel log = new()
        {
            Text = "Grid: - | Layout: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkResponsiveGrid grid = new()
        {
            CompactColumns = 1,
            MediumColumns = 2,
            ExpandedColumns = 3,
            LargeColumns = 4,
            ExtraLargeColumns = 5,
        };
        for (int i = 1; i <= 6; i++)
        {
            grid.Items.Add(
                new WkCard
                {
                    Variant = WkCardVariant.Filled,
                    Content = new WkLabel
                    {
                        Text = $"Cell {i}",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                }
            );
        }

        WkResponsiveLayout layout = new()
        {
            CompactContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new WkLabel
                {
                    Text = "COMPACT layout active",
                    Variant = WkLabelVariant.TitleSmall,
                    Tone = WkTone.Warning,
                },
            },
            MediumContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new WkLabel
                {
                    Text = "MEDIUM layout active",
                    Variant = WkLabelVariant.TitleSmall,
                    Tone = WkTone.Info,
                },
            },
            ExpandedContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new WkLabel
                {
                    Text = "EXPANDED layout active",
                    Variant = WkLabelVariant.TitleSmall,
                    Tone = WkTone.Success,
                },
            },
            LargeContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new WkLabel
                {
                    Text = "LARGE layout active",
                    Variant = WkLabelVariant.TitleSmall,
                    Tone = WkTone.Primary,
                },
            },
            ExtraLargeContent = new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Content = new WkLabel
                {
                    Text = "EXTRA-LARGE layout active",
                    Variant = WkLabelVariant.TitleSmall,
                    Tone = WkTone.Tertiary,
                },
            },
        };

        void UpdateLog()
        {
            Diagnostics["gridBreakpoint"] = grid.CurrentBreakpoint.ToString();
            Diagnostics["layoutBreakpoint"] = layout.CurrentBreakpoint.ToString();
            log.Text = $"Grid: {grid.CurrentBreakpoint} | Layout: {layout.CurrentBreakpoint}";
        }

        grid.BreakpointChanged += (_, _) => UpdateLog();
        layout.BreakpointChanged += (_, _) => UpdateLog();

        VerticalStackLayout host = new()
        {
            Spacing = Spacings.Space200,
            HorizontalOptions = LayoutOptions.Start,
            WidthRequest = 680.0,
            Children = { layout, grid },
        };

        WkButton bCompact = new()
        {
            Text = "Compact (360)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton bMedium = new()
        {
            Text = "Medium (680)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton bExpanded = new()
        {
            Text = "Expanded (880)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton bLarge = new()
        {
            Text = "Large (1240)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton bExtraLarge = new()
        {
            Text = "ExtraLarge (1640)",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        bCompact.Clicked += (_, _) => host.WidthRequest = 360.0;
        bMedium.Clicked += (_, _) => host.WidthRequest = 680.0;
        bExpanded.Clicked += (_, _) => host.WidthRequest = 880.0;
        bLarge.Clicked += (_, _) => host.WidthRequest = 1240.0;
        bExtraLarge.Clicked += (_, _) => host.WidthRequest = 1640.0;

        Targets["bp-compact"] = bCompact;
        Targets["bp-medium"] = bMedium;
        Targets["bp-expanded"] = bExpanded;
        Targets["bp-large"] = bLarge;
        Targets["bp-xlarge"] = bExtraLarge;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(
            body,
            "Breakpoints",
            log,
            SamplePageHelpers.Row(bCompact, bMedium, bExpanded, bLarge, bExtraLarge)
        );
        SamplePageHelpers.AddSection(body, "Responsive Host", host);
        UpdateLog();
        return scroll;
    }
}
