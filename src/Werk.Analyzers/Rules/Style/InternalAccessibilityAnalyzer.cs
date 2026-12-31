using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class InternalAccessibilityAnalyzer : WerkAnalyzer
{
    private const string IndexerDisplayName = "this[]";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.InternalAccessibility,
        title: "Accessibility modifier 'internal' is forbidden",
        messageFormat: "Accessibility 'internal' is forbidden on '{0}'; use 'public', 'protected', 'private', or 'file' instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids explicit and implicit 'internal' accessibility on types, members, and accessors in executable projects."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.IsExecutable;
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeTypeOrDelegateDeclaration,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.UnionDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.DelegateDeclaration
        );

        context.RegisterSyntaxNodeAction(
            AnalyzeMemberDeclaration,
            SyntaxKind.FieldDeclaration,
            SyntaxKind.EventFieldDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.OperatorDeclaration,
            SyntaxKind.ConversionOperatorDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.IndexerDeclaration
        );

        context.RegisterSyntaxNodeAction(
            AnalyzeAccessorDeclaration,
            SyntaxKind.GetAccessorDeclaration,
            SyntaxKind.SetAccessorDeclaration,
            SyntaxKind.InitAccessorDeclaration
        );
    }

    private static void AnalyzeTypeOrDelegateDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (context.IsDuplicateUnionDeclarationCallback())
        {
            return;
        }

        (SyntaxTokenList modifiers, SyntaxToken identifier) = context.Node switch
        {
            BaseTypeDeclarationSyntax typeDeclaration => (
                typeDeclaration.Modifiers,
                typeDeclaration.Identifier
            ),
            DelegateDeclarationSyntax delegateDeclaration => (
                delegateDeclaration.Modifiers,
                delegateDeclaration.Identifier
            ),
            _ => default,
        };

        if (identifier.IsKind(SyntaxKind.None))
        {
            return;
        }

        if (TryFindInternalKeyword(modifiers, out SyntaxToken internalToken))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(_rule, internalToken.GetLocation(), identifier.ValueText)
            );
            return;
        }

        if (
            context.Node.Parent is BaseNamespaceDeclarationSyntax or CompilationUnitSyntax
            && !modifiers.Any(SyntaxKind.PublicKeyword)
            && !modifiers.Any(SyntaxKind.FileKeyword)
            && context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken)
                is { DeclaredAccessibility: Accessibility.Internal }
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(_rule, identifier.GetLocation(), identifier.ValueText)
            );
        }
    }

    private static void AnalyzeMemberDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (
            context.Node is not MemberDeclarationSyntax member
            || !TryFindInternalKeyword(member.Modifiers, out SyntaxToken internalToken)
        )
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(_rule, internalToken.GetLocation(), GetMemberName(member))
        );
    }

    private static void AnalyzeAccessorDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (
            context.Node is not AccessorDeclarationSyntax accessor
            || !TryFindInternalKeyword(accessor.Modifiers, out SyntaxToken internalToken)
        )
        {
            return;
        }

        string displayName = accessor.Parent?.Parent is MemberDeclarationSyntax parentMember
            ? $"{GetMemberName(parentMember)}.{accessor.Keyword.ValueText}"
            : accessor.Keyword.ValueText;

        context.ReportDiagnostic(
            Diagnostic.Create(_rule, internalToken.GetLocation(), displayName)
        );
    }

    private static bool TryFindInternalKeyword(
        SyntaxTokenList modifiers,
        out SyntaxToken internalToken
    )
    {
        foreach (SyntaxToken modifier in modifiers)
        {
            if (modifier.IsKind(SyntaxKind.InternalKeyword))
            {
                internalToken = modifier;
                return true;
            }
        }

        internalToken = default;
        return false;
    }

    private static string GetMemberName(MemberDeclarationSyntax member)
    {
        return member switch
        {
            FieldDeclarationSyntax { Declaration.Variables.Count: > 0 } field => field
                .Declaration
                .Variables[0]
                .Identifier
                .ValueText,
            EventFieldDeclarationSyntax { Declaration.Variables.Count: > 0 } eventField =>
                eventField.Declaration.Variables[0].Identifier.ValueText,
            ConstructorDeclarationSyntax ctor => ctor.Identifier.ValueText,
            PropertyDeclarationSyntax prop => prop.Identifier.ValueText,
            EventDeclarationSyntax evt => evt.Identifier.ValueText,
            IndexerDeclarationSyntax => IndexerDisplayName,
            OperatorDeclarationSyntax op => $"operator {op.OperatorToken.ValueText}",
            ConversionOperatorDeclarationSyntax convOp => $"operator {convOp.Type}",
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            _ => string.Empty,
        };
    }
}
