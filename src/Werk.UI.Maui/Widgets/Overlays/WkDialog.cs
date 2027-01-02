using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Centered modal dialog supporting declarative <see cref="IsOpen"/> binding, custom <see cref="BodyContent"/>, or imperative <see cref="ShowAlertAsync"/>, <see cref="ShowConfirmAsync"/>, and <see cref="ShowPromptAsync"/> helpers.
/// Use <see cref="WkBottomSheet"/> or <see cref="WkSideSheet"/> for edge-anchored sheets and <see cref="WkPopover"/> or <see cref="WkActionMenu"/> for anchored popups.
/// </summary>
public sealed partial class WkDialog : ContentView
{
    private readonly WkPopupHost _popupHost;
    private readonly WkCommandSubscription _confirmSubscription;
    private readonly WkCommandSubscription _cancelSubscription;
    private VerticalStackLayout? _activeBodyHost;
    private View? _attachedBody;
    private WkButton? _confirmButton;
    private WkButton? _cancelButton;
    private Func<bool>? _beforeConfirm;
    private Action? _onDetachedCallback;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDialog"/> class.
    /// </summary>
    public WkDialog()
    {
        SfPopup popup = WkPopupFactory.CreateModalPopup(
            preferredWidth: WkPopupFactory.DialogWidth,
            cornerRadius: CornerRadii.Large,
            autoSizeHeight: true,
            dismissOnOutsideTap: true
        );
        _popupHost = new(
            this,
            popup,
            () => IsOpen,
            value => IsOpen = value,
            PresentPopup,
            onClosed: HandlePopupClosed,
            onDetaching: HandleHostDetaching
        );
        _confirmSubscription = new(this, UpdateCommandButtonStates);
        _cancelSubscription = new(this, UpdateCommandButtonStates);

        IsVisible = false;
        InputTransparent = true;
    }

    /// <summary>
    /// Occurs when the user confirms the dialog before <see cref="ConfirmCommand"/> executes.
    /// </summary>
    public event EventHandler? Confirmed;

