using System;
using System.Collections.Specialized;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Manages a lifecycle-aware <see cref="INotifyCollectionChanged"/> subscription for a <see cref="VisualElement"/>, marshaling callbacks to the UI thread.
/// </summary>
public sealed partial class WkCollectionSubscription
{
    private readonly VisualElement _owner;
    private readonly Action _onChanged;
    private INotifyCollectionChanged? _collection;
    private bool _subscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCollectionSubscription"/> class bound to <paramref name="owner"/>.
    /// </summary>
    /// <param name="owner">The visual element whose handler lifecycle controls when the subscription is active.</param>
    /// <param name="onChanged">Callback invoked on the main thread when the collection changes or when the handler attaches with an active collection.</param>
    public WkCollectionSubscription(VisualElement owner, Action onChanged)
    {
        _owner = owner;
        _onChanged = onChanged;
        owner.HandlerChanging += OnHandlerChanging;
        owner.HandlerChanged += OnHandlerChanged;
    }

    /// <summary>
    /// Replaces the observed collection, subscribing immediately if <paramref name="items"/> implements <see cref="INotifyCollectionChanged"/> and the owner has an active handler.
    /// </summary>
    /// <param name="items">The new items source to observe, or <see langword="null"/> to detach.</param>
    public void Set(object? items)
    {
        INotifyCollectionChanged? next = items as INotifyCollectionChanged;
        if (ReferenceEquals(_collection, next))
        {
            return;
        }

        Unsubscribe();
        _collection = next;
        if (_owner.Handler is not null)
        {
            Subscribe();
        }
    }

    private void Subscribe()
    {
        if (_collection is not null && !_subscribed)
        {
            _collection.CollectionChanged += OnCollectionChanged;
            _subscribed = true;
        }
    }

    private void Unsubscribe()
    {
        if (_collection is not null && _subscribed)
        {
            _collection.CollectionChanged -= OnCollectionChanged;
            _subscribed = false;
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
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
        if (_owner.Handler is not null && _collection is not null && !_subscribed)
        {
            Subscribe();
            _onChanged();
        }
    }
}
