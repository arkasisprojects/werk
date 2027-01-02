using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkTooltipPage : ISamplePage
{
    public string PageId => "overlays/wktooltip";
    public string Category => "Overlays";
    public string Title => "WkTooltip";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkIconButton infoBtn = new()
        {
            Glyph = MaterialGlyphs.Info,
            Variant = WkIconButtonVariant.Tonal,
        };
        WkTooltip hoverTip = new()
        {
            Text = "Plain M3 hover tooltip",
            Placement = WkActionMenuPlacement.Bottom,
            BodyContent = infoBtn,
        };
        Targets["tooltip-hover"] = hoverTip;

        WkButton tapBtn = new() { Text = "Tap for tooltip", Variant = WkButtonVariant.Outlined };
        WkTooltip tapTip = new()
        {
            Text = "Opened on tap",
            OpenOnTap = true,
            Placement = WkActionMenuPlacement.Right,
            BodyContent = tapBtn,
        };
        tapTip.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkTooltip.IsOpen))
            {
                Diagnostics["tapOpen"] = tapTip.IsOpen;
            }
        };
        Targets["tooltip-tap"] = tapBtn;

        WkButton openStatic = new()
        {
            Text = "Show static tooltip",
            Variant = WkButtonVariant.Secondary,
        };
        openStatic.Clicked += (_, _) =>
            WkTooltip.Show(openStatic, "Static plain tooltip", WkActionMenuPlacement.Bottom);
        Targets["tooltip-static"] = openStatic;

        SamplePageHelpers.AddSection(
            body,
            "Plain Tooltips",
            SamplePageHelpers.Row(hoverTip, tapTip, openStatic)
        );
        return scroll;
    }
}
