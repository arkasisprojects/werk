using System;
using System.Globalization;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Centralized default UI labels, placeholders, accessibility descriptions, and format templates for Werk.UI.Maui controls.
/// Replace <see cref="Current"/> directly or pass an instance to <c>UseWerkUI(strings)</c> to localize built-in control text.
/// </summary>
public sealed partial record WkUIStrings
{
    /// <summary>Gets or sets the active <see cref="WkUIStrings"/> instance read by built-in controls.</summary>
    public static WkUIStrings Current { get; set; } = new();

    /// <summary>Gets the confirmation label (default: <c>"OK"</c>).</summary>
    public string Ok { get; init; } = "OK";

    /// <summary>Gets the cancel action label (default: <c>"Cancel"</c>).</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>Gets the save action label (default: <c>"Save"</c>).</summary>
    public string Save { get; init; } = "Save";

    /// <summary>Gets the close action label (default: <c>"Close"</c>).</summary>
    public string Close { get; init; } = "Close";

    /// <summary>Gets the clear action label (default: <c>"Clear"</c>).</summary>
    public string Clear { get; init; } = "Clear";

    /// <summary>Gets the confirm action label (default: <c>"Confirm"</c>).</summary>
    public string Confirm { get; init; } = "Confirm";

    /// <summary>Gets the dismiss action label (default: <c>"Dismiss"</c>).</summary>
    public string Dismiss { get; init; } = "Dismiss";

    /// <summary>Gets the back navigation label (default: <c>"Back"</c>).</summary>
    public string Back { get; init; } = "Back";

    /// <summary>Gets the next navigation label (default: <c>"Next"</c>).</summary>
    public string Next { get; init; } = "Next";

    /// <summary>Gets the finish action label (default: <c>"Finish"</c>).</summary>
    public string Finish { get; init; } = "Finish";

    /// <summary>Gets the overflow menu accessibility label (default: <c>"More options"</c>).</summary>
    public string MoreOptions { get; init; } = "More options";

    /// <summary>Gets the loading state label (default: <c>"Loading"</c>).</summary>
    public string Loading { get; init; } = "Loading";

    /// <summary>Gets the selected state accessibility text (default: <c>"selected"</c>).</summary>
    public string Selected { get; init; } = "selected";

    /// <summary>Gets the expanded state accessibility text (default: <c>"expanded"</c>).</summary>
    public string Expanded { get; init; } = "expanded";

    /// <summary>Gets the collapsed state accessibility text (default: <c>"collapsed"</c>).</summary>
    public string Collapsed { get; init; } = "collapsed";

    /// <summary>Gets the placeholder text for search inputs (default: <c>"Search..."</c>).</summary>
    public string SearchPlaceholder { get; init; } = "Search...";

    /// <summary>Gets the placeholder text for sort selectors (default: <c>"Sort"</c>).</summary>
    public string SortPlaceholder { get; init; } = "Sort";

    /// <summary>Gets the placeholder text for inline edit fields (default: <c>"Click to edit"</c>).</summary>
    public string InlineEditPlaceholder { get; init; } = "Click to edit";

    /// <summary>Gets the placeholder text for tag inputs (default: <c>"Add tag..."</c>).</summary>
    public string TagInputPlaceholder { get; init; } = "Add tag...";

    /// <summary>Gets the placeholder text for file pickers (default: <c>"Select files"</c>).</summary>
    public string FilePickerPlaceholder { get; init; } = "Select files";

    /// <summary>Gets the placeholder text for command palette search (default: <c>"Type a command or search..."</c>).</summary>
    public string CommandPalettePlaceholder { get; init; } = "Type a command or search...";

    /// <summary>Gets the empty-filter message (default: <c>"No matches found"</c>).</summary>
    public string NoMatchesFound { get; init; } = "No matches found";

    /// <summary>Gets the empty command-palette message (default: <c>"No matching commands."</c>).</summary>
    public string NoMatchingCommands { get; init; } = "No matching commands.";

    /// <summary>Gets the heading text for validation summaries (default: <c>"Please fix the following issues:"</c>).</summary>
    public string ValidationSummaryTitle { get; init; } = "Please fix the following issues:";

    /// <summary>Gets the validation message for invalid hexadecimal colors (default: <c>"Invalid hex color"</c>).</summary>
    public string InvalidHexColor { get; init; } = "Invalid hex color";

