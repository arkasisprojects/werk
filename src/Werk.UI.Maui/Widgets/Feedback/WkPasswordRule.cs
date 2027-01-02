using System;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Validation rule evaluated and displayed by <see cref="WkPasswordStrengthMeter"/>.
/// </summary>
public sealed partial class WkPasswordRule
{
    /// <summary>
    /// Gets the human-readable requirement text displayed in the checklist.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>
    /// Gets the predicate evaluated against non-empty password input to determine whether the rule is satisfied.
    /// </summary>
    public required Func<string, bool> Predicate { get; init; }
}
