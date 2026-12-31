namespace Werk.Analyzers.Rules.Style;

public sealed partial class MemberOrderingAnalyzer
{
    private enum MemberCategory
    {
        None = 0,
        ConstField,
        StaticReadOnlyField,
        ReadOnlyField,
        MutableField,
        StaticConstructor,
        Constructor,
        Finalizer,
        EventOrDelegate,
        PropertyOrIndexer,
        OperatorOrMethod,
    }
}
