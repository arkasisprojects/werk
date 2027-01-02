using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Werk.Primitives.IO;

/// <summary>
/// Provides an asynchronous, hierarchical reader-writer lock keyed by <see cref="RelativePath"/>.
/// </summary>
/// <remarks>
/// Multiple concurrent readers are allowed on overlapping or identical paths.
/// Writers are exclusive against both readers and other writers on any overlapping ancestor or descendant path (determined via <see cref="RelativePath.StartsWith(RelativePath)"/>).
/// Waiters are evaluated in FIFO order to prevent writer starvation.
/// Active leases and waiters are scanned linearly (O(N)), making this lock suited for client-level storage concurrency rather than highly contended server filesystems.
/// This lock is strictly non-reentrant: even acquiring a second read lock on the same async flow deadlocks if a conflicting writer is queued in between.
/// <see cref="RelativePath.Empty"/> acts as a root lock that conflicts with every path in the hierarchy.
/// Pre-disposed and pre-canceled calls return faulted or canceled tasks rather than throwing synchronously.
/// </remarks>
public sealed partial class PathLock : IDisposable
{
    private readonly Lock _syncRoot = new();
    private readonly List<Lease> _activeLeases = [];
    private readonly List<Waiter> _waitQueue = [];

    private bool _isDisposed;

    /// <summary>
    /// Disposes this lock and faults any pending waiters with <see cref="ObjectDisposedException"/>.
    /// </summary>
    /// <remarks>
    /// Already-active leases are not revoked; disposing them after this lock is disposed is a safe no-op.
    /// </remarks>
    public void Dispose()
    {
        List<Waiter> waitersToCancel;

        lock (_syncRoot)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            waitersToCancel = [.. _waitQueue];
            _waitQueue.Clear();
            _activeLeases.Clear();
        }

        foreach (Waiter waiter in waitersToCancel)
        {
            _ = waiter.TrySetDisposed();
        }
    }

    /// <summary>
    /// Acquires a shared read lock covering <paramref name="path"/> and its overlapping hierarchy.
    /// </summary>
    /// <param name="path">The relative path to lock for reading (<see cref="RelativePath.Empty"/> locks the root hierarchy).</param>
    /// <param name="cancellationToken">A token to cancel waiting for the lock.</param>
    /// <returns>
    /// A task that completes with a lease releasing the lock when disposed, faults with <see cref="ObjectDisposedException"/> if this lock is disposed, or cancels if <paramref name="cancellationToken"/> is canceled before acquisition.
    /// </returns>
    public Task<IDisposable> AcquireReadAsync(
        RelativePath path,
        CancellationToken cancellationToken = default
    )
    {
        return AcquireAsync(path, isWrite: false, cancellationToken);
    }

    /// <summary>
    /// Acquires an exclusive write lock covering <paramref name="path"/> and its overlapping hierarchy.
    /// </summary>
    /// <param name="path">The relative path to lock for writing (<see cref="RelativePath.Empty"/> locks the root hierarchy).</param>
    /// <param name="cancellationToken">A token to cancel waiting for the lock.</param>
    /// <returns>
    /// A task that completes with a lease releasing the lock when disposed, faults with <see cref="ObjectDisposedException"/> if this lock is disposed, or cancels if <paramref name="cancellationToken"/> is canceled before acquisition.
    /// </returns>
    public Task<IDisposable> AcquireWriteAsync(
        RelativePath path,
        CancellationToken cancellationToken = default
    )
    {
        return AcquireAsync(path, isWrite: true, cancellationToken);
    }

    private static bool Conflicts(
        RelativePath firstPath,
        bool firstIsWrite,
        RelativePath secondPath,
        bool secondIsWrite
    )
    {
        return (firstIsWrite || secondIsWrite)
            && (firstPath.StartsWith(secondPath) || secondPath.StartsWith(firstPath));
    }

    private void Release(Lease lease)
    {
        lock (_syncRoot)
        {
            if (_isDisposed || !_activeLeases.Remove(lease))
            {
                return;
            }

            DrainWaitQueueCore();
        }
    }

    private void CancelWaiter(Waiter waiter, CancellationToken cancellationToken)
    {
        lock (_syncRoot)
        {
            if (_isDisposed || !_waitQueue.Remove(waiter))
            {
                return;
            }

            _ = waiter.TrySetCanceled(cancellationToken);
            DrainWaitQueueCore();
        }
    }

    private Task<IDisposable> AcquireAsync(
        RelativePath path,
        bool isWrite,
        CancellationToken cancellationToken = default
    )
    {
        lock (_syncRoot)
        {
            if (_isDisposed)
            {
                return Task.FromException<IDisposable>(
                    new ObjectDisposedException(typeof(PathLock).FullName)
                );
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled<IDisposable>(cancellationToken);
            }

            if (CanAcquireCore(path, isWrite, earlierWaiterCount: _waitQueue.Count))
            {
                Lease lease = new(this, path, isWrite);
                _activeLeases.Add(lease);
                return Task.FromResult<IDisposable>(lease);
            }

            Waiter waiter = new(this, path, isWrite);
            _waitQueue.Add(waiter);

            if (cancellationToken.CanBeCanceled)
            {
                waiter.RegisterCancellation(cancellationToken);
            }

            return waiter.Task;
        }
    }

    private bool CanAcquireCore(RelativePath path, bool isWrite, int earlierWaiterCount)
    {
        foreach (Lease active in _activeLeases)
        {
            if (Conflicts(path, isWrite, active.Path, active.IsWrite))
            {
                return false;
            }
        }

        for (int i = 0; i < earlierWaiterCount; i++)
        {
            Waiter earlier = _waitQueue[i];
            if (Conflicts(path, isWrite, earlier.Path, earlier.IsWrite))
            {
                return false;
            }
        }

        return true;
    }

    private void DrainWaitQueueCore()
    {
        int i = 0;
        while (i < _waitQueue.Count)
        {
            Waiter candidate = _waitQueue[i];
            if (!CanAcquireCore(candidate.Path, candidate.IsWrite, earlierWaiterCount: i))
            {
                i++;
                continue;
            }

            _waitQueue.RemoveAt(i);
            Lease lease = new(this, candidate.Path, candidate.IsWrite);
            if (candidate.TryGrant(lease))
            {
                _activeLeases.Add(lease);
            }
        }
    }
}
