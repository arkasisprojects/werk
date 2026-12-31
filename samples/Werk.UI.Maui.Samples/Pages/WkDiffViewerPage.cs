using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDiffViewerPage : ISamplePage
{
    public string PageId => "layout/wkdiffviewer";
    public string Category => "Layout";
    public string Title => "WkDiffViewer";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkDiffViewer diff = new()
        {
            OriginalTitle = "v1.cs",
            ModifiedTitle = "v2.cs",
            OriginalText = """
                var timeout = 30;
                var retries = 2;
                var theme = "Light";
                Log("Started");
                """,
            ModifiedText = """
                var timeout = 60;
                var retries = 2;
                var theme = "Dark";
                var cacheEnabled = true;
                Log("Started");
                """,
            Mode = WkDiffMode.Auto,
        };
        diff.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkDiffViewer.Mode))
            {
                Diagnostics["mode"] = diff.Mode.ToString();
            }
        };
        Diagnostics["mode"] = diff.Mode.ToString();
        Targets["diff-viewer"] = diff;

        SamplePageHelpers.AddSection(body, "Line Diff Viewer", diff);
        return scroll;
    }
}
