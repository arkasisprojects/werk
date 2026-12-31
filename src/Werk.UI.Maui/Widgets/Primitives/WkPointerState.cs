using System;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Tracks hover, press, focus, and drag interaction states for a <see cref="View"/> and invokes a callback when any state changes.
/// </summary>
public sealed partial class WkPointerState
{
    private readonly Action<WkPointerState> _onChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPointerState"/> class attached to <paramref name="target"/>.
    /// </summary>
    /// <param name="target">The view whose pointer, focus, unload, and handler-detach events are observed.</param>
    /// <param name="onChanged">Callback invoked whenever any tracked interaction flag changes.</param>
    public WkPointerState(View target, Action onChanged)
        : this(target, _ => onChanged()) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPointerState"/> class attached to <paramref name="target"/>.
    /// </summary>
    /// <param name="target">The view whose pointer, focus, unload, and handler-detach events are observed.</param>
    /// <param name="onChanged">Callback receiving this instance whenever any tracked interaction flag changes.</param>
    public WkPointerState(View target, Action<WkPointerState> onChanged)
    {
        _onChanged = onChanged;
        PointerGestureRecognizer pointer = new();
        pointer.PointerEntered += OnPointerEntered;
        pointer.PointerExited += OnPointerExited;
        pointer.PointerPressed += OnPointerPressed;
        pointer.PointerReleased += OnPointerReleased;
        target.GestureRecognizers.Add(pointer);
        target.Focused += OnTargetFocused;
        target.Unfocused += OnTargetUnfocused;
        target.Unloaded += OnTargetUnloaded;
        target.HandlerChanging += OnTargetHandlerChanging;
    }

    /// <summary>
    /// Gets a value indicating whether the pointer is currently over the target view.
    /// </summary>
    public bool IsHovered { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the pointer is currently pressed on the target view.
    /// </summary>
    public bool IsPressed { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the target view currently holds input focus.
    /// </summary>
    public bool IsFocused { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the target view is currently marked as dragged via <see cref="SetDragged"/>.
    /// </summary>
    public bool IsDragged { get; private set; }

    /// <summary>
    /// Attaches a <see cref="WkPointerState"/> that applies <paramref name="hoverColorKey"/> as the dynamic background of <paramref name="target"/> while hovered and enabled.
    /// </summary>
    /// <param name="target">The view to observe and style on hover.</param>
    /// <param name="isEnabled">Delegate evaluated on state changes to determine whether hover styling applies.</param>
    /// <param name="hoverColorKey">Theme color resource key applied when hovered and enabled.</param>
    /// <returns>The attached <see cref="WkPointerState"/> instance.</returns>
    public static WkPointerState AttachHoverBackground(
        View target,
        Func<bool> isEnabled,
        string hoverColorKey = ColorKeys.OnSurfaceStateLayerHover
    )
    {
        return new(target, state =>
            WkToneResources.SetDynamicBackground(
                target,
                isEnabled() && state.IsHovered ? hoverColorKey : null
            )
        );
    }

    /// <summary>
    /// Updates <see cref="IsDragged"/> and notifies the change callback if the value changed.
    /// </summary>
    /// <param name="isDragged">The new dragged state.</param>
    public void SetDragged(bool isDragged)
    {
        if (IsDragged == isDragged)
        {
            return;
        }

        IsDragged = isDragged;
        _onChanged(this);
    }

    /// <summary>
    /// Clears all active hover, press, focus, and drag flags and notifies the change callback if any flag was set.
    /// </summary>
    public void Reset()
    {
        if (!IsHovered && !IsPressed && !IsFocused && !IsDragged)
        {
            return;
        }

        IsHovered = false;
        IsPressed = false;
        IsFocused = false;
        IsDragged = false;
        _onChanged(this);
    }

    /// <summary>
    /// Resolves the state-layer opacity for the highest-priority active interaction flag using <see cref="StateOpacities"/>.
    /// </summary>
    /// <param name="enabled">When <see langword="false"/>, always returns <c>0.0</c>.</param>
    /// <returns>Opacity corresponding to drag, press, hover, or focus precedence, or <c>0.0</c> when inactive or disabled.</returns>
    public double ResolveOpacity(bool enabled)
    {
        return !enabled ? 0.0
            : IsDragged ? StateOpacities.Dragged
            : IsPressed ? StateOpacities.Pressed
            : IsHovered ? StateOpacities.Hover
            : IsFocused ? StateOpacities.Focus
            : 0.0;
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        IsHovered = true;
        _onChanged(this);
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        IsHovered = false;
        IsPressed = false;
        _onChanged(this);
    }

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        IsPressed = true;
        _onChanged(this);
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e)
    {
        IsPressed = false;
        _onChanged(this);
    }

    private void OnTargetFocused(object? sender, FocusEventArgs e)
    {
        IsFocused = true;
        _onChanged(this);
    }

    private void OnTargetUnfocused(object? sender, FocusEventArgs e)
    {
        IsFocused = false;
        _onChanged(this);
    }

    private void OnTargetUnloaded(object? sender, EventArgs e)
    {
        Reset();
    }

    private void OnTargetHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            Reset();
        }
    }
}
