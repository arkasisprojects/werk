using System;
using System.IO;
using System.Threading.Tasks;

namespace Werk.Primitives.IO;

/// <summary>
/// Wraps a <see cref="Stream"/> and disposes an associated <paramref name="owner"/> resource after disposing <paramref name="innerStream"/>.
/// </summary>
/// <param name="innerStream">The wrapped stream.</param>
/// <param name="owner">The owning resource disposed alongside this stream (asynchronously when implementing <see cref="IAsyncDisposable"/>).</param>
/// <remarks>
/// <paramref name="owner"/> is still disposed even if disposing <paramref name="innerStream"/> throws.
/// </remarks>
public sealed partial class OwningStream(Stream innerStream, IDisposable owner)
    : DelegatingStream(innerStream)
{
    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        try
        {
            await base.DisposeAsyncCore();
        }
        finally
        {
            if (owner is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                owner.Dispose();
            }
        }
    }

    /// <inheritdoc />
    protected override void DisposeCore()
    {
        try
        {
            base.DisposeCore();
        }
        finally
        {
            owner.Dispose();
        }
    }
}
