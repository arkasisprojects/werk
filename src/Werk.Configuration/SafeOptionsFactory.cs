using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Options;
using Werk.Primitives.Errors;

namespace Werk.Configuration;

internal sealed partial class SafeOptionsFactory<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        TOptions
> : IOptionsFactory<TOptions>
    where TOptions : class
{
    private readonly Dictionary<string, SafeOptionsSetup<TOptions>>? _setupsByName;
    private readonly OptionsFactory<TOptions>? _fallbackFactory;

    public SafeOptionsFactory(
        IEnumerable<IOptionsChangeTokenSource<TOptions>> changeTokenSources,
        IEnumerable<IConfigureOptions<TOptions>> setups,
        IEnumerable<IPostConfigureOptions<TOptions>> postConfigures,
        IEnumerable<IValidateOptions<TOptions>> validations
    )
    {
        Dictionary<string, SafeOptionsSetup<TOptions>>? setupsByName = null;
        foreach (IOptionsChangeTokenSource<TOptions> source in changeTokenSources)
        {
            if (source is not SafeOptionsSetup<TOptions> safeSetup)
            {
                continue;
            }

            setupsByName ??= [with(StringComparer.Ordinal)];
            if (!setupsByName.TryAdd(safeSetup.Name, safeSetup))
            {
                throw new ImpossibleStateException(
                    $"Duplicate {nameof(SafeOptionsSetup<>)} registration for '{typeof(TOptions)}' with name '{safeSetup.Name}'."
                );
            }
        }

        _setupsByName = setupsByName;
        if (_setupsByName is null)
        {
            _fallbackFactory = new(setups, postConfigures, validations);
        }
    }

    public TOptions Create(string name)
    {
        return _fallbackFactory is { } fallback ? fallback.Create(name)
            : _setupsByName is not null
            && _setupsByName.TryGetValue(name, out SafeOptionsSetup<TOptions>? matchedSetup)
                ? matchedSetup.Create()
            : throw new ImpossibleStateException(
                $"No {nameof(SafeOptionsSetup<>)} registered for '{typeof(TOptions)}' matching option name '{name}'."
            );
    }
}
