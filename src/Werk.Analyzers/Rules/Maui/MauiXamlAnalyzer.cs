using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Maui;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class MauiXamlAnalyzer : WerkAnalyzer
{
    private const string XamlFilePathAttributeMetadataName =
        "Microsoft.Maui.Controls.Xaml.XamlFilePathAttribute";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.MauiXaml,
        title: "MAUI XAML UI files are forbidden",
        messageFormat: "XAML UI definition on '{0}' is forbidden; author all MAUI pages, widgets, styles, and shells in pure C#",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids .NET MAUI XAML UI files in favor of pure C# UI definitions."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override GeneratedCodeAnalysisFlags GeneratedCodeFlags =>
        GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.HasType(XamlFilePathAttributeMetadataName);
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        if (
            context.Compilation.GetTypeByMetadataName(XamlFilePathAttributeMetadataName) is
            { } xamlFilePathAttribute
        )
        {
            context.RegisterSymbolAction(
                symbolContext => AnalyzeNamedType(symbolContext, xamlFilePathAttribute),
                SymbolKind.NamedType
            );
        }
    }

    private static void AnalyzeNamedType(
        SymbolAnalysisContext context,
        INamedTypeSymbol xamlFilePathAttribute
    )
    {
        if (
            context.Symbol is not INamedTypeSymbol typeSymbol
            || !SymbolEqualityComparer.Default.Equals(
                typeSymbol.ContainingAssembly,
                context.Compilation.Assembly
            )
            || !HasAttribute(typeSymbol, xamlFilePathAttribute)
        )
        {
            return;
        }

        Location? reportLocation = GetPreferredReportLocation(
            typeSymbol,
            context.CancellationToken
        );
        if (reportLocation is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(_rule, reportLocation, typeSymbol.Name));
        }
    }

    private static bool HasAttribute(INamedTypeSymbol type, INamedTypeSymbol attributeType)
    {
        foreach (AttributeData attribute in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return true;
            }
        }

        return false;
    }

    private static Location? GetPreferredReportLocation(
        INamedTypeSymbol symbol,
        CancellationToken cancellationToken = default
    )
    {
        if (symbol.TryGetUserDeclarationIdentifierLocation(cancellationToken) is { } userLocation)
        {
            return userLocation;
        }

        foreach (Location location in symbol.Locations)
        {
            if (location.IsInSource)
            {
                return location;
            }
        }

        return null;
    }
}
