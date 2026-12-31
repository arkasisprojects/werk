using System.Runtime.InteropServices;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private partial struct InputStruct
    {
        [FieldOffset(0)]
        public uint Type;

        [FieldOffset(8)]
        public MouseInput Mouse;

        [FieldOffset(8)]
        public KeyboardInput Keyboard;
    }
}
