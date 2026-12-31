using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSnackbarPage : ISamplePage
{
    public string PageId => "overlays/wksnackbar";
    public string Category => "Overlays";
    public string Title => "WkSnackbar";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["actionClicks"] = 0;
        Diagnostics["queueLog"] = string.Empty;
        Diagnostics["queueError"] = string.Empty;
        int clicks = 0;
        int batchCount = 0;
        List<string> queueEvents = [];
        WkLabel log = new()
        {
            Text = "Undo clicks: 0 | Queue: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        async System.Threading.Tasks.Task EnqueueItemAsync(
            int batch,
            int step,
            string message,
            WkTone tone
        )
        {
            try
            {
                await WkSnackbar.ShowAsync(
                    message,
                    tone,
                    duration: TimeSpan.FromMilliseconds(550),
                    enqueue: true
                );
                queueEvents.Add($"b{batch}:{step}");
                string joined = string.Join(",", queueEvents);
                Diagnostics["queueLog"] = joined;
                log.Text = $"Undo clicks: {clicks} | Queue: {joined}";
            }
            catch (Exception ex)
            {
                Diagnostics["queueError"] = $"b{batch}:{step}:{ex.GetType().Name}:{ex.Message}";
            }
        }

        WkButton MakeToneBtn(
            string label,
            WkTone tone,
            WkButtonVariant variant = WkButtonVariant.Outlined
        )
        {
            WkButton btn = new()
            {
                Text = label,
                Variant = variant,
                Size = WkSize.Small,
            };
            btn.Clicked += (_, _) =>
                _ = WkSnackbar.ShowAsync(
                    $"{label} notification message.",
                    tone,
                    duration: TimeSpan.FromSeconds(6)
                );
            return btn;
        }

        WkButton defBtn = MakeToneBtn("Default", WkTone.Default);
        WkButton infoBtn = MakeToneBtn("Info", WkTone.Info);
        WkButton okBtn = MakeToneBtn("Success", WkTone.Success);
        WkButton warnBtn = MakeToneBtn("Warning", WkTone.Warning);
        WkButton errBtn = MakeToneBtn("Error", WkTone.Error, WkButtonVariant.Destructive);

        WkButton actionBtn = new()
        {
            Text = "With Undo Action",
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        actionBtn.Clicked += (_, _) =>
            _ = WkSnackbar.ShowAsync(
                "Record archived.",
                WkTone.Default,
                actionText: "Undo",
                action: () =>
                {
                    clicks++;
                    Diagnostics["actionClicks"] = clicks;
                    log.Text = $"Undo clicks: {clicks}";
                },
                duration: TimeSpan.FromSeconds(8)
            );

        WkButton queueBtn = new()
        {
            Text = "Queue Two (FIFO)",
            Variant = WkButtonVariant.Secondary,
            Size = WkSize.Small,
        };
        queueBtn.Clicked += (_, _) =>
        {
            int batch = ++batchCount;
            _ = EnqueueItemAsync(batch, 1, $"Batch {batch} · First", WkTone.Info);
            _ = EnqueueItemAsync(batch, 2, $"Batch {batch} · Second", WkTone.Success);
        };

        WkButton dismissBtn = new()
        {
            Text = "Dismiss Active",
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        dismissBtn.Clicked += (_, _) => _ = WkSnackbar.DismissAsync();

        Targets["snack-default"] = defBtn;
        Targets["snack-info"] = infoBtn;
        Targets["snack-success"] = okBtn;
        Targets["snack-warning"] = warnBtn;
        Targets["snack-error"] = errBtn;
        Targets["snack-action"] = actionBtn;
        Targets["snack-queue"] = queueBtn;
        Targets["snack-dismiss"] = dismissBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Tones",
            SamplePageHelpers.WrapRow(defBtn, infoBtn, okBtn, warnBtn, errBtn)
        );
        SamplePageHelpers.AddSection(
            body,
            "Action, Queue & Dismiss",
            SamplePageHelpers.WrapRow(actionBtn, queueBtn, dismissBtn)
        );
        return scroll;
    }
}
