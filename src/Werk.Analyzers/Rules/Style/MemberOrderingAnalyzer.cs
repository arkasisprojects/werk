using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Werk.Analyzers.Common;

namespace Werk.Analyzers.Rules.Style;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class MemberOrderingAnalyzer : WerkAnalyzer
{
    private const string IndexerDisplayName = "this[]";
    private const string ExtensionBlockDisplayName = "extension";

    private static readonly DiagnosticDescriptor _rule = new(
        id: DiagnosticIds.MemberOrdering,
        title: "Type members must follow the canonical ordering",
        messageFormat: "Member '{0}' ({1}) must appear before '{2}' ({3})",
        category: DiagnosticCategories.Maintainability,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Orders type members top-to-bottom: fields (const, static readonly, readonly, mutable), constructors, finalizers, delegates/events, properties/indexers, and operators/methods."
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
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.ExtensionBlockDeclaration
        );
    }

    private static void AnalyzeTypeDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (
            context.IsDuplicateUnionDeclarationCallback()
            || context.Node is not TypeDeclarationSyntax typeDeclaration
        )
        {
            return;
        }

        SyntaxList<MemberDeclarationSyntax> members = typeDeclaration.Members;
        if (members.Count <= 1)
        {
            return;
        }

        bool isInterface = typeDeclaration is InterfaceDeclarationSyntax;
        MemberOrderInfo? previous = null;

        foreach (MemberDeclarationSyntax member in members)
        {
            MemberOrderInfo current = ClassifyMember(member, isInterface);
            if (current.Category == MemberCategory.None)
            {
                continue;
            }

            if (
                previous is { Declaration: { } prevDeclaration } prev
                && current.Declaration is { } currentDeclaration
                && IsOutOfOrder(current, prev)
            )
            {
                bool includeVisibility =
                    current.Category == prev.Category && current.Visibility != prev.Visibility;
                string currentLabel = FormatMemberLabel(
                    currentDeclaration,
                    current,
                    includeVisibility
                );
                string previousLabel = FormatMemberLabel(prevDeclaration, prev, includeVisibility);

                context.ReportDiagnostic(
                    Diagnostic.Create(
                        _rule,
                        GetMemberLocation(currentDeclaration),
                        GetMemberName(currentDeclaration),
                        currentLabel,
                        GetMemberName(prevDeclaration),
                        previousLabel
                    )
                );
            }
            else
            {
                previous = current;
            }
        }
    }

    private static bool IsOutOfOrder(MemberOrderInfo current, MemberOrderInfo previous)
    {
        return current.Category != previous.Category ? current.Category < previous.Category
            : current.Visibility != previous.Visibility ? current.Visibility < previous.Visibility
            : current.SubCategory < previous.SubCategory;
    }

    private static MemberOrderInfo ClassifyMember(MemberDeclarationSyntax member, bool isInterface)
    {
        switch (member)
        {
            case FieldDeclarationSyntax field:
            {
                if (field.Declaration.Variables.Count == 0)
                {
                    return default;
                }

                bool isConst = field.Modifiers.Any(SyntaxKind.ConstKeyword);
                bool isStatic = field.Modifiers.Any(SyntaxKind.StaticKeyword);
                bool isReadOnly = field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
                bool isStaticReadOnly = !isConst && isStatic && isReadOnly;

                return new()
                {
                    Declaration = field,
                    Category =
                        isConst ? MemberCategory.ConstField
                        : isStaticReadOnly ? MemberCategory.StaticReadOnlyField
                        : isReadOnly ? MemberCategory.ReadOnlyField
                        : MemberCategory.MutableField,
                    Visibility = GetVisibility(
                        field.Modifiers,
                        isExplicitInterface: false,
                        isInterface
                    ),
                };
            }
            case ConstructorDeclarationSyntax ctor:
            {
                bool isStatic = ctor.Modifiers.Any(SyntaxKind.StaticKeyword);
                return new()
                {
                    Declaration = ctor,
                    Category = isStatic
                        ? MemberCategory.StaticConstructor
                        : MemberCategory.Constructor,
                    Visibility = isStatic
                        ? MemberVisibility.None
                        : GetVisibility(
                            ctor.Modifiers,
                            isExplicitInterface: false,
                            isInterface: false
                        ),
                };
            }
            case DestructorDeclarationSyntax dtor:
            {
                return new()
                {
                    Declaration = dtor,
                    Category = MemberCategory.Finalizer,
                    Visibility = MemberVisibility.None,
                };
            }
            case DelegateDeclarationSyntax del:
            {
                return new()
                {
                    Declaration = del,
                    Category = MemberCategory.EventOrDelegate,
                    Visibility = GetVisibility(
                        del.Modifiers,
                        isExplicitInterface: false,
                        isInterface
                    ),
                };
            }
            case EventDeclarationSyntax evt:
            {
                return new()
                {
                    Declaration = evt,
                    Category = MemberCategory.EventOrDelegate,
                    Visibility = GetVisibility(
                        evt.Modifiers,
                        evt.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case EventFieldDeclarationSyntax evtField:
            {
                return evtField.Declaration.Variables.Count == 0
                    ? default
                    : new()
                    {
                        Declaration = evtField,
                        Category = MemberCategory.EventOrDelegate,
                        Visibility = GetVisibility(
                            evtField.Modifiers,
                            isExplicitInterface: false,
                            isInterface
                        ),
                    };
            }
            case PropertyDeclarationSyntax prop:
            {
                return new()
                {
                    Declaration = prop,
                    Category = MemberCategory.PropertyOrIndexer,
                    SubCategory = MemberSubCategory.Primary,
                    Visibility = GetVisibility(
                        prop.Modifiers,
                        prop.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case IndexerDeclarationSyntax indexer:
            {
                return new()
                {
                    Declaration = indexer,
                    Category = MemberCategory.PropertyOrIndexer,
                    SubCategory = MemberSubCategory.Secondary,
                    Visibility = GetVisibility(
                        indexer.Modifiers,
                        indexer.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case OperatorDeclarationSyntax op:
            {
                return new()
                {
                    Declaration = op,
                    Category = MemberCategory.OperatorOrMethod,
                    SubCategory = MemberSubCategory.Primary,
                    Visibility = GetVisibility(
                        op.Modifiers,
                        op.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case ConversionOperatorDeclarationSyntax convOp:
            {
                return new()
                {
                    Declaration = convOp,
                    Category = MemberCategory.OperatorOrMethod,
                    SubCategory = MemberSubCategory.Primary,
                    Visibility = GetVisibility(
                        convOp.Modifiers,
                        convOp.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case MethodDeclarationSyntax method:
            {
                return new()
                {
                    Declaration = method,
                    Category = MemberCategory.OperatorOrMethod,
                    SubCategory = MemberSubCategory.Secondary,
                    Visibility = GetVisibility(
                        method.Modifiers,
                        method.ExplicitInterfaceSpecifier is not null,
                        isInterface
                    ),
                };
            }
            case ExtensionBlockDeclarationSyntax extensionBlock:
            {
                return new()
                {
                    Declaration = extensionBlock,
                    Category = MemberCategory.OperatorOrMethod,
                    SubCategory = MemberSubCategory.Secondary,
                    Visibility = GetExtensionBlockVisibility(extensionBlock),
                };
            }
            default:
            {
                return default;
            }
        }
    }

    private static MemberVisibility GetExtensionBlockVisibility(
        ExtensionBlockDeclarationSyntax extensionBlock
    )
    {
        MemberVisibility bestVisibility = MemberVisibility.Private;

        foreach (MemberDeclarationSyntax member in extensionBlock.Members)
        {
            MemberVisibility visibility = GetVisibility(
                member.Modifiers,
                isExplicitInterface: false,
                isInterface: false
            );
            if (visibility < bestVisibility)
            {
                bestVisibility = visibility;
            }
        }

        return bestVisibility;
    }

    private static MemberVisibility GetVisibility(
        SyntaxTokenList modifiers,
        bool isExplicitInterface,
        bool isInterface
    )
    {
        if (isExplicitInterface)
        {
            return MemberVisibility.ExplicitInterface;
        }

        bool hasPublic = modifiers.Any(SyntaxKind.PublicKeyword);
        bool hasInternal = modifiers.Any(SyntaxKind.InternalKeyword);
        bool hasProtected = modifiers.Any(SyntaxKind.ProtectedKeyword);
        bool hasPrivate = modifiers.Any(SyntaxKind.PrivateKeyword);

        return hasPublic ? MemberVisibility.Public
            : hasProtected && hasInternal ? MemberVisibility.ProtectedInternal
            : hasInternal ? MemberVisibility.Internal
            : hasPrivate && hasProtected ? MemberVisibility.PrivateProtected
            : hasProtected ? MemberVisibility.Protected
            : hasPrivate ? MemberVisibility.Private
            : isInterface ? MemberVisibility.Public
            : MemberVisibility.Private;
    }

    private static string GetMemberName(MemberDeclarationSyntax member)
    {
        return member switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.ValueText,
            ConstructorDeclarationSyntax ctor => ctor.Identifier.ValueText,
            DestructorDeclarationSyntax dtor => $"~{dtor.Identifier.ValueText}",
            DelegateDeclarationSyntax del => del.Identifier.ValueText,
            EventDeclarationSyntax evt => evt.Identifier.ValueText,
            EventFieldDeclarationSyntax evtField => evtField
                .Declaration
                .Variables[0]
                .Identifier
                .ValueText,
            PropertyDeclarationSyntax prop => prop.Identifier.ValueText,
            IndexerDeclarationSyntax => IndexerDisplayName,
            OperatorDeclarationSyntax op => $"operator {op.OperatorToken.ValueText}",
            ConversionOperatorDeclarationSyntax convOp => $"operator {convOp.Type}",
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            ExtensionBlockDeclarationSyntax => ExtensionBlockDisplayName,
            _ => string.Empty,
        };
    }

    private static Location GetMemberLocation(MemberDeclarationSyntax member)
    {
        return member switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.GetLocation(),
            ConstructorDeclarationSyntax ctor => ctor.Identifier.GetLocation(),
            DestructorDeclarationSyntax dtor => dtor.Identifier.GetLocation(),
            DelegateDeclarationSyntax del => del.Identifier.GetLocation(),
            EventDeclarationSyntax evt => evt.Identifier.GetLocation(),
            EventFieldDeclarationSyntax evtField => evtField
                .Declaration.Variables[0]
                .Identifier.GetLocation(),
            PropertyDeclarationSyntax prop => prop.Identifier.GetLocation(),
            IndexerDeclarationSyntax indexer => indexer.ThisKeyword.GetLocation(),
            OperatorDeclarationSyntax op => op.OperatorToken.GetLocation(),
            ConversionOperatorDeclarationSyntax convOp => convOp.OperatorKeyword.GetLocation(),
            MethodDeclarationSyntax method => method.Identifier.GetLocation(),
            ExtensionBlockDeclarationSyntax extensionBlock => extensionBlock.Keyword.GetLocation(),
            _ => member.GetLocation(),
        };
    }

    private static string FormatMemberLabel(
        MemberDeclarationSyntax member,
        MemberOrderInfo info,
        bool includeVisibility
    )
    {
        string categoryLabel = GetCategoryLabel(member, info.Category);
        if (!includeVisibility)
        {
            return categoryLabel;
        }

        string visibilityLabel = GetVisibilityLabel(info.Visibility);
        return string.IsNullOrEmpty(visibilityLabel)
            ? categoryLabel
            : $"{visibilityLabel} {categoryLabel}";
    }

    private static string GetCategoryLabel(MemberDeclarationSyntax member, MemberCategory category)
    {
        return category switch
        {
            MemberCategory.ConstField => "const field",
            MemberCategory.StaticReadOnlyField => "static readonly field",
            MemberCategory.ReadOnlyField => "readonly field",
            MemberCategory.MutableField => "mutable field",
            MemberCategory.StaticConstructor => "static constructor",
            MemberCategory.Constructor => "constructor",
            MemberCategory.Finalizer => "finalizer",
            MemberCategory.EventOrDelegate => member is DelegateDeclarationSyntax
                ? "delegate"
                : "event",
            MemberCategory.PropertyOrIndexer => member is IndexerDeclarationSyntax
                ? "indexer"
                : "property",
            MemberCategory.OperatorOrMethod => member switch
            {
                MethodDeclarationSyntax => "method",
                ExtensionBlockDeclarationSyntax => "extension block",
                _ => "operator",
            },
            _ => string.Empty,
        };
    }

    private static string GetVisibilityLabel(MemberVisibility visibility)
    {
        return visibility switch
        {
            MemberVisibility.Public => "public",
            MemberVisibility.Internal => "internal",
            MemberVisibility.ProtectedInternal => "protected internal",
            MemberVisibility.Protected => "protected",
            MemberVisibility.PrivateProtected => "private protected",
            MemberVisibility.Private => "private",
            MemberVisibility.ExplicitInterface => "explicit interface",
            _ => string.Empty,
        };
    }
}
