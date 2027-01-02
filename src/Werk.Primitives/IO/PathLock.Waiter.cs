using System;
using System.Threading;
using System.Threading.Tasks;

namespace Werk.Primitives.IO;

public sealed partial class PathLock
{
    private sealed partial class Waiter(PathLock owner, RelativePath path, bool isWrite)
    {
        private readonly TaskCompletionSource<IDisposable> _completionSource = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        private CancellationTokenRegistration _registration;

        public RelativePath Path => path;
        public bool IsWrite => isWrite;
        public Task<IDisposable> Task => _completionSource.Task;

        public void RegisterCancellation(CancellationToken cancellationToken)
        {
            _registration = cancellationToken.UnsafeRegister(
                static (state, ct) =>
                {
                    if (state is Waiter waiter)
                    {
                        waiter.Cancel(ct);
                    }
                },
                this
            );
        }

        public bool TryGrant(Lease lease)
        {
            _ = _registration.Unregister();
            return _completionSource.TrySetResult(lease);
        }

        public bool TrySetCanceled(CancellationToken cancellationToken)
        {
            _ = _registration.Unregister();
            return _completionSource.TrySetCanceled(cancellationToken);
        }

        public bool TrySetDisposed()
        {
            _ = _registration.Unregister();
            return _completionSource.TrySetException(
                new ObjectDisposedException(typeof(PathLock).FullName)
            );
        }

        private void Cancel(CancellationToken cancellationToken)
        {
            owner.CancelWaiter(this, cancellationToken);
        }
    }
}
