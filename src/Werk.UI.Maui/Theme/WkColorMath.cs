using System;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Color compositing, relative luminance, and WCAG contrast utilities used to derive accessible theme tokens.
/// </summary>
public static partial class WkColorMath
{
    private const int DefaultMaxContrastSteps = 16;

    /// <summary>
    /// Linearly blends <paramref name="stateLayer"/> over <paramref name="container"/> in sRGB channels while preserving <paramref name="container"/>'s alpha channel.
    /// </summary>
    /// <param name="container">Base background color whose alpha channel is retained.</param>
    /// <param name="stateLayer">Overlay state-layer color blended toward.</param>
    /// <param name="opacity">Blend weight applied to <paramref name="stateLayer"/> (not clamped by this method).</param>
    /// <returns>The composited color with <c>container.Alpha</c>.</returns>
    public static Color BlendStateLayer(Color container, Color stateLayer, float opacity)
    {
        float inverse = 1f - opacity;
        return new(
            (stateLayer.Red * opacity) + (container.Red * inverse),
            (stateLayer.Green * opacity) + (container.Green * inverse),
            (stateLayer.Blue * opacity) + (container.Blue * inverse),
            container.Alpha
        );
    }

    /// <summary>
    /// Iteratively blends <paramref name="candidate"/> toward <paramref name="anchor"/> until its contrast ratio against <paramref name="foreground"/> meets <paramref name="minRatio"/>.
    /// </summary>
    /// <param name="candidate">Starting color evaluated first.</param>
    /// <param name="foreground">Color against which contrast is measured.</param>
    /// <param name="anchor">Fallback target color blended toward when contrast is insufficient.</param>
    /// <param name="minRatio">Minimum required WCAG contrast ratio.</param>
    /// <param name="maxSteps">Maximum linear interpolation steps between <paramref name="candidate"/> and <paramref name="anchor"/>. Defaults to <c>16</c>.</param>
    /// <returns><paramref name="candidate"/> if it already satisfies <paramref name="minRatio"/>, the first blended step that satisfies <paramref name="minRatio"/>, or <paramref name="anchor"/> if <paramref name="minRatio"/> is not reached within <paramref name="maxSteps"/> (including when <paramref name="maxSteps"/> is <c>&lt;= 0</c>).</returns>
    public static Color EnsureMinContrast(
        Color candidate,
        Color foreground,
        Color anchor,
        double minRatio,
        int maxSteps = DefaultMaxContrastSteps
    )
    {
        if (ContrastRatio(foreground, candidate) >= minRatio)
        {
            return candidate;
        }

        for (int step = 1; step <= maxSteps; step++)
        {
            Color deepened = BlendStateLayer(candidate, anchor, step / (float)maxSteps);
            if (ContrastRatio(foreground, deepened) >= minRatio)
            {
                return deepened;
            }
        }

        return anchor;
    }

    /// <summary>
    /// Computes the WCAG relative luminance contrast ratio between two colors.
    /// </summary>
    /// <param name="first">First color to compare.</param>
    /// <param name="second">Second color to compare.</param>
    /// <returns>A contrast ratio in the range <c>1.0</c> to <c>21.0</c>, symmetric in argument order.</returns>
    public static double ContrastRatio(Color first, Color second)
    {
        double l1 = RelativeLuminance(first);
        double l2 = RelativeLuminance(second);
        double lighter = Math.Max(l1, l2);
        double darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>
    /// Computes the WCAG sRGB relative luminance of <paramref name="color"/>.
    /// </summary>
    /// <param name="color">Color whose RGB channels are clamped to <c>[0, 1]</c> and linearized.</param>
    /// <returns>Relative luminance in the range <c>0.0</c> (black) to <c>1.0</c> (white).</returns>
    public static double RelativeLuminance(Color color)
    {
        static double Linearize(double channel)
        {
            double clamped = Math.Clamp(channel, 0.0, 1.0);
            return clamped <= 0.04045 ? clamped / 12.92 : Math.Pow((clamped + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linearize(color.Red))
            + (0.7152 * Linearize(color.Green))
            + (0.0722 * Linearize(color.Blue));
    }
}
