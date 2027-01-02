using System;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// <see cref="IDrawable"/> renderer for circular, spinner, and linear progress indicators in determinate or indeterminate mode.
/// </summary>
public sealed partial class WkProgressDrawable : IDrawable
{
    private const float MinStrokeWidth = 2f;
    private const float ClipSafetyInset = 2f;
    private const float MinArcFraction = 0.001f;
    private const float FullArcFraction = 0.999f;
    private const float StartAngleTop = 90f;
    private const float FullCircleDegrees = 360f;
    private const float SpinnerFixedSweep = 250f;
    private const float IndeterminateBaseSweep = 90f;
    private const float IndeterminateSweepSpan = 180f;
    private const float IndeterminateRotationDegrees = 720f;
    private const float LinearMinWidth = 0.5f;
    private const float LinearBaseFraction = 0.25f;
    private const float LinearAmplitudeFraction = 0.20f;
    private const float LinearIndeterminatePhaseOffset = 0.35f;

    /// <summary>
    /// Gets or sets a value indicating whether to render a linear bar instead of a circular arc.
    /// </summary>
    public bool IsLinear { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether circular mode omits the background track and draws a fixed-sweep rotating arc when indeterminate.
    /// </summary>
    public bool IsSpinnerMode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to animate an indeterminate indicator driven by <see cref="AnimationPhase"/> instead of <see cref="Fraction"/>.
    /// </summary>
    public bool IsIndeterminate { get; set; }

    /// <summary>
    /// Gets or sets the normalized determinate progress value clamped to <c>[0, 1]</c> when drawing.
    /// </summary>
    public float Fraction { get; set; }

    /// <summary>
    /// Gets or sets the normalized indeterminate animation phase clamped to <c>[0, 1]</c> when drawing.
    /// </summary>
    public float AnimationPhase { get; set; }

    /// <summary>
    /// Gets or sets the stroke thickness for circular modes or bar height for linear mode; clamped to a minimum of <c>2</c>.
    /// </summary>
    public float StrokeWidth { get; set; } = 4f;

    /// <summary>
    /// Gets or sets the color used to render the background track when its alpha is greater than zero.
    /// </summary>
    public Color TrackColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the color used to render the active progress arc or bar segment.
    /// </summary>
    public Color ProgressColor { get; set; } = Colors.Transparent;

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0f || dirtyRect.Height <= 0f)
        {
            return;
        }

        canvas.SaveState();
        if (IsLinear)
        {
            DrawLinear(canvas, dirtyRect);
        }
        else
        {
            DrawCircular(canvas, dirtyRect);
        }

        canvas.RestoreState();
    }

    private void DrawCircular(ICanvas canvas, RectF dirtyRect)
    {
        float stroke = Math.Max(MinStrokeWidth, StrokeWidth);
        float diameter = Math.Min(dirtyRect.Width, dirtyRect.Height) - stroke - ClipSafetyInset;
        if (diameter <= 0f)
        {
            return;
        }

        float arcX = dirtyRect.X + ((dirtyRect.Width - diameter) * 0.5f);
        float arcY = dirtyRect.Y + ((dirtyRect.Height - diameter) * 0.5f);

        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeSize = stroke;

        if (!IsSpinnerMode && TrackColor.Alpha > 0f)
        {
            canvas.StrokeColor = TrackColor;
            canvas.DrawEllipse(arcX, arcY, diameter, diameter);
        }

        canvas.StrokeColor = ProgressColor;
        if (IsIndeterminate)
        {
            float phase =
                (Math.Clamp(AnimationPhase, 0f, 1f) + LinearIndeterminatePhaseOffset) % 1f;
            if (IsSpinnerMode)
            {
                float startAngle = StartAngleTop - (phase * FullCircleDegrees);
                canvas.DrawArc(
                    arcX,
                    arcY,
                    diameter,
                    diameter,
                    startAngle,
                    startAngle - SpinnerFixedSweep,
                    clockwise: true,
                    closed: false
                );
            }
            else
            {
                float sweep =
                    IndeterminateBaseSweep
                    + (IndeterminateSweepSpan * 0.5f * (1f - MathF.Cos(phase * MathF.PI * 2f)));
                float startAngle = StartAngleTop - (phase * IndeterminateRotationDegrees);
                canvas.DrawArc(
                    arcX,
                    arcY,
                    diameter,
                    diameter,
                    startAngle,
                    startAngle - sweep,
                    clockwise: true,
                    closed: false
                );
            }
        }
        else
        {
            float clamped = Math.Clamp(Fraction, 0f, 1f);
            if (clamped >= FullArcFraction)
            {
                canvas.DrawEllipse(arcX, arcY, diameter, diameter);
            }
            else if (clamped > MinArcFraction)
            {
                float endAngle = StartAngleTop - (FullCircleDegrees * clamped);
                canvas.DrawArc(
                    arcX,
                    arcY,
                    diameter,
                    diameter,
                    StartAngleTop,
                    endAngle,
                    clockwise: true,
                    closed: false
                );
            }
        }
    }

    private void DrawLinear(ICanvas canvas, RectF dirtyRect)
    {
        float barHeight = Math.Min(Math.Max(MinStrokeWidth, StrokeWidth), dirtyRect.Height);
        float trackY = dirtyRect.Y + ((dirtyRect.Height - barHeight) * 0.5f);
        float radius = barHeight * 0.5f;

        if (TrackColor.Alpha > 0f)
        {
            canvas.FillColor = TrackColor;
            canvas.FillRoundedRectangle(dirtyRect.X, trackY, dirtyRect.Width, barHeight, radius);
        }

        canvas.FillColor = ProgressColor;
        if (IsIndeterminate)
        {
            float phase =
                (Math.Clamp(AnimationPhase, 0f, 1f) + LinearIndeterminatePhaseOffset) % 1f;
            float segWidth =
                dirtyRect.Width
                * (LinearBaseFraction + (LinearAmplitudeFraction * MathF.Sin(phase * MathF.PI)));
            float startX = dirtyRect.X - segWidth + (phase * (dirtyRect.Width + segWidth));
            float left = Math.Max(dirtyRect.X, startX);
            float right = Math.Min(dirtyRect.Right, startX + segWidth);
            float width = right - left;
            if (width > LinearMinWidth)
            {
                canvas.FillRoundedRectangle(
                    left,
                    trackY,
                    width,
                    barHeight,
                    MathF.Min(radius, width * 0.5f)
                );
            }
        }
        else
        {
            float width = dirtyRect.Width * Math.Clamp(Fraction, 0f, 1f);
            if (width > LinearMinWidth)
            {
                canvas.FillRoundedRectangle(
                    dirtyRect.X,
                    trackY,
                    width,
                    barHeight,
                    MathF.Min(radius, width * 0.5f)
                );
            }
        }
    }
}
