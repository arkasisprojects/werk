using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBottomSheetPage : ISamplePage
{
    public string PageId => "overlays/wkbottomsheet";
    public string Category => "Overlays";
    public string Title => "WkBottomSheet";
    public ScrollView? PrimaryScrollView => null;
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["closedCount"] = 0;
        Diagnostics["isOpen"] = false;
        int closed = 0;
        WkLabel log = new()
        {
            Text = "Closed: 0 | IsOpen: False",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkButton openBtn = new() { Text = "Open Bottom Sheet", Variant = WkButtonVariant.Primary };
        VerticalStackLayout sheetBody = new() { Spacing = Spacings.Space100 };
        for (int i = 1; i <= 10; i++)
        {
            sheetBody.Children.Add(
                new WkListRow { Title = $"Sheet Item {i}", Subtitle = "Scrollable content row" }
            );
            if (i < 10)
            {
                sheetBody.Children.Add(new WkDivider());
            }
        }

        WkBottomSheet sheet = new()
        {
            Title = "Options Sheet",
            ShowGrabber = true,
            HalfExpandedRatio = 0.5,
            BodyContent = sheetBody,
            HostContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space200,
                Padding = new Thickness(Spacings.Space300),
                Children = { log, openBtn },
            },
        };
        sheet.Closed += (_, _) =>
        {
            closed++;
            Diagnostics["closedCount"] = closed;
            Diagnostics["isOpen"] = sheet.IsOpen;
            log.Text = $"Closed: {closed} | IsOpen: {sheet.IsOpen}";
        };
        openBtn.Clicked += (_, _) =>
        {
            sheet.IsOpen = true;
            Diagnostics["isOpen"] = true;
            log.Text = $"Closed: {closed} | IsOpen: True";
        };
        Targets["sheet-open"] = openBtn;
        return sheet;
    }
}
