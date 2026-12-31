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

public sealed partial class WkSideSheetPage : ISamplePage
{
    public string PageId => "overlays/wksidesheet";
    public string Category => "Overlays";
    public string Title => "WkSideSheet";
    public ScrollView? PrimaryScrollView => null;
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["closedCount"] = 0;
        Diagnostics["applyClicks"] = 0;
        int closed = 0;
        int applies = 0;
        WkLabel log = new()
        {
            Text = "Closed: 0 | Apply: 0",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        void Update()
        {
            log.Text = $"Closed: {closed} | Apply: {applies}";
        }

        WkButton openBtn = new() { Text = "Open Side Sheet", Variant = WkButtonVariant.Primary };
        WkButton applyBtn = new()
        {
            Text = "Apply Filters",
            Variant = WkButtonVariant.Primary,
            HorizontalOptions = LayoutOptions.Fill,
        };
        WkSideSheet sheet = new()
        {
            Title = "Filter Panel",
            DismissOnOverlayTap = true,
            BodyContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children =
                {
                    new WkListRow { Title = "Status: Active" },
                    new WkDivider(),
                    new WkListRow { Title = "Region: EU Central" },
                    new WkDivider(),
                    new WkListRow { Title = "Date: Last 30 days" },
                },
            },
            FooterContent = applyBtn,
            HostContent = new VerticalStackLayout
            {
                Spacing = Spacings.Space200,
                Padding = new Thickness(Spacings.Space300),
                Children = { log, openBtn },
            },
        };
        applyBtn.Clicked += (_, _) =>
        {
            applies++;
            Diagnostics["applyClicks"] = applies;
            sheet.IsOpen = false;
            Update();
        };
        sheet.Closed += (_, _) =>
        {
            closed++;
            Diagnostics["closedCount"] = closed;
            Update();
        };
        openBtn.Clicked += (_, _) => sheet.IsOpen = true;
        Targets["sidesheet-open"] = openBtn;
        return sheet;
    }
}
