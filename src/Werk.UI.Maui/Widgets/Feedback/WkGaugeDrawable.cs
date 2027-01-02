using System;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// <see cref="IDrawable"/> renderer for <see cref="WkGauge"/> supporting circular 270-degree arcs and linear tracks with optional capacity gradients.
/// </summary>
public sealed partial class WkGaugeDrawable : IDrawable
{
    /// <summary>
    /// Normalized position (<c>0.5</c>) of the warning color stop in the capacity gradient.
    /// </summary>
    public const float GradientMidpoint = 0.5f;

    private const float ClipSafetyInset = 2f;
    private const float CircularStartAngle = 225f;
    private const float CircularSweepAngle = 270f;
    private const float MinActiveArcFraction = 0.001f;
    private const float LinearTrackHeight = 8f;
    private const float LinearThumbRadius = 7f;
    private const float LinearThumbRingWidth = 2f;
    private const float MinActiveLinearWidth = 0.5f;
    private const float MinStrokeWidth = 2f;

    private LinearGradientPaint? _cachedGradientPaint;
    private Color? _cachedSuccess;
    private Color? _cachedWarning;
    private Color? _cachedError;

    /// <summary>
    /// Gets or sets the gauge layout variant rendered by <see cref="Draw"/>.
    /// </summary>
    public WkGaugeVariant Variant { get; set; }

    /// <summary>
    /// Gets or sets the normalized fill fraction in the range <c>[0, 1]</c>.
    /// </summary>
    /// <remarks>
    /// Values outside <c>[0, 1]</c> are clamped during <see cref="Draw"/>.
    /// </remarks>
    public float NormalizedValue { get; set; }

    /// <summary>
    /// Gets or sets the background track color.
    /// </summary>
    public Color TrackColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the active fill color used when <see cref="UseCapacityGradient"/> or <see cref="IsEnabled"/> is <see langword="false"/>.
    /// </summary>
    public Color ActiveColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the low-capacity gradient color stop used when <see cref="UseCapacityGradient"/> is <see langword="true"/>.
    /// </summary>
    public Color SuccessColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the midpoint gradient color stop used at <see cref="GradientMidpoint"/> when <see cref="UseCapacityGradient"/> is <see langword="true"/>.
    /// </summary>
    public Color WarningColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the high-capacity gradient color stop used when <see cref="UseCapacityGradient"/> is <see langword="true"/>.
    /// </summary>
    public Color ErrorColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets the outer ring fill color of the linear gauge thumb.
    /// </summary>
    public Color SurfaceColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Gets or sets a value indicating whether the active indicator interpolates between <see cref="SuccessColor"/>, <see cref="WarningColor"/>, and <see cref="ErrorColor"/>.
    /// </summary>
    public bool UseCapacityGradient { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the gauge is rendered in its enabled state.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, the capacity gradient is suppressed and <see cref="ActiveColor"/> is used.
    /// </remarks>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the circular arc stroke thickness in device-independent units.
    /// </summary>
    /// <remarks>
    /// Clamped to a minimum of <c>2</c> during rendering.
    /// </remarks>
    public float StrokeWidth { get; set; } = 10f;

    /// <summary>
    /// Renders the circular or linear gauge onto the specified canvas.
    /// </summary>
    /// <param name="canvas">The drawing canvas.</param>
    /// <param name="dirtyRect">The bounding rectangle available for drawing; non-positive widths or heights return without drawing.</param>
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0f || dirtyRect.Height <= 0f)
        {
            return;
        }

        float fraction = Math.Clamp(NormalizedValue, 0f, 1f);
        canvas.SaveState();

        if (Variant == WkGaugeVariant.Linear)
        {
            DrawLinear(canvas, dirtyRect, fraction);
        }
        else
        {
            DrawCircular(canvas, dirtyRect, fraction);
        }

