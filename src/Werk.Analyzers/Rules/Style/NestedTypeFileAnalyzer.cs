using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class NestedTypeFileAnalyzer : WerkAnalyzer
{
    private const string CSharpFileExtension = ".cs";
    private const string TypeChainSeparator = ".";

    private static readonly string[] _platformAndCodeBehindSuffixes =
    [
        ".core",
        ".windows",
        ".macos",
        ".android",
        ".ios",
        ".maccatalyst",
        ".apple",
        ".tizen",
        ".browser",
        ".desktop",
        ".mobile",
        ".xaml",
        ".razor",
    ];

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.NestedTypeFile,
        title: "Nested types must be extracted into dedicated Outer.Nested.cs files",
        messageFormat: "{0}",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Requires every nested type (class, struct, record, record struct, union, interface, enum) to be extracted into its own dedicated '<Outer>.<Nested>.cs' file."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        context.RegisterSyntaxNodeAction(
            AnalyzeNestedType,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.UnionDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration
        );
    }

    private static void AnalyzeNestedType(SyntaxNodeAnalysisContext context)
    {
        if (
            context.IsDuplicateUnionDeclarationCallback()
            || context.Node is not BaseTypeDeclarationSyntax nestedType
            || nestedType.Parent is not TypeDeclarationSyntax
            || nestedType.IsEnclosingPartialShell()
        )
        {
            return;
        }

        string expectedChain = GetTypeChain(nestedType);
        string fileName = Path.GetFileName(nestedType.SyntaxTree.FilePath);
        ReadOnlySpan<char> fileStem = GetNormalizedFileStem(fileName);

        if (!fileStem.IsEmpty && !fileStem.Equals(expectedChain.AsSpan(), StringComparison.Ordinal))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    nestedType.Identifier.GetLocation(),
                    $"Nested type '{nestedType.Identifier.ValueText}' must be extracted into a dedicated file named '{expectedChain}.cs'"
                )
            );
        }
        else if (!AreAllAncestorsPureShells(nestedType))
        {
            string targetFile = string.IsNullOrEmpty(fileName) ? $"{expectedChain}.cs" : fileName;
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    nestedType.Identifier.GetLocation(),
                    $"Enclosing declarations in '{targetFile}' for nested type '{nestedType.Identifier.ValueText}' must be pure 'partial' shells without attributes, base types, parameters, or sibling members"
                )
            );
        }
    }

    private static bool AreAllAncestorsPureShells(BaseTypeDeclarationSyntax nestedType)
    {
        SyntaxNode? current = nestedType.Parent;
        while (current is not null)
        {
            switch (current)
            {
                case TypeDeclarationSyntax ancestor when !ancestor.IsEnclosingPartialShell():
                case BaseNamespaceDeclarationSyntax { Members.Count: > 1 }:
                case CompilationUnitSyntax { Members.Count: > 1 }:
                    return false;
            }

            current = current.Parent;
        }

        return true;
    }

    private static string GetTypeChain(BaseTypeDeclarationSyntax typeDeclaration)
    {
        List<string> names = [];
        SyntaxNode? current = typeDeclaration;

        while (current is BaseTypeDeclarationSyntax type)
        {
            if (!string.IsNullOrEmpty(type.Identifier.ValueText))
            {
                names.Add(type.Identifier.ValueText);
            }

            current = type.Parent;
        }

        names.Reverse();
        return string.Join(TypeChainSeparator, names);
    }

    private static ReadOnlySpan<char> GetNormalizedFileStem(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return [];
        }

        ReadOnlySpan<char> span = fileName.AsSpan();
        if (span.EndsWith(CSharpFileExtension.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            span = span.Slice(0, span.Length - CSharpFileExtension.Length);
        }

        bool stripped;
        do
        {
            stripped = false;
            foreach (string suffix in _platformAndCodeBehindSuffixes)
            {
                if (span.EndsWith(suffix.AsSpan(), StringComparison.Ordinal))
                {
                    span = span.Slice(0, span.Length - suffix.Length);
                    stripped = true;
                    break;
                }
            }
        } while (stripped);

        return span;
    }
}
