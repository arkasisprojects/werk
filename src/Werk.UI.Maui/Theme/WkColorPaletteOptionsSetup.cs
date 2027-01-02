using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Werk.Configuration;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Provides a safe, reload-aware <see cref="SafeOptionsSetup{TOptions}"/> that reads <see cref="WkColorPalette"/> light and dark color schemes from <see cref="IConfiguration"/>.
/// </summary>
/// <remarks>
/// Reads color role overrides from <c>{SectionName}:Light:&lt;Role&gt;</c> and <c>{SectionName}:Dark:&lt;Role&gt;</c> (default section: <see cref="DefaultSectionName"/>) using <see cref="WkColorPalette.FromConfiguration"/>.
/// Only <c>#RGB</c>, <c>#RRGGBB</c>, and opaque CSS or named colors accepted by <see cref="Microsoft.Maui.Graphics.Color.TryParse(string, out Microsoft.Maui.Graphics.Color)"/> are applied; 4-digit and 8-digit hex strings, translucent colors, and invalid entries silently fall back to <see cref="DefaultPalette"/>.
/// Enable via <c>builder.UseWerkUI(ui =&gt; ui.UseConfigurationPalette(...))</c> or register directly with <c>services.AddSafeOptions&lt;WkColorPalette, WkColorPaletteOptionsSetup&gt;()</c>.
/// </remarks>
public partial class WkColorPaletteOptionsSetup : SafeOptionsSetup<WkColorPalette>
{
    /// <summary>
    /// Defines the default configuration section name (<c>"Theme"</c>) read for palette overrides.
    /// </summary>
    public const string DefaultSectionName = "Theme";

    private readonly string _sectionName;
    private readonly WkColorPalette _defaultPalette;

    /// <summary>
    /// Initializes a new <see cref="WkColorPaletteOptionsSetup"/> reading from <see cref="DefaultSectionName"/> over <see cref="WkColorPalette.Default"/>.
    /// </summary>
    /// <param name="configuration">The root configuration instance supplying color overrides and reload tokens.</param>
    [ActivatorUtilitiesConstructor]
    public WkColorPaletteOptionsSetup(IConfiguration configuration)
        : this(configuration, DefaultSectionName, WkColorPalette.Default) { }

    /// <summary>
    /// Initializes a new <see cref="WkColorPaletteOptionsSetup"/> reading from <paramref name="sectionName"/> over <paramref name="defaultPalette"/>.
    /// </summary>
    /// <param name="configuration">The root configuration instance supplying color overrides and reload tokens.</param>
    /// <param name="sectionName">The configuration section path to read, or <see cref="string.Empty"/> to read from the root configuration.</param>
    /// <param name="defaultPalette">The fallback palette used when sections or color entries are missing or invalid; defaults to <see cref="WkColorPalette.Default"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="sectionName"/> is non-empty whitespace.</exception>
    public WkColorPaletteOptionsSetup(
        IConfiguration configuration,
        string sectionName,
        WkColorPalette? defaultPalette = null
    )
        : base(configuration)
    {
        if (sectionName.Length > 0 && string.IsNullOrWhiteSpace(sectionName))
        {
            throw new ArgumentException("Section name cannot be whitespace.", nameof(sectionName));
        }

        _sectionName = sectionName;
        _defaultPalette = defaultPalette ?? WkColorPalette.Default;
    }

    /// <inheritdoc />
    public override string SectionName => _sectionName;

    /// <summary>
    /// Gets the fallback <see cref="WkColorPalette"/> used when configuration sections or color entries are missing or invalid.
    /// </summary>
    protected virtual WkColorPalette DefaultPalette => _defaultPalette;

    /// <inheritdoc />
    public override WkColorPalette Create()
    {
        return WkColorPalette.FromConfiguration(Section, DefaultPalette);
    }
}
