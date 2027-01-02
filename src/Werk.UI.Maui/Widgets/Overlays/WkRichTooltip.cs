using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Anchored rich explanation card with an optional title, supporting message, and inline action link.
/// Use <see cref="WkPopover"/> for interactive popovers hosting arbitrary <see cref="View"/> content.
/// </summary>
public sealed partial class WkRichTooltip : ContentView
{
    private const double DefaultPreferredWidth = 280.0;
    private const double BaseEstimatedHeight = 80.0;
    private const double TitleEstimatedHeight = 28.0;
    private const double ActionEstimatedHeight = 32.0;

    private readonly WkPopupHost _popupHost;
    private readonly WkCommandSubscription _actionCommandSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkRichTooltip"/> class.
    /// </summary>
    public WkRichTooltip()
    {
        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: true,
            preferredWidth: PreferredWidth
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: _ => Closed?.Invoke(this, EventArgs.Empty)
        );
        _actionCommandSubscription = new(this, RefreshOpenTooltip);

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when the rich tooltip popup closes.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets or sets the optional heading text displayed at the top of the tooltip card.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the supporting explanation text displayed in the tooltip body. Defaults to <see cref="string.Empty"/>.
    /// </summary>
    [BindableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional label for the inline action link; omitted when <see langword="null"/> or whitespace.
    /// </summary>
    [BindableProperty]
    public partial string? ActionText { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the inline action link is clicked, after the tooltip dismisses.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ActionCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="ActionCommand"/> for availability checks and execution.
    /// </summary>
    [BindableProperty]
    public partial object? ActionCommandParameter { get; set; }

    /// <summary>
    /// Gets or sets the view to which the tooltip popup is anchored when opened.
    /// </summary>
    [BindableProperty]
    public partial View? AnchorView { get; set; }

    /// <summary>
    /// Gets or sets the preferred placement of the tooltip relative to <see cref="AnchorView"/>. Defaults to <see cref="WkActionMenuPlacement.Top"/>.
    /// </summary>
    [BindableProperty]
    public partial WkActionMenuPlacement Placement { get; set; } = WkActionMenuPlacement.Top;

    /// <summary>
    /// Gets or sets the preferred width of the tooltip card in device-independent units. Defaults to <c>280.0</c>.
    /// </summary>
    [BindableProperty]
    public partial double PreferredWidth { get; set; } = DefaultPreferredWidth;

    /// <summary>
    /// Gets or sets a value indicating whether the rich tooltip is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so dismissal synchronizes back to the bound property. Opening when both <see cref="Title"/> and <see cref="Message"/> are blank resets this property back to <see langword="false"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Displays a transient rich tooltip anchored to <paramref name="anchor"/>.
    /// </summary>
    /// <param name="anchor">The view to anchor the tooltip to, or <see langword="null"/> to present it unanchored.</param>
    /// <param name="title">Optional heading text displayed above <paramref name="message"/>.</param>
    /// <param name="message">Supporting explanation text. If both <paramref name="title"/> and <paramref name="message"/> are blank, no tooltip is shown.</param>
    /// <param name="actionText">Optional inline action link label.</param>
    /// <param name="actionCommand">Optional command executed when the inline action link is clicked.</param>
    /// <param name="actionCommandParameter">Optional parameter passed to <paramref name="actionCommand"/>.</param>
    /// <param name="placement">Preferred placement relative to <paramref name="anchor"/>.</param>
    public static void Show(
        View? anchor,
        string? title,
        string message,
        string? actionText = null,
        ICommand? actionCommand = null,
        object? actionCommandParameter = null,
        WkActionMenuPlacement placement = WkActionMenuPlacement.Top
    )
    {
        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: anchor is { Handler: not null },
            preferredWidth: DefaultPreferredWidth
        );
        popup.Closed += (_, _) => WkPopupFactory.DetachPopup(popup, clearContentTemplate: true);
        WkPopupFactory.AttachStaticUnloadHost(popup, anchor);
        popup.ContentTemplate = new DataTemplate(() =>
            BuildTooltipContent(
                title,
                message,
                actionText,
                actionCommand,
                actionCommandParameter,
                popup.Dismiss
            )
        );
        WkPopupPlacement.Present(
            popup,
            anchor,
            placement,
            DefaultPreferredWidth,
            EstimateHeight(title, actionText)
        );
        WkAccessibility.Announce(WkAccessibility.JoinParts(title, message));
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(ActionCommand):
                _actionCommandSubscription.Set(ActionCommand);
                RefreshOpenTooltip();
                break;
            case nameof(Title):
            case nameof(Message):
            case nameof(ActionText):
            case nameof(ActionCommandParameter):
            case nameof(PreferredWidth):
                RefreshOpenTooltip();
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static double EstimateHeight(string? title, string? actionText)
    {
        double height = BaseEstimatedHeight;
        if (!string.IsNullOrWhiteSpace(title))
        {
            height += TitleEstimatedHeight;
        }

        if (!string.IsNullOrWhiteSpace(actionText))
        {
            height += ActionEstimatedHeight;
        }

        return height;
    }

    private static VerticalStackLayout BuildTooltipContent(
        string? title,
        string message,
        string? actionText,
        ICommand? actionCommand,
        object? actionCommandParameter,
        Action dismissAction
    )
    {
        VerticalStackLayout stack = new VerticalStackLayout { Spacing = Spacings.Space75 }
            .Padding(Spacings.Space150)
            .DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);

        if (!string.IsNullOrWhiteSpace(title))
        {
            stack.Children.Add(new WkLabel { Text = title, Variant = WkLabelVariant.TitleSmall });
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            stack.Children.Add(
                new WkLabel
                {
                    Text = message,
                    Variant = WkLabelVariant.BodyMedium,
                    Tone = WkTone.Muted,
                }
            );
        }

        if (!string.IsNullOrWhiteSpace(actionText))
        {
            bool canExecute =
                actionCommand is null || actionCommand.CanExecute(actionCommandParameter);
            WkLabel actionLabel = new()
            {
                Text = actionText,
                Variant = WkLabelVariant.LabelLarge,
                Tone = WkTone.Primary,
                IsEnabled = canExecute,
            };
            WkPressable actionLink = new()
            {
                CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                ContentPadding = new Thickness(Spacings.Space50, Spacings.Space25),
                HorizontalOptions = LayoutOptions.Start,
                IsEnabled = canExecute,
                BodyContent = actionLabel,
            };
            bool actionInvoked = false;
            actionLink.Clicked += (_, _) =>
            {
                if (actionInvoked)
                {
                    return;
                }

                if (actionCommand is not null && !actionCommand.CanExecute(actionCommandParameter))
                {
                    actionLink.IsEnabled = false;
                    actionLabel.IsEnabled = false;
                    return;
                }

                actionInvoked = true;
                dismissAction();
                actionCommand.TryExecute(actionCommandParameter);
            };
            WkAccessibility.SetSemantics(actionLink, actionText);
            stack.Children.Add(actionLink);
        }

        return stack;
    }

    private void PresentPopup(SfPopup popup)
    {
        if (string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Message))
        {
            _popupHost.SetOpenSilently(false);
            return;
        }

        WkPopupFactory.ApplyOverlayMode(popup, anchored: AnchorView is { Handler: not null });
        popup.ContentTemplate = new DataTemplate(() =>
            BuildTooltipContent(
                Title,
                Message,
                ActionText,
                ActionCommand,
                ActionCommandParameter,
                _popupHost.Close
            )
        );
        WkPopupPlacement.Present(
            popup,
            AnchorView,
            Placement,
            PreferredWidth,
            EstimateHeight(Title, ActionText)
        );
        WkAccessibility.Announce(WkAccessibility.JoinParts(Title, Message));
    }

    private void RefreshOpenTooltip()
    {
        if (!IsOpen)
        {
            return;
        }

        _popupHost.Refresh(popup =>
        {
            popup.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(PreferredWidth);
            popup.ContentTemplate = new DataTemplate(() =>
                BuildTooltipContent(
                    Title,
                    Message,
                    ActionText,
                    ActionCommand,
                    ActionCommandParameter,
                    _popupHost.Close
                )
            );
        });
    }
}
