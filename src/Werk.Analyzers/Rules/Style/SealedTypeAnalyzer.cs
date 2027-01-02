using System.Collections.Concurrent;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class SealedTypeAnalyzer : WerkAnalyzer
{
    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.SealedType,
        title: "Concrete non-inherited classes and records must be declared sealed",
        messageFormat: "Type '{0}' must be declared 'sealed' (unless 'abstract', 'static', or inherited)",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Requires all non-abstract, non-static, non-inherited classes and records to be declared sealed.",
        customTags: [WellKnownDiagnosticTags.CompilationEnd]
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override GeneratedCodeAnalysisFlags GeneratedCodeFlags =>
        GeneratedCodeAnalysisFlags.Analyze;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        ConcurrentDictionary<INamedTypeSymbol, byte> inheritedTypes = new(
            SymbolEqualityComparer.Default
        );
        ConcurrentDictionary<INamedTypeSymbol, byte> unsealedCandidates = new(
            SymbolEqualityComparer.Default
        );

        context.RegisterSymbolAction(
            symbolContext => AnalyzeNamedType(symbolContext, inheritedTypes, unsealedCandidates),
            SymbolKind.NamedType
        );

        context.RegisterCompilationEndAction(endContext =>
        {
            foreach (INamedTypeSymbol candidate in unsealedCandidates.Keys)
            {
                if (
                    !inheritedTypes.ContainsKey(candidate.OriginalDefinition)
                    && candidate.TryGetUserDeclarationIdentifierLocation(
                        endContext.CancellationToken
                    )
                        is { } location
                )
                {
                    endContext.ReportDiagnostic(Diagnostic.Create(_rule, location, candidate.Name));
                }
            }
        });
    }

    private static void AnalyzeNamedType(
        SymbolAnalysisContext context,
        ConcurrentDictionary<INamedTypeSymbol, byte> inheritedTypes,
        ConcurrentDictionary<INamedTypeSymbol, byte> unsealedCandidates
    )
    {
        if (
            context.Symbol
            is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsImplicitlyDeclared: false } symbol
        )
        {
            return;
        }

        for (
            INamedTypeSymbol? baseType = symbol.BaseType;
            baseType is { SpecialType: not SpecialType.System_Object };
            baseType = baseType.BaseType
        )
        {
            _ = inheritedTypes.TryAdd(baseType.OriginalDefinition, 0);
        }

        if (
            symbol.IsAbstract
            || symbol.IsStatic
            || symbol.IsSealed
            || symbol.IsComImport
            || HasExtensibilityMembers(symbol)
        )
        {
            return;
        }

        _ = unsealedCandidates.TryAdd(symbol, 0);
    }

    private static bool HasExtensibilityMembers(INamedTypeSymbol symbol)
    {
        foreach (ISymbol member in symbol.GetMembers())
        {
            if (member.IsImplicitlyDeclared)
            {
                continue;
            }

            if (
                member.IsVirtual
                || (
                    !member.IsOverride
                    && member.DeclaredAccessibility
                        is Accessibility.Protected
                            or Accessibility.ProtectedOrInternal
                            or Accessibility.ProtectedAndInternal
                )
            )
            {
                return true;
            }
        }

        return false;
    }
}