    /// <summary>Gets the composite format string for pagination summaries where <c>{0}</c> is the current page and <c>{1}</c> is total pages (default: <c>"Page {0} of {1}"</c>).</summary>
    public string PageSummaryFormat { get; init; } = "Page {0} of {1}";

    /// <summary>Gets the composite format string for page button labels where <c>{0}</c> is the page number (default: <c>"Page {0}"</c>).</summary>
    public string PageItemFormat { get; init; } = "Page {0}";

    /// <summary>Gets the composite format string for the current page button label where <c>{0}</c> is the page number (default: <c>"Page {0}, current"</c>).</summary>
    public string PageCurrentFormat { get; init; } = "Page {0}, current";

    /// <summary>Gets the accessibility label for navigating to the first page (default: <c>"First page"</c>).</summary>
    public string FirstPage { get; init; } = "First page";

    /// <summary>Gets the accessibility label for navigating to the previous page (default: <c>"Previous page"</c>).</summary>
    public string PreviousPage { get; init; } = "Previous page";

    /// <summary>Gets the accessibility label for navigating to the next page (default: <c>"Next page"</c>).</summary>
    public string NextPage { get; init; } = "Next page";

    /// <summary>Gets the accessibility label for navigating to the last page (default: <c>"Last page"</c>).</summary>
    public string LastPage { get; init; } = "Last page";

    /// <summary>Gets the accessibility label for decrement actions (default: <c>"Decrease"</c>).</summary>
    public string Decrease { get; init; } = "Decrease";

    /// <summary>Gets the accessibility label for increment actions (default: <c>"Increase"</c>).</summary>
    public string Increase { get; init; } = "Increase";

    /// <summary>Gets the accessibility label for clearing a search field (default: <c>"Clear search"</c>).</summary>
    public string ClearSearch { get; init; } = "Clear search";

    /// <summary>Gets the accessibility label for toggling option lists (default: <c>"Toggle options"</c>).</summary>
    public string ToggleOptions { get; init; } = "Toggle options";

    /// <summary>Gets the accessibility label for adding a tag (default: <c>"Add tag"</c>).</summary>
    public string AddTag { get; init; } = "Add tag";

    /// <summary>Gets the accessibility label for revealing a password (default: <c>"Show password"</c>).</summary>
    public string ShowPassword { get; init; } = "Show password";

    /// <summary>Gets the accessibility label for masking a password (default: <c>"Hide password"</c>).</summary>
    public string HidePassword { get; init; } = "Hide password";

    /// <summary>Gets the accessibility label for copying a code block (default: <c>"Copy code"</c>).</summary>
    public string CopyCode { get; init; } = "Copy code";

    /// <summary>Gets the composite format string for copy actions where <c>{0}</c> is the item label (default: <c>"Copy {0}"</c>).</summary>
    public string CopyItemFormat { get; init; } = "Copy {0}";

    /// <summary>Gets the composite format string for remove actions where <c>{0}</c> is the item label (default: <c>"Remove {0}"</c>).</summary>
    public string RemoveItemFormat { get; init; } = "Remove {0}";

    /// <summary>Gets the composite format string for expand actions where <c>{0}</c> is the item label (default: <c>"Expand {0}"</c>).</summary>
    public string ExpandItemFormat { get; init; } = "Expand {0}";

    /// <summary>Gets the composite format string for collapse actions where <c>{0}</c> is the item label (default: <c>"Collapse {0}"</c>).</summary>
    public string CollapseItemFormat { get; init; } = "Collapse {0}";

    /// <summary>Gets the accessibility label for selecting all rows (default: <c>"Select all rows"</c>).</summary>
    public string SelectAllRows { get; init; } = "Select all rows";

    /// <summary>Gets the accessibility label for selecting a single row (default: <c>"Select row"</c>).</summary>
    public string SelectRow { get; init; } = "Select row";

    /// <summary>Gets the composite format string for ascending sort announcements where <c>{0}</c> is the column header (default: <c>"{0}, sorted ascending"</c>).</summary>
    public string SortedAscendingFormat { get; init; } = "{0}, sorted ascending";

    /// <summary>Gets the composite format string for descending sort announcements where <c>{0}</c> is the column header (default: <c>"{0}, sorted descending"</c>).</summary>
    public string SortedDescendingFormat { get; init; } = "{0}, sorted descending";

