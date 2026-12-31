using System;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Coordinates an <see cref="SfPopup"/> lifecycle with an owner element's open-state flag, handling deferred reopen, unload cleanup, and silent state synchronization.
/// </summary>
public sealed partial class WkPopupHost
{
    private readonly VisualElement _owner;
    private readonly SfPopup _popup;
    private readonly Func<bool> _getIsOpen;
    private readonly Action<bool> _setIsOpen;
    private readonly Action<SfPopup> _present;
    private readonly Func<bool>? _canOpen;
    private readonly Action<bool>? _onClosed;
    private readonly Action? _onDetaching;
    private readonly Func<View>? _buildContent;
    private VisualElement? _trackedUnloadHost;
    private bool _isDismissing;
    private bool _pendingReopen;
    private bool _isSyncingOpenState;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPopupHost"/> class bound to <paramref name="owner"/> and <paramref name="popup"/>.
    /// </summary>
    /// <param name="owner">The visual element whose unload and handler-detach events dismiss and clean up <paramref name="popup"/>.</param>
    /// <param name="popup">The managed <see cref="SfPopup"/> instance.</param>
    /// <param name="getIsOpen">Delegate returning the owner's current open-state flag.</param>
    /// <param name="setIsOpen">Delegate updating the owner's open-state flag.</param>
    /// <param name="present">Delegate invoked to show <paramref name="popup"/>.</param>
    /// <param name="canOpen">Optional predicate checked before opening; when it returns <see langword="false"/>, the open flag is reset silently.</param>
    /// <param name="onClosed">Optional callback invoked after the popup closes, receiving <see langword="true"/> when dismissed while the open flag was still set.</param>
    /// <param name="onDetaching">Optional callback invoked during owner unload or handler detachment cleanup.</param>
    /// <param name="buildContent">Optional factory used by <see cref="Refresh()"/> to rebuild the popup content template.</param>
    public WkPopupHost(
        VisualElement owner,
        SfPopup popup,
        Func<bool> getIsOpen,
        Action<bool> setIsOpen,
        Action<SfPopup> present,
        Func<bool>? canOpen = null,
        Action<bool>? onClosed = null,
        Action? onDetaching = null,
        Func<View>? buildContent = null
    )
    {
        _owner = owner;
        _popup = popup;
        _getIsOpen = getIsOpen;
        _setIsOpen = setIsOpen;
        _present = present;
        _canOpen = canOpen;
        _onClosed = onClosed;
        _onDetaching = onDetaching;
        _buildContent = buildContent;
        _popup.Closed += OnPopupClosed;
        owner.Unloaded += OnOwnerUnloaded;
        owner.HandlerChanging += OnHandlerChanging;
    }

    /// <summary>
    /// Gets a value indicating whether the host is currently updating the owner's open-state flag internally via <see cref="SetOpenSilently"/>.
    /// </summary>
    public bool IsSyncingOpenState => _isSyncingOpenState;

    /// <summary>
    /// Creates a <see cref="WkPopupHost"/> preconfigured with a modal picker popup that synchronizes open state with <paramref name="shell"/>.
    /// </summary>
    /// <param name="owner">The picker control owning the popup.</param>
    /// <param name="shell">The <see cref="WkPickerFieldShell"/> whose open styling mirrors the popup state.</param>
    /// <param name="getIsOpen">Delegate returning the owner's current open-state flag.</param>
    /// <param name="setIsOpen">Delegate updating the owner's open-state flag.</param>
    /// <param name="buildContent">Factory producing the popup body view each time the picker opens or refreshes.</param>
    /// <param name="preferredWidth">Preferred modal popup width before responsive clamping.</param>
    /// <param name="canOpen">Optional predicate checked before opening; defaults to checking <see cref="VisualElement.IsEnabled"/> on <paramref name="owner"/>.</param>
    /// <returns>A configured <see cref="WkPopupHost"/> instance.</returns>
    public static WkPopupHost CreatePicker(
        VisualElement owner,
        WkPickerFieldShell shell,
        Func<bool> getIsOpen,
        Action<bool> setIsOpen,
        Func<View> buildContent,
        double preferredWidth = WkPopupFactory.ModalWidth,
        Func<bool>? canOpen = null
    )
    {
        SfPopup popup = WkPopupFactory.CreateModalPopup(
            preferredWidth: preferredWidth,
            cornerRadius: CornerRadii.Medium
        );
        return new WkPopupHost(
            owner,
            popup,
            getIsOpen,
            setIsOpen,
            p =>
            {
                shell.SetOpen(true);
                p.WidthRequest = WkPopupFactory.ResolveResponsiveWidth(preferredWidth);
                p.ContentTemplate = new DataTemplate(buildContent);
                p.Show();
            },
            canOpen: canOpen ?? (() => owner.IsEnabled),
            onClosed: _ => shell.SetOpen(false),
            onDetaching: () => shell.SetOpen(false),
            buildContent: buildContent
        );
    }

