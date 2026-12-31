using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Werk.Analyzers.Common;

public abstract partial class WerkAnalyzer : DiagnosticAnalyzer
{
    private protected WerkAnalyzer() { }

    public sealed override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    private protected abstract DiagnosticDescriptor Rule { get; }

    private protected virtual GeneratedCodeAnalysisFlags GeneratedCodeFlags =>
        GeneratedCodeAnalysisFlags.None;

    public sealed override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeFlags);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(compilationContext =>
        {
            TriggerContext triggerContext = new(
                compilationContext.Compilation,
                compilationContext.Options
            );
            if (IsEnabled(triggerContext))
            {
                Register(compilationContext);
            }
        });
    }

    private protected virtual bool IsEnabled(TriggerContext context)
    {
        return true;
    }

    private protected abstract void Register(CompilationStartAnalysisContext context);
}