    /// <summary>Gets the composite format string for step progress where <c>{0}</c> is the current step and <c>{1}</c> is total steps (default: <c>"Step {0} of {1}"</c>).</summary>
    public string StepOfFormat { get; init; } = "Step {0} of {1}";

    /// <summary>Gets the accessibility label for completed steps (default: <c>"completed"</c>).</summary>
    public string StepCompleted { get; init; } = "completed";

    /// <summary>Gets the accessibility label for the active step (default: <c>"current"</c>).</summary>
    public string StepCurrent { get; init; } = "current";

    /// <summary>Gets the accessibility label for future steps (default: <c>"upcoming"</c>).</summary>
    public string StepUpcoming { get; init; } = "upcoming";

    /// <summary>Gets the composite format string for OTP entry announcements where <c>{0}</c> is entered characters and <c>{1}</c> is total length (default: <c>"{0} of {1} characters"</c>).</summary>
    public string OtpCharactersFormat { get; init; } = "{0} of {1} characters";

    /// <summary>Gets the composite format string for ratings where <c>{0}</c> is the value and <c>{1}</c> is the maximum rating (default: <c>"{0} out of {1}"</c>).</summary>
    public string RatingOutOfFormat { get; init; } = "{0} out of {1}";

    /// <summary>Gets the accessibility label for zooming out (default: <c>"Zoom out"</c>).</summary>
    public string ZoomOut { get; init; } = "Zoom out";

    /// <summary>Gets the accessibility label for zooming in (default: <c>"Zoom in"</c>).</summary>
    public string ZoomIn { get; init; } = "Zoom in";

    /// <summary>Gets the accessibility label for resetting zoom (default: <c>"Reset zoom"</c>).</summary>
    public string ResetZoom { get; init; } = "Reset zoom";

    /// <summary>Gets the label for hours fields (default: <c>"Hours"</c>).</summary>
    public string Hours { get; init; } = "Hours";

    /// <summary>Gets the label for minutes fields (default: <c>"Minutes"</c>).</summary>
    public string Minutes { get; init; } = "Minutes";

    /// <summary>Gets the accessibility label for incrementing the hour (default: <c>"Increase hour"</c>).</summary>
    public string IncreaseHour { get; init; } = "Increase hour";

    /// <summary>Gets the accessibility label for decrementing the hour (default: <c>"Decrease hour"</c>).</summary>
    public string DecreaseHour { get; init; } = "Decrease hour";

    /// <summary>Gets the accessibility label for incrementing the minute (default: <c>"Increase minute"</c>).</summary>
    public string IncreaseMinute { get; init; } = "Increase minute";

    /// <summary>Gets the accessibility label for decrementing the minute (default: <c>"Decrease minute"</c>).</summary>
    public string DecreaseMinute { get; init; } = "Decrease minute";

    /// <summary>Gets the ante meridiem indicator label (default: <c>"AM"</c>).</summary>
    public string Am { get; init; } = "AM";

    /// <summary>Gets the post meridiem indicator label (default: <c>"PM"</c>).</summary>
    public string Pm { get; init; } = "PM";

    /// <summary>Gets the accessibility label for navigating to the previous month (default: <c>"Previous month"</c>).</summary>
    public string PreviousMonth { get; init; } = "Previous month";

    /// <summary>Gets the accessibility label for navigating to the next month (default: <c>"Next month"</c>).</summary>
    public string NextMonth { get; init; } = "Next month";

    /// <summary>Gets the accessibility label for navigating to previous years (default: <c>"Previous years"</c>).</summary>
    public string PreviousYears { get; init; } = "Previous years";

    /// <summary>Gets the accessibility label for navigating to subsequent years (default: <c>"Next years"</c>).</summary>
    public string NextYears { get; init; } = "Next years";

    /// <summary>Gets the composite format string for switching a calendar to year view where <c>{0}</c> is the current heading (default: <c>"{0}, switch to year view"</c>).</summary>
    public string SwitchToYearViewFormat { get; init; } = "{0}, switch to year view";

    /// <summary>Gets the composite format string for switching a calendar to day view where <c>{0}</c> is the current heading (default: <c>"{0}, switch to day view"</c>).</summary>
    public string SwitchToDayViewFormat { get; init; } = "{0}, switch to day view";

    /// <summary>Gets the label for selecting all items (default: <c>"Select all"</c>).</summary>
    public string SelectAll { get; init; } = "Select all";

