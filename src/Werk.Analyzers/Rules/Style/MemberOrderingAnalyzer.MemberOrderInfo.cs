using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Werk.Analyzers.Rules.Style;

public sealed partial class MemberOrderingAnalyzer
{
    private partial struct MemberOrderInfo
    {
        public MemberDeclarationSyntax? Declaration { get; set; }
        public MemberCategory Category { get; set; }
        public MemberSubCategory SubCategory { get; set; }
        public MemberVisibility Visibility { get; set; }
    }
}
