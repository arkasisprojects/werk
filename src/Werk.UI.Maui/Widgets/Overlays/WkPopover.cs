using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Anchored floating popover displaying arbitrary <see cref="BodyContent"/> with an optional header and declarative <see cref="IsOpen"/> binding.
/// Use <see cref="WkRichTooltip"/> for informational callouts, <see cref="WkActionMenu"/> for quick action lists, and <see cref="WkDialog"/> for centered modal confirmations.
/// </summary>
public sealed partial class WkPopover : ContentView
{
    private const double DefaultPreferredWidth = 280.0;
    private const double EstimatedContentHeight = 220.0;

    private readonly WkPopupHost _popupHost;
    private ContentView? _activeBodyHost;
    private View? _attachedBody;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPopover"/> class.
    /// </summary>
    public WkPopover()
    {
        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: AnchorView is { Handler: not null },
            preferredWidth: PreferredWidth
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: _ =>
            {
                DetachBodyContent();
                Closed?.Invoke(this, EventArgs.Empty);
            },
            onDetaching: DetachBodyContent
        );
        ContentPadding = new Thickness(Spacings.Space200);

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when the popover popup closes.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the content displayed inside the scrollable popover body.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the optional header title displayed above a divider and close button.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the view to which the popover is anchored when opened.
    /// </summary>
    [BindableProperty]
    public partial View? AnchorView { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the popover relative to <see cref="AnchorView"/>. Defaults to <see cref="WkActionMenuPlacement.Auto"/>.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement Placement { get; set; } = WkActionMenuPlacement.Auto;

    /// <summary>
    /// Gets or sets the preferred width of the popover in device-independent units. Defaults to <c>280.0</c>.
    /// </summary>
    [BindableProperty]
    public partial double PreferredWidth { get; set; } = DefaultPreferredWidth;

    /// <summary>
    /// Gets or sets the padding applied around <see cref="BodyContent"/> inside the popover. Defaults to <see cref="Spacings.Space200"/> on all sides.
    /// </summary>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a dimmed backdrop overlay is displayed behind the popover even when anchored.
    /// </summary>
    [BindableProperty]
    public partial bool ShowBackdrop { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the popover is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
            case nameof(Title):
            case nameof(PreferredWidth):
            case nameof(ContentPadding):
            case nameof(ShowBackdrop):
                _popupHost.Refresh(popup =>
                {
                    DetachBodyContent();
                    WkPopupFactory.ApplyOverlayMode(
                        popup,
                        anchored: !ShowBackdrop && AnchorView is { Handler: not null }
                    );
                    popup.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(PreferredWidth);
                    popup.ContentTemplate = new DataTemplate(BuildContent);
                });
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private VerticalStackLayout BuildContent()
    {
        DetachBodyContent();

        VerticalStackLayout stack = new VerticalStackLayout { Spacing = 0.0 }.DynamicResource(
            BackgroundColorProperty,
            ColorKeys.SurfaceContainer
        );

        if (!string.IsNullOrWhiteSpace(Title))
        {
            Grid header = WkOverlayChrome
                .CreateHeader(Title, _popupHost.Close, out _)
                .Paddings(
                    left: Spacings.Space200,
                    top: Spacings.Space100,
                    right: Spacings.Space100,
                    bottom: Spacings.Space100
                );
            stack.Children.Add(header);
            stack.Children.Add(new WkDivider());
        }

        ContentView bodyHost = new ContentView { Padding = ContentPadding }.Assign(
            out _activeBodyHost
        );

        if (BodyContent is not null)
        {
            WkOverlayChrome.DetachFromParent(BodyContent);
            _attachedBody = BodyContent;
            bodyHost.Content = BodyContent;
        }

        stack.Children.Add(
            new ScrollView
            {
                MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(
                    WkPopupFactory.ScrollMaxHeight,
                    verticalMargin: WkPopupFactory.VerticalOverlayMargin
                ),
                Content = bodyHost,
            }
        );

        return stack;
    }

    private void PresentPopup(SfPopup popup)
    {
        bool overlayTransparent = !ShowBackdrop && AnchorView is { Handler: not null };
        WkPopupFactory.ApplyOverlayMode(popup, anchored: overlayTransparent);
        DetachBodyContent();
        popup.ContentTemplate = new DataTemplate(BuildContent);
        WkPopupPlacement.Present(
            popup,
            AnchorView,
            Placement,
            PreferredWidth,
            EstimatedContentHeight
        );
        WkAccessibility.Announce(Title);
    }

    private void DetachBodyContent()
    {
        _activeBodyHost?.Content = null;

        if (_attachedBody is { } attached)
        {
            WkOverlayChrome.DetachFromParent(attached);
        }

        if (BodyContent is { } body && !ReferenceEquals(body, _attachedBody))
        {
            WkOverlayChrome.DetachFromParent(body);
        }

        _attachedBody = null;
        _activeBodyHost = null;
    }
}
