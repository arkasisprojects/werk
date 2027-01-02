namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkChatMessageList
{
    private sealed partial record class ChatEntry
    {
        public bool IsDateHeader { get; init; }
        public string? DateText { get; init; }
        public WkCommentItem? Message { get; init; }
        public bool IsGroupedWithPrevious { get; init; }
    }
}
