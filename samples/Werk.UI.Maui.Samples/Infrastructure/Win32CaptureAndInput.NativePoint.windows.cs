using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Sequential)]
    private partial struct NativePoint
    {
        public int X;
        public int Y;
    }
}
