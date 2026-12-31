using System;
using Microsoft.Maui;

namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 motion duration (in milliseconds) and easing curve tokens.
/// </summary>
public static partial class Motion
{
    /// <summary>Short 1 duration token (<c>50</c> ms).</summary>
    public const uint Short1 = 50u;

    /// <summary>Short 2 duration token (<c>100</c> ms).</summary>
    public const uint Short2 = 100u;

    /// <summary>Short 3 duration token (<c>150</c> ms).</summary>
    public const uint Short3 = 150u;

    /// <summary>Short 4 duration token (<c>200</c> ms).</summary>
    public const uint Short4 = 200u;

    /// <summary>Medium 1 duration token (<c>250</c> ms).</summary>
    public const uint Medium1 = 250u;

    /// <summary>Medium 2 duration token (<c>300</c> ms).</summary>
    public const uint Medium2 = 300u;

    /// <summary>Medium 3 duration token (<c>350</c> ms).</summary>
    public const uint Medium3 = 350u;

    /// <summary>Medium 4 duration token (<c>400</c> ms).</summary>
    public const uint Medium4 = 400u;

    /// <summary>Long 1 duration token (<c>450</c> ms).</summary>
    public const uint Long1 = 450u;

    /// <summary>Long 2 duration token (<c>500</c> ms).</summary>
    public const uint Long2 = 500u;

    /// <summary>Long 3 duration token (<c>550</c> ms).</summary>
    public const uint Long3 = 550u;

    /// <summary>Long 4 duration token (<c>600</c> ms).</summary>
    public const uint Long4 = 600u;

    /// <summary>Extra-long 1 duration token (<c>700</c> ms).</summary>
    public const uint ExtraLong1 = 700u;

    /// <summary>Extra-long 2 duration token (<c>800</c> ms).</summary>
    public const uint ExtraLong2 = 800u;

    /// <summary>Extra-long 3 duration token (<c>900</c> ms).</summary>
    public const uint ExtraLong3 = 900u;

    /// <summary>Extra-long 4 duration token (<c>1000</c> ms).</summary>
    public const uint ExtraLong4 = 1000u;

    /// <summary>Standard easing curve (<c>cubic-bezier(0.2, 0.0, 0.0, 1.0)</c>).</summary>
    public static readonly Easing Standard = CreateCubicBezier(0.2, 0.0, 0.0, 1.0);

    /// <summary>Standard decelerate easing curve for entering elements (<c>cubic-bezier(0.0, 0.0, 0.0, 1.0)</c>).</summary>
    public static readonly Easing StandardDecelerate = CreateCubicBezier(0.0, 0.0, 0.0, 1.0);

    /// <summary>Standard accelerate easing curve for exiting elements (<c>cubic-bezier(0.3, 0.0, 1.0, 1.0)</c>).</summary>
    public static readonly Easing StandardAccelerate = CreateCubicBezier(0.3, 0.0, 1.0, 1.0);

    /// <summary>Two-segment Material Design 3 emphasized easing curve.</summary>
    public static readonly Easing Emphasized = new(EvaluateEmphasized);

    /// <summary>Emphasized decelerate easing curve for entering elements (<c>cubic-bezier(0.05, 0.7, 0.1, 1.0)</c>).</summary>
    public static readonly Easing EmphasizedDecelerate = CreateCubicBezier(0.05, 0.7, 0.1, 1.0);

    /// <summary>Emphasized accelerate easing curve for exiting elements (<c>cubic-bezier(0.3, 0.0, 0.8, 0.15)</c>).</summary>
    public static readonly Easing EmphasizedAccelerate = CreateCubicBezier(0.3, 0.0, 0.8, 0.15);

    /// <summary>Linear constant-velocity easing curve.</summary>
    public static readonly Easing Linear = Easing.Linear;

    private static Easing CreateCubicBezier(double x1, double y1, double x2, double y2)
    {
        return new(t => SolveCubicSegment(t, 0.0, 0.0, x1, y1, x2, y2, 1.0, 1.0));
    }

    private static double EvaluateEmphasized(double t)
    {
        return t <= 0.0 ? 0.0
            : t >= 1.0 ? 1.0
            : t < 0.166666
                ? SolveCubicSegment(t, 0.0, 0.0, 0.05, 0.0, 0.133333, 0.06, 0.166666, 0.4)
            : SolveCubicSegment(t, 0.166666, 0.4, 0.208333, 0.82, 0.25, 1.0, 1.0, 1.0);
    }

    private static double SolveCubicSegment(
        double t,
        double x0,
        double y0,
        double x1,
        double y1,
        double x2,
        double y2,
        double x3,
        double y3
    )
    {
        if (t <= x0)
        {
            return y0;
        }

        if (t >= x3)
        {
            return y3;
        }

        double lo = 0.0;
        double hi = 1.0;
        double u = (t - x0) / (x3 - x0);
        for (int iteration = 0; iteration < 8; iteration++)
        {
            double error = SampleBezier(x0, x1, x2, x3, u) - t;
            if (Math.Abs(error) < 1e-7)
            {
                break;
            }

            if (error < 0.0)
            {
                lo = u;
            }
            else
            {
                hi = u;
            }

            double derivative = SampleBezierDerivative(x0, x1, x2, x3, u);
            double candidate =
                Math.Abs(derivative) > 1e-6 ? u - (error / derivative) : 0.5 * (lo + hi);
            u = candidate > lo && candidate < hi ? candidate : 0.5 * (lo + hi);
        }

        return SampleBezier(y0, y1, y2, y3, u);
    }

    private static double SampleBezier(double p0, double p1, double p2, double p3, double u)
    {
        double inv = 1.0 - u;
        return (inv * inv * inv * p0)
            + (3.0 * inv * inv * u * p1)
            + (3.0 * inv * u * u * p2)
            + (u * u * u * p3);
    }

    private static double SampleBezierDerivative(
        double p0,
        double p1,
        double p2,
        double p3,
        double u
    )
    {
        double inv = 1.0 - u;
        return (3.0 * inv * inv * (p1 - p0))
            + (6.0 * inv * u * (p2 - p1))
            + (3.0 * u * u * (p3 - p2));
    }
}
