using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Aot;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class AotSuppressionAnalyzer : WerkAnalyzer
{
    private const string UnconditionalSuppressMessageMetadataName =
        "System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessageAttribute";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.AotSuppression,
        title: "[UnconditionalSuppressMessage] is forbidden",
        messageFormat: "Attribute '[UnconditionalSuppressMessage]' is forbidden; it silences trim and Native AOT analysis at publish, fix the underlying trim or AOT warning instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids [UnconditionalSuppressMessage], the only attribute that silences trim and Native AOT warnings in the compiled output."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.HasType(UnconditionalSuppressMessageMetadataName);
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        if (
            context.Compilation.GetTypeByMetadataName(UnconditionalSuppressMessageMetadataName) is
            { } unconditionalSuppressMessageSymbol
        )
        {
            context.RegisterSyntaxNodeAction(
                syntaxContext =>
                    AnalyzeAttribute(syntaxContext, unconditionalSuppressMessageSymbol),
                SyntaxKind.Attribute
            );
        }
    }

    private static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol unconditionalSuppressMessageSymbol
    )
    {
        if (
            context.Node is AttributeSyntax attribute
            && context
                .SemanticModel.GetSymbolInfo(attribute, context.CancellationToken)
                .Symbol?.ContainingType
                is INamedTypeSymbol attributeType
            && SymbolEqualityComparer.Default.Equals(
                attributeType,
                unconditionalSuppressMessageSymbol
            )
        )
        {
            context.ReportDiagnostic(Diagnostic.Create(_rule, attribute.GetLocation()));
        }
    }
}
