using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Safety;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class PragmaWarningAnalyzer : WerkAnalyzer
{
    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.PragmaWarning,
        title: "Directive '#pragma warning' is forbidden",
        messageFormat: "Directive '#pragma warning' is forbidden; use '[SuppressMessage(\"Category\", \"RuleId\", Justification = \"...\")]' with a clear technical justification instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids '#pragma warning' directives in favor of [SuppressMessage] with a non-empty Justification."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzePragmaWarning,
            SyntaxKind.PragmaWarningDirectiveTrivia
        );
    }

    private static void AnalyzePragmaWarning(SyntaxNodeAnalysisContext context)
    {
        context.ReportDiagnostic(Diagnostic.Create(_rule, context.Node.GetLocation()));
    }
}
