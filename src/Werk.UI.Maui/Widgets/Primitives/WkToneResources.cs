using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Theme-aware resource resolution, dynamic brush/element tracking, ripple surface builders, and exception classification helpers for Werk UI controls.
/// </summary>
public static partial class WkToneResources
{
    private static readonly ConditionalWeakTable<
        SolidColorBrush,
        Tuple<string, Color>
    > _trackedBrushes = [];

    private static readonly ConditionalWeakTable<
        BindableObject,
        Dictionary<object, Action<BindableObject>>
    > _trackedThemeElements = [];

    private static readonly ConditionalWeakTable<
        SfEffectsView,
        StrongBox<bool>
    > _pendingIgnoreTouches = [];

    private static readonly object _fontSourceThemeKey = new();

    static WkToneResources()
    {
        ThemeResourceDictionary.ActiveThemeChanged += OnActiveThemeChanged;
    }

    /// <summary>
    /// Maps <paramref name="tone"/> to its foreground, container background, and on-container foreground theme resource keys.
    /// </summary>
    /// <param name="tone">The semantic tone to resolve.</param>
    /// <returns>A tuple of <see cref="ColorKeys"/> resource keys for foreground, container, and on-container colors.</returns>
    public static (string ForegroundKey, string ContainerKey, string OnContainerKey) Resolve(
        WkTone tone
    )
    {
        return tone switch
        {
            WkTone.Primary => (
                ColorKeys.Primary,
                ColorKeys.PrimaryContainer,
                ColorKeys.OnPrimaryContainer
            ),
            WkTone.Secondary => (
                ColorKeys.Secondary,
                ColorKeys.SecondaryContainer,
                ColorKeys.OnSecondaryContainer
            ),
            WkTone.Tertiary => (
                ColorKeys.Tertiary,
                ColorKeys.TertiaryContainer,
                ColorKeys.OnTertiaryContainer
            ),
            WkTone.Muted => (
                ColorKeys.OnSurfaceVariant,
                ColorKeys.SurfaceContainerHigh,
                ColorKeys.OnSurfaceVariant
            ),
            WkTone.OnPrimary => (ColorKeys.OnPrimary, ColorKeys.Primary, ColorKeys.OnPrimary),
            WkTone.Info => (ColorKeys.Info, ColorKeys.InfoContainer, ColorKeys.OnInfoContainer),
            WkTone.Success => (
                ColorKeys.Success,
                ColorKeys.SuccessContainer,
                ColorKeys.OnSuccessContainer
            ),
            WkTone.Warning => (
                ColorKeys.Warning,
                ColorKeys.WarningContainer,
                ColorKeys.OnWarningContainer
            ),
            WkTone.Error => (ColorKeys.Error, ColorKeys.ErrorContainer, ColorKeys.OnErrorContainer),
            _ => (ColorKeys.OnSurface, ColorKeys.SurfaceContainerHigh, ColorKeys.OnSurface),
        };
    }

    /// <summary>
    /// Maps <paramref name="tone"/> to the background and foreground resource keys used by filled surfaces.
    /// </summary>
    /// <param name="tone">The semantic tone to resolve.</param>
    /// <returns>A tuple of <see cref="ColorKeys"/> resource keys for filled background and foreground colors; <see cref="WkTone.Default"/> and <see cref="WkTone.Muted"/> resolve to surface-container defaults, and <see cref="WkTone.OnPrimary"/> resolves identically to <see cref="WkTone.Primary"/>.</returns>
    public static (string BackgroundKey, string ForegroundKey) ResolveFilled(WkTone tone)
    {
        return tone switch
        {
            WkTone.Primary or WkTone.OnPrimary => (ColorKeys.Primary, ColorKeys.OnPrimary),
            WkTone.Secondary => (ColorKeys.Secondary, ColorKeys.OnSecondary),
            WkTone.Tertiary => (ColorKeys.Tertiary, ColorKeys.OnTertiary),
            WkTone.Info => (ColorKeys.Info, ColorKeys.OnInfo),
            WkTone.Success => (ColorKeys.Success, ColorKeys.OnSuccess),
            WkTone.Warning => (ColorKeys.Warning, ColorKeys.OnWarning),
            WkTone.Error => (ColorKeys.Error, ColorKeys.OnError),
            _ => (ColorKeys.SurfaceContainerHigh, ColorKeys.OnSurface),
        };
    }

    /// <summary>
    /// Looks up <paramref name="colorKey"/> in the current application resource dictionary, returning <paramref name="fallback"/> if absent or not a <see cref="Color"/>.
    /// </summary>
    /// <param name="colorKey">The theme resource key to resolve.</param>
    /// <param name="fallback">Color returned when the resource cannot be resolved.</param>
    /// <returns>The resolved <see cref="Color"/> or <paramref name="fallback"/>.</returns>
    public static Color ResolveColor(string colorKey, Color fallback)
    {
        return
            Application.Current?.Resources.TryGetValue(colorKey, out object? raw) == true
            && raw is Color color
            ? color
            : fallback;
    }

