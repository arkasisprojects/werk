using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Lightweight anchored confirmation popover without a backdrop scrim for quick inline approve/delete actions near a trigger button.
/// Use <see cref="WkDialog"/> for centered modal confirmations with a scrim.
/// </summary>
public sealed partial class WkConfirmPopover : ContentView
{
    private const double DefaultPreferredWidth = 280.0;
    private const double EstimatedHeight = 140.0;

    private readonly WkPopupHost _popupHost;
    private readonly WkCommandSubscription _commandSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkConfirmPopover"/> class.
    /// </summary>
    public WkConfirmPopover()
    {
        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: true,
            preferredWidth: DefaultPreferredWidth
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: dismissedByUser =>
            {
                if (dismissedByUser)
                {
                    Cancelled?.Invoke(this, EventArgs.Empty);
                }
            }
        );
        _commandSubscription = new(this, RefreshOpenPopover);

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when the user confirms the popover action and <see cref="ConfirmCommand"/> has been invoked.
    /// </summary>
    public event EventHandler? Confirmed;

    /// <summary>
    /// Occurs when the user cancels or dismisses the popover without confirming.
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// Gets or sets the optional heading text displayed at the top of the popover.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the confirmation message displayed in the popover body. Defaults to <see cref="string.Empty"/>.
    /// </summary>
    [BindableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional label for the confirm button; falls back to the localized default when <see langword="null"/> or whitespace.
    /// </summary>
    [BindableProperty]
    public partial string? ConfirmText { get; set; }

    /// <summary>
    /// Gets or sets the optional label for the cancel button; falls back to the localized default when <see langword="null"/> or whitespace.
    /// </summary>
    [BindableProperty]
    public partial string? CancelText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the confirm button uses destructive styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsDestructive { get; set; }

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
    /// Gets or sets the optional command executed when the user confirms the popover.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ConfirmCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter passed to <see cref="ConfirmCommand"/> for availability checks and execution.
    /// </summary>
    [BindableProperty]
    public partial object? ConfirmCommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the confirmation popover is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Displays a transient confirmation popover anchored to <paramref name="anchor"/>.
    /// </summary>
    /// <param name="anchor">The view to anchor the popover to, or <see langword="null"/> to present it unanchored.</param>
    /// <param name="title">Optional heading text displayed above <paramref name="message"/>.</param>
    /// <param name="message">The confirmation message shown in the popover body.</param>
    /// <param name="onConfirm">Optional callback invoked when the user clicks the confirm button.</param>
    /// <param name="onCancel">Optional callback invoked when the user clicks cancel or dismisses the popover without confirming.</param>
    /// <param name="confirmText">Optional confirm button label; falls back to the localized default when <see langword="null"/> or whitespace.</param>
    /// <param name="cancelText">Optional cancel button label; falls back to the localized default when <see langword="null"/> or whitespace.</param>
    /// <param name="isDestructive"><see langword="true"/> to style the confirm button as destructive; otherwise <see langword="false"/>.</param>
    /// <param name="placement">Preferred placement relative to <paramref name="anchor"/>.</param>
    public static void Show(
        View? anchor,
        string? title,
        string message,
        Action? onConfirm = null,
        Action? onCancel = null,
        string? confirmText = null,
        string? cancelText = null,
        bool isDestructive = false,
        WkActionMenuPlacement placement = WkActionMenuPlacement.Auto
    )
    {
        SfPopup popup = WkPopupFactory.CreatePopoverPopup(
            anchored: anchor is { Handler: not null },
            preferredWidth: DefaultPreferredWidth
        );
        bool resolved = false;
        popup.Closed += (_, _) =>
        {
            WkPopupFactory.DetachPopup(popup, clearContentTemplate: true);
            if (!resolved)
            {
                onCancel?.Invoke();
            }
        };
        WkPopupFactory.AttachStaticUnloadHost(popup, anchor);
        popup.ContentTemplate = new DataTemplate(() =>
            BuildContent(
                title,
                message,
                confirmText,
                cancelText,
                isDestructive,
                onConfirm: () =>
                {
                    if (resolved)
                    {
                        return;
                    }

                    resolved = true;
                    popup.Dismiss();
                    onConfirm?.Invoke();
                },
                onCancel: () =>
                {
                    if (resolved)
                    {
                        return;
                    }

                    resolved = true;
                    popup.Dismiss();
                    onCancel?.Invoke();
                }
            )
        );
        WkPopupPlacement.Present(popup, anchor, placement, DefaultPreferredWidth, EstimatedHeight);
        WkAccessibility.Announce(WkAccessibility.JoinParts(title, message));
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(ConfirmCommand):
                _commandSubscription.Set(ConfirmCommand);
                RefreshOpenPopover();
                break;
            case nameof(Title):
            case nameof(Message):
            case nameof(ConfirmText):
            case nameof(CancelText):
            case nameof(IsDestructive):
            case nameof(ConfirmCommandParameter):
                RefreshOpenPopover();
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static VerticalStackLayout BuildContent(
        string? title,
        string message,
        string? confirmText,
        string? cancelText,
        bool isDestructive,
        Action onConfirm,
        Action onCancel,
        bool confirmEnabled = true
    )
    {
        VerticalStackLayout stack = new VerticalStackLayout { Spacing = Spacings.Space100 }
            .Padding(Spacings.Space200)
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

        WkButton cancelButton = new()
        {
            Text = string.IsNullOrWhiteSpace(cancelText) ? WkUIStrings.Current.Cancel : cancelText,
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        cancelButton.Clicked += (_, _) => onCancel();

        WkButton confirmButton = new()
        {
            Text = string.IsNullOrWhiteSpace(confirmText)
                ? WkUIStrings.Current.Confirm
                : confirmText,
            Variant = isDestructive ? WkButtonVariant.Destructive : WkButtonVariant.Primary,
            Size = WkSize.Small,
            IsEnabled = confirmEnabled,
        };
        confirmButton.Clicked += (_, _) => onConfirm();

        stack.Children.Add(
            new HorizontalStackLayout
            {
                Spacing = Spacings.Space100,
                HorizontalOptions = LayoutOptions.End,
                Margin = new Thickness(0.0, Spacings.Space50, 0.0, 0.0),
                Children = { cancelButton, confirmButton },
            }
        );

        return stack;
    }

    private void PresentPopup(SfPopup popup)
    {
        WkPopupFactory.ApplyOverlayMode(popup, anchored: AnchorView is { Handler: not null });
        popup.ContentTemplate = new DataTemplate(BuildDeclarativeContent);
        WkPopupPlacement.Present(
            popup,
            AnchorView,
            Placement,
            DefaultPreferredWidth,
            EstimatedHeight
        );
        WkAccessibility.Announce(WkAccessibility.JoinParts(Title, Message));
    }

    private VerticalStackLayout BuildDeclarativeContent()
    {
        bool canConfirm = IsEnabled && _commandSubscription.CanExecute(ConfirmCommandParameter);
        return BuildContent(
            Title,
            Message,
            ConfirmText,
            CancelText,
            IsDestructive,
            onConfirm: () =>
            {
                if (!IsEnabled || !_commandSubscription.CanExecute(ConfirmCommandParameter))
                {
                    return;
                }

                _popupHost.Close();
                ConfirmCommand.TryExecute(ConfirmCommandParameter);
                Confirmed?.Invoke(this, EventArgs.Empty);
            },
            onCancel: () =>
            {
                _popupHost.Close();
                Cancelled?.Invoke(this, EventArgs.Empty);
            },
            confirmEnabled: canConfirm
        );
    }

    private void RefreshOpenPopover()
    {
        if (!IsOpen)
        {
            return;
        }

        _popupHost.Refresh(popup =>
            popup.ContentTemplate = new DataTemplate(BuildDeclarativeContent)
        );
    }
}
