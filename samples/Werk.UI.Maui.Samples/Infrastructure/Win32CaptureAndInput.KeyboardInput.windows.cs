using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Sequential)]
    private partial struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }
}
