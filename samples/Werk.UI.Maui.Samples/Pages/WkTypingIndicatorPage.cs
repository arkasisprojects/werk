using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTypingIndicatorPage : ISamplePage
{
    public string PageId => "feedback/wktypingindicator";
    public string Category => "Feedback";
    public string Title => "WkTypingIndicator";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkTypingIndicator main = new()
        {
            Label = "Alice is typing...",
            Tone = WkTone.Primary,
            ShowBubble = true,
            IsActive = true,
        };
        Targets["typing-main"] = main;

        SamplePageHelpers.AddSection(
            body,
            "Bubble & Bare Variants",
            main,
            new WkTypingIndicator { ShowBubble = true, Tone = WkTone.Muted },
            new WkTypingIndicator
            {
                ShowBubble = false,
                Tone = WkTone.Secondary,
                Label = "Assistant streaming",
            },
            new WkTypingIndicator
            {
                ShowBubble = true,
                IsActive = false,
                Label = "Paused (inactive)",
            },
            new WkTypingIndicator
            {
                ShowBubble = true,
                IsEnabled = false,
                Label = "Disabled",
            }
        );
        return scroll;
    }
}
