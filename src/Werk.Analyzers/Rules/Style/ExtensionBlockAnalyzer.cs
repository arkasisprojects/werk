using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class ExtensionBlockAnalyzer : WerkAnalyzer
{
    private const string ExtensionAttributeMetadataName =
        "System.Runtime.CompilerServices.ExtensionAttribute";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.ExtensionBlock,
        title: "Extension methods must use C# 14 extension blocks",
        messageFormat: "Extension method '{0}' must be declared inside a C# 14 'extension(...)' block instead of using legacy 'this' parameter syntax",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Requires all extension methods to be declared inside C# 14 extension(TargetType @this) blocks rather than legacy 'this' parameter methods."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.HasCSharp14OrGreater && context.HasType(ExtensionAttributeMetadataName);
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(AnalyzeMethodDeclaration, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethodDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (
            context.Node
                is MethodDeclarationSyntax
                {
                    ParameterList.Parameters: { Count: > 0 } parameters,
                } method
            && parameters[0].Modifiers.Any(SyntaxKind.ThisKeyword)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    method.Identifier.GetLocation(),
                    method.Identifier.ValueText
                )
            );
        }
    }
}
