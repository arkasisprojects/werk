using System;
using Microsoft.Maui.Handlers;
using UIKit;

namespace Werk.UI.Maui.Widgets.Primitives;

public static partial class WkBorderlessInputPlatform
{
    static partial void StripPlatformEntry(IEntryHandler handler)
    {
        handler.PlatformView.BorderStyle = UITextBorderStyle.None;
        handler.PlatformView.BackgroundColor = UIColor.Clear;
        if (OperatingSystem.IsMacCatalyst())
        {
            handler.PlatformView.FocusEffect = null;
        }
    }

    static partial void StripPlatformEditor(IEditorHandler handler)
    {
        handler.PlatformView.BackgroundColor = UIColor.Clear;
        handler.PlatformView.TextContainerInset = UIEdgeInsets.Zero;
        handler.PlatformView.TextContainer.LineFragmentPadding = 0;
        if (OperatingSystem.IsMacCatalyst())
        {
            handler.PlatformView.FocusEffect = null;
        }
    }
}
