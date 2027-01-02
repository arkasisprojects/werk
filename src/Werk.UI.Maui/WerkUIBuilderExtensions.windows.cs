using System;
using System.Runtime.CompilerServices;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Hosting;
using Werk.UI.Maui.Platform;

namespace Werk.UI.Maui;

public static partial class WerkUIBuilderExtensions
{
    private static readonly ConditionalWeakTable<
        IServiceProvider,
        WkFontImageSourceService
    > _servicesByProvider = [];

    static partial void ConfigurePlatform(MauiAppBuilder builder)
    {
        _ = builder.ConfigureImageSources(static sources =>
        {
            _ = sources.AddService<FontImageSource>(GetSharedService);
            _ = sources.AddService<IFontImageSource>(GetSharedService);
        });
    }

    private static WkFontImageSourceService GetSharedService(IServiceProvider services)
    {
        return _servicesByProvider.GetValue(services, WkFontImageSourceService.Create);
    }
}