    /// <summary>
    /// Handles changes to the owner's open-state property, opening or dismissing the popup unless <see cref="IsSyncingOpenState"/> is <see langword="true"/>.
    /// </summary>
    /// <param name="open">The requested open state.</param>
    public void HandleOpenChanged(bool open)
    {
        if (IsSyncingOpenState)
        {
            return;
        }

        if (open)
        {
            if (_canOpen is not null && !_canOpen())
            {
                SetOpenSilently(false);
                return;
            }

            if (_isDismissing)
            {
                _pendingReopen = true;
                return;
            }

            AttachUnloadHost();
            _present(_popup);
            if (!_popup.IsOpen)
            {
                DetachUnloadHost();
                SetOpenSilently(false);
                _onClosed?.Invoke(false);
            }
        }
        else
        {
            _pendingReopen = false;
            DismissCore();
        }
    }

    /// <summary>
    /// Resets the owner's open-state flag silently and dismisses the popup if open.
    /// </summary>
    public void Close()
    {
        SetOpenSilently(false);
        DismissCore();
    }

    /// <summary>
    /// Updates the owner's open-state flag inside a <see cref="WkSyncScope"/> so re-entrant calls to <see cref="HandleOpenChanged"/> are ignored, cancelling any pending reopen.
    /// </summary>
    /// <param name="value">The new open-state value to assign.</param>
    public void SetOpenSilently(bool value)
    {
        _pendingReopen = false;
        using WkSyncScope _ = new(ref _isSyncingOpenState);
        _setIsOpen(value);
    }

    /// <summary>
    /// Rebuilds the popup content template using the configured content factory and refreshes the popup if it is currently open and not dismissing.
    /// </summary>
    public void Refresh()
    {
        if (_buildContent is { } builder)
        {
            Refresh(popup => popup.ContentTemplate = new DataTemplate(builder));
        }
    }

    /// <summary>
    /// Applies <paramref name="updateTemplate"/> and refreshes the popup if it is currently open and not dismissing.
    /// </summary>
    /// <param name="updateTemplate">Delegate that updates the popup's template or visual state before refreshing.</param>
    public void Refresh(Action<SfPopup> updateTemplate)
    {
        if (_getIsOpen() && !_isDismissing && _popup.IsOpen)
        {
            updateTemplate(_popup);
            _popup.Refresh();
        }
    }

    private void DismissCore()
    {
        if (_popup.IsOpen)
        {
            _isDismissing = true;
        }

        _popup.Dismiss();
        if (!_popup.IsOpen)
        {
            _isDismissing = false;
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _isDismissing = false;
        WkPopupFactory.DetachPopup(_popup, clearContentTemplate: true);

        if (_pendingReopen)
        {
            _pendingReopen = false;
            if (_getIsOpen() && (_canOpen is null || _canOpen()))
            {
                AttachUnloadHost();
                _present(_popup);
                if (!_popup.IsOpen)
                {
                    DetachUnloadHost();
                    SetOpenSilently(false);
                    _onClosed?.Invoke(false);
                }

                return;
            }

            DetachUnloadHost();
            SetOpenSilently(false);
            _onClosed?.Invoke(false);
            return;
        }

        DetachUnloadHost();

        bool dismissedByUser = _getIsOpen();
        if (dismissedByUser)
        {
            SetOpenSilently(false);
        }

        _onClosed?.Invoke(dismissedByUser);
    }

    private void OnOwnerUnloaded(object? sender, EventArgs e)
    {
        CleanupOnDetach();
    }

    private void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is not null)
        {
            return;
        }

        CleanupOnDetach();
    }

    private void CleanupOnDetach()
    {
        DetachUnloadHost();
        _pendingReopen = false;
        if (_getIsOpen())
        {
            SetOpenSilently(false);
        }

        if (_popup.IsOpen)
        {
            _isDismissing = true;
        }

        _popup.Dismiss();
        if (!_popup.IsOpen)
        {
            _isDismissing = false;
        }

        _onDetaching?.Invoke();
        WkPopupFactory.DetachPopup(_popup, clearContentTemplate: true);
    }

    private void AttachUnloadHost()
    {
        DetachUnloadHost();
        VisualElement? host = WkPopupFactory.ResolveUnloadHost(_owner);
        if (host is not null && !ReferenceEquals(host, _owner))
        {
            _trackedUnloadHost = host;
            host.Unloaded += OnOwnerUnloaded;
        }
    }

    private void DetachUnloadHost()
    {
        if (_trackedUnloadHost is { } host)
        {
            host.Unloaded -= OnOwnerUnloaded;
            _trackedUnloadHost = null;
        }
    }
}