    /// <summary>
    /// Creates a <see cref="SolidColorBrush"/> initialized from <paramref name="colorKey"/> that updates automatically when <see cref="ThemeResourceDictionary.ActiveThemeChanged"/> fires.
    /// </summary>
    /// <param name="colorKey">The theme resource key tracked by the brush.</param>
    /// <param name="fallback">Optional fallback color; defaults to <see cref="Colors.Transparent"/>.</param>
    /// <returns>A weakly tracked <see cref="SolidColorBrush"/> instance.</returns>
    public static SolidColorBrush CreateDynamicBrush(string colorKey, Color? fallback = null)
    {
        Color resolvedFallback = fallback ?? Colors.Transparent;
        SolidColorBrush brush = new(ResolveColor(colorKey, resolvedFallback));
        _trackedBrushes.AddOrUpdate(brush, Tuple.Create(colorKey, resolvedFallback));
        return brush;
    }

    /// <summary>
    /// Wraps <paramref name="content"/> in an <see cref="SfEffectsView"/> configured with theme-tracked ripple, highlight, and selection brushes.
    /// </summary>
    /// <param name="content">The inner content view.</param>
    /// <param name="colorKey">Theme resource key used for the effect brushes.</param>
    /// <param name="isInteractive">When <see langword="true"/>, enables ripple touch-down effects and touch handling.</param>
    /// <returns>The configured <see cref="SfEffectsView"/>.</returns>
    public static SfEffectsView CreateEffectsView(
        View content,
        string colorKey = ColorKeys.OnSurface,
        bool isInteractive = true
    )
    {
        SfEffectsView effectsView = new()
        {
            Content = content,
            TouchDownEffects = isInteractive ? SfEffects.Ripple : SfEffects.None,
            ShouldIgnoreTouches = !isInteractive,
        };
        return ApplyEffectsBrushes(effectsView, colorKey);
    }

    /// <summary>
    /// Applies theme-tracked ripple, highlight, and selection brushes for <paramref name="colorKey"/> to <paramref name="effectsView"/>, skipping reassignment if matching brushes are already attached.
    /// </summary>
    /// <param name="effectsView">The effects view to update.</param>
    /// <param name="colorKey">Theme resource key for the brush color.</param>
    /// <returns>The same <paramref name="effectsView"/> instance for fluent chaining.</returns>
    public static SfEffectsView ApplyEffectsBrushes(
        SfEffectsView effectsView,
        string colorKey = ColorKeys.OnSurface
    )
    {
        if (
            effectsView.RippleBackground is SolidColorBrush existingRipple
            && _trackedBrushes.TryGetValue(existingRipple, out Tuple<string, Color>? binding)
            && string.Equals(binding.Item1, colorKey, StringComparison.Ordinal)
            && effectsView.HighlightBackground is SolidColorBrush
            && effectsView.SelectionBackground is SolidColorBrush
        )
        {
            return effectsView;
        }

        SolidColorBrush brush = CreateDynamicBrush(colorKey);
        effectsView.RippleBackground = brush;
        effectsView.HighlightBackground = brush;
        effectsView.SelectionBackground = brush;
        return effectsView;
    }

