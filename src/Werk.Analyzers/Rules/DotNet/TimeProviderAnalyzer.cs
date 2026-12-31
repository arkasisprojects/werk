using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.DotNet;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class TimeProviderAnalyzer : WerkAnalyzer
{
    private const string TimeProviderMetadataName = "System.TimeProvider";
    private const string DateTimeOffsetMetadataName = "System.DateTimeOffset";
    private const string NowPropertyName = "Now";
    private const string UtcNowPropertyName = "UtcNow";
    private const string TodayPropertyName = "Today";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.TimeProvider,
        title: "Ambient system clock properties are forbidden",
        messageFormat: "Property '{0}.{1}' is forbidden; use 'System.TimeProvider' ('GetUtcNow()' or 'GetLocalNow()') instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids DateTime.Now, DateTime.UtcNow, DateTime.Today, DateTimeOffset.Now, and DateTimeOffset.UtcNow in favor of System.TimeProvider."
    );

    protected override DiagnosticDescriptor Rule => _rule;

    protected override bool IsEnabled(TriggerContext context)
    {
        return context.IsNet8OrGreater && context.HasType(TimeProviderMetadataName);
    }

    protected override void Register(CompilationStartAnalysisContext context)
    {
        INamedTypeSymbol dateTimeType = context.Compilation.GetSpecialType(
            SpecialType.System_DateTime
        );
        INamedTypeSymbol? dateTimeOffsetType = context.Compilation.GetTypeByMetadataName(
            DateTimeOffsetMetadataName
        );

        context.RegisterOperationAction(
            operationContext =>
                AnalyzePropertyReference(operationContext, dateTimeType, dateTimeOffsetType),
            OperationKind.PropertyReference
        );
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        INamedTypeSymbol dateTimeType,
        INamedTypeSymbol? dateTimeOffsetType
    )
    {
        if (
            context.Operation is not IPropertyReferenceOperation propertyReference
            || propertyReference.IsInsideNameOf()
        )
        {
            return;
        }

        IPropertySymbol property = propertyReference.Property;
        string propertyName = property.Name;

        bool isNowOrUtcNow =
            string.Equals(propertyName, NowPropertyName, StringComparison.Ordinal)
            || string.Equals(propertyName, UtcNowPropertyName, StringComparison.Ordinal);
        bool isToday =
            !isNowOrUtcNow
            && string.Equals(propertyName, TodayPropertyName, StringComparison.Ordinal);

        if (!isNowOrUtcNow && !isToday)
        {
            return;
        }

        INamedTypeSymbol? containingType = property.ContainingType;
        if (containingType is null)
        {
            return;
        }

        if (
            SymbolEqualityComparer.Default.Equals(containingType, dateTimeType)
            || (
                isNowOrUtcNow
                && dateTimeOffsetType is not null
                && SymbolEqualityComparer.Default.Equals(containingType, dateTimeOffsetType)
            )
        )
        {
            Location location = propertyReference.Syntax
                is MemberAccessExpressionSyntax memberAccess
                ? memberAccess.Name.GetLocation()
                : propertyReference.Syntax.GetLocation();

            context.ReportDiagnostic(
                Diagnostic.Create(_rule, location, containingType.Name, propertyName)
            );
        }
    }
}
