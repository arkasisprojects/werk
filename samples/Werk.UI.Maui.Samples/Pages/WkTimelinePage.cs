using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTimelinePage : ISamplePage
{
    public string PageId => "feedback/wktimeline";
    public string Category => "Feedback";
    public string Title => "WkTimeline";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkTimeline timeline = new()
        {
            Items = (WkTimelineItem[])
                [
                    new()
                    {
                        Title = "Sync in progress",
                        Description = "Uploading 2 inspection photos and delta payload.",
                        Timestamp = "14:02",
                        Glyph = MaterialGlyphs.Sync,
                        Tone = WkTone.Primary,
                        IsActive = true,
                    },
                    new()
                    {
                        Title = "Validation passed",
                        Description = "All required fields verified locally.",
                        Timestamp = "14:00",
                        Glyph = MaterialGlyphs.CheckCircle,
                        Tone = WkTone.Success,
                    },
                    new()
                    {
                        Title = "Retry queued",
                        Description = "Temporary offline state detected while leaving site.",
                        Timestamp = "13:51",
                        Glyph = MaterialGlyphs.Schedule,
                        Tone = WkTone.Warning,
                    },
                    new()
                    {
                        Title = "Attachment added",
                        Description = "inspection_report.pdf (1.4 MB)",
                        Timestamp = "13:44",
                        Tone = WkTone.Info,
                    },
                    new()
                    {
                        Title = "Mission created",
                        Timestamp = "09:15",
                        Tone = WkTone.Muted,
                    },
                ],
        };

        Targets["timeline-basic"] = timeline;
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(
            body,
            "Sync History (Card)",
            new WkCard
            {
                Variant = WkCardVariant.Outlined,
                Padding = new Thickness(Spacings.Space200),
                Content = timeline,
            }
        );
        return scroll;
    }
}
