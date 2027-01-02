using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkKeyCapPage : ISamplePage
{
    public string PageId => "typography/wkkeycap";
    public string Category => "Typography";
    public string Title => "WkKeyCap";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkSection shortcuts = new()
        {
            Title = "Command Shortcuts",
            CardVariant = WkCardVariant.Outlined,
            ShowDividers = true,
        };
        shortcuts.Rows.Add(
            new WkListRow
            {
                Title = "Open Command Palette",
                TrailingContent = new WkKeyCap { Keys = "Ctrl+K" },
            }
        );
        shortcuts.Rows.Add(
            new WkListRow
            {
                Title = "Quick Actions",
                TrailingContent = new WkKeyCap { Keys = "Ctrl+Shift+P" },
            }
        );
        shortcuts.Rows.Add(
            new WkListRow
            {
                Title = "Submit Form",
                TrailingContent = new WkKeyCap { Keys = "Alt+Enter" },
            }
        );
        shortcuts.Rows.Add(
            new WkListRow
            {
                Title = "Close Overlay",
                TrailingContent = new WkKeyCap { Keys = "Esc" },
            }
        );

        SamplePageHelpers.AddSection(
            body,
            "Sizes",
            SamplePageHelpers.Row(
                new WkKeyCap { Keys = "Ctrl+K", Size = WkSize.Small },
                new WkKeyCap { Keys = "Ctrl+Shift+P", Size = WkSize.Medium },
                new WkKeyCap { Keys = "Alt+Enter", Size = WkSize.Large },
                new WkKeyCap { Keys = "Ctrl+S", IsEnabled = false }
            )
        );
        SamplePageHelpers.AddSection(body, "Inside List Rows", shortcuts);
        return scroll;
    }
}
