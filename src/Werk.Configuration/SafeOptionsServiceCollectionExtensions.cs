using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Werk.Configuration;

/// <summary>
/// Provides dependency injection registration helpers for safe options resolution and <see cref="SafeOptionsSetup{TOptions}"/> implementations.
/// </summary>
public static partial class SafeOptionsServiceCollectionExtensions
{
    extension(IServiceCollection @this)
    {
        /// <summary>
        /// Ensures options services are registered and replaces the open generic <see cref="IOptionsFactory{TOptions}"/> registration with a transient safe options factory backed by <see cref="SafeOptionsSetup{TOptions}"/>.
        /// </summary>
        /// <returns>The service collection for fluent chaining.</returns>
        /// <remarks>
        /// Use this overload when setup classes are registered separately (for example via source-generated DI scanning).
        /// When at least one <see cref="SafeOptionsSetup{TOptions}"/> is registered for an options type, standard <see cref="IConfigureOptions{TOptions}"/>, <see cref="IPostConfigureOptions{TOptions}"/>, and <see cref="IValidateOptions{TOptions}"/> callbacks are bypassed for that type (unrelated options types fall back to <see cref="OptionsFactory{TOptions}"/>).
        /// Duplicate setup names for the same options type, or resolving an unregistered name when another <see cref="SafeOptionsSetup{TOptions}"/> exists for that type, throws <see cref="Werk.Primitives.Errors.ImpossibleStateException"/>.
        /// </remarks>
        public IServiceCollection AddSafeOptions()
        {
            _ = @this.AddOptions();
            @this.Replace(
                ServiceDescriptor.Transient(typeof(IOptionsFactory<>), typeof(SafeOptionsFactory<>))
            );
            return @this;
        }

        /// <summary>
        /// Registers the safe options factory and idempotently registers <typeparamref name="TSetup"/> as a singleton <see cref="IOptionsChangeTokenSource{TOptions}"/>.
        /// </summary>
        /// <typeparam name="TOptions">The options type created by <typeparamref name="TSetup"/>.</typeparam>
        /// <typeparam name="TSetup">The concrete <see cref="SafeOptionsSetup{TOptions}"/> implementation to register.</typeparam>
        /// <returns>The service collection for fluent chaining.</returns>
        /// <remarks>
        /// Registering <typeparamref name="TSetup"/> bypasses standard <see cref="IConfigureOptions{TOptions}"/>, <see cref="IPostConfigureOptions{TOptions}"/>, and <see cref="IValidateOptions{TOptions}"/> callbacks for <typeparamref name="TOptions"/>, and duplicate setup names throw <see cref="Werk.Primitives.Errors.ImpossibleStateException"/>.
        /// </remarks>
        public IServiceCollection AddSafeOptions<
            TOptions,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSetup
        >()
            where TOptions : class
            where TSetup : SafeOptionsSetup<TOptions>
        {
            _ = @this.AddSafeOptions();
            @this.TryAddEnumerable(
                ServiceDescriptor.Singleton<IOptionsChangeTokenSource<TOptions>, TSetup>()
            );
            return @this;
        }
    }
}
