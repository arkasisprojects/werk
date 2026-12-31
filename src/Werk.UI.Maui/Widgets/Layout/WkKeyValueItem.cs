using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Key-value row descriptor (label, value, optional glyph, badge, monospace formatting, and copy toggle) rendered by <see cref="WkKeyValueList"/>.
/// </summary>
public sealed partial record class WkKeyValueItem
{
    /// <summary>
    /// Gets the label displayed on the leading side of the row.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the value displayed on the trailing side of the row and copied when <see cref="IsCopyable"/> is <see langword="true"/>.
    /// </summary>
    public required string Value { get; init; }

    /// <summary>
    /// Gets the optional icon glyph displayed before <see cref="Label"/>.
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// Gets the optional badge text displayed before <see cref="Value"/>.
    /// </summary>
    public string? BadgeText { get; init; }

    /// <summary>
    /// Gets the visual tone applied to the badge when <see cref="BadgeText"/> is set. Defaults to <see cref="WkTone.Default"/>.
    /// </summary>
    public WkTone BadgeTone { get; init; } = WkTone.Default;

    /// <summary>
    /// Gets a value indicating whether <see cref="Value"/> renders using the monospace code text style.
    /// </summary>
    public bool IsMonospace { get; init; }

    /// <summary>
    /// Gets a value indicating whether a clipboard copy button is shown beside <see cref="Value"/>.
    /// </summary>
    public bool IsCopyable { get; init; }
}
