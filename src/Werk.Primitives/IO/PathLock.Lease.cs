using System;
using System.Threading;

namespace Werk.Primitives.IO;

public sealed partial class PathLock
{
    private sealed partial class Lease(PathLock owner, RelativePath path, bool isWrite)
        : IDisposable
    {
        private int _disposed;

        public RelativePath Path => path;
        public bool IsWrite => isWrite;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.Release(this);
            }
        }
    }
}
