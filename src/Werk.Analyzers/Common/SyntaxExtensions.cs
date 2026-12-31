using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Werk.Analyzers.Common;

internal static partial class SyntaxExtensions
{
    extension(BaseTypeDeclarationSyntax @this)
    {
        public bool IsEnclosingPartialShell()
        {
            return @this
                    is TypeDeclarationSyntax
                    {
                        AttributeLists.Count: 0,
                        BaseList: null,
                        ParameterList: null,
                        Members: { Count: 1 } members,
                    } type
                && members[0] is BaseTypeDeclarationSyntax and not ExtensionBlockDeclarationSyntax
                && type.Modifiers.Any(SyntaxKind.PartialKeyword);
        }
    }

    extension(SyntaxNodeAnalysisContext @this)
    {
        public bool IsDuplicateUnionDeclarationCallback()
        {
            if (
                !@this.Node.IsKind(SyntaxKind.UnionDeclaration)
                || @this.ContainingSymbol is not INamedTypeSymbol containingType
            )
            {
                return false;
            }

            SyntaxNode node = @this.Node;
            foreach (SyntaxReference syntaxRef in containingType.DeclaringSyntaxReferences)
            {
                if (syntaxRef.SyntaxTree == node.SyntaxTree && syntaxRef.Span == node.Span)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