    /// <summary>Gets the accessibility label for moving an item up (default: <c>"Move up"</c>).</summary>
    public string MoveUp { get; init; } = "Move up";

    /// <summary>Gets the accessibility label for moving an item down (default: <c>"Move down"</c>).</summary>
    public string MoveDown { get; init; } = "Move down";

    /// <summary>Gets the accessibility label for reorder drag handles (default: <c>"Drag to reorder"</c>).</summary>
    public string DragToReorder { get; init; } = "Drag to reorder";

    /// <summary>Gets the heading label for available items in transfer lists (default: <c>"Available"</c>).</summary>
    public string Available { get; init; } = "Available";

    /// <summary>Gets the heading label for selected items in transfer lists (default: <c>"Selected"</c>).</summary>
    public string SelectedItems { get; init; } = "Selected";

    /// <summary>Gets the accessibility label for transferring selected items right (default: <c>"Move selected right"</c>).</summary>
    public string MoveRight { get; init; } = "Move selected right";

    /// <summary>Gets the accessibility label for transferring selected items left (default: <c>"Move selected left"</c>).</summary>
    public string MoveLeft { get; init; } = "Move selected left";

    /// <summary>Gets the accessibility label for transferring all items right (default: <c>"Move all right"</c>).</summary>
    public string MoveAllRight { get; init; } = "Move all right";

    /// <summary>Gets the accessibility label for transferring all items left (default: <c>"Move all left"</c>).</summary>
    public string MoveAllLeft { get; init; } = "Move all left";

    /// <summary>Gets the label for date inputs or columns (default: <c>"Date"</c>).</summary>
    public string Date { get; init; } = "Date";

    /// <summary>Gets the label for time inputs or columns (default: <c>"Time"</c>).</summary>
    public string Time { get; init; } = "Time";

    /// <summary>Gets the composite format string for overflow avatar counts where <c>{0}</c> is the hidden count (default: <c>"+{0}"</c>).</summary>
    public string MoreAvatarsFormat { get; init; } = "+{0}";

    /// <summary>Gets the default accessibility label for tooltips (default: <c>"Tooltip"</c>).</summary>
    public string Tooltip { get; init; } = "Tooltip";

    /// <summary>Gets the empty-state label when no data is available (default: <c>"No data"</c>).</summary>
    public string NoData { get; init; } = "No data";

    /// <summary>Gets the unified diff mode label (default: <c>"Unified"</c>).</summary>
    public string Unified { get; init; } = "Unified";

    /// <summary>Gets the side-by-side diff mode label (default: <c>"Side by side"</c>).</summary>
    public string SideBySide { get; init; } = "Side by side";

    /// <summary>Gets the empty diff message (default: <c>"No differences"</c>).</summary>
    public string NoDifferences { get; init; } = "No differences";

    /// <summary>Gets the validation message for invalid JSON content (default: <c>"Invalid JSON"</c>).</summary>
    public string InvalidJson { get; init; } = "Invalid JSON";

    /// <summary>Gets the action label for expanding all sections or nodes (default: <c>"Expand all"</c>).</summary>
    public string ExpandAll { get; init; } = "Expand all";

    /// <summary>Gets the action label for collapsing all sections or nodes (default: <c>"Collapse all"</c>).</summary>
    public string CollapseAll { get; init; } = "Collapse all";

    /// <summary>Gets the label representing the current day (default: <c>"Today"</c>).</summary>
    public string Today { get; init; } = "Today";

    /// <summary>Gets the empty-state message for calendar event lists (default: <c>"No events"</c>).</summary>
    public string NoEvents { get; init; } = "No events";

    /// <summary>Gets the placeholder text for property-grid filter inputs (default: <c>"Filter properties..."</c>).</summary>
    public string FilterPropertiesPlaceholder { get; init; } = "Filter properties...";

    /// <summary>Gets the label for moving a board item to another column (default: <c>"Move to column"</c>).</summary>
    public string MoveToColumn { get; init; } = "Move to column";

    /// <summary>Gets the skip action label (default: <c>"Skip"</c>).</summary>
    public string Skip { get; init; } = "Skip";

    /// <summary>Gets the compact step progress format string where <c>{0}</c> is the current step and <c>{1}</c> is total steps (default: <c>"{0} / {1}"</c>).</summary>
    public string StepProgressFormat { get; init; } = "{0} / {1}";

    /// <summary>Gets the label for days units (default: <c>"Days"</c>).</summary>
    public string Days { get; init; } = "Days";

