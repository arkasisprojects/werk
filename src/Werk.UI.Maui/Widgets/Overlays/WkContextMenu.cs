using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Wrapper that attaches a secondary-click (right-click) gesture to open a <see cref="WkActionMenu"/> anchored to its body content.
/// Leaves primary clicks and taps untouched for nested interactive controls.
/// </summary>
[ContentProperty(nameof(BodyContent))]
public sealed partial class WkContextMenu : ContentView
{
    private readonly ContentView _bodyHost = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="WkContextMenu"/> class.
    /// </summary>
    public WkContextMenu()
    {
        TapGestureRecognizer secondaryTap = new() { Buttons = ButtonsMask.Secondary };
        secondaryTap.Tapped += (_, _) => Open();
        _bodyHost.GestureRecognizers.Add(secondaryTap);
        Content = _bodyHost;
    }

    /// <summary>
    /// Occurs after the context menu popup is presented by <see cref="Open"/>.
    /// </summary>
    public event EventHandler? Opened;

    /// <summary>
    /// Gets or sets the content view that triggers the context menu on secondary click.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the optional header text displayed above the menu items.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the action items displayed when the context menu opens.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkActionItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the menu popup relative to this control. Defaults to <see cref="WkActionMenuPlacement.Auto"/>.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement Placement { get; set; } = WkActionMenuPlacement.Auto;

    /// <summary>
    /// Gets or sets a value indicating whether secondary clicks open the context menu. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsMenuEnabled { get; set; } = true;

    /// <summary>
    /// Opens the context menu anchored to this control when enabled and <see cref="Items"/> is non-empty.
    /// </summary>
    public void Open()
    {
        if (!IsEnabled || !IsMenuEnabled || Items is not { Count: > 0 })
        {
            return;
        }

        WkActionMenu.Show(this, Items, Title, Placement);
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(BodyContent))
        {
            _bodyHost.Content = BodyContent;
        }
    }
}
