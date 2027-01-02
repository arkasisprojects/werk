using System;
using System.Globalization;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// <see cref="IDrawable"/> renderer and shared numeric/formatting helper suite for <see cref="WkSlider"/> and <see cref="WkRangeSlider"/>.
/// </summary>
public sealed partial class WkSliderTrackDrawable : IDrawable
{
    /// <summary>
    /// Horizontal padding applied on each side of the track when the available width exceeds twice this inset.
    /// </summary>
    public const float HorizontalInset = 12f;

    private const float TrackHeight = 4f;
    private const float ThumbRadius = 9f;
    private const float ThumbStrokeWidth = 2f;

    private Color _trackColor = Colors.Transparent;
    private Color _disabledTrackColor = Colors.Transparent;
    private Color _activeColor = Colors.Transparent;
    private Color _disabledActiveColor = Colors.Transparent;
    private Color _thumbFillColor = Colors.Transparent;
    private Color _disabledThumbFillColor = Colors.Transparent;

    /// <summary>
    /// Initializes a new instance of <see cref="WkSliderTrackDrawable"/> and resolves the current theme colors.
    /// </summary>
    public WkSliderTrackDrawable()
    {
        RefreshColors();
    }

    /// <summary>
    /// Gets or sets a value indicating whether the track draws two thumbs spanning <see cref="LowerFraction"/> to <see cref="UpperFraction"/>.
    /// </summary>
    public bool IsRange { get; set; }

    /// <summary>
    /// Gets or sets the normalized start position (<c>0.0</c>–<c>1.0</c>) of the active segment when <see cref="IsRange"/> is <see langword="true"/>.
    /// </summary>
    public double LowerFraction { get; set; }