    /// <summary>Gets the label for seconds units (default: <c>"Seconds"</c>).</summary>
    public string Seconds { get; init; } = "Seconds";

    /// <summary>Gets the weak password strength label (default: <c>"Weak"</c>).</summary>
    public string PasswordWeak { get; init; } = "Weak";

    /// <summary>Gets the fair password strength label (default: <c>"Fair"</c>).</summary>
    public string PasswordFair { get; init; } = "Fair";

    /// <summary>Gets the good password strength label (default: <c>"Good"</c>).</summary>
    public string PasswordGood { get; init; } = "Good";

    /// <summary>Gets the strong password strength label (default: <c>"Strong"</c>).</summary>
    public string PasswordStrong { get; init; } = "Strong";

    /// <summary>Gets the composite format string for minimum password length rules where <c>{0}</c> is the character count (default: <c>"At least {0} characters"</c>).</summary>
    public string RuleMinLengthFormat { get; init; } = "At least {0} characters";

    /// <summary>Gets the password rule label requiring an uppercase letter (default: <c>"Uppercase letter"</c>).</summary>
    public string RuleUppercase { get; init; } = "Uppercase letter";

    /// <summary>Gets the password rule label requiring a lowercase letter (default: <c>"Lowercase letter"</c>).</summary>
    public string RuleLowercase { get; init; } = "Lowercase letter";

    /// <summary>Gets the password rule label requiring a numeric digit (default: <c>"Number"</c>).</summary>
    public string RuleDigit { get; init; } = "Number";

    /// <summary>Gets the password rule label requiring a symbol character (default: <c>"Symbol"</c>).</summary>
    public string RuleSymbol { get; init; } = "Symbol";

    /// <summary>Gets the before comparison label (default: <c>"Before"</c>).</summary>
    public string Before { get; init; } = "Before";

    /// <summary>Gets the after comparison label (default: <c>"After"</c>).</summary>
    public string After { get; init; } = "After";

    /// <summary>Gets the accessibility label for scrolling back to the top (default: <c>"Back to top"</c>).</summary>
    public string BackToTop { get; init; } = "Back to top";

    /// <summary>Gets the accessibility label for displaying the previous image (default: <c>"Previous image"</c>).</summary>
    public string PreviousImage { get; init; } = "Previous image";

    /// <summary>Gets the accessibility label for displaying the next image (default: <c>"Next image"</c>).</summary>
    public string NextImage { get; init; } = "Next image";

    /// <summary>Gets the accessibility label for required field indicators (default: <c>"Required"</c>).</summary>
    public string Required { get; init; } = "Required";

    /// <summary>Gets the accessibility label for field information buttons (default: <c>"Field information"</c>).</summary>
    public string LabelInfo { get; init; } = "Field information";

    /// <summary>Gets the placeholder text for table filter inputs (default: <c>"Filter rows..."</c>).</summary>
    public string FilterTablePlaceholder { get; init; } = "Filter rows...";

    /// <summary>Gets the placeholder text for message composers (default: <c>"Write a message..."</c>).</summary>
    public string TypeMessagePlaceholder { get; init; } = "Write a message...";

    /// <summary>Gets the send action label (default: <c>"Send"</c>).</summary>
    public string Send { get; init; } = "Send";

    /// <summary>Gets the accessibility label for attaching files (default: <c>"Attach file"</c>).</summary>
    public string AttachFile { get; init; } = "Attach file";

    /// <summary>Gets the empty-state message for comment threads (default: <c>"No comments yet"</c>).</summary>
    public string NoComments { get; init; } = "No comments yet";

    /// <summary>Gets the day calendar view label (default: <c>"Day"</c>).</summary>
    public string Day { get; init; } = "Day";

    /// <summary>Gets the work-week calendar view label (default: <c>"Work week"</c>).</summary>
    public string WorkWeek { get; init; } = "Work week";

    /// <summary>Gets the week calendar view label (default: <c>"Week"</c>).</summary>
    public string Week { get; init; } = "Week";

    /// <summary>Gets the accessibility label for clearing an input control (default: <c>"Clear input"</c>).</summary>
    public string ClearInput { get; init; } = "Clear input";

    /// <summary>Gets the accessibility label for backspace actions (default: <c>"Backspace"</c>).</summary>
    public string Backspace { get; init; } = "Backspace";

