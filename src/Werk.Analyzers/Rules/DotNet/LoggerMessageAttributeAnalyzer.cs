using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.DotNet;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class LoggerMessageAttributeAnalyzer : WerkAnalyzer
{
    private const string LoggerMessageMetadataName =
        "Microsoft.Extensions.Logging.LoggerMessageAttribute";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.LoggerMessageAttribute,
        title: "Source-generated [LoggerMessage] is forbidden",
        messageFormat: "Attribute '[LoggerMessage]' is forbidden; use inline structured ILogger calls ('logger.Log*') with PascalCase placeholders instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids [LoggerMessage] in favor of inline structured ILogger calls."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.HasType(LoggerMessageMetadataName);
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        if (
            context.Compilation.GetTypeByMetadataName(LoggerMessageMetadataName) is
            { } loggerMessageSymbol
        )
        {
            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, loggerMessageSymbol),
                SyntaxKind.Attribute
            );
        }
    }

    private static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol loggerMessageSymbol
    )
    {
        if (
            context.Node is AttributeSyntax attribute
            && context
                .SemanticModel.GetSymbolInfo(attribute, context.CancellationToken)
                .Symbol?.ContainingType
                is INamedTypeSymbol attributeType
            && SymbolEqualityComparer.Default.Equals(attributeType, loggerMessageSymbol)
        )
        {
            context.ReportDiagnostic(Diagnostic.Create(_rule, attribute.GetLocation()));
        }
    }
}
