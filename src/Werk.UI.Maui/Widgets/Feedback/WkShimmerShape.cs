namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Preset skeleton placeholder shapes supported by <see cref="WkShimmer"/>.
/// </summary>
public enum WkShimmerShape
{
    /// <summary>
    /// Renders an article-style skeleton layout.
    /// </summary>
    Article = 0,

    /// <summary>
    /// Renders a feed-item skeleton layout.
    /// </summary>
    Feed,

    /// <summary>
    /// Renders a circular persona/profile skeleton layout.
    /// </summary>
    Profile,

    /// <summary>
    /// Renders a full-width rounded rectangle block with a height of 72 DIP.
    /// </summary>
    Rectangle,

    /// <summary>
    /// Renders a 56 DIP circular block.
    /// </summary>
    Circle,
}
