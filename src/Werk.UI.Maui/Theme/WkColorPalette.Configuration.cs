using Microsoft.Extensions.Configuration;

namespace Werk.UI.Maui.Theme;

public sealed partial record class WkColorPalette
{
    /// <summary>
    /// Creates a <see cref="WkColorPalette"/> by reading optional <c>Light</c> and <c>Dark</c> subsections from <paramref name="section"/> over <paramref name="defaults"/>.
    /// </summary>
    /// <param name="section">The configuration containing optional <c>Light</c> and <c>Dark</c> subsections.</param>
    /// <param name="defaults">The fallback palette used when subsections or color entries are missing or invalid; defaults to <see cref="Default"/>.</param>
    /// <returns>A <see cref="WkColorPalette"/> with valid overrides applied, or the fallback palette itself when <paramref name="section"/> is a non-existent <see cref="IConfigurationSection"/>.</returns>
    /// <remarks>
    /// Color parsing and fallback rules follow <see cref="WkColorScheme.FromConfiguration"/>: only <c>#RGB</c>, <c>#RRGGBB</c>, and opaque CSS or named colors accepted by <see cref="Microsoft.Maui.Graphics.Color.TryParse(string, out Microsoft.Maui.Graphics.Color)"/> are accepted; 4-digit and 8-digit hex strings and translucent colors silently fall back to defaults.
    /// </remarks>
    public static WkColorPalette FromConfiguration(
        IConfiguration section,
        WkColorPalette? defaults = null
    )
    {
        WkColorPalette fallback = defaults ?? Default;
        return section is IConfigurationSection configSection && !configSection.Exists()
            ? fallback
            : new()
            {
                Light = WkColorScheme.FromConfiguration(
                    section.GetSection("Light"),
                    fallback.Light
                ),
                Dark = WkColorScheme.FromConfiguration(section.GetSection("Dark"), fallback.Dark),
            };
    }
}
