using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkStatusIndicatorPage : ISamplePage
{
    public string PageId => "feedback/wkstatusindicator";
    public string Category => "Feedback";
    public string Title => "WkStatusIndicator";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(
            body,
            "Static Tones",
            SamplePageHelpers.WrapRow(
                new WkStatusIndicator { Tone = WkTone.Success, Label = "Online" },
                new WkStatusIndicator { Tone = WkTone.Warning, Label = "Syncing" },
                new WkStatusIndicator { Tone = WkTone.Error, Label = "Offline" },
                new WkStatusIndicator { Tone = WkTone.Info, Label = "Idle" },
                new WkStatusIndicator
                {
                    Tone = WkTone.Muted,
                    Label = "Disabled",
                    IsEnabled = false,
                }
            )
        );
        SamplePageHelpers.AddSection(
            body,
            "Pulsing & Sizes",
            SamplePageHelpers.WrapRow(
                new WkStatusIndicator
                {
                    Tone = WkTone.Success,
                    Size = WkSize.Small,
                    Label = "Live (S)",
                    IsPulsing = true,
                },
                new WkStatusIndicator
                {
                    Tone = WkTone.Info,
                    Size = WkSize.Medium,
                    Label = "Streaming (M)",
                    IsPulsing = true,
                },
                new WkStatusIndicator
                {
                    Tone = WkTone.Error,
                    Size = WkSize.Large,
                    Label = "Alert (L)",
                    IsPulsing = true,
                }
            )
        );
        return scroll;
    }
}
