namespace Werk.UI.Maui.Theme;

/// <summary>
/// Official Material Design 3 state layer, disabled, scrim, and drag-handle opacity tokens plus derived outline/subtle disabled helpers.
/// </summary>
public static partial class StateOpacities
{
    /// <summary>State-layer opacity for pointer hover (<c>0.08</c>).</summary>
    public const float Hover = 0.08f;

    /// <summary>State-layer opacity for keyboard or input focus (<c>0.10</c>).</summary>
    public const float Focus = 0.10f;

    /// <summary>State-layer opacity for pressed interactions (<c>0.10</c>).</summary>
    public const float Pressed = 0.10f;

    /// <summary>State-layer opacity for dragged elements (<c>0.16</c>).</summary>
    public const float Dragged = 0.16f;

    /// <summary>Foreground opacity for disabled content (<c>0.38</c>).</summary>
    public const float DisabledContent = 0.38f;

    /// <summary>Background opacity for disabled containers (<c>0.12</c>).</summary>
    public const float DisabledContainer = 0.12f;

    /// <summary>Derived stroke opacity for disabled outlines and borders (<c>0.24</c>).</summary>
    public const float DisabledBorder = 0.24f;

    /// <summary>Derived subtle tint opacity for muted disabled surfaces (<c>0.04</c>).</summary>
    public const float DisabledSubtle = 0.04f;

    /// <summary>Overlay opacity for modal scrims (<c>0.32</c>).</summary>
    public const float Scrim = 0.32f;

    /// <summary>Opacity for sheet drag handles (<c>0.40</c>).</summary>
    public const float DragHandle = 0.40f;
}
