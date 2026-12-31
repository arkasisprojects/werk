using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class PartialTypeAnalyzer : WerkAnalyzer
{
    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.PartialType,
        title: "Types must be declared partial",
        messageFormat: "Type '{0}' must be declared 'partial'",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Requires all classes, structs, records, unions, and interfaces to be declared partial."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeTypeDeclaration,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.UnionDeclaration,
            SyntaxKind.InterfaceDeclaration
        );
    }

    private static void AnalyzeTypeDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (
            !context.IsDuplicateUnionDeclarationCallback()
            && context.Node is TypeDeclarationSyntax typeDeclaration
            && !typeDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    typeDeclaration.Identifier.GetLocation(),
                    typeDeclaration.Identifier.ValueText
                )
            );
        }
    }
}