    /// <summary>
    /// Gets or sets the normalized end position (<c>0.0</c>–<c>1.0</c>) of the active segment and primary thumb.
    /// </summary>
    public double UpperFraction { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the track and thumbs render using enabled theme colors.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Normalizes slider bounds so both endpoints are finite and the maximum strictly exceeds the minimum.
    /// </summary>
    /// <param name="minimum">Requested lower bound. Non-finite values default to <c>0.0</c>.</param>
    /// <param name="maximum">Requested upper bound. Non-finite values default to <c>min + defaultSpan</c>.</param>
    /// <param name="defaultSpan">Span added to the normalized minimum when <paramref name="maximum"/> is non-finite.</param>
    /// <returns>Normalized bounds where <c>Max</c> is strictly greater than <c>Min</c> (falling back to <c>Min + 1.0</c> if <paramref name="maximum"/> is less than or equal to the normalized minimum).</returns>
    public static (double Min, double Max) NormalizeBounds(
        double minimum,
        double maximum,
        double defaultSpan = 100.0
    )
    {
        double min = double.IsFinite(minimum) ? minimum : 0.0;
        double rawMax = double.IsFinite(maximum) ? maximum : min + defaultSpan;
        double max = rawMax > min ? rawMax : min + 1.0;
        return (min, max);
    }

    /// <summary>
    /// Computes the clamped normalized position of <paramref name="value"/> within <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    /// <param name="value">Value to project onto the unit interval.</param>
    /// <param name="min">Lower bound of the range.</param>
    /// <param name="max">Upper bound of the range.</param>
    /// <returns>A value in <c>[0.0, 1.0]</c>, or <c>0.0</c> when <paramref name="max"/> is not greater than <paramref name="min"/>.</returns>
    public static double GetFraction(double value, double min, double max)
    {
        double span = max - min;
        return span > 0.0 ? Math.Clamp((value - min) / span, 0.0, 1.0) : 0.0;
    }

    /// <summary>
    /// Calculates the horizontal inset and drawable track width for a canvas of the specified <paramref name="width"/>.
    /// </summary>
    /// <param name="width">Total available canvas width.</param>
    /// <param name="inset">Computed inset applied to both ends: <see cref="HorizontalInset"/> when <paramref name="width"/> exceeds <c>HorizontalInset * 2</c>, otherwise <c>0.0</c>.</param>
    /// <param name="trackWidth">Usable track width remaining after subtracting both insets.</param>
    /// <returns><see langword="true"/> if <paramref name="width"/> and the resulting <paramref name="trackWidth"/> are strictly positive; otherwise <see langword="false"/>.</returns>
    public static bool TryGetTrackMetrics(double width, out double inset, out double trackWidth)
    {
        if (width <= 0.0)
        {
            inset = 0.0;
            trackWidth = 0.0;
            return false;
        }

        inset = width > HorizontalInset * 2.0 ? HorizontalInset : 0.0;
        trackWidth = width - (inset * 2.0);
        return trackWidth > 0.0;
    }

    /// <summary>
    /// Formats a numeric slider value using <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    /// <param name="value">Value to format.</param>
    /// <param name="format">Numeric format string. Null, whitespace, or invalid format strings fall back to <c>"0"</c>.</param>
    /// <returns>The formatted numeric string.</returns>
    public static string FormatValue(double value, string? format)
    {
        string effectiveFormat = string.IsNullOrWhiteSpace(format) ? "0" : format;
        try
        {
            return value.ToString(effectiveFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString("0", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// Appends an optional unit suffix to a formatted value string.
    /// </summary>
    /// <param name="text">Formatted numeric text.</param>
    /// <param name="unitSuffix">Optional suffix. Returns <paramref name="text"/> unchanged when null or whitespace.</param>
    /// <returns>
    /// <paramref name="text"/> with <paramref name="unitSuffix"/> attached directly when the suffix begins with whitespace (trailing whitespace trimmed) or its trimmed text starts with <c>'%'</c> or <c>'°'</c>; otherwise separated by a single space with the suffix trimmed.
    /// </returns>
    public static string AppendUnitSuffix(string text, string? unitSuffix)
    {
        if (string.IsNullOrWhiteSpace(unitSuffix))
        {
            return text;
        }

        string trimmed = unitSuffix.Trim();
        bool attachDirectly = char.IsWhiteSpace(unitSuffix[0]) || trimmed[0] is '%' or '°';
        return attachDirectly
            ? $"{text}{(char.IsWhiteSpace(unitSuffix[0]) ? unitSuffix.TrimEnd() : trimmed)}"
            : $"{text} {trimmed}";
    }

    /// <summary>
    /// Clamps <paramref name="raw"/> to <c>[min, max]</c> and optionally snaps it to the nearest increment of <paramref name="step"/>.
    /// </summary>
    /// <param name="raw">Input value. Non-finite values return <paramref name="min"/>.</param>
    /// <param name="min">Lower bound of the range.</param>
    /// <param name="max">Upper bound of the range.</param>
    /// <param name="step">Step increment. Non-finite or non-positive values disable snapping.</param>
    /// <returns>The clamped and, when applicable, step-snapped value. Uses <see langword="decimal"/> arithmetic when magnitudes are below <c>1e12</c> and snaps to <paramref name="max"/> if <paramref name="max"/> is closer than the step below it.</returns>
    public static double NormalizeStepValue(double raw, double min, double max, double step)
    {
        if (!double.IsFinite(raw))
        {
            return min;
        }

        double clamped = Math.Clamp(raw, min, max);
        if (!double.IsFinite(step) || step <= 0.0)
        {
            return clamped;
        }

        double steps = Math.Round((clamped - min) / step, MidpointRounding.AwayFromZero);
        double snapped =
            Math.Abs(min) < 1e12 && Math.Abs(step) < 1e12 && Math.Abs(steps) < 1e12
                ? (double)((decimal)min + ((decimal)steps * (decimal)step))
                : min + (steps * step);

        return snapped < max && (max - clamped) < (clamped - snapped)
            ? max
            : Math.Clamp(snapped, min, max);
    }

    /// <summary>
    /// Re-resolves cached track, active-fill, and thumb colors from the active application theme resources.
    /// </summary>
    public void RefreshColors()
    {
        _trackColor = WkToneResources.ResolveColor(
            ColorKeys.SurfaceContainerHighest,
            Colors.Transparent
        );
        _disabledTrackColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceDisabledContainer,
            Colors.Transparent
        );
        _activeColor = WkToneResources.ResolveColor(ColorKeys.Primary, Colors.Transparent);
        _disabledActiveColor = WkToneResources.ResolveColor(
            ColorKeys.OnSurfaceDisabled,
            Colors.Transparent
        );
        _thumbFillColor = WkToneResources.ResolveColor(ColorKeys.ControlThumb, Colors.Transparent);
        _disabledThumbFillColor = WkToneResources.ResolveColor(
            ColorKeys.Surface,
            Colors.Transparent
        );
    }

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float inset = dirtyRect.Width > HorizontalInset * 2f ? HorizontalInset : 0f;
        float trackWidth = dirtyRect.Width - (inset * 2f);
        if (trackWidth <= 0f || dirtyRect.Height <= 0f)
        {
            return;
        }

        double upper = Math.Clamp(UpperFraction, 0.0, 1.0);
        double lower = IsRange ? Math.Clamp(LowerFraction, 0.0, upper) : 0.0;

        float centerY = dirtyRect.Y + (dirtyRect.Height * 0.5f);
        float trackLeft = dirtyRect.X + inset;
        float trackTop = centerY - (TrackHeight * 0.5f);
        float trackRadius = TrackHeight * 0.5f;
        float lowerX = trackLeft + (float)(lower * trackWidth);
        float upperX = trackLeft + (float)(upper * trackWidth);

        canvas.SaveState();

        canvas.FillColor = IsEnabled ? _trackColor : _disabledTrackColor;
        canvas.FillRoundedRectangle(trackLeft, trackTop, trackWidth, TrackHeight, trackRadius);

        Color activeColor = IsEnabled ? _activeColor : _disabledActiveColor;
        float activeWidth = Math.Max(0f, upperX - lowerX);
        if (activeWidth > 0f)
        {
            canvas.FillColor = activeColor;
            canvas.FillRoundedRectangle(lowerX, trackTop, activeWidth, TrackHeight, trackRadius);
        }

        Color thumbFill = IsEnabled ? _thumbFillColor : _disabledThumbFillColor;
        if (IsRange)
        {
            DrawThumb(canvas, lowerX, centerY, thumbFill, activeColor);
        }

        DrawThumb(canvas, upperX, centerY, thumbFill, activeColor);

        canvas.RestoreState();
    }

    private static void DrawThumb(
        ICanvas canvas,
        float centerX,
        float centerY,
        Color fillColor,
        Color ringColor
    )
    {
        canvas.FillColor = fillColor;
        canvas.FillCircle(centerX, centerY, ThumbRadius);

        canvas.StrokeColor = ringColor;
        canvas.StrokeSize = ThumbStrokeWidth;
        canvas.DrawCircle(centerX, centerY, ThumbRadius);
    }
}