    /// <summary>
    /// Occurs when the user cancels or dismisses the dialog without confirming.
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// Gets or sets the heading text displayed at the top of the dialog. Defaults to <see cref="string.Empty"/>.
    /// </summary>
    [BindableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional body message displayed beneath <see cref="Title"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Message { get; set; }

    /// <summary>
    /// Gets or sets optional custom content rendered inside the scrollable dialog body beneath <see cref="Message"/>.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the label for the confirm button. Defaults to <see cref="string.Empty"/>, which hides the confirm button when blank.
    /// </summary>
    [BindableProperty]
    public partial string ConfirmText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional label for the cancel button; omitted when <see langword="null"/> or whitespace.
    /// </summary>
    [BindableProperty]
    public partial string? CancelText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the confirm button uses destructive styling.
    /// </summary>
    [BindableProperty]
    public partial bool IsDestructive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the modal dialog is open.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default so outside-tap dismissal synchronizes back to the bound property.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the user confirms the dialog.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ConfirmCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the user cancels or dismisses the dialog.
    /// </summary>
    [BindableProperty]
    public partial ICommand? CancelCommand { get; set; }

    /// <summary>
    /// Displays a modal alert dialog with a single acknowledgment button.
    /// </summary>
    /// <param name="title">The dialog heading text.</param>
    /// <param name="message">The alert message text.</param>
    /// <param name="okText">Optional acknowledgment button label; falls back to the localized OK label when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Token that closes the dialog and cancels the returned task when signaled.</param>
    /// <returns>A task that completes when the dialog is dismissed or detached, or is canceled when <paramref name="cancellationToken"/> fires.</returns>
    public static Task ShowAlertAsync(
        string title,
        string message,
        string? okText = null,
        CancellationToken cancellationToken = default
    )
    {
        return ShowModalCoreAsync(
            () =>
                new WkDialog
                {
                    Title = title,
                    Message = message,
                    ConfirmText = okText ?? WkUIStrings.Current.Ok,
                    CancelText = null,
                },
            static _ => true,
            cancelledResult: false,
            cancellationToken
        );
    }

    /// <summary>
    /// Displays a modal confirmation dialog and returns whether the user confirmed.
    /// </summary>
    /// <param name="title">The dialog heading text.</param>
    /// <param name="message">The confirmation message text.</param>
    /// <param name="confirmText">The label for the confirm button.</param>
    /// <param name="cancelText">Optional label for the cancel button; omitted when <see langword="null"/> or whitespace.</param>
    /// <param name="isDestructive"><see langword="true"/> to style the confirm button as destructive; otherwise <see langword="false"/>.</param>
    /// <param name="cancellationToken">Token that closes the dialog and cancels the returned task when signaled.</param>
    /// <returns>A task that resolves to <see langword="true"/> when confirmed, or <see langword="false"/> when canceled, dismissed, or detached.</returns>
    public static Task<bool> ShowConfirmAsync(
        string title,
        string message,
        string confirmText,
        string? cancelText = null,
        bool isDestructive = false,
        CancellationToken cancellationToken = default
    )
    {
        return ShowModalCoreAsync(
            () =>
                new WkDialog
                {
                    Title = title,
                    Message = message,
                    ConfirmText = confirmText,
                    CancelText = cancelText,
                    IsDestructive = isDestructive,
                },
            static _ => true,
            cancelledResult: false,
            cancellationToken
        );
    }

    /// <summary>
    /// Displays a modal text-input prompt dialog and returns the submitted value.
    /// </summary>
    /// <param name="title">The dialog heading text.</param>
    /// <param name="message">Optional descriptive text displayed above the input field.</param>
    /// <param name="placeholder">Optional placeholder text shown inside the input field.</param>
    /// <param name="initialValue">Optional initial text populated in the input field.</param>
    /// <param name="confirmText">Optional confirm button label; falls back to the localized OK label when <see langword="null"/>.</param>
    /// <param name="cancelText">Optional cancel button label; falls back to the localized Cancel label when <see langword="null"/>.</param>
    /// <param name="fieldLabel">Optional label displayed above the input field.</param>
    /// <param name="keyboard">Optional soft keyboard configuration; defaults to <see cref="Keyboard.Default"/>.</param>
    /// <param name="isPassword"><see langword="true"/> to mask input characters; otherwise <see langword="false"/>.</param>
    /// <param name="validator">Optional callback returning an error message when the input is invalid, or <see langword="null"/> or whitespace when valid. Invalid values block confirmation and display inline error text.</param>
    /// <param name="cancellationToken">Token that closes the dialog and cancels the returned task when signaled.</param>
    /// <returns>A task that resolves to the entered text when confirmed, or <see langword="null"/> when canceled, dismissed, or detached.</returns>
    public static Task<string?> ShowPromptAsync(
        string title,
        string? message = null,
        string? placeholder = null,
        string? initialValue = null,
        string? confirmText = null,
        string? cancelText = null,
        string? fieldLabel = null,
        Keyboard? keyboard = null,
        bool isPassword = false,
        Func<string, string?>? validator = null,
        CancellationToken cancellationToken = default
    )
    {
        return ShowModalCoreAsync<string?>(
            () =>
            {
                WkTextField input = new()
                {
                    Label = fieldLabel,
                    Placeholder = placeholder,
                    Text = initialValue ?? string.Empty,
                    Keyboard = keyboard ?? Keyboard.Default,
                    IsPassword = isPassword,
                };
                WkDialog dialog = new()
                {
                    Title = title,
                    Message = message,
                    BodyContent = input,
                    ConfirmText = confirmText ?? WkUIStrings.Current.Ok,
                    CancelText = cancelText ?? WkUIStrings.Current.Cancel,
                };

                bool Validate()
                {
                    string? error = validator?.Invoke(input.Text ?? string.Empty);
                    bool isValid = string.IsNullOrWhiteSpace(error);
                    input.ErrorText = isValid ? null : error;
                    input.HasError = !isValid;
                    return isValid;
                }

                input.Loaded += (_, _) => _ = input.Focus();
                if (validator is not null)
                {
                    input.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(WkTextField.Text) && input.HasError)
                        {
                            _ = Validate();
                        }
                    };
                    dialog._beforeConfirm = Validate;
                }

                input.Completed += (_, _) => dialog.DismissWithConfirm();
                return dialog;
            },
            dialog => (dialog.BodyContent as WkTextField)?.Text ?? string.Empty,
            cancelledResult: null,
            cancellationToken
        );
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
            case nameof(Message):
            case nameof(BodyContent):
            case nameof(ConfirmText):
            case nameof(CancelText):
            case nameof(IsDestructive):
                _popupHost.Refresh(popup =>
                {
                    DetachBodyContent();
                    popup.ContentTemplate = new DataTemplate(BuildDialogContent);
                });
                break;
            case nameof(ConfirmCommand):
                _confirmSubscription.Set(ConfirmCommand);
                UpdateCommandButtonStates();
                break;
            case nameof(CancelCommand):
                _cancelSubscription.Set(CancelCommand);
                UpdateCommandButtonStates();
                break;
            case nameof(IsOpen):
                _popupHost.HandleOpenChanged(IsOpen);
                break;
        }
    }

    private static Task<TResult> ShowModalCoreAsync<TResult>(
        Func<WkDialog> createDialog,
        Func<WkDialog, TResult> getConfirmedResult,
        TResult cancelledResult,
        CancellationToken cancellationToken
    )
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<TResult>(cancellationToken);
        }

        TaskCompletionSource<TResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationTokenRegistration registration = default;

        void ShowOnMainThread()
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _ = tcs.TrySetCanceled(cancellationToken);
                return;
            }

            WkDialog dialog = createDialog();
            dialog.Confirmed += (_, _) =>
            {
                registration.Dispose();
                _ = tcs.TrySetResult(getConfirmedResult(dialog));
            };
            dialog.Cancelled += (_, _) =>
            {
                registration.Dispose();
                _ = tcs.TrySetResult(cancelledResult);
            };
            dialog._onDetachedCallback = () =>
            {
                registration.Dispose();
                _ = tcs.TrySetResult(cancelledResult);
            };

            if (cancellationToken.CanBeCanceled)
            {
                registration = cancellationToken.Register(() =>
                {
                    if (MainThread.IsMainThread)
                    {
                        dialog._popupHost.Close();
                    }
                    else
                    {
                        MainThread.BeginInvokeOnMainThread(dialog._popupHost.Close);
                    }

                    _ = tcs.TrySetCanceled(cancellationToken);
                });
            }

            if (cancellationToken.IsCancellationRequested)
            {
                registration.Dispose();
                _ = tcs.TrySetCanceled(cancellationToken);
                return;
            }

            dialog.IsOpen = true;
            if (!dialog.IsOpen && !tcs.Task.IsCompleted)
            {
                registration.Dispose();
                _ = tcs.TrySetResult(cancelledResult);
            }
        }

        if (MainThread.IsMainThread)
        {
            ShowOnMainThread();
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(ShowOnMainThread);
        }

        return tcs.Task;
    }

    private VerticalStackLayout BuildDialogContent()
    {
        DetachBodyContent();
        _confirmButton = null;
        _cancelButton = null;

        VerticalStackLayout stack = new VerticalStackLayout { Spacing = Spacings.Space200 }
            .Padding(Spacings.Space300)
            .DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainerHigh);

        if (!string.IsNullOrWhiteSpace(Title))
        {
            stack.Children.Add(
                new WkLabel { Text = Title, Variant = WkLabelVariant.HeadlineSmall }
            );
        }

        VerticalStackLayout bodyStack = new() { Spacing = Spacings.Space150 };
        if (!string.IsNullOrWhiteSpace(Message))
        {
            bodyStack.Children.Add(
                new WkLabel
                {
                    Text = Message,
                    Variant = WkLabelVariant.BodyMedium,
                    Tone = WkTone.Muted,
                }
            );
        }

        if (BodyContent is not null)
        {
            _activeBodyHost = bodyStack;
            _attachedBody = BodyContent;
            bodyStack.Children.Add(BodyContent);
        }

        if (bodyStack.Children.Count > 0)
        {
            stack.Children.Add(
                new ScrollView
                {
                    MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(
                        WkPopupFactory.ScrollMaxHeight,
                        verticalMargin: WkPopupFactory.VerticalOverlayMargin
                    ),
                    Content = bodyStack,
                }
            );
        }

        string? cancelText = string.IsNullOrWhiteSpace(CancelText) ? null : CancelText;
        string? confirmText = string.IsNullOrWhiteSpace(ConfirmText) ? null : ConfirmText;
        if (confirmText is null && cancelText is null)
        {
            return stack;
        }

        Grid footer = new Grid { ColumnSpacing = Spacings.Space100 }
            .Margins(top: Spacings.Space100)
            .FillHorizontal();

        WkButton? cancelButton = null;
        if (cancelText is not null)
        {
            cancelButton = new()
            {
                Text = cancelText,
                Variant = WkButtonVariant.Outlined,
                IsEnabled = _cancelSubscription.CanExecute(),
            };
            cancelButton.Clicked += (_, _) => DismissWithCancel();
        }

        WkButton? confirmButton = null;
        if (confirmText is not null)
        {
            confirmButton = new()
            {
                Text = confirmText,
                Variant = IsDestructive ? WkButtonVariant.Destructive : WkButtonVariant.Primary,
                IsEnabled = _confirmSubscription.CanExecute(),
            };
            confirmButton.Clicked += (_, _) => DismissWithConfirm();
        }

        _cancelButton = cancelButton;
        _confirmButton = confirmButton;

        if (cancelButton is not null && confirmButton is not null)
        {
            footer.ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star
            );
            footer.Children.Add(cancelButton.FillHorizontal().Column(0));
            footer.Children.Add(confirmButton.FillHorizontal().Column(1));
        }
        else if ((confirmButton ?? cancelButton) is { } singleButton)
        {
            footer.ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Auto
            );
            footer.Children.Add(singleButton.End().Column(1));
        }

        stack.Children.Add(footer);
        return stack;
    }

    private void PresentPopup(SfPopup popup)
    {
        DetachBodyContent();
        popup.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(WkPopupFactory.DialogWidth);
        popup.ContentTemplate = new DataTemplate(BuildDialogContent);
        popup.Show();
        WkAccessibility.Announce(WkAccessibility.JoinParts(Title, Message));
    }

    private void DetachBodyContent()
    {
        if (_attachedBody is { } attached)
        {
            _activeBodyHost?.Children.Remove(attached);
            WkOverlayChrome.DetachFromParent(attached);
        }

        if (BodyContent is { } body && !ReferenceEquals(body, _attachedBody))
        {
            _activeBodyHost?.Children.Remove(body);
            WkOverlayChrome.DetachFromParent(body);
        }

        _attachedBody = null;
        _activeBodyHost = null;
    }

    private void HandleHostDetaching()
    {
        DetachBodyContent();
        _onDetachedCallback?.Invoke();
    }

    private void DismissWithConfirm()
    {
        if (!IsOpen || !_confirmSubscription.CanExecute() || _beforeConfirm?.Invoke() == false)
        {
            return;
        }

        _popupHost.Close();
        Confirmed?.Invoke(this, EventArgs.Empty);
        ConfirmCommand.TryExecute();
    }

    private void DismissWithCancel()
    {
        if (!IsOpen || !_cancelSubscription.CanExecute())
        {
            return;
        }

        _popupHost.Close();
        Cancelled?.Invoke(this, EventArgs.Empty);
        CancelCommand.TryExecute();
    }

    private void HandlePopupClosed(bool dismissedByUser)
    {
        DetachBodyContent();
        _confirmButton = null;
        _cancelButton = null;

        if (dismissedByUser)
        {
            Cancelled?.Invoke(this, EventArgs.Empty);
            CancelCommand.TryExecute();
        }
    }

    private void UpdateCommandButtonStates()
    {
        _confirmButton?.IsEnabled = _confirmSubscription.CanExecute();
        _cancelButton?.IsEnabled = _cancelSubscription.CanExecute();
    }
}
