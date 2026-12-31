using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Responsive content host that adapts automatically to live container width changes (rotation, split-view, window resize) using <see cref="WkBreakpoints"/>.
/// Supply prebuilt <see cref="CompactContent"/>, <see cref="MediumContent"/>, <see cref="ExpandedContent"/>, <see cref="LargeContent"/>, and <see cref="ExtraLargeContent"/> slots, or a cached <see cref="ContentBuilder"/> delegate.
/// </summary>
public sealed partial class WkResponsiveLayout : ContentView
{
    private readonly Dictionary<WkBreakpoint, View> _builderCache = [];
    private bool _hasInitializedBreakpoint;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkResponsiveLayout"/> class and resolves the initial breakpoint from the current viewport width.
    /// </summary>
    public WkResponsiveLayout()
    {
        SizeChanged += OnContainerSizeChanged;
        UpdateForWidth(WkPopupFactory.GetViewportSize(this).Width, notify: false);
    }

    /// <summary>
    /// Occurs when the resolved <see cref="CurrentBreakpoint"/> changes due to a container resize or breakpoint threshold update.
    /// </summary>
    public event EventHandler<WkBreakpoint>? BreakpointChanged;

    /// <summary>
    /// Gets or sets the content displayed at <see cref="WkBreakpoint.Compact"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="MediumContent"/> and then <see cref="ExpandedContent"/> when <see langword="null"/>. Ignored while <see cref="ContentBuilder"/> is set.</remarks>
    [BindableProperty]
    public partial View? CompactContent { get; set; }

    /// <summary>
    /// Gets or sets the content displayed at <see cref="WkBreakpoint.Medium"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="CompactContent"/> and then <see cref="ExpandedContent"/> when <see langword="null"/>. Ignored while <see cref="ContentBuilder"/> is set.</remarks>
    [BindableProperty]
    public partial View? MediumContent { get; set; }

    /// <summary>
    /// Gets or sets the content displayed at <see cref="WkBreakpoint.Expanded"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="MediumContent"/> and then <see cref="CompactContent"/> when <see langword="null"/>. Ignored while <see cref="ContentBuilder"/> is set.</remarks>
    [BindableProperty]
    public partial View? ExpandedContent { get; set; }

    /// <summary>
    /// Gets or sets the content displayed at <see cref="WkBreakpoint.Large"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="ExpandedContent"/>, <see cref="MediumContent"/>, and <see cref="CompactContent"/> when <see langword="null"/>. Ignored while <see cref="ContentBuilder"/> is set.</remarks>
    [BindableProperty]
    public partial View? LargeContent { get; set; }

    /// <summary>
    /// Gets or sets the content displayed at <see cref="WkBreakpoint.ExtraLarge"/>.
    /// </summary>
    /// <remarks>Falls back to <see cref="LargeContent"/>, <see cref="ExpandedContent"/>, <see cref="MediumContent"/>, and <see cref="CompactContent"/> when <see langword="null"/>. Ignored while <see cref="ContentBuilder"/> is set.</remarks>
    [BindableProperty]
    public partial View? ExtraLargeContent { get; set; }

    /// <summary>
    /// Gets or sets a delegate that lazily constructs and caches one <see cref="View"/> per <see cref="WkBreakpoint"/>.
    /// </summary>
    /// <remarks>When non-<see langword="null"/>, this delegate takes precedence over all slot properties. Assigning a new value clears the view cache and rebuilds content for <see cref="CurrentBreakpoint"/>.</remarks>
    [BindableProperty]
    public partial Func<WkBreakpoint, View>? ContentBuilder { get; set; }

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Medium"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Medium"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double MediumBreakpoint { get; set; } = WkBreakpoints.Medium;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Expanded"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Expanded"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double ExpandedBreakpoint { get; set; } = WkBreakpoints.Expanded;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.Large"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.Large"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double LargeBreakpoint { get; set; } = WkBreakpoints.Large;

    /// <summary>
    /// Gets or sets the minimum width threshold, in device-independent units, for <see cref="WkBreakpoint.ExtraLarge"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="WkBreakpoints.ExtraLarge"/>. Thresholds are normalized in ascending order during breakpoint resolution.</remarks>
    [BindableProperty]
    public partial double ExtraLargeBreakpoint { get; set; } = WkBreakpoints.ExtraLarge;

    /// <summary>
    /// Gets the currently active <see cref="WkBreakpoint"/> resolved from the container width.
    /// </summary>
    public WkBreakpoint CurrentBreakpoint { get; private set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(ContentBuilder):
                _builderCache.Clear();
                ApplyContent(CurrentBreakpoint);
                break;
            case nameof(CompactContent):
            case nameof(MediumContent):
            case nameof(ExpandedContent):
            case nameof(LargeContent):
            case nameof(ExtraLargeContent):
                ApplyContent(CurrentBreakpoint);
                break;
            case nameof(MediumBreakpoint):
            case nameof(ExpandedBreakpoint):
            case nameof(LargeBreakpoint):
            case nameof(ExtraLargeBreakpoint):
                double width = Width > 0.0 ? Width : WkPopupFactory.GetViewportSize(this).Width;
                UpdateForWidth(width, notify: true);
                break;
        }
    }

    private void OnContainerSizeChanged(object? sender, EventArgs e)
    {
        if (Width > 0.0)
        {
            UpdateForWidth(Width, notify: true);
        }
    }

    private void UpdateForWidth(double width, bool notify)
    {
        double medium = Math.Min(MediumBreakpoint, ExpandedBreakpoint);
        double expanded = Math.Max(MediumBreakpoint, ExpandedBreakpoint);
        double large = Math.Max(expanded, Math.Min(LargeBreakpoint, ExtraLargeBreakpoint));
        double extraLarge = Math.Max(large, Math.Max(LargeBreakpoint, ExtraLargeBreakpoint));
        WkBreakpoint next = WkBreakpoints.Resolve(width, medium, expanded, large, extraLarge);
        bool changed = !_hasInitializedBreakpoint || CurrentBreakpoint != next;
        _hasInitializedBreakpoint = true;
        if (!changed)
        {
            return;
        }

        CurrentBreakpoint = next;
        OnPropertyChanged(nameof(CurrentBreakpoint));
        ApplyContent(next);

        if (notify)
        {
            BreakpointChanged?.Invoke(this, next);
        }
    }

    private void ApplyContent(WkBreakpoint breakpoint)
    {
        View? resolved;
        if (ContentBuilder is { } builder)
        {
            if (!_builderCache.TryGetValue(breakpoint, out resolved))
            {
                resolved = builder(breakpoint);
                _builderCache[breakpoint] = resolved;
            }
        }
        else
        {
            resolved = breakpoint switch
            {
                WkBreakpoint.ExtraLarge => ExtraLargeContent
                    ?? LargeContent
                    ?? ExpandedContent
                    ?? MediumContent
                    ?? CompactContent,
                WkBreakpoint.Large => LargeContent
                    ?? ExpandedContent
                    ?? MediumContent
                    ?? CompactContent,
                WkBreakpoint.Expanded => ExpandedContent ?? MediumContent ?? CompactContent,
                WkBreakpoint.Medium => MediumContent ?? CompactContent ?? ExpandedContent,
                _ => CompactContent ?? MediumContent ?? ExpandedContent,
            };
        }

        if (!ReferenceEquals(Content, resolved))
        {
            Content = resolved;
        }
    }
}