    /// <summary>Gets the legend label for lower values (default: <c>"Less"</c>).</summary>
    public string Less { get; init; } = "Less";

    /// <summary>Gets the legend label for higher values (default: <c>"More"</c>).</summary>
    public string More { get; init; } = "More";

    /// <summary>Gets the placeholder text for searchable option pickers (default: <c>"Search or select..."</c>).</summary>
    public string AddOptionPlaceholder { get; init; } = "Search or select...";

    /// <summary>Gets the label representing the previous day (default: <c>"Yesterday"</c>).</summary>
    public string Yesterday { get; init; } = "Yesterday";

    /// <summary>Gets the action label for loading earlier chat messages (default: <c>"Load older messages"</c>).</summary>
    public string LoadOlderMessages { get; init; } = "Load older messages";

    /// <summary>Gets the action label for scrolling to the latest message (default: <c>"Jump to latest"</c>).</summary>
    public string JumpToLatest { get; init; } = "Jump to latest";

    /// <summary>Gets the composite format string for reply banners where <c>{0}</c> is the sender or target label (default: <c>"Replying to {0}"</c>).</summary>
    public string ReplyingToFormat { get; init; } = "Replying to {0}";

    /// <summary>Gets the accessibility label for cancelling a reply (default: <c>"Cancel reply"</c>).</summary>
    public string CancelReply { get; init; } = "Cancel reply";

    /// <summary>Gets the reply action label (default: <c>"Reply"</c>).</summary>
    public string Reply { get; init; } = "Reply";

    /// <summary>Gets the empty-state message for chat timelines (default: <c>"No messages yet"</c>).</summary>
    public string NoMessages { get; init; } = "No messages yet";

    /// <summary>Gets the composite format string for typing indicators where <c>{0}</c> is the participant name (default: <c>"{0} is typing"</c>).</summary>
    public string TypingFormat { get; init; } = "{0} is typing";

    /// <summary>Gets the fallback typing indicator label when no participant name is supplied (default: <c>"Typing"</c>).</summary>
    public string TypingDefault { get; init; } = "Typing";

    /// <summary>Gets the empty-state message for attachment lists (default: <c>"No attachments"</c>).</summary>
    public string NoAttachments { get; init; } = "No attachments";

    /// <summary>Gets the download action label (default: <c>"Download"</c>).</summary>
    public string Download { get; init; } = "Download";

    /// <summary>Gets the open action label (default: <c>"Open"</c>).</summary>
    public string Open { get; init; } = "Open";

    /// <summary>Gets the composite format string for overflow image counts where <c>{0}</c> is the hidden count (default: <c>"+{0}"</c>).</summary>
    public string MoreImagesFormat { get; init; } = "+{0}";

    /// <summary>Gets the empty-state message for task lists (default: <c>"No tasks"</c>).</summary>
    public string NoTasks { get; init; } = "No tasks";

    /// <summary>
    /// Formats <paramref name="template"/> with <paramref name="args"/> using <see cref="CultureInfo.CurrentCulture"/>, falling back to <paramref name="fallbackTemplate"/> when <paramref name="template"/> is null, empty, or invalid.
    /// </summary>
    /// <param name="template">Primary composite format template to apply.</param>
    /// <param name="fallbackTemplate">Fallback composite format template used when <paramref name="template"/> is null, empty, or throws <see cref="FormatException"/>.</param>
    /// <param name="args">Arguments substituted into the format placeholders.</param>
    /// <returns>The formatted string.</returns>
    public static string Format(
        string? template,
        string fallbackTemplate,
        params ReadOnlySpan<object?> args
    )
    {
        string pattern = string.IsNullOrEmpty(template) ? fallbackTemplate : template;
        try
        {
            return string.Format(CultureInfo.CurrentCulture, pattern, args);
        }
        catch (FormatException)
        {
            return string.Format(CultureInfo.CurrentCulture, fallbackTemplate, args);
        }
    }

    /// <summary>
    /// Formats <paramref name="template"/> with <paramref name="args"/> using <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    /// <param name="template">Composite format template to apply.</param>
    /// <param name="args">Arguments substituted into the format placeholders.</param>
    /// <returns>The formatted string.</returns>
    /// <exception cref="FormatException">Thrown when <paramref name="template"/> is not a valid composite format string for <paramref name="args"/>.</exception>
    public static string Format(string template, params ReadOnlySpan<object?> args)
    {
        return Format(template, template, args);
    }
}
