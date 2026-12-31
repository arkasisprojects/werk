namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkDiffViewer
{
    private readonly partial record struct DiffEntry(
        DiffKind Kind,
        int? OldNumber,
        int? NewNumber,
        string OldLine,
        string NewLine
    );
}
