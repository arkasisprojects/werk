using System.Windows.Input;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Navigation segment descriptor (text, optional glyph, and command) rendered by <see cref="WkBreadcrumbs"/>.
/// </summary>
public sealed partial record class WkBreadcrumbItem(
    string Text,
    string? Glyph = null,
    ICommand? Command = null,
    object? CommandParameter = null
);
