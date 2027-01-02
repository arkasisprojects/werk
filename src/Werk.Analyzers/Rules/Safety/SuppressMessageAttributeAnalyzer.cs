using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Safety;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class SuppressMessageAttributeAnalyzer : WerkAnalyzer
{
    private const string SuppressMessageMetadataName =
        "System.Diagnostics.CodeAnalysis.SuppressMessageAttribute";
    private const string JustificationArgumentName = "Justification";
    private const string CheckIdParameterName = "checkId";
    private const string PendingJustificationValue = "<Pending>";
    private const string CompilerIdPrefix = "CS";
    private const string TrimIdPrefix = "IL";
    private const char TrimWarningSeries = '2';
    private const char AotWarningSeries = '3';
    private const int TrimIdLength = 6;
    private const char CheckIdColonSeparator = ':';
    private const int MinimumSuppressMessageArgumentCount = 2;
    private const int CheckIdPositionalIndex = 1;

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.SuppressMessageAttribute,
        title: "[SuppressMessage] must specify a suppressible bare diagnostic ID and a non-empty Justification",
        messageFormat: "{0}",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Requires [SuppressMessage] attributes to specify a bare analyzer diagnostic ID (without ': Title') and a non-empty Justification, and forbids compiler (CS) and trim or Native AOT (IL2, IL3) IDs that [SuppressMessage] cannot suppress."
    );

    private protected override DiagnosticDescriptor Rule => _rule;

    private protected override void Register(CompilationStartAnalysisContext context)
    {
        if (
            context.Compilation.GetTypeByMetadataName(SuppressMessageMetadataName) is
            { } suppressMessageSymbol
        )
        {
            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, suppressMessageSymbol),
                SyntaxKind.Attribute
            );
        }
    }

    private static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol suppressMessageSymbol
    )
    {
        if (
            context.Node is not AttributeSyntax attribute
            || context
                .SemanticModel.GetSymbolInfo(attribute, context.CancellationToken)
                .Symbol?.ContainingType
                is not INamedTypeSymbol attributeType
            || !SymbolEqualityComparer.Default.Equals(attributeType, suppressMessageSymbol)
        )
        {
            return;
        }

        SeparatedSyntaxList<AttributeArgumentSyntax>? arguments = attribute.ArgumentList?.Arguments;
        if (arguments is null || arguments.Value.Count < MinimumSuppressMessageArgumentCount)
        {
            return;
        }

        AttributeArgumentSyntax? checkIdArg = null;
        AttributeArgumentSyntax? justificationArg = null;

        for (int i = 0; i < arguments.Value.Count; i++)
        {
            AttributeArgumentSyntax arg = arguments.Value[i];
            string? argName = arg.NameEquals?.Name.Identifier.ValueText
                ?? arg.NameColon?.Name.Identifier.ValueText;

            if (string.Equals(argName, JustificationArgumentName, StringComparison.Ordinal))
            {
                justificationArg = arg;
            }
            else if (
                string.Equals(argName, CheckIdParameterName, StringComparison.Ordinal)
                || (argName is null && i == CheckIdPositionalIndex)
            )
            {
                checkIdArg = arg;
            }
        }

        if (checkIdArg is not null)
        {
            Optional<object?> constantCheckId = context.SemanticModel.GetConstantValue(
                checkIdArg.Expression,
                context.CancellationToken
            );

            if (constantCheckId.HasValue)
            {
                if (
                    constantCheckId.Value is not string checkId
                    || string.IsNullOrWhiteSpace(checkId)
                )
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            _rule,
                            checkIdArg.GetLocation(),
                            "[SuppressMessage] checkId must be a non-empty diagnostic ID."
                        )
                    );
                }
                else
                {
                    int colonIndex = checkId.IndexOf(CheckIdColonSeparator);
                    string bareId = (
                        colonIndex >= 0 ? checkId.Substring(0, colonIndex) : checkId
                    ).Trim();

                    if (IsCompilerId(bareId))
                    {
                        context.ReportDiagnostic(
                            Diagnostic.Create(
                                _rule,
                                checkIdArg.GetLocation(),
                                $"[SuppressMessage] cannot suppress compiler diagnostic '{bareId}'; fix the code or add '{bareId}' to <NoWarn> in the project file."
                            )
                        );
                    }
                    else if (IsTrimOrAotId(bareId))
                    {
                        context.ReportDiagnostic(
                            Diagnostic.Create(
                                _rule,
                                checkIdArg.GetLocation(),
                                $"[SuppressMessage] cannot suppress trim or Native AOT diagnostic '{bareId}' because the attribute is removed before publish; fix the code."
                            )
                        );
                    }
                    else if (colonIndex >= 0)
                    {
                        context.ReportDiagnostic(
                            Diagnostic.Create(
                                _rule,
                                checkIdArg.GetLocation(),
                                $"[SuppressMessage] checkId '{checkId}' must be a bare diagnostic ID ('{bareId}') without a rule title or colon."
                            )
                        );
                    }
                }
            }
        }

        if (justificationArg is null)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    attribute.GetLocation(),
                    "[SuppressMessage] must include a non-empty 'Justification = \"...\"' explaining why the rule is suppressed."
                )
            );
            return;
        }

        Optional<object?> constantJustification = context.SemanticModel.GetConstantValue(
            justificationArg.Expression,
            context.CancellationToken
        );

        if (
            constantJustification.HasValue
            && (
                constantJustification.Value is not string justification
                || string.IsNullOrWhiteSpace(justification)
                || string.Equals(
                    justification.Trim(),
                    PendingJustificationValue,
                    StringComparison.OrdinalIgnoreCase
                )
            )
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    justificationArg.GetLocation(),
                    "[SuppressMessage] 'Justification' must contain a meaningful technical explanation and cannot be empty or '<Pending>'."
                )
            );
        }
    }

    private static bool IsCompilerId(string id)
    {
        return id.Length > CompilerIdPrefix.Length
            && id.StartsWith(CompilerIdPrefix, StringComparison.OrdinalIgnoreCase)
            && AreAsciiDigits(id, CompilerIdPrefix.Length);
    }

    private static bool IsTrimOrAotId(string id)
    {
        return id.Length == TrimIdLength
            && id.StartsWith(TrimIdPrefix, StringComparison.OrdinalIgnoreCase)
            && id[TrimIdPrefix.Length] is TrimWarningSeries or AotWarningSeries
            && AreAsciiDigits(id, TrimIdPrefix.Length);
    }

    private static bool AreAsciiDigits(string value, int startIndex)
    {
        for (int i = startIndex; i < value.Length; i++)
        {
            if (value[i] is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }
}
