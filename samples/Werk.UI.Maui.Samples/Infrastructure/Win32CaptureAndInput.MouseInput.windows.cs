using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Sequential)]
    private partial struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }
}
