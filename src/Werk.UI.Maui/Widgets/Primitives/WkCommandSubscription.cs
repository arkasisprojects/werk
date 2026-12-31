using System;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Manages a lifecycle-aware <see cref="ICommand.CanExecuteChanged"/> subscription for a <see cref="VisualElement"/>, marshaling callbacks to the UI thread.
/// </summary>
public sealed partial class WkCommandSubscription
{
    private readonly VisualElement _owner;
    private readonly Action _onChanged;
    private ICommand? _command;
    private bool _subscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCommandSubscription"/> class bound to <paramref name="owner"/>.
    /// </summary>
    /// <param name="owner">The visual element whose handler lifecycle controls when the subscription is active.</param>
    /// <param name="onChanged">Callback invoked on the main thread when <see cref="ICommand.CanExecuteChanged"/> fires or when the handler attaches with an active command.</param>
    public WkCommandSubscription(VisualElement owner, Action onChanged)
    {
        _owner = owner;
        _onChanged = onChanged;
        owner.HandlerChanging += OnHandlerChanging;
        owner.HandlerChanged += OnHandlerChanged;
    }

    /// <summary>
    /// Replaces the observed command, subscribing immediately if the owner has an active handler.
    /// </summary>
    /// <param name="command">The command to observe, or <see langword="null"/> to detach.</param>
    public void Set(ICommand? command)
    {
        if (ReferenceEquals(_command, command))
        {
            return;
        }

        Unsubscribe();
        _command = command;
        if (_owner.Handler is not null)
        {
            Subscribe();
        }
    }

    /// <summary>
    /// Evaluates whether the current command can execute with <paramref name="parameter"/>.
    /// </summary>
    /// <param name="parameter">Optional data passed to <see cref="ICommand.CanExecute"/>.</param>
    /// <returns><see langword="true"/> when no command is set or <see cref="ICommand.CanExecute"/> returns <see langword="true"/>; otherwise, <see langword="false"/>.</returns>
    public bool CanExecute(object? parameter = null)
    {
        return _command is null || _command.CanExecute(parameter);
    }

    private void Subscribe()
    {
        if (_command is not null && !_subscribed)
        {
            _command.CanExecuteChanged += OnCanExecuteChanged;
            _subscribed = true;
        }
    }

    private void Unsubscribe()
    {
        if (_command is not null && _subscribed)
        {
            _command.CanExecuteChanged -= OnCanExecuteChanged;
            _subscribed = false;
        }
    }

    private void OnCanExecuteChanged(object? sender, EventArgs e)
    {
        if (MainThread.IsMainThread)
        {
            if (_subscribed)
            {
                _onChanged();
            }
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_subscribed)
                {
                    _onChanged();
                }
            });
        }
    }

    private void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.NewHandler is null)
        {
            Unsubscribe();
        }
    }

    private void OnHandlerChanged(object? sender, EventArgs e)
    {
        if (_owner.Handler is not null && _command is not null && !_subscribed)
        {
            Subscribe();
            _onChanged();
        }
    }
}
