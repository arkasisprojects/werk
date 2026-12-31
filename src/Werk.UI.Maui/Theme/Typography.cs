using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 baseline 15-role type scale tokens (sp size, line-height ratio, sp tracking, weight) plus <see cref="CodeMedium"/> monospace extension.
/// </summary>
public sealed partial record class Typography
{
    /// <summary>Display Large role (<c>57</c> sp size, <c>64</c> sp line height, <c>-0.25</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography DisplayLarge = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 57.0,
        LineHeight = 64.0 / 57.0,
        CharacterSpacing = -0.25,
    };

    /// <summary>Display Medium role (<c>45</c> sp size, <c>52</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography DisplayMedium = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 45.0,
        LineHeight = 52.0 / 45.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Display Small role (<c>36</c> sp size, <c>44</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography DisplaySmall = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 36.0,
        LineHeight = 44.0 / 36.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Headline Large role (<c>32</c> sp size, <c>40</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography HeadlineLarge = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 32.0,
        LineHeight = 40.0 / 32.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Headline Medium role (<c>28</c> sp size, <c>36</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography HeadlineMedium = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 28.0,
        LineHeight = 36.0 / 28.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Headline Small role (<c>24</c> sp size, <c>32</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography HeadlineSmall = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 24.0,
        LineHeight = 32.0 / 24.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Title Large role (<c>22</c> sp size, <c>28</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography TitleLarge = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 22.0,
        LineHeight = 28.0 / 22.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Title Medium role (<c>16</c> sp size, <c>24</c> sp line height, <c>0.15</c> sp tracking, <see cref="FontNames.GoogleSansMedium"/>).</summary>
    public static readonly Typography TitleMedium = new()
    {
        FontFamily = FontNames.GoogleSansMedium,
        FontSize = 16.0,
        LineHeight = 24.0 / 16.0,
        CharacterSpacing = 0.15,
    };

    /// <summary>Title Small role (<c>14</c> sp size, <c>20</c> sp line height, <c>0.1</c> sp tracking, <see cref="FontNames.GoogleSansMedium"/>).</summary>
    public static readonly Typography TitleSmall = new()
    {
        FontFamily = FontNames.GoogleSansMedium,
        FontSize = 14.0,
        LineHeight = 20.0 / 14.0,
        CharacterSpacing = 0.1,
    };

    /// <summary>Body Large role (<c>16</c> sp size, <c>24</c> sp line height, <c>0.5</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography BodyLarge = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 16.0,
        LineHeight = 24.0 / 16.0,
        CharacterSpacing = 0.5,
    };

    /// <summary>Body Medium role (<c>14</c> sp size, <c>20</c> sp line height, <c>0.25</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography BodyMedium = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 14.0,
        LineHeight = 20.0 / 14.0,
        CharacterSpacing = 0.25,
    };

    /// <summary>Body Small role (<c>12</c> sp size, <c>16</c> sp line height, <c>0.4</c> sp tracking, <see cref="FontNames.GoogleSans"/>).</summary>
    public static readonly Typography BodySmall = new()
    {
        FontFamily = FontNames.GoogleSans,
        FontSize = 12.0,
        LineHeight = 16.0 / 12.0,
        CharacterSpacing = 0.4,
    };

    /// <summary>Label Large role (<c>14</c> sp size, <c>20</c> sp line height, <c>0.1</c> sp tracking, <see cref="FontNames.GoogleSansMedium"/>).</summary>
    public static readonly Typography LabelLarge = new()
    {
        FontFamily = FontNames.GoogleSansMedium,
        FontSize = 14.0,
        LineHeight = 20.0 / 14.0,
        CharacterSpacing = 0.1,
    };

    /// <summary>Label Medium role (<c>12</c> sp size, <c>16</c> sp line height, <c>0.5</c> sp tracking, <see cref="FontNames.GoogleSansMedium"/>).</summary>
    public static readonly Typography LabelMedium = new()
    {
        FontFamily = FontNames.GoogleSansMedium,
        FontSize = 12.0,
        LineHeight = 16.0 / 12.0,
        CharacterSpacing = 0.5,
    };

    /// <summary>Label Small role (<c>11</c> sp size, <c>16</c> sp line height, <c>0.5</c> sp tracking, <see cref="FontNames.GoogleSansMedium"/>).</summary>
    public static readonly Typography LabelSmall = new()
    {
        FontFamily = FontNames.GoogleSansMedium,
        FontSize = 11.0,
        LineHeight = 16.0 / 11.0,
        CharacterSpacing = 0.5,
    };

    /// <summary>Monospace code role (<c>14</c> sp size, <c>20</c> sp line height, <c>0</c> sp tracking, <see cref="FontNames.GoogleSansCode"/>).</summary>
    public static readonly Typography CodeMedium = new()
    {
        FontFamily = FontNames.GoogleSansCode,
        FontSize = 14.0,
        LineHeight = 20.0 / 14.0,
        CharacterSpacing = 0.0,
    };

    /// <summary>Gets the registered font alias assigned to controls.</summary>
    public required string FontFamily { get; init; }

    /// <summary>Gets the font size in scale-independent pixels (sp).</summary>
    public required double FontSize { get; init; }

    /// <summary>Gets the line-height multiplier (target line height divided by <see cref="FontSize"/>).</summary>
    public required double LineHeight { get; init; }

    /// <summary>Gets the character tracking spacing.</summary>
    public required double CharacterSpacing { get; init; }

    /// <summary>
    /// Applies <see cref="FontFamily"/>, <see cref="FontSize"/>, <see cref="LineHeight"/>, and <see cref="CharacterSpacing"/> to <paramref name="label"/>.
    /// </summary>
    /// <param name="label">The target <see cref="Label"/> to update.</param>
    public void ApplyTo(Label label)
    {
        label.FontFamily = FontFamily;
        label.FontSize = FontSize;
        label.LineHeight = LineHeight;
        label.CharacterSpacing = CharacterSpacing;
    }

    /// <summary>
    /// Applies <see cref="FontFamily"/>, <see cref="FontSize"/>, and <see cref="CharacterSpacing"/> to <paramref name="input"/>.
    /// </summary>
    /// <param name="input">The target <see cref="InputView"/> to update.</param>
    /// <remarks>
    /// Does not modify line height because <see cref="InputView"/> does not expose a <c>LineHeight</c> property.
    /// </remarks>
    public void ApplyTo(InputView input)
    {
        input.FontFamily = FontFamily;
        input.FontSize = FontSize;
        input.CharacterSpacing = CharacterSpacing;
    }
}
