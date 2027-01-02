using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Maui;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class AotBindingAnalyzer : WerkAnalyzer
{
    private const string BindPrefix = "Bind";
    private const string BindMethodName = "Bind";
    private const string SetBindingMethodName = "SetBinding";
    private const string BindingMetadataName = "Microsoft.Maui.Controls.Binding";
    private const string BindingBaseMetadataName = "Microsoft.Maui.Controls.BindingBase";
    private const string MauiBindableObjectExtensionsMetadataName =
        "Microsoft.Maui.Controls.BindableObjectExtensions";
    private const string MarkupBindableObjectExtensionsMetadataName =
        "CommunityToolkit.Maui.Markup.BindableObjectExtensions";

    private static readonly string[] _forbiddenMarkupTypeNames =
    [
        "CommunityToolkit.Maui.Markup.TypedBindingExtensions",
        "CommunityToolkit.Maui.Markup.StringGesturesExtensions",
        "CommunityToolkit.Maui.Markup.TypedGesturesExtensions",
    ];

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.AotBinding,
        title: "UI data bindings must use Native AOT-safe source-generated bindings",
        messageFormat: "Binding call '{0}' uses runtime reflection or Expression.Compile() and is not Native AOT compatible; use '.Bind(property, Binding.Create(static (TSource vm) => ...))' instead",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Forbids reflection-based Binding constructors, string-path bindings, and expression-tree CommunityToolkit.Maui.Markup Bind overloads in favor of source-generated Binding.Create."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override bool IsEnabled(TriggerContext context)
    {
        return context.HasType(BindingMetadataName);
    }

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        Compilation compilation = context.Compilation;
        INamedTypeSymbol? bindingType = compilation.GetTypeByMetadataName(BindingMetadataName);
        INamedTypeSymbol? bindingBaseType = compilation.GetTypeByMetadataName(
            BindingBaseMetadataName
        );

        if (bindingType is null || bindingBaseType is null)
        {
            return;
        }

        INamedTypeSymbol? mauiExtensions = compilation.GetTypeByMetadataName(
            MauiBindableObjectExtensionsMetadataName
        );
        INamedTypeSymbol? markupExtensions = compilation.GetTypeByMetadataName(
            MarkupBindableObjectExtensionsMetadataName
        );

        HashSet<INamedTypeSymbol> forbiddenMarkupTypes = [with(SymbolEqualityComparer.Default)];
        foreach (string metadataName in _forbiddenMarkupTypeNames)
        {
            if (compilation.GetTypeByMetadataName(metadataName) is { } symbol)
            {
                _ = forbiddenMarkupTypes.Add(symbol);
            }
        }

        context.RegisterOperationAction(
            operationContext => AnalyzeObjectCreation(operationContext, bindingType),
            OperationKind.ObjectCreation
        );

        context.RegisterOperationAction(
            operationContext =>
                AnalyzeInvocation(
                    operationContext,
                    bindingBaseType,
                    mauiExtensions,
                    markupExtensions,
                    forbiddenMarkupTypes
                ),
            OperationKind.Invocation
        );
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        INamedTypeSymbol bindingType
    )
    {
        if (
            context.Operation is IObjectCreationOperation creation
            && SymbolEqualityComparer.Default.Equals(creation.Type, bindingType)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(_rule, creation.Syntax.GetLocation(), "new Binding(...)")
            );
        }
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol bindingBaseType,
        INamedTypeSymbol? mauiExtensions,
        INamedTypeSymbol? markupExtensions,
        HashSet<INamedTypeSymbol> forbiddenMarkupTypes
    )
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        IMethodSymbol originalMethod = invocation.TargetMethod.ReducedFrom
            ?? invocation.TargetMethod.OriginalDefinition;
        string methodName = originalMethod.Name;

        if (
            !methodName.StartsWith(BindPrefix, StringComparison.Ordinal)
            && !string.Equals(methodName, SetBindingMethodName, StringComparison.Ordinal)
        )
        {
            return;
        }

        if (originalMethod.ContainingType is not INamedTypeSymbol containingType)
        {
            return;
        }

        if (
            forbiddenMarkupTypes.Contains(containingType)
            || (
                markupExtensions is not null
                && SymbolEqualityComparer.Default.Equals(containingType, markupExtensions)
                && !IsSafeMarkupBindOverload(originalMethod, bindingBaseType)
            )
            || (
                mauiExtensions is not null
                && SymbolEqualityComparer.Default.Equals(containingType, mauiExtensions)
                && IsStringPathSetBinding(originalMethod)
            )
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    GetDiagnosticLocation(invocation.Syntax),
                    $"{containingType.Name}.{methodName}"
                )
            );
        }
    }

    private static bool IsSafeMarkupBindOverload(
        IMethodSymbol originalMethod,
        INamedTypeSymbol bindingBaseType
    )
    {
        return string.Equals(originalMethod.Name, BindMethodName, StringComparison.Ordinal)
            && originalMethod.Parameters.Length == 3
            && SymbolEqualityComparer.Default.Equals(
                originalMethod.Parameters[2].Type,
                bindingBaseType
            );
    }

    private static bool IsStringPathSetBinding(IMethodSymbol originalMethod)
    {
        return string.Equals(originalMethod.Name, SetBindingMethodName, StringComparison.Ordinal)
            && originalMethod.Parameters.Length >= 3
            && originalMethod.Parameters[2].Type.SpecialType == SpecialType.System_String;
    }

    private static Location GetDiagnosticLocation(SyntaxNode syntax)
    {
        return syntax switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccess } =>
                memberAccess.Name.GetLocation(),
            InvocationExpressionSyntax
            {
                Expression: MemberBindingExpressionSyntax memberBinding,
            } => memberBinding.Name.GetLocation(),
            _ => syntax.GetLocation(),
        };
    }
}
