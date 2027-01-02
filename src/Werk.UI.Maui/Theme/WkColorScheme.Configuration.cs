using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Theme;

public sealed partial record class WkColorScheme
{
    /// <summary>
    /// Creates a <see cref="WkColorScheme"/> by overriding properties of <paramref name="defaults"/> with valid opaque colors found in <paramref name="section"/>.
    /// </summary>
    /// <param name="section">The configuration containing color role keys matching <see cref="WkColorScheme"/> property names.</param>
    /// <param name="defaults">The fallback scheme returned when <paramref name="section"/> does not exist or individual color entries are missing or invalid.</param>
    /// <returns>A <see cref="WkColorScheme"/> with valid overrides applied, or <paramref name="defaults"/> itself when <paramref name="section"/> is a non-existent <see cref="IConfigurationSection"/>.</returns>
    /// <remarks>
    /// Supported color formats are 3-digit or 6-digit hex (<c>#RGB</c>, <c>#RRGGBB</c>) and opaque CSS or named colors accepted by <see cref="Color.TryParse(string, out Color)"/> (such as <c>rgb(10, 20, 30)</c> or <c>Red</c>).
    /// 4-digit (<c>#RGBA</c>) and 8-digit (<c>#AARRGGBB</c> / <c>#RRGGBBAA</c>) hex strings are rejected to avoid ARGB/RGBA byte-order ambiguity, and any color with <c>Alpha &lt; 1.0f</c> is rejected because Material Design 3 base roles must be opaque.
    /// Missing, blank, malformed, or rejected values silently fall back to the corresponding color in <paramref name="defaults"/>.
    /// </remarks>
    public static WkColorScheme FromConfiguration(IConfiguration section, WkColorScheme defaults)
    {
        return section is IConfigurationSection configSection && !configSection.Exists()
            ? defaults
            : defaults with
            {
                Primary = ReadColor(section, nameof(Primary), defaults.Primary),
                OnPrimary = ReadColor(section, nameof(OnPrimary), defaults.OnPrimary),
                PrimaryContainer = ReadColor(
                    section,
                    nameof(PrimaryContainer),
                    defaults.PrimaryContainer
                ),
                OnPrimaryContainer = ReadColor(
                    section,
                    nameof(OnPrimaryContainer),
                    defaults.OnPrimaryContainer
                ),
                PrimaryFixed = ReadColor(section, nameof(PrimaryFixed), defaults.PrimaryFixed),
                PrimaryFixedDim = ReadColor(
                    section,
                    nameof(PrimaryFixedDim),
                    defaults.PrimaryFixedDim
                ),
                OnPrimaryFixed = ReadColor(
                    section,
                    nameof(OnPrimaryFixed),
                    defaults.OnPrimaryFixed
                ),
                OnPrimaryFixedVariant = ReadColor(
                    section,
                    nameof(OnPrimaryFixedVariant),
                    defaults.OnPrimaryFixedVariant
                ),
                Secondary = ReadColor(section, nameof(Secondary), defaults.Secondary),
                OnSecondary = ReadColor(section, nameof(OnSecondary), defaults.OnSecondary),
                SecondaryContainer = ReadColor(
                    section,
                    nameof(SecondaryContainer),
                    defaults.SecondaryContainer
                ),
                OnSecondaryContainer = ReadColor(
                    section,
                    nameof(OnSecondaryContainer),
                    defaults.OnSecondaryContainer
                ),
                SecondaryFixed = ReadColor(
                    section,
                    nameof(SecondaryFixed),
                    defaults.SecondaryFixed
                ),
                SecondaryFixedDim = ReadColor(
                    section,
                    nameof(SecondaryFixedDim),
                    defaults.SecondaryFixedDim
                ),
                OnSecondaryFixed = ReadColor(
                    section,
                    nameof(OnSecondaryFixed),
                    defaults.OnSecondaryFixed
                ),
                OnSecondaryFixedVariant = ReadColor(
                    section,
                    nameof(OnSecondaryFixedVariant),
                    defaults.OnSecondaryFixedVariant
                ),
                Tertiary = ReadColor(section, nameof(Tertiary), defaults.Tertiary),
                OnTertiary = ReadColor(section, nameof(OnTertiary), defaults.OnTertiary),
                TertiaryContainer = ReadColor(
                    section,
                    nameof(TertiaryContainer),
                    defaults.TertiaryContainer
                ),
                OnTertiaryContainer = ReadColor(
                    section,
                    nameof(OnTertiaryContainer),
                    defaults.OnTertiaryContainer
                ),
                TertiaryFixed = ReadColor(section, nameof(TertiaryFixed), defaults.TertiaryFixed),
                TertiaryFixedDim = ReadColor(
                    section,
                    nameof(TertiaryFixedDim),
                    defaults.TertiaryFixedDim
                ),
                OnTertiaryFixed = ReadColor(
                    section,
                    nameof(OnTertiaryFixed),
                    defaults.OnTertiaryFixed
                ),
                OnTertiaryFixedVariant = ReadColor(
                    section,
                    nameof(OnTertiaryFixedVariant),
                    defaults.OnTertiaryFixedVariant
                ),
                Error = ReadColor(section, nameof(Error), defaults.Error),
                OnError = ReadColor(section, nameof(OnError), defaults.OnError),
                ErrorContainer = ReadColor(
                    section,
                    nameof(ErrorContainer),
                    defaults.ErrorContainer
                ),
                OnErrorContainer = ReadColor(
                    section,
                    nameof(OnErrorContainer),
                    defaults.OnErrorContainer
                ),
                Success = ReadColor(section, nameof(Success), defaults.Success),
                OnSuccess = ReadColor(section, nameof(OnSuccess), defaults.OnSuccess),
                SuccessContainer = ReadColor(
                    section,
                    nameof(SuccessContainer),
                    defaults.SuccessContainer
                ),
                OnSuccessContainer = ReadColor(
                    section,
                    nameof(OnSuccessContainer),
                    defaults.OnSuccessContainer
                ),
                Warning = ReadColor(section, nameof(Warning), defaults.Warning),
                OnWarning = ReadColor(section, nameof(OnWarning), defaults.OnWarning),
                WarningContainer = ReadColor(
                    section,
                    nameof(WarningContainer),
                    defaults.WarningContainer
                ),
                OnWarningContainer = ReadColor(
                    section,
                    nameof(OnWarningContainer),
                    defaults.OnWarningContainer
                ),
                Info = ReadColor(section, nameof(Info), defaults.Info),
                OnInfo = ReadColor(section, nameof(OnInfo), defaults.OnInfo),
                InfoContainer = ReadColor(section, nameof(InfoContainer), defaults.InfoContainer),
                OnInfoContainer = ReadColor(
                    section,
                    nameof(OnInfoContainer),
                    defaults.OnInfoContainer
                ),
                SurfaceDim = ReadColor(section, nameof(SurfaceDim), defaults.SurfaceDim),
                Surface = ReadColor(section, nameof(Surface), defaults.Surface),
                SurfaceBright = ReadColor(section, nameof(SurfaceBright), defaults.SurfaceBright),
                SurfaceContainerLowest = ReadColor(
                    section,
                    nameof(SurfaceContainerLowest),
                    defaults.SurfaceContainerLowest
                ),
                SurfaceContainerLow = ReadColor(
                    section,
                    nameof(SurfaceContainerLow),
                    defaults.SurfaceContainerLow
                ),
                SurfaceContainer = ReadColor(
                    section,
                    nameof(SurfaceContainer),
                    defaults.SurfaceContainer
                ),
                SurfaceContainerHigh = ReadColor(
                    section,
                    nameof(SurfaceContainerHigh),
                    defaults.SurfaceContainerHigh
                ),
                SurfaceContainerHighest = ReadColor(
                    section,
                    nameof(SurfaceContainerHighest),
                    defaults.SurfaceContainerHighest
                ),
                OnSurface = ReadColor(section, nameof(OnSurface), defaults.OnSurface),
                OnSurfaceVariant = ReadColor(
                    section,
                    nameof(OnSurfaceVariant),
                    defaults.OnSurfaceVariant
                ),
                Outline = ReadColor(section, nameof(Outline), defaults.Outline),
                OutlineVariant = ReadColor(
                    section,
                    nameof(OutlineVariant),
                    defaults.OutlineVariant
                ),
                Shadow = ReadColor(section, nameof(Shadow), defaults.Shadow),
                Scrim = ReadColor(section, nameof(Scrim), defaults.Scrim),
                InverseSurface = ReadColor(
                    section,
                    nameof(InverseSurface),
                    defaults.InverseSurface
                ),
                InverseOnSurface = ReadColor(
                    section,
                    nameof(InverseOnSurface),
                    defaults.InverseOnSurface
                ),
                InversePrimary = ReadColor(
                    section,
                    nameof(InversePrimary),
                    defaults.InversePrimary
                ),
                SurfaceTint = ReadColor(section, nameof(SurfaceTint), defaults.SurfaceTint),
            };
    }

    private static Color ReadColor(IConfiguration section, string key, Color fallback)
    {
        string? rawValue = section[key];
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return fallback;
        }

        string trimmed = rawValue.Trim();
        return
            (!trimmed.StartsWith('#') || IsValidHexColor(trimmed))
            && Color.TryParse(trimmed, out Color? parsed)
            && parsed.Alpha >= 1.0f
            ? parsed
            : fallback;
    }

    private static bool IsValidHexColor(string value)
    {
        if (!value.StartsWith('#'))
        {
            return false;
        }

        int hexLen = value.Length - 1;
        if (hexLen is not (3 or 6))
        {
            return false;
        }

        foreach (char ch in value.AsSpan(1))
        {
            if (!char.IsAsciiHexDigit(ch))
            {
                return false;
            }
        }

        return true;
    }
}
