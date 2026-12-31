using Microsoft.Maui.Hosting;
using Syncfusion.Maui.Toolkit.Hosting;
using Werk.UI.Maui.Platform;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui;

/// <summary>
/// Central MAUI builder registration for the Werk.UI.Maui design system (fonts, handlers, Syncfusion Toolkit, and platform hooks).
/// </summary>
public static partial class WerkUIBuilderExtensions
{
    extension(MauiAppBuilder @this)
    {
        /// <summary>
        /// Registers Werk.UI.Maui fonts, platform handlers, window theme synchronization, effects hooks, and Syncfusion Toolkit services on the MAUI app builder.
        /// </summary>
        /// <param name="strings">Optional localized UI strings assigned to <see cref="WkUIStrings.Current"/> before startup. When <see langword="null"/>, the existing <see cref="WkUIStrings.Current"/> value is kept.</param>
        /// <returns>The same <see cref="MauiAppBuilder"/> instance for fluent chaining.</returns>
        public MauiAppBuilder UseWerkUI(WkUIStrings? strings = null)
        {
            if (strings is not null)
            {
                WkUIStrings.Current = strings;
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
}