        canvas.RestoreState();
    }

    private static Color InterpolateColor(Color from, Color to, float t)
    {
        float clamped = Math.Clamp(t, 0f, 1f);
        return Color.FromRgba(
            from.Red + ((to.Red - from.Red) * clamped),
            from.Green + ((to.Green - from.Green) * clamped),
            from.Blue + ((to.Blue - from.Blue) * clamped),
            from.Alpha + ((to.Alpha - from.Alpha) * clamped)
        );
    }

    private void DrawCircular(ICanvas canvas, RectF dirtyRect, float fraction)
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
        canvas.StrokeColor = TrackColor;
        canvas.DrawArc(
            arcX,
            arcY,
            diameter,
            diameter,
            CircularStartAngle,
            CircularStartAngle - CircularSweepAngle,
            clockwise: true,
            closed: false
        );

        if (fraction > MinActiveArcFraction)
        {
            canvas.StrokeColor = ResolveIndicatorColor(fraction);
            float endAngle = CircularStartAngle - (CircularSweepAngle * fraction);
            canvas.DrawArc(
                arcX,
                arcY,
                diameter,
                diameter,
                CircularStartAngle,
                endAngle,
                clockwise: true,
                closed: false
            );
        }
    }

    private void DrawLinear(ICanvas canvas, RectF dirtyRect, float fraction)
    {
        float horizontalPad = MathF.Min(
            LinearThumbRadius + (ClipSafetyInset * 0.5f),
            dirtyRect.Width * 0.25f
        );
        float trackLeft = dirtyRect.X + horizontalPad;
        float trackWidth = Math.Max(0f, dirtyRect.Width - (horizontalPad * 2f));
        if (trackWidth <= 0f)
        {
            return;
        }

        float trackY = dirtyRect.Y + ((dirtyRect.Height - LinearTrackHeight) * 0.5f);
        float centerY = dirtyRect.Y + (dirtyRect.Height * 0.5f);
        float trackRadius = LinearTrackHeight * 0.5f;

        canvas.FillColor = TrackColor;
        canvas.FillRoundedRectangle(trackLeft, trackY, trackWidth, LinearTrackHeight, trackRadius);

        float activeWidth = trackWidth * fraction;
        if (activeWidth > MinActiveLinearWidth)
        {
            float activeRadius = MathF.Min(trackRadius, activeWidth * 0.5f);
            if (UseCapacityGradient && IsEnabled)
            {
                if (
                    _cachedGradientPaint is null
                    || !Equals(_cachedSuccess, SuccessColor)
                    || !Equals(_cachedWarning, WarningColor)
                    || !Equals(_cachedError, ErrorColor)
                )
                {
                    _cachedSuccess = SuccessColor;
                    _cachedWarning = WarningColor;
                    _cachedError = ErrorColor;
                    _cachedGradientPaint = new LinearGradientPaint(
                        [
                            new PaintGradientStop(0f, SuccessColor),
                            new PaintGradientStop(GradientMidpoint, WarningColor),
                            new PaintGradientStop(1f, ErrorColor),
                        ],
                        new Point(0.0, 0.5),
                        new Point(1.0, 0.5)
                    );
                }

                canvas.SetFillPaint(
                    _cachedGradientPaint,
                    new RectF(trackLeft, trackY, trackWidth, LinearTrackHeight)
                );
            }
            else
            {
                canvas.FillColor = ActiveColor;
            }

            canvas.FillRoundedRectangle(
                trackLeft,
                trackY,
                activeWidth,
                LinearTrackHeight,
                activeRadius
            );
        }

        float thumbX = trackLeft + activeWidth;
        canvas.FillColor = SurfaceColor;
        canvas.FillCircle(thumbX, centerY, LinearThumbRadius);

        canvas.FillColor = ResolveIndicatorColor(fraction);
        canvas.FillCircle(thumbX, centerY, LinearThumbRadius - LinearThumbRingWidth);
    }

    private Color ResolveIndicatorColor(float fraction)
    {
        return !IsEnabled || !UseCapacityGradient ? ActiveColor
            : fraction <= GradientMidpoint
                ? InterpolateColor(SuccessColor, WarningColor, fraction / GradientMidpoint)
            : InterpolateColor(
                WarningColor,
                ErrorColor,
                (fraction - GradientMidpoint) / (1f - GradientMidpoint)
            );
    }
}
