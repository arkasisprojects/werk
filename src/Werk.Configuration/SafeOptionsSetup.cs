using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Werk.Configuration;

/// <summary>
/// Provides a base class for safe, reload-aware construction of an options instance from <see cref="IConfiguration"/>.
/// </summary>
/// <typeparam name="TOptions">The options type produced by this setup.</typeparam>
/// <param name="configuration">The root configuration instance supplying option values and reload tokens.</param>
public abstract partial class SafeOptionsSetup<TOptions>(IConfiguration configuration)
    : IOptionsChangeTokenSource<TOptions>
    where TOptions : class
{
    /// <summary>
    /// Gets the named options key handled by this setup (defaults to <see cref="Options.DefaultName"/>).
    /// </summary>
    public virtual string Name => Options.DefaultName;

    /// <summary>
    /// Gets the configuration section path used to resolve <see cref="Section"/>, or <see cref="string.Empty"/> for the root configuration.
    /// </summary>
    public virtual string SectionName => string.Empty;

    /// <summary>
    /// Gets the underlying root <see cref="IConfiguration"/> instance.
    /// </summary>
    protected IConfiguration Configuration => configuration;

    /// <summary>
    /// Gets the configuration section selected by <see cref="SectionName"/>, or <see cref="Configuration"/> when <see cref="SectionName"/> is empty.
    /// </summary>
    protected IConfiguration Section =>
        string.IsNullOrEmpty(SectionName) ? Configuration : Configuration.GetSection(SectionName);

    /// <summary>
    /// Creates a new <typeparamref name="TOptions"/> instance from the current configuration state.
    /// </summary>
    /// <returns>The constructed <typeparamref name="TOptions"/> instance.</returns>
    public abstract TOptions Create();

    /// <inheritdoc />
    public IChangeToken GetChangeToken()
    {
        return configuration.GetReloadToken();
    }
}
