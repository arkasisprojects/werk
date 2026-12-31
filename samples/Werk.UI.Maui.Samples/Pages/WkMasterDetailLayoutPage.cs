using System.Collections.Generic;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMasterDetailLayoutPage : ISamplePage
{
    public string PageId => "layout/wkmasterdetaillayout";
    public string Category => "Layout";
    public string Title => "WkMasterDetailLayout";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        (string Id, string Title, string Subtitle)[] missions =
        [
            ("M-101", "Bridge Inspection", "Sector North · Due today"),
            ("M-102", "Hydrant Audit", "District 4 · Pending sync"),
            ("M-103", "Solar Roof Check", "Warehouse B · Completed"),
        ];

        Diagnostics["selected"] = "M-101";
        Diagnostics["isTwoPane"] = true;
        Diagnostics["compactHasSelection"] = false;

        WkLabel detailTitle = new()
        {
            Text = missions[0].Title,
            Variant = WkLabelVariant.TitleLarge,
        };
        WkLabel detailSub = new()
        {
            Text = $"{missions[0].Id} · {missions[0].Subtitle}",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        WkLabel detailBody = new()
        {
            Text =
                "Detailed checklist, offline attachments, and sync diagnostics render here while the master list stays mounted.",
            Variant = WkLabelVariant.BodyMedium,
        };

        VerticalStackLayout masterStack = new()
        {
            Spacing = 0.0,
            Padding = new Thickness(Spacings.Space100),
        };
        for (int i = 0; i < missions.Length; i++)
        {
            (string id, string title, string sub) = missions[i];
            if (i > 0)
            {
                masterStack.Children.Add(new WkDivider());
            }

            WkListRow row = new()
            {
                LeadingGlyph = MaterialGlyphs.Description,
                Title = $"{id} — {title}",
                Subtitle = sub,
                ShowChevron = true,
                IsInteractive = true,
            };
            row.Clicked += (_, _) =>
            {
                Diagnostics["selected"] = id;
                detailTitle.Text = title;
                detailSub.Text = $"{id} · {sub}";
            };
            Targets[$"md-row-{id}"] = row;
            masterStack.Children.Add(row);
        }

        WkMasterDetailLayout twoPane = new()
        {
            MasterWidth = 300.0,
            ExpandedBreakpoint = 700.0,
            HasSelection = true,
            HeightRequest = 240.0,
            MasterContent = masterStack,
            DetailContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Padding = new Thickness(Spacings.Space200),
                Children = { detailTitle, detailSub, new WkDivider(), detailBody },
            },
            EmptyDetailContent = new WkEmptyState
            {
                Glyph = MaterialGlyphs.Info,
                Title = "Select a mission",
            },
        };
        twoPane.LayoutModeChanged += (_, isTwo) => Diagnostics["isTwoPane"] = isTwo;

        WkMasterDetailLayout compactPreview = new()
        {
            WidthRequest = 380.0,
            HeightRequest = 180.0,
            ExpandedBreakpoint = 600.0,
            HasSelection = false,
            HorizontalOptions = LayoutOptions.Start,
            MasterContent = new VerticalStackLayout
            {
                Padding = new Thickness(Spacings.Space150),
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Compact Master Pane",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                    new WkButton { Text = "Open Detail", Size = WkSize.Small }.Assign(
                        out WkButton openDetailBtn
                    ),
                },
            },
            DetailContent = new VerticalStackLayout
            {
                Padding = new Thickness(Spacings.Space150),
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkLabel
                    {
                        Text = "Compact Detail Pane",
                        Variant = WkLabelVariant.TitleSmall,
                    },
                    new WkButton
                    {
                        Text = "Back to List",
                        Variant = WkButtonVariant.Outlined,
                        Size = WkSize.Small,
                    }.Assign(out WkButton backBtn),
                },
            },
        };
        openDetailBtn.Clicked += (_, _) =>
        {
            compactPreview.HasSelection = true;
            Diagnostics["compactHasSelection"] = true;
        };
        backBtn.Clicked += (_, _) =>
        {
            compactPreview.HasSelection = false;
            Diagnostics["compactHasSelection"] = false;
        };
        Targets["md-compact-open"] = openDetailBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(
            body,
            "Two-Pane (>= 700dp)",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = Thickness.Zero,
                Content = twoPane,
            }
        );
        SamplePageHelpers.AddSection(
            body,
            "Compact Single-Pane Preview (380dp)",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = Thickness.Zero,
                WidthRequest = 380.0,
                HorizontalOptions = LayoutOptions.Start,
                Content = compactPreview,
            }
        );
        return scroll;
    }
}
