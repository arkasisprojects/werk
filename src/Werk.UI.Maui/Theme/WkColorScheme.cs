using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Complete set of 46 active official Material Design 3 color roles (excluding deprecated Background, OnBackground, and SurfaceVariant) plus 12 official M3 Extended Color status roles (Success, Warning, Info).
/// </summary>
public sealed partial record class WkColorScheme
{
    /// <summary>Gets the primary brand accent color.</summary>
    public required Color Primary { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Primary"/>.</summary>
    public required Color OnPrimary { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Primary"/>.</summary>
    public required Color PrimaryContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="PrimaryContainer"/>.</summary>
    public required Color OnPrimaryContainer { get; init; }

    /// <summary>Gets the theme-invariant primary container color.</summary>
    public required Color PrimaryFixed { get; init; }

    /// <summary>Gets the dimmed theme-invariant primary container color.</summary>
    public required Color PrimaryFixedDim { get; init; }

    /// <summary>Gets the high-contrast foreground color rendered on <see cref="PrimaryFixed"/> and <see cref="PrimaryFixedDim"/>.</summary>
    public required Color OnPrimaryFixed { get; init; }

    /// <summary>Gets the lower-emphasis foreground color rendered on <see cref="PrimaryFixed"/> and <see cref="PrimaryFixedDim"/>.</summary>
    public required Color OnPrimaryFixedVariant { get; init; }

    /// <summary>Gets the secondary supporting accent color.</summary>
    public required Color Secondary { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Secondary"/>.</summary>
    public required Color OnSecondary { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Secondary"/>.</summary>
    public required Color SecondaryContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="SecondaryContainer"/>.</summary>
    public required Color OnSecondaryContainer { get; init; }

    /// <summary>Gets the theme-invariant secondary container color.</summary>
    public required Color SecondaryFixed { get; init; }

    /// <summary>Gets the dimmed theme-invariant secondary container color.</summary>
    public required Color SecondaryFixedDim { get; init; }

    /// <summary>Gets the high-contrast foreground color rendered on <see cref="SecondaryFixed"/> and <see cref="SecondaryFixedDim"/>.</summary>
    public required Color OnSecondaryFixed { get; init; }

    /// <summary>Gets the lower-emphasis foreground color rendered on <see cref="SecondaryFixed"/> and <see cref="SecondaryFixedDim"/>.</summary>
    public required Color OnSecondaryFixedVariant { get; init; }

    /// <summary>Gets the tertiary contrasting accent color.</summary>
    public required Color Tertiary { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Tertiary"/>.</summary>
    public required Color OnTertiary { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Tertiary"/>.</summary>
    public required Color TertiaryContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="TertiaryContainer"/>.</summary>
    public required Color OnTertiaryContainer { get; init; }

    /// <summary>Gets the theme-invariant tertiary container color.</summary>
    public required Color TertiaryFixed { get; init; }

    /// <summary>Gets the dimmed theme-invariant tertiary container color.</summary>
    public required Color TertiaryFixedDim { get; init; }

    /// <summary>Gets the high-contrast foreground color rendered on <see cref="TertiaryFixed"/> and <see cref="TertiaryFixedDim"/>.</summary>
    public required Color OnTertiaryFixed { get; init; }

    /// <summary>Gets the lower-emphasis foreground color rendered on <see cref="TertiaryFixed"/> and <see cref="TertiaryFixedDim"/>.</summary>
    public required Color OnTertiaryFixedVariant { get; init; }

    /// <summary>Gets the error semantic accent color.</summary>
    public required Color Error { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Error"/>.</summary>
    public required Color OnError { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Error"/>.</summary>
    public required Color ErrorContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="ErrorContainer"/>.</summary>
    public required Color OnErrorContainer { get; init; }

    /// <summary>Gets the extended success semantic accent color.</summary>
    public required Color Success { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Success"/>.</summary>
    public required Color OnSuccess { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Success"/>.</summary>
    public required Color SuccessContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="SuccessContainer"/>.</summary>
    public required Color OnSuccessContainer { get; init; }

    /// <summary>Gets the extended warning semantic accent color.</summary>
    public required Color Warning { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Warning"/>.</summary>
    public required Color OnWarning { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Warning"/>.</summary>
    public required Color WarningContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="WarningContainer"/>.</summary>
    public required Color OnWarningContainer { get; init; }

    /// <summary>Gets the extended informational semantic accent color.</summary>
    public required Color Info { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="Info"/>.</summary>
    public required Color OnInfo { get; init; }

    /// <summary>Gets the lower-emphasis container color derived from <see cref="Info"/>.</summary>
    public required Color InfoContainer { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="InfoContainer"/>.</summary>
    public required Color OnInfoContainer { get; init; }

    /// <summary>Gets the lowest-luminance surface tone.</summary>
    public required Color SurfaceDim { get; init; }

    /// <summary>Gets the default background surface color.</summary>
    public required Color Surface { get; init; }

    /// <summary>Gets the highest-luminance surface tone.</summary>
    public required Color SurfaceBright { get; init; }

    /// <summary>Gets the lowest-emphasis surface container color.</summary>
    public required Color SurfaceContainerLowest { get; init; }

    /// <summary>Gets the low-emphasis surface container color.</summary>
    public required Color SurfaceContainerLow { get; init; }

    /// <summary>Gets the default surface container color.</summary>
    public required Color SurfaceContainer { get; init; }

    /// <summary>Gets the high-emphasis surface container color.</summary>
    public required Color SurfaceContainerHigh { get; init; }

    /// <summary>Gets the highest-emphasis surface container color.</summary>
    public required Color SurfaceContainerHighest { get; init; }

    /// <summary>Gets the primary foreground color rendered on surface roles.</summary>
    public required Color OnSurface { get; init; }

    /// <summary>Gets the secondary, lower-emphasis foreground color rendered on surface roles.</summary>
    public required Color OnSurfaceVariant { get; init; }

    /// <summary>Gets the prominent border and interactive control outline color.</summary>
    public required Color Outline { get; init; }

    /// <summary>Gets the subtle divider and decorative border color.</summary>
    public required Color OutlineVariant { get; init; }

    /// <summary>Gets the base elevation shadow color.</summary>
    public required Color Shadow { get; init; }

    /// <summary>Gets the base modal scrim color.</summary>
    public required Color Scrim { get; init; }

    /// <summary>Gets the high-contrast inverted surface color.</summary>
    public required Color InverseSurface { get; init; }

    /// <summary>Gets the foreground color rendered on <see cref="InverseSurface"/>.</summary>
    public required Color InverseOnSurface { get; init; }

    /// <summary>Gets the primary accent color rendered on <see cref="InverseSurface"/>.</summary>
    public required Color InversePrimary { get; init; }

    /// <summary>Gets the tonal elevation tint color applied over surfaces.</summary>
    public required Color SurfaceTint { get; init; }
}
