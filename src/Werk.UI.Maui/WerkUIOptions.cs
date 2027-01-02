using System;
using Microsoft.Maui.ApplicationModel;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui;

/// <summary>
/// Configures Werk.UI.Maui strings, initial theme, and static or hot-reloadable color palette registration during <c>UseWerkUI</c>.
/// </summary>
public sealed partial class WerkUIOptions
{
    /// <summary>
    /// Gets or sets optional localized UI strings assigned to <see cref="WkUIStrings.Current"/> before startup.
    /// </summary>
    public WkUIStrings? Strings { get; set; }

    /// <summary>
    /// Gets or sets the color palette applied to the registered <see cref="ThemeResourceDictionary"/> (and used as the fallback when <see cref="UseConfigurationPalette"/> is enabled). Defaults to <see cref="WkColorPalette.Default"/>.
    /// </summary>
    public WkColorPalette Palette { get; set; } = WkColorPalette.Default;

    /// <summary>
    /// Gets or sets the initial <see cref="AppTheme"/> applied to the registered <see cref="ThemeResourceDictionary"/>. Defaults to <see cref="AppTheme.Light"/>.
    /// </summary>
    public AppTheme InitialTheme { get; set; } = AppTheme.Light;

    internal bool IsConfigurationPaletteEnabled { get; private set; }

    internal string PaletteSectionName { get; private set; } =
        WkColorPaletteOptionsSetup.DefaultSectionName;

    /// <summary>
    /// Enables live hot-reload of <see cref="WkColorPalette"/> from <see cref="Microsoft.Extensions.Configuration.IConfiguration"/> using <see cref="Palette"/> as the fallback for missing or invalid entries.
    /// </summary>
    /// <param name="sectionName">The configuration section path to read (<see cref="string.Empty"/> reads from the configuration root). Defaults to <see cref="WkColorPaletteOptionsSetup.DefaultSectionName"/>.</param>
    /// <returns>This options instance for fluent chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="sectionName"/> is non-empty whitespace.</exception>
    public WerkUIOptions UseConfigurationPalette(
        string sectionName = WkColorPaletteOptionsSetup.DefaultSectionName
    )
    {
        if (sectionName.Length > 0 && string.IsNullOrWhiteSpace(sectionName))
        {
            throw new ArgumentException("Section name cannot be whitespace.", nameof(sectionName));
        }

        IsConfigurationPaletteEnabled = true;
        PaletteSectionName = sectionName;
        return this;
    }
}
