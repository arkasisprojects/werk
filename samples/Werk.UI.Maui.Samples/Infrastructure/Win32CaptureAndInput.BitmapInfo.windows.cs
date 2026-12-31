using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Sequential)]
    private partial struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public uint Color;
    }
}
