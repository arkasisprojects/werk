using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSwipeableRowPage : ISamplePage
{
    public string PageId => "layout/wkswipeablerow";
    public string Category => "Layout";
    public string Title => "WkSwipeableRow";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int actionCount = 0;
        Diagnostics["lastAction"] = "-";
        Diagnostics["actionCount"] = 0;
        Diagnostics["isOpen"] = false;

        WkLabel log = new()
        {
            Text = "Last: - | Count: 0 | IsOpen: False",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void Record(string name, bool isOpen)
        {
            actionCount++;
            Diagnostics["lastAction"] = name;
            Diagnostics["actionCount"] = actionCount;
            Diagnostics["isOpen"] = isOpen;
            log.Text = $"Last: {name} | Count: {actionCount} | IsOpen: {isOpen}";
        }

        WkSwipeableRow revealRow = new()
        {
            LeadingActions = (WkSwipeAction[])
                [
                    new()
                    {
                        Label = "Pin",
                        Glyph = MaterialGlyphs.PushPin,
                        Tone = WkTone.Info,
                    },
                    new()
                    {
                        Label = "Archive",
                        Glyph = MaterialGlyphs.Archive,
                        Tone = WkTone.Success,
                    },
                ],
            TrailingActions = (WkSwipeAction[])
                [
                    new()
                    {
                        Label = "Edit",
                        Glyph = MaterialGlyphs.Edit,
                        Tone = WkTone.Primary,
                    },
                    new()
                    {
                        Label = "Delete",
                        Glyph = MaterialGlyphs.Delete,
                        Tone = WkTone.Error,
                    },
                ],
            BodyContent = new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Mail,
                LeadingTone = WkTone.Primary,
                Title = "Quarterly Inspection Report",
                Subtitle = "Drag left for Edit/Delete or right for Pin/Archive",
                TrailingText = "10:42",
            },
        };
        revealRow.ActionInvoked += (_, action) =>
            Record(action.Label.ToLowerInvariant(), revealRow.IsOpen);
        revealRow.SwipeEnded += (_, isOpen) =>
        {
            Diagnostics["isOpen"] = isOpen;
            log.Text =
                $"Last: {Diagnostics["lastAction"]} | Count: {actionCount} | IsOpen: {isOpen}";
        };

        WkSwipeableRow executeRow = new()
        {
            TrailingSwipeMode = SwipeMode.Execute,
            TrailingActions = (WkSwipeAction[])
                [
                    new()
                    {
                        Label = "Archive",
                        Glyph = MaterialGlyphs.Archive,
                        Tone = WkTone.Warning,
                    },
                ],
            BodyContent = new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Description,
                Title = "Execute Mode Row",
                Subtitle = "Swipe left past threshold to trigger immediately",
                TrailingText = "Auto",
            },
        };
        executeRow.ActionInvoked += (_, action) =>
            Record($"exec:{action.Label.ToLowerInvariant()}", executeRow.IsOpen);

        WkSwipeableRow disabledRow = new()
        {
            IsEnabled = false,
            TrailingActions = (WkSwipeAction[])
                [
                    new()
                    {
                        Label = "Delete",
                        Glyph = MaterialGlyphs.Delete,
                        Tone = WkTone.Error,
                    },
                ],
            BodyContent = new WkListRow
            {
                LeadingGlyph = MaterialGlyphs.Lock,
                Title = "Disabled Row",
                Subtitle = "Swiping is disabled",
                IsEnabled = false,
            },
        };

        WkButton openLeadingBtn = new()
        {
            Text = "Open Leading",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton openTrailingBtn = new()
        {
            Text = "Open Trailing",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        WkButton closeBtn = new()
        {
            Text = "Close",
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        openLeadingBtn.Clicked += (_, _) => revealRow.OpenLeading();
        openTrailingBtn.Clicked += (_, _) => revealRow.OpenTrailing();
        closeBtn.Clicked += (_, _) => revealRow.Close();

        Targets["swipe-reveal"] = revealRow;
        Targets["swipe-execute"] = executeRow;
        Targets["swipe-open-leading"] = openLeadingBtn;
        Targets["swipe-open-trailing"] = openTrailingBtn;
        Targets["swipe-close"] = closeBtn;

        WkCard card = new()
        {
            Variant = WkCardVariant.Outlined,
            Padding = Thickness.Zero,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children = { revealRow, new WkDivider(), executeRow, new WkDivider(), disabledRow },
            },
        };

        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;
        SamplePageHelpers.AddSection(
            body,
            "Diagnostics",
            log,
            SamplePageHelpers.Row(openLeadingBtn, openTrailingBtn, closeBtn)
        );
        SamplePageHelpers.AddSection(body, "Swipeable Rows", card);
        return scroll;
    }
}
