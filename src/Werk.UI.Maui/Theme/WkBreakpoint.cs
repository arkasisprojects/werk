namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 window size class used by responsive layout controls.
/// </summary>
public enum WkBreakpoint
{
    /// <summary>Compact width class (&lt; 600 dp), typically phones in portrait.</summary>
    Compact,

    /// <summary>Medium width class (600–839 dp), typically portrait tablets or unfolded foldables.</summary>
    Medium,

    /// <summary>Expanded width class (840–1199 dp), typically landscape tablets or small desktop windows.</summary>
    Expanded,

    /// <summary>Large width class (1200–1599 dp), typically desktop windows.</summary>
    Large,

    /// <summary>Extra-large width class (&gt;= 1600 dp), typically wide desktop displays.</summary>
    ExtraLarge,
}
