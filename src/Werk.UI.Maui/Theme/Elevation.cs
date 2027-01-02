using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 elevation levels (0, 1, 3, 6, 8, and 12 dp) paired with cross-platform shadow geometry.
/// </summary>
public sealed partial record class Elevation
{
    /// <summary>Elevation level 0 (<c>0</c> dp, no shadow).</summary>
    public static readonly Elevation Level0 = new()
    {
        Dp = 0.0f,
        Offset = new(0.0, 0.0),
        Radius = 0.0f,
        Opacity = 0.0f,
    };

    /// <summary>Elevation level 1 (<c>1</c> dp, offset <c>(0, 1)</c>, radius <c>4</c>, opacity <c>0.06</c>).</summary>
    public static readonly Elevation Level1 = new()
    {
        Dp = 1.0f,
        Offset = new(0.0, 1.0),
        Radius = 4.0f,
        Opacity = 0.06f,
    };

    /// <summary>Elevation level 2 (<c>3</c> dp, offset <c>(0, 2)</c>, radius <c>8</c>, opacity <c>0.08</c>).</summary>
    public static readonly Elevation Level2 = new()
    {
        Dp = 3.0f,
        Offset = new(0.0, 2.0),
        Radius = 8.0f,
        Opacity = 0.08f,
    };

    /// <summary>Elevation level 3 (<c>6</c> dp, offset <c>(0, 4)</c>, radius <c>12</c>, opacity <c>0.10</c>).</summary>
    public static readonly Elevation Level3 = new()
    {
        Dp = 6.0f,
        Offset = new(0.0, 4.0),
        Radius = 12.0f,
        Opacity = 0.10f,
    };

    /// <summary>Elevation level 4 (<c>8</c> dp, offset <c>(0, 8)</c>, radius <c>20</c>, opacity <c>0.14</c>).</summary>
    public static readonly Elevation Level4 = new()
    {
        Dp = 8.0f,
        Offset = new(0.0, 8.0),
        Radius = 20.0f,
        Opacity = 0.14f,
    };

    /// <summary>Elevation level 5 (<c>12</c> dp, offset <c>(0, 12)</c>, radius <c>28</c>, opacity <c>0.18</c>).</summary>
    public static readonly Elevation Level5 = new()
    {
        Dp = 12.0f,
        Offset = new(0.0, 12.0),
        Radius = 28.0f,
        Opacity = 0.18f,
    };

    /// <summary>Gets the Material Design 3 elevation height in device-independent pixels (dp).</summary>
    public required float Dp { get; init; }

    /// <summary>Gets the cross-platform shadow offset relative to the element.</summary>
    public required Point Offset { get; init; }

    /// <summary>Gets the cross-platform shadow blur radius.</summary>
    public required float Radius { get; init; }

    /// <summary>Gets the cross-platform shadow opacity in the range <c>0</c>–<c>1</c>.</summary>
    public required float Opacity { get; init; }

    /// <summary>
    /// Returns the <see cref="Elevation"/> token corresponding to <paramref name="level"/>.
    /// </summary>
    /// <param name="level">Numeric elevation level. Values <c>&lt;= 0</c> map to <see cref="Level0"/>; values <c>&gt;= 5</c> map to <see cref="Level5"/>.</param>
    /// <returns>The matching <see cref="Elevation"/> definition.</returns>
    public static Elevation FromLevel(int level)
    {
        return level switch
        {
            <= 0 => Level0,
            1 => Level1,
            2 => Level2,
            3 => Level3,
            4 => Level4,
            _ => Level5,
        };
    }
}
