using Microsoft.Maui.Handlers;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Werk.UI.Maui.Widgets.Primitives;

public static partial class WkBorderlessInputPlatform
{
    static partial void StripPlatformEntry(IEntryHandler handler)
    {
        StripTextBox(handler.PlatformView);
    }

    static partial void StripPlatformEditor(IEditorHandler handler)
    {
        StripTextBox(handler.PlatformView);
    }

    private static void StripTextBox(TextBox textBox)
    {
        SolidColorBrush transparentBrush = new(Colors.Transparent);
        textBox.BorderThickness = new Thickness(0);
        textBox.Padding = new Thickness(0);
        textBox.MinWidth = 0;
        textBox.MinHeight = 0;
        textBox.Background = transparentBrush;
        textBox.FocusVisualPrimaryThickness = new Thickness(0);
        textBox.FocusVisualSecondaryThickness = new Thickness(0);
        textBox.Resources["TextControlThemeMinWidth"] = 0.0;
        textBox.Resources["TextControlThemeMinHeight"] = 0.0;
        textBox.Resources["TextControlThemePadding"] = new Thickness(0);
        textBox.Resources["TextControlBorderBrush"] = transparentBrush;
        textBox.Resources["TextControlBorderBrushPointerOver"] = transparentBrush;
        textBox.Resources["TextControlBorderBrushFocused"] = transparentBrush;
        textBox.Resources["TextControlBorderBrushDisabled"] = transparentBrush;
        textBox.Resources["TextControlBackground"] = transparentBrush;
        textBox.Resources["TextControlBackgroundPointerOver"] = transparentBrush;
        textBox.Resources["TextControlBackgroundFocused"] = transparentBrush;
        textBox.Resources["TextControlBackgroundDisabled"] = transparentBrush;
        textBox.Resources["TextControlElevationBorderBrush"] = transparentBrush;
        textBox.Resources["TextControlElevationBorderFocusedBrush"] = transparentBrush;
    }
}
