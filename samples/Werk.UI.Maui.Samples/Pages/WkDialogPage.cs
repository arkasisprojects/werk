using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkDialogPage : ISamplePage
{
    public string PageId => "overlays/wkdialog";
    public string Category => "Overlays";
    public string Title => "WkDialog";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        Diagnostics["lastResult"] = "-";
        WkLabel log = new()
        {
            Text = "Last result: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };
        void SetResult(string r)
        {
            Diagnostics["lastResult"] = r;
            log.Text = $"Last result: {r}";
        }

        WkDialog stdDialog = new()
        {
            Title = "Save Changes?",
            Message = "Your draft contains unsaved edits.",
            ConfirmText = "Save",
            CancelText = "Cancel",
        };
        stdDialog.Confirmed += (_, _) => SetResult("std:confirmed");
        stdDialog.Cancelled += (_, _) => SetResult("std:cancelled");

        WkDialog destructiveDialog = new()
        {
            Title = "Delete Form?",
            Message = "This permanently removes the form and all local entries.",
            ConfirmText = "Delete",
            CancelText = "Keep",
            IsDestructive = true,
        };
        destructiveDialog.Confirmed += (_, _) => SetResult("destructive:confirmed");
        destructiveDialog.Cancelled += (_, _) => SetResult("destructive:cancelled");

        WkDialog bodyDialog = new()
        {
            Title = "Rename Workspace",
            ConfirmText = "Rename",
            CancelText = "Cancel",
            BodyContent = new WkTextField { Label = "New name", Text = "Field Ops" },
        };
        bodyDialog.Confirmed += (_, _) => SetResult("body:confirmed");
        bodyDialog.Cancelled += (_, _) => SetResult("body:cancelled");

        WkButton stdBtn = new() { Text = "Standard Dialog", Variant = WkButtonVariant.Primary };
        WkButton destBtn = new()
        {
            Text = "Destructive Dialog",
            Variant = WkButtonVariant.Destructive,
        };
        WkButton bodyBtn = new() { Text = "Body Dialog", Variant = WkButtonVariant.Outlined };
        WkButton alertBtn = new() { Text = "ShowAlertAsync", Variant = WkButtonVariant.Outlined };
        WkButton confirmBtn = new()
        {
            Text = "ShowConfirmAsync",
            Variant = WkButtonVariant.Outlined,
        };
        WkButton promptBtn = new() { Text = "ShowPromptAsync", Variant = WkButtonVariant.Primary };
        stdBtn.Clicked += (_, _) => stdDialog.IsOpen = true;
        destBtn.Clicked += (_, _) => destructiveDialog.IsOpen = true;
        bodyBtn.Clicked += (_, _) => bodyDialog.IsOpen = true;
        alertBtn.Clicked += async (_, _) =>
        {
            await WkDialog.ShowAlertAsync(
                "Sync Complete",
                "All 12 entries were uploaded.",
                "Got it"
            );
            SetResult("alert:done");
        };
        confirmBtn.Clicked += async (_, _) =>
        {
            bool accepted = await WkDialog.ShowConfirmAsync(
                "Archive Mission?",
                "It will move to read-only history.",
                "Archive",
                "Cancel"
            );
            SetResult($"confirm:{accepted.ToString().ToLowerInvariant()}");
        };
        promptBtn.Clicked += async (_, _) =>
        {
            string? value = await WkDialog.ShowPromptAsync(
                "Rename Form",
                "Enter a unique display title.",
                placeholder: "Form title",
                initialValue: "",
                confirmText: "Save",
                cancelText: "Cancel",
                fieldLabel: "Title",
                validator: text => string.IsNullOrWhiteSpace(text) ? "Title is required." : null
            );
            SetResult(value is null ? "prompt:cancelled" : $"prompt:{value}");
        };

        Targets["dialog-std"] = stdBtn;
        Targets["dialog-destructive"] = destBtn;
        Targets["dialog-body"] = bodyBtn;
        Targets["dialog-alert"] = alertBtn;
        Targets["dialog-confirm"] = confirmBtn;
        Targets["dialog-prompt"] = promptBtn;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(
            body,
            "Variants",
            SamplePageHelpers.Row(stdBtn, destBtn, bodyBtn),
            stdDialog,
            destructiveDialog,
            bodyDialog
        );
        SamplePageHelpers.AddSection(
            body,
            "Async Shortcuts",
            SamplePageHelpers.WrapRow(alertBtn, confirmBtn, promptBtn)
        );
        return scroll;
    }
}
