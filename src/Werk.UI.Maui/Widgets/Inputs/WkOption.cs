using System;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Selectable option item with value, label, optional subtitle, glyph, and query matching shared by <see cref="WkRadioGroup"/>, <see cref="WkCheckBoxGroup"/>, <see cref="WkSelectField"/>, <see cref="WkComboBox"/>, <see cref="WkMultiComboBox"/>, and <see cref="WkMessageComposer"/>.
/// </summary>
public sealed partial record class WkOption
{
    /// <summary>
    /// Gets the programmatic identifier for this option.
    /// </summary>
    public required string Value { get; init; }

    /// <summary>
    /// Gets the primary display text for this option.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets optional secondary description text displayed beneath <see cref="Label"/>.
    /// </summary>
    public string? Subtitle { get; init; }

    /// <summary>
    /// Gets an optional Material Symbols glyph associated with this option.
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// Determines whether this option matches the specified search query.
    /// </summary>
    /// <param name="query">The search text to match, or <see langword="null"/> or whitespace to match unconditionally.</param>
    /// <returns><see langword="true"/> if <paramref name="query"/> is <see langword="null"/> or whitespace, or if the trimmed query occurs case-insensitively in <see cref="Label"/> or <see cref="Subtitle"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not inspect <see cref="Value"/>.
    /// </remarks>
    public bool MatchesQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        string trimmed = query.Trim();
        return Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || (
                Subtitle is not null
                && Subtitle.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            );
    }
}
