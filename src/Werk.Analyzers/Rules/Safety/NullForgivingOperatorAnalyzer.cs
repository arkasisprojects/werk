using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Safety;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class NullForgivingOperatorAnalyzer : WerkAnalyzer
{
    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.NullForgivingOperator,
        title: "Avoid the null-forgiving operator (!)",
        messageFormat: "Do not use the null-forgiving operator ('!'); use type-safe pattern matching or explicit null checks instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids the postfix null-forgiving operator (!) in favor of pattern matching or explicit null checks."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeSuppressNullableWarning,
            SyntaxKind.SuppressNullableWarningExpression
        );
    }

    private static void AnalyzeSuppressNullableWarning(SyntaxNodeAnalysisContext context)
    {
        context.ReportDiagnostic(Diagnostic.Create(_rule, context.Node.GetLocation()));
    }
}
