using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Sequential)]
    private partial struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
