using Android.Widget;
using Microsoft.Maui.Handlers;

namespace Werk.UI.Maui.Widgets.Primitives;

public static partial class WkBorderlessInputPlatform
{
    static partial void StripPlatformEntry(IEntryHandler handler)
    {
        StripEditText(handler.PlatformView);
    }

    static partial void StripPlatformEditor(IEditorHandler handler)
    {
        StripEditText(handler.PlatformView);
    }

    private static void StripEditText(EditText editText)
    {
        editText.Background = null;
        editText.SetPadding(0, 0, 0, 0);
        editText.SetMinWidth(0);
        editText.SetMinimumWidth(0);
        editText.SetMinHeight(0);
        editText.SetMinimumHeight(0);
    }
}
