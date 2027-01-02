using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers;
using Microsoft.Maui.Hosting;
using Werk.UI.Maui.Platform;

namespace Werk.UI.Maui;

public static partial class WerkUIBuilderExtensions
{
    static partial void ConfigurePlatform(MauiAppBuilder builder)
    {
        _ = builder.ConfigureMauiHandlers(static handlers =>
            handlers
                .AddHandler<Shell, WkShellHandler>()
                .AddHandler<ShellItem, ShellItemHandler>()
                .AddHandler<ShellSection, ShellSectionHandler>()
                .AddHandler<ShellContent, ShellContentHandler>()
        );
    }
}
