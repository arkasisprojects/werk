using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkFilePickerPage : ISamplePage
{
    public string PageId => "inputs/wkfilepicker";
    public string Category => "Inputs";
    public string Title => "WkFilePicker";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int nextSampleIndex = 1;
        WkAttachmentItem[] samplePool =
        [
            new()
            {
                FileName = "inspection_report.pdf",
                SizeBytes = 1_468_006,
                ContentType = "application/pdf",
            },
            new()
            {
                FileName = "site_photo.png",
                SizeBytes = 524_288,
                ContentType = "image/png",
            },
            new()
            {
                FileName = "measurements.csv",
                SizeBytes = 12_800,
                ContentType = "text/csv",
            },
        ];

        Diagnostics["count"] = 1;
        Diagnostics["lastTapped"] = "-";
        Diagnostics["lastRemoved"] = "-";

        WkLabel log = new()
        {
            Text = "Count: 1 | Tapped: - | Removed: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        WkFilePicker picker = new()
        {
            Label = "Attachments",
            Placeholder = "Select files to attach",
            SupportingHint = "PDF, PNG, or CSV up to 10 MB (max 3 files)",
            MaxFiles = 3,
            Items = (WkAttachmentItem[])[samplePool[0]],
            HelperText = "Tap a row to preview or X to remove.",
        };
        picker.PickCommand = new Command(() =>
        {
            List<WkAttachmentItem> next = picker.Items is not null ? [.. picker.Items] : [];
            if (next.Count >= picker.MaxFiles)
            {
                return;
            }

            WkAttachmentItem template = samplePool[nextSampleIndex % samplePool.Length];
            nextSampleIndex++;
            next.Add(template with { FileName = $"{nextSampleIndex}_{template.FileName}" });
            picker.Items = next.AsReadOnly();
        });

        void UpdateLog()
        {
            Diagnostics["count"] = picker.Items?.Count ?? 0;
            log.Text =
                $"Count: {Diagnostics["count"]} | Tapped: {Diagnostics["lastTapped"]} | Removed: {Diagnostics["lastRemoved"]}";
        }

        picker.ItemsChanged += (_, _) => UpdateLog();
        picker.ItemTapped += (_, item) =>
        {
            Diagnostics["lastTapped"] = item.FileName;
            UpdateLog();
        };
        picker.ItemRemoved += (_, item) =>
        {
            Diagnostics["lastRemoved"] = item.FileName;
            UpdateLog();
        };

        WkFilePicker readOnly = new()
        {
            Label = "Read-Only Viewer",
            IsReadOnly = true,
            Items = (WkAttachmentItem[])[samplePool[0], samplePool[1]],
        };
        WkFilePicker error = new()
        {
            Label = "Required Attachment",
            Placeholder = "Upload signed document",
            HasError = true,
            ErrorText = "At least one file is required.",
        };
        WkFilePicker disabled = new()
        {
            Label = "Disabled",
            IsEnabled = false,
            Items = (WkAttachmentItem[])[samplePool[2]],
        };

        Targets["filepicker-basic"] = picker;

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(body, "Diagnostics", log);
        SamplePageHelpers.AddSection(body, "Interactive", picker);
        SamplePageHelpers.AddSection(body, "States", readOnly, error, disabled);
        return scroll;
    }
}
