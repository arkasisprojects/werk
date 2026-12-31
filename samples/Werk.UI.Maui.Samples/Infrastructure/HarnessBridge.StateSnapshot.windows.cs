using System.Collections.Generic;

namespace Werk.UI.Maui.Samples.Infrastructure;

public sealed partial class HarnessBridge
{
    private sealed partial record StateSnapshot(
        string PageId,
        string Theme,
        string Palette,
        double ScrollY,
        object? Focused,
        Dictionary<string, object?> Diagnostics,
        Dictionary<string, ScreenRect> Targets
    );
}
