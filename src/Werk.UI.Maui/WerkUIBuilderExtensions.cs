using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Maui.Hosting;
using Syncfusion.Maui.Toolkit.Hosting;
using Werk.Configuration;
using Werk.UI.Maui.Platform;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui;

/// <summary>
/// Central MAUI builder registration for the Werk.UI.Maui design system (fonts, handlers, theme resources, Syncfusion Toolkit, and platform hooks).
/// </summary>
public static partial class WerkUIBuilderExtensions
{
    extension(MauiAppBuilder @this)
    {
        /// <summary>
        /// Registers Werk.UI.Maui fonts, platform handlers, window theme synchronization, effects hooks, Syncfusion Toolkit services, and a singleton <see cref="ThemeResourceDictionary"/> on the MAUI app builder.
        /// </summary>
        /// <param name="configure">An optional callback configuring <see cref="WerkUIOptions"/> (strings, initial theme, static palette, or live configuration hot-reload via <see cref="WerkUIOptions.UseConfigurationPalette"/>).</param>
        /// <returns>The same <see cref="MauiAppBuilder"/> instance for fluent chaining.</returns>
        /// <remarks>
        /// Inject the registered <see cref="ThemeResourceDictionary"/> into your <c>Application</c> subclass and add it together with <see cref="Styles.WkDesignSystemStyles"/> to <c>Resources.MergedDictionaries</c>.
        /// In static mode (default), no <see cref="IConfiguration"/> dependency is required.
        /// When <see cref="WerkUIOptions.UseConfigurationPalette"/> is called, <see cref="WkColorPaletteOptionsSetup"/> is registered via <c>AddSafeOptions()</c> and updates the singleton <see cref="ThemeResourceDictionary.Palette"/> automatically whenever configuration reloads.
        /// </remarks>
        public MauiAppBuilder UseWerkUI(Action<WerkUIOptions>? configure = null)
        {
            WerkUIOptions options = new();
            configure?.Invoke(options);

            if (options.Strings is not null)
            {
                WkUIStrings.Current = options.Strings;
            }

            if (options.IsConfigurationPaletteEnabled)
            {
                _ = @this.Services.AddSafeOptions();
                if (!HasPaletteOptionsSetup(@this.Services))
                {
                    _ = @this.Services.AddSingleton(
                        serviceProvider => new WkColorPaletteOptionsSetup(
                            serviceProvider.GetRequiredService<IConfiguration>(),
                            options.PaletteSectionName,
                            options.Palette
                        )
                    );
                    _ = @this.Services.AddSingleton<IOptionsChangeTokenSource<WkColorPalette>>(
                        serviceProvider =>
                            serviceProvider.GetRequiredService<WkColorPaletteOptionsSetup>()
                    );
                }

                @this.Services.TryAddSingleton(serviceProvider => new WkPaletteHotReloadBinding(
                    serviceProvider.GetRequiredService<IOptionsMonitor<WkColorPalette>>(),
                    options.InitialTheme
                ));
                @this.Services.TryAddSingleton(serviceProvider =>
                    serviceProvider.GetRequiredService<WkPaletteHotReloadBinding>().Theme
                );
            }
            else
            {
                @this.Services.TryAddSingleton(_ => new ThemeResourceDictionary(
                    options.InitialTheme,
                    options.Palette
                ));
            }

            WkBorderlessEntry.RegisterHandler();
            WkBorderlessEditor.RegisterHandler();
            WkWindowThemeSync.RegisterHandler();
            WkEffectsViewPlatform.RegisterHandler();

            _ = @this
                .ConfigureFonts(static fonts =>
                {
                    _ = fonts
                        .AddFont("GoogleSans-Regular.ttf", FontNames.GoogleSans)
                        .AddFont("GoogleSans-Medium.ttf", FontNames.GoogleSansMedium)
                        .AddFont("GoogleSansCode-Regular.ttf", FontNames.GoogleSansCode)
                        .AddFont(
                            "MaterialSymbolsRounded-Regular.ttf",
                            FontNames.MaterialSymbolsRounded
                        )
                        .AddFont(
                            "MaterialSymbolsRoundedFilled-Regular.ttf",
                            FontNames.MaterialSymbolsRoundedFilled
                        );
                })
                .ConfigureSyncfusionToolkit();

            ConfigurePlatform(@this);
            return @this;
        }
    }

    static partial void ConfigurePlatform(MauiAppBuilder builder);

    private static bool HasPaletteOptionsSetup(IServiceCollection services)
    {
        foreach (ServiceDescriptor descriptor in services)
        {
            if (
                descriptor.ServiceType == typeof(WkColorPaletteOptionsSetup)
                || (
                    descriptor.ServiceType == typeof(IOptionsChangeTokenSource<WkColorPalette>)
                    && descriptor.ImplementationType == typeof(WkColorPaletteOptionsSetup)
                )
            )
            {
                return true;
            }
        }

        return false;
    }
}
