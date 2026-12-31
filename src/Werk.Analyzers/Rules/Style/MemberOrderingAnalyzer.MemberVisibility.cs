namespace Werk.Analyzers.Rules.Style;

public sealed partial class MemberOrderingAnalyzer
{
    private enum MemberVisibility
    {
        None = 0,
        Public,
        Internal,
        ProtectedInternal,
        Protected,
        PrivateProtected,
        Private,
        ExplicitInterface,
    }
}
