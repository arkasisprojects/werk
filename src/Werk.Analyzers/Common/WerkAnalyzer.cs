using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Werk.Analyzers.Common;

public abstract partial class WerkAnalyzer : DiagnosticAnalyzer
{
    public sealed override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    protected abstract DiagnosticDescriptor Rule { get; }

    protected virtual GeneratedCodeAnalysisFlags GeneratedCodeFlags =>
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

    protected virtual bool IsEnabled(TriggerContext context)
    {
        return true;
    }

    protected abstract void Register(CompilationStartAnalysisContext context);
}
