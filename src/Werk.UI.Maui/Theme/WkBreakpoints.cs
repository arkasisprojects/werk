namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 window size class thresholds, canonical layout margins, and pane spacing helpers.
/// </summary>
public static partial class WkBreakpoints
{
    /// <summary>Minimum width (in dp) for <see cref="WkBreakpoint.Medium"/>.</summary>
    public const double Medium = 600.0;

    /// <summary>Minimum width (in dp) for <see cref="WkBreakpoint.Expanded"/>.</summary>
    public const double Expanded = 840.0;

    /// <summary>Minimum width (in dp) for <see cref="WkBreakpoint.Large"/>.</summary>
    public const double Large = 1200.0;

    /// <summary>Minimum width (in dp) for <see cref="WkBreakpoint.ExtraLarge"/>.</summary>
    public const double ExtraLarge = 1600.0;

    /// <summary>Canonical M3 outer layout margin (in dp) for <see cref="WkBreakpoint.Compact"/>.</summary>
    public const double CompactMargin = Spacings.Space200;

    /// <summary>Canonical M3 outer layout margin (in dp) for <see cref="WkBreakpoint.Medium"/> and larger.</summary>
    public const double MediumMargin = Spacings.Space300;

    /// <summary>Canonical M3 spacer width (in dp) between adjacent layout panes.</summary>
    public const double PaneSpacing = Spacings.Space300;

    /// <summary>
    /// Classifies an available width (in dp) into a <see cref="WkBreakpoint"/>.
    /// </summary>
    public static WkBreakpoint Resolve(
        double width,
        double mediumThreshold = Medium,
        double expandedThreshold = Expanded,
        double largeThreshold = Large,
        double extraLargeThreshold = ExtraLarge
    )
    {
        return width >= extraLargeThreshold ? WkBreakpoint.ExtraLarge
            : width >= largeThreshold ? WkBreakpoint.Large
            : width >= expandedThreshold ? WkBreakpoint.Expanded
            : width >= mediumThreshold ? WkBreakpoint.Medium
            : WkBreakpoint.Compact;
    }

    /// <summary>
    /// Returns the canonical M3 outer layout margin (in dp) for the specified <see cref="WkBreakpoint"/>.
    /// </summary>
    public static double ResolveMargin(WkBreakpoint breakpoint)
    {
        return breakpoint == WkBreakpoint.Compact ? CompactMargin : MediumMargin;
    }
}
