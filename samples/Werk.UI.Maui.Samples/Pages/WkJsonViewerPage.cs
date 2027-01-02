using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkJsonViewerPage : ISamplePage
{
    public string PageId => "layout/wkjsonviewer";
    public string Category => "Layout";
    public string Title => "WkJsonViewer";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkJsonViewer valid = new()
        {
            MaxInitialDepth = 2,
            Json = """
                {
                  "app": "Werk.UI.Maui",
                  "version": 11,
                  "offline": true,
                  "empty": null,
                  "targets": ["android", "ios", "windows"],
                  "theme": {
                    "seed": "#256489",
                    "tokens": 58
                  }
                }
                """,
        };
        Targets["json-valid"] = valid;

        WkJsonViewer invalid = new() { Json = "{ \"broken\": true, " };

        SamplePageHelpers.AddSection(body, "Collapsible Tree", valid);
        SamplePageHelpers.AddSection(body, "Invalid JSON Safe Fallback", invalid);
        return scroll;
    }
}