    /// <summary>
    /// Wraps <paramref name="content"/> in a borderless rounded <see cref="Border"/> with ripple touch feedback and hover background styling.
    /// </summary>
    /// <param name="content">The inner content view.</param>
    /// <param name="onTap">Callback invoked when the surface is tapped while <paramref name="isInteractive"/> is <see langword="true"/>.</param>
    /// <param name="isInteractive">Whether the surface responds to touch and hover events (captured as fixed state at construction time).</param>
    /// <param name="rippleColorKey">Theme resource key used for the ripple brush.</param>
    /// <param name="cornerRadius">Corner radius applied to the wrapping border.</param>
    /// <param name="semanticsDescription">Optional accessible description applied to the inner effects view.</param>
    /// <returns>The configured hover-enabled <see cref="Border"/>.</returns>
    public static Border CreateHoverSurface(
        View content,
        Action onTap,
        bool isInteractive = true,
        string rippleColorKey = ColorKeys.OnSurface,
        double cornerRadius = CornerRadii.Small,
        string? semanticsDescription = null
    )
    {
        SfEffectsView effects = CreateEffectsView(content, rippleColorKey, isInteractive);
        effects.TouchUp += (_, _) =>
        {
            if (isInteractive)
            {
                onTap();
            }
        };
        if (semanticsDescription is not null)
        {
            WkAccessibility.SetSemantics(effects, semanticsDescription);
        }

        Border border = new()
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(cornerRadius) },
            BackgroundColor = Colors.Transparent,
            Padding = Thickness.Zero,
            Content = effects,
        };
        _ = WkPointerState.AttachHoverBackground(border, () => isInteractive);
        return border;
    }

    /// <summary>
    /// Binds <see cref="VisualElement.BackgroundColorProperty"/> dynamically to <paramref name="colorKey"/>, or clears the binding and sets <see cref="Colors.Transparent"/> when <see langword="null"/>.
    /// </summary>
    /// <param name="element">The target visual element.</param>
    /// <param name="colorKey">Theme resource key to bind, or <see langword="null"/> for a transparent background.</param>
    public static void SetDynamicBackground(VisualElement element, string? colorKey)
    {
        if (colorKey is not null)
        {
            element.ClearValue(VisualElement.BackgroundColorProperty);
            element.SetDynamicResource(VisualElement.BackgroundColorProperty, colorKey);
        }
        else
        {
            element.RemoveDynamicResource(VisualElement.BackgroundColorProperty);
            element.BackgroundColor = Colors.Transparent;
        }
    }

    /// <summary>
    /// Binds <see cref="Border.StrokeProperty"/> dynamically to <paramref name="colorKey"/> and sets <see cref="Border.StrokeThickness"/>, clearing the stroke and setting thickness to <see cref="ControlSizes.StrokeNone"/> when <see langword="null"/>.
    /// </summary>
    /// <param name="border">The target border element.</param>
    /// <param name="colorKey">Theme resource key to bind, or <see langword="null"/> to remove the stroke.</param>
    /// <param name="strokeThickness">Stroke thickness applied when <paramref name="colorKey"/> is non-<see langword="null"/>.</param>
    /// <remarks>Invalidates layout measurement whenever the effective stroke thickness changes.</remarks>
    public static void SetDynamicStroke(
        Border border,
        string? colorKey,
        double strokeThickness = ControlSizes.StrokeThin
    )
    {
        double nextThickness = colorKey is not null ? strokeThickness : ControlSizes.StrokeNone;
        bool thicknessChanged = Math.Abs(border.StrokeThickness - nextThickness) > 0.001;
        if (colorKey is not null)
        {
            border.ClearValue(Border.StrokeProperty);
            border.SetDynamicResource(Border.StrokeProperty, colorKey);
            border.StrokeThickness = nextThickness;
        }
        else
        {
            border.RemoveDynamicResource(Border.StrokeProperty);
            border.Stroke = Brush.Transparent;
            border.StrokeThickness = nextThickness;
        }

        if (thicknessChanged)
        {
            ((IView)border).InvalidateMeasure();
        }
    }

    /// <summary>
    /// Sets <see cref="FontImageSource.Color"/> from <paramref name="colorKey"/> and tracks theme changes, or untracks and clears the color when <paramref name="colorKey"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="source">The <see cref="FontImageSource"/> to update.</param>
    /// <param name="colorKey">Theme resource key to track, or <see langword="null"/>/empty to clear tracking.</param>
    public static void TrackFontImageSource(FontImageSource source, string? colorKey)
    {
        if (string.IsNullOrEmpty(colorKey))
        {
            UntrackThemeChanged(source, _fontSourceThemeKey);
            source.RemoveDynamicResource(FontImageSource.ColorProperty);
            source.ClearValue(FontImageSource.ColorProperty);
            return;
        }

        source.Color = ResolveColor(colorKey, ResolveFallbackForeground());
        TrackThemeChanged(
            source,
            obj =>
                ((FontImageSource)obj).Color = ResolveColor(colorKey, ResolveFallbackForeground()),
            _fontSourceThemeKey
        );
    }

    /// <summary>
    /// Registers or replaces a callback invoked on <paramref name="owner"/> whenever <see cref="ThemeResourceDictionary.ActiveThemeChanged"/> fires.
    /// </summary>
    /// <param name="owner">The weakly referenced <see cref="BindableObject"/> passed back to <paramref name="onChanged"/>.</param>
    /// <param name="onChanged">Callback invoked with <paramref name="owner"/> on theme change.</param>
    /// <param name="key">Optional sub-key allowing multiple independent callbacks per owner; defaults to <paramref name="owner"/>.</param>
    /// <remarks>Prefer static lambdas that use the callback parameter rather than capturing <paramref name="owner"/> directly so weak tracking does not retain the object.</remarks>
    public static void TrackThemeChanged(
        BindableObject owner,
        Action<BindableObject> onChanged,
        object? key = null
    )
    {
        object effectiveKey = key ?? owner;
        Dictionary<object, Action<BindableObject>> handlers = _trackedThemeElements.GetValue(
            owner,
            static _ => []
        );
        handlers[effectiveKey] = onChanged;
    }

    /// <summary>
    /// Removes a previously registered theme-change callback for <paramref name="owner"/> and <paramref name="key"/>.
    /// </summary>
    /// <param name="owner">The tracked owner object.</param>
    /// <param name="key">The sub-key passed to <see cref="TrackThemeChanged"/>; defaults to <paramref name="owner"/>.</param>
    public static void UntrackThemeChanged(BindableObject owner, object? key = null)
    {
        if (
            !_trackedThemeElements.TryGetValue(
                owner,
                out Dictionary<object, Action<BindableObject>>? handlers
            )
        )
        {
            return;
        }

        object effectiveKey = key ?? owner;
        _ = handlers.Remove(effectiveKey);
        if (handlers.Count == 0)
        {
            _ = _trackedThemeElements.Remove(owner);
        }
    }

    /// <summary>
    /// Determines whether <paramref name="ex"/> is a non-critical exception that may safely be handled by UI fallback logic.
    /// </summary>
    /// <param name="ex">The exception instance to classify.</param>
    /// <returns><see langword="false"/> for <see cref="OutOfMemoryException"/>, <see cref="AccessViolationException"/>, <see cref="StackOverflowException"/>, <see cref="InsufficientExecutionStackException"/>, and <see cref="ThreadAbortException"/>; otherwise, <see langword="true"/>.</returns>
    public static bool IsNonCriticalException(Exception ex)
    {
        return ex
            is not (
                OutOfMemoryException
                or AccessViolationException
                or StackOverflowException
                or InsufficientExecutionStackException
                or ThreadAbortException
            );
    }

    /// <summary>
    /// Enables or disables ripple touch effects and touch handling on <paramref name="effectsView"/>.
    /// </summary>
    /// <param name="effectsView">The effects view to configure.</param>
    /// <param name="isInteractive">When <see langword="true"/>, enables <see cref="SfEffects.Ripple"/> and accepts touches; otherwise, disables effects and ignores touches.</param>
    /// <remarks>When <paramref name="effectsView"/> is already loaded, updates to <see cref="SfEffectsView.ShouldIgnoreTouches"/> are coalesced and dispatched on its dispatcher.</remarks>
    public static void SetInteractive(SfEffectsView effectsView, bool isInteractive)
    {
        effectsView.TouchDownEffects = isInteractive ? SfEffects.Ripple : SfEffects.None;
        SetIgnoreTouches(effectsView, !isInteractive);
    }

    private static void SetIgnoreTouches(SfEffectsView effectsView, bool shouldIgnore)
    {
        if (!effectsView.IsLoaded)
        {
            _ = _pendingIgnoreTouches.Remove(effectsView);
            if (shouldIgnore)
            {
                effectsView.Reset(forceReset: true);
            }

            effectsView.ShouldIgnoreTouches = shouldIgnore;
            return;
        }

        if (_pendingIgnoreTouches.TryGetValue(effectsView, out StrongBox<bool>? pending))
        {
            pending.Value = shouldIgnore;
            return;
        }

        if (effectsView.ShouldIgnoreTouches == shouldIgnore)
        {
            return;
        }

        pending = new StrongBox<bool>(shouldIgnore);
        _pendingIgnoreTouches.Add(effectsView, pending);
        bool dispatched = effectsView.Dispatcher.Dispatch(() =>
        {
            if (
                !_pendingIgnoreTouches.TryGetValue(effectsView, out StrongBox<bool>? current)
                || !ReferenceEquals(current, pending)
            )
            {
                return;
            }

            _ = _pendingIgnoreTouches.Remove(effectsView);
            if (pending.Value)
            {
                effectsView.Reset(forceReset: true);
            }

            if (effectsView.ShouldIgnoreTouches != pending.Value)
            {
                effectsView.ShouldIgnoreTouches = pending.Value;
            }
        });
        if (!dispatched)
        {
            _ = _pendingIgnoreTouches.Remove(effectsView);
        }
    }

    private static Color ResolveFallbackForeground()
    {
        return Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black;
    }

    private static void OnActiveThemeChanged(object? sender, AppTheme theme)
    {
        foreach (KeyValuePair<SolidColorBrush, Tuple<string, Color>> entry in _trackedBrushes)
        {
            entry.Key.Color = ResolveColor(entry.Value.Item1, entry.Value.Item2);
        }

        foreach (
            KeyValuePair<
                BindableObject,
                Dictionary<object, Action<BindableObject>>
            > entry in _trackedThemeElements
        )
        {
            foreach (Action<BindableObject> callback in entry.Value.Values)
            {
                callback(entry.Key);
            }
        }
    }
}
