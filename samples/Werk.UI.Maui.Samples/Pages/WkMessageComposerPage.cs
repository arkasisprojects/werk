using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkMessageComposerPage : ISamplePage
{
    public string PageId => "inputs/wkmessagecomposer";
    public string Category => "Inputs";
    public string Title => "WkMessageComposer";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkLabel status = new() { Text = "Sent: 0", Variant = WkLabelVariant.BodySmall };
        int sent = 0;

        WkMessageComposer composer = new()
        {
            Text = "Ready for review",
            Attachments = (string[])["photo_01.jpg", "checklist.pdf"],
            ReplyToAuthor = "Alice Meyer",
            ReplyToPreview = "Uploaded the revised floor plan for Sector North.",
            MentionCandidates = (WkOption[])
                [
                    new WkOption
                    {
                        Value = "alice",
                        Label = "Alice",
                        Subtitle = "Site lead",
                    },
                    new WkOption
                    {
                        Value = "bob",
                        Label = "Bob",
                        Subtitle = "Safety officer",
                    },
                    new WkOption
                    {
                        Value = "carla",
                        Label = "Carla",
                        Subtitle = "Operations",
                    },
                ],
        };
        composer.MessageSent += (_, msg) =>
        {
            sent++;
            Diagnostics["sent"] = sent;
            Diagnostics["lastMessage"] = msg;
            status.Text = $"Sent: {sent} ({msg})";
        };
        composer.ReplyDismissed += (_, _) =>
        {
            Diagnostics["replyDismissed"] = true;
            status.Text = "Reply dismissed";
        };
        composer.MentionSelected += (_, opt) =>
        {
            Diagnostics["mention"] = opt.Label;
            status.Text = $"Mentioned: @{opt.Label}";
        };
        Targets["composer-main"] = composer;

        WkMessageComposer mentionComposer = new()
        {
            Text = "@al",
            Placeholder = "Type @ to mention...",
            MentionCandidates = composer.MentionCandidates,
        };
        mentionComposer.MentionSelected += (_, opt) =>
        {
            Diagnostics["mention"] = opt.Label;
            status.Text = $"Mentioned: @{opt.Label}";
        };
        Targets["composer-mention"] = mentionComposer;

        SamplePageHelpers.AddSection(
            body,
            "Chat / Comment Composer (Reply + Attachments)",
            status,
            composer
        );
        SamplePageHelpers.AddSection(body, "@-Mention Popup Preview", mentionComposer);
        return scroll;
    }
}
