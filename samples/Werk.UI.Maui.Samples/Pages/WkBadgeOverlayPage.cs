using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkBadgeOverlayPage : ISamplePage
{
    public string PageId => "feedback/wkbadgeoverlay";
    public string Category => "Feedback";
    public string Title => "WkBadgeOverlay";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();
        (ScrollView scroll, VerticalStackLayout body) = SamplePageHelpers.CreateScrollPage();
        PrimaryScrollView = scroll;

        WkBadgeOverlay bellDot = new()
        {
            IsDot = true,
            Tone = WkTone.Error,
            BodyContent = new WkIconButton
            {
                Glyph = MaterialGlyphs.Notifications,
                Variant = WkIconButtonVariant.Tonal,
            },
        };
        WkBadgeOverlay mailCount = new()
        {
            Count = 5,
            Tone = WkTone.Error,
            BodyContent = new WkIconButton
            {
                Glyph = MaterialGlyphs.Mail,
                Variant = WkIconButtonVariant.Tonal,
            },
        };
        WkBadgeOverlay cappedCount = new()
        {
            Count = 142,
            MaxCount = 99,
            Tone = WkTone.Primary,
            BodyContent = new WkAvatar { Initials = "AK", Tone = WkTone.Secondary },
        };
        WkBadgeOverlay textBadge = new()
        {
            Text = "NEW",
            Tone = WkTone.Success,
            BodyContent = new WkButton { Text = "Reports", Variant = WkButtonVariant.Outlined },
        };
        WkBadgeOverlay zeroHidden = new()
        {
            Count = 0,
            ShowZero = false,
            BodyContent = new WkIconButton
            {
                Glyph = MaterialGlyphs.Inbox,
                Variant = WkIconButtonVariant.Outlined,
            },
        };

        SamplePageHelpers.AddSection(
            body,
            "Anchored Badges",
            SamplePageHelpers.WrapRow(bellDot, mailCount, cappedCount, textBadge, zeroHidden)
        );
        return scroll;
    }
}
