using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMarkdownViewPage : ISamplePage
{
    public string PageId => "layout/wkmarkdownview";
    public string Category => "Layout";
    public string Title => "WkMarkdownView";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel linkStatus = new() { Text = "Last link: none", Variant = WkLabelVariant.BodySmall };
        WkMarkdownView md = new()
        {
            Markdown = """
                # Release Notes
                This view renders **bold**, *italic*, `inline code`, and [clickable links](https://example.com).

                > Material Design 3 tokens apply live across Light and Dark modes.

                - Headings and lists
                - Blockquotes with primary accent bar
                1. Ordered item one
                2. Ordered item two

                ---

                ```csharp
                var label = new WkLabel { Variant = WkLabelVariant.TitleMedium };
                ```
                """,
        };
        md.LinkClicked += (_, url) =>
        {
            Diagnostics["lastLink"] = url;
            linkStatus.Text = $"Last link: {url}";
        };

        SamplePageHelpers.AddSection(
            body,
            "Native Markdown",
            linkStatus,
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = md,
            }
        );
        return scroll;
    }
}
