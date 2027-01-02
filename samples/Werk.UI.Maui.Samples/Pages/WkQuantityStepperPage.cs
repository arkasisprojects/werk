using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkQuantityStepperPage : ISamplePage
{
    public string PageId => "inputs/wkquantitystepper";
    public string Category => "Inputs";
    public string Title => "WkQuantityStepper";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Qty: 3", Variant = WkLabelVariant.BodySmall };
        Diagnostics["value"] = 3;

        WkQuantityStepper main = new()
        {
            Value = 3,
            Minimum = 0,
            Maximum = 10,
            Size = WkSize.Medium,
        };
        main.ValueChanged += (_, v) =>
        {
            Diagnostics["value"] = v;
            status.Text = $"Qty: {v}";
        };
        Targets["stepper-main"] = main;

        WkSection list = new()
        {
            Title = "Inside List Rows",
            CardVariant = WkCardVariant.Outlined,
            ShowDividers = true,
        };
        list.Rows.Add(
            new WkListRow
            {
                Title = "Safety Helmets",
                Subtitle = "Warehouse A",
                TrailingContent = new WkQuantityStepper { Value = 5, Size = WkSize.Small },
            }
        );
        list.Rows.Add(
            new WkListRow
            {
                Title = "Inspection Badges",
                Subtitle = "Out of stock limit 100",
                TrailingContent = new WkQuantityStepper { Value = 0, Size = WkSize.Small },
            }
        );

        SamplePageHelpers.AddSection(
            body,
            "Sizes & Interactive",
            status,
            SamplePageHelpers.Row(
                main,
                new WkQuantityStepper { Value = 2, Size = WkSize.Small },
                new WkQuantityStepper { Value = 8, Size = WkSize.Large },
                new WkQuantityStepper { Value = 4, IsEnabled = false }
            )
        );
        SamplePageHelpers.AddSection(body, "Embedded in List", list);
        return scroll;
    }
}
