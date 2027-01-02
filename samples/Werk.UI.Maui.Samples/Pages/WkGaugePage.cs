using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkGaugePage : ISamplePage
{
    public string PageId => "feedback/wkgauge";
    public string Category => "Feedback";
    public string Title => "WkGauge";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkGauge liveCircular = new()
        {
            Variant = WkGaugeVariant.Circular,
            Value = 40,
            Label = "Storage",
            UnitSuffix = "%",
            UseCapacityGradient = true,
            Size = WkSize.Large,
        };
        WkGauge liveLinear = new()
        {
            Variant = WkGaugeVariant.Linear,
            Value = 40,
            Label = "Memory",
            UnitSuffix = "%",
            UseCapacityGradient = true,
        };
        Diagnostics["value"] = 40.0;

        void Shift(double delta)
        {
            double next = Math.Clamp(liveCircular.Value + delta, 0.0, 100.0);
            liveCircular.Value = next;
            liveLinear.Value = next;
            Diagnostics["value"] = next;
        }

        WkButton decBtn = new()
        {
            Text = "-25",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton incBtn = new()
        {
            Text = "+25",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        decBtn.Clicked += (_, _) => Shift(-25.0);
        incBtn.Clicked += (_, _) => Shift(25.0);
        Targets["gauge-dec"] = decBtn;
        Targets["gauge-inc"] = incBtn;
        Targets["gauge-live"] = liveCircular;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        SamplePageHelpers.AddSection(
            body,
            "Interactive Capacity Gradient",
            SamplePageHelpers.Row(decBtn, incBtn),
            SamplePageHelpers.Row(liveCircular),
            liveLinear
        );

        SamplePageHelpers.AddSection(
            body,
            "Circular Sizes & Gradient Thresholds",
            SamplePageHelpers.WrapRow(
                new WkGauge
                {
                    Value = 20,
                    Label = "Low",
                    UnitSuffix = "%",
                    UseCapacityGradient = true,
                    Size = WkSize.Small,
                },
                new WkGauge
                {
                    Value = 60,
                    Label = "Mid",
                    UnitSuffix = "%",
                    UseCapacityGradient = true,
                    Size = WkSize.Medium,
                },
                new WkGauge
                {
                    Value = 92,
                    Label = "High",
                    UnitSuffix = "%",
                    UseCapacityGradient = true,
                    Size = WkSize.Large,
                },
                new WkGauge
                {
                    Value = 75,
                    Label = "Success",
                    Tone = WkTone.Success,
                    ShowBounds = false,
                    Size = WkSize.Medium,
                }
            )
        );

        SamplePageHelpers.AddSection(
            body,
            "Linear Variants",
            new WkGauge
            {
                Variant = WkGaugeVariant.Linear,
                Value = 30,
                Label = "Primary",
                Tone = WkTone.Primary,
                UnitSuffix = "%",
            },
            new WkGauge
            {
                Variant = WkGaugeVariant.Linear,
                Value = 65,
                Label = "Warning",
                Tone = WkTone.Warning,
                ShowBounds = false,
            },
            new WkGauge
            {
                Variant = WkGaugeVariant.Linear,
                Value = 90,
                Label = "Error",
                Tone = WkTone.Error,
                UnitSuffix = "%",
            }
        );

        return scroll;
    }
}
