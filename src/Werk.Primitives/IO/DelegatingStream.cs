using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Werk.Primitives.IO;

/// <summary>
/// Provides an abstract <see cref="Stream"/> decorator that forwards all operations to an inner stream with thread-safe, once-only disposal guards.
/// </summary>
/// <param name="innerStream">The wrapped stream.</param>
/// <param name="leaveOpen"><see langword="true"/> to leave <paramref name="innerStream"/> open when disposing this wrapper.</param>
public abstract partial class DelegatingStream(Stream innerStream, bool leaveOpen = false) : Stream
{
    private int _disposeState;

    /// <inheritdoc />
    public override bool CanRead => !IsDisposed && InnerStream.CanRead;

    /// <inheritdoc />
    public override bool CanSeek => !IsDisposed && InnerStream.CanSeek;

    /// <inheritdoc />
    public override bool CanTimeout => !IsDisposed && InnerStream.CanTimeout;

    /// <inheritdoc />
    public override bool CanWrite => !IsDisposed && InnerStream.CanWrite;

    /// <inheritdoc />
    public override long Length
    {
        get
        {
            ThrowIfDisposed();
            return InnerStream.Length;
        }
    }

    /// <inheritdoc />
    public override long Position
    {
        get
        {
            ThrowIfDisposed();
            return InnerStream.Position;
        }
        set
        {
            ThrowIfDisposed();
            InnerStream.Position = value;
        }
    }

    /// <inheritdoc />
    public override int ReadTimeout
    {
        get
        {
            ThrowIfDisposed();
            return InnerStream.ReadTimeout;
        }
        set
        {
            ThrowIfDisposed();
            InnerStream.ReadTimeout = value;
        }
    }

    /// <inheritdoc />
    public override int WriteTimeout
    {
        get
        {
            ThrowIfDisposed();
            return InnerStream.WriteTimeout;
        }
        set
        {
            ThrowIfDisposed();
            InnerStream.WriteTimeout = value;
        }
    }

    /// <summary>
    /// Gets the wrapped stream.
    /// </summary>
    protected Stream InnerStream { get; } = innerStream;

    /// <summary>
    /// Gets a value indicating whether disposal of this wrapper has begun.
    /// </summary>
    protected bool IsDisposed => Volatile.Read(ref _disposeState) != 0;

    /// <summary>
    /// Gets a value indicating whether <see cref="InnerStream"/> stays open on disposal.
    /// </summary>
    protected bool LeaveOpen { get; } = leaveOpen;

    /// <inheritdoc />
    public override IAsyncResult BeginRead(
        byte[] buffer,
        int offset,
        int count,
        AsyncCallback? callback,
        object? state
    )
    {
        ThrowIfDisposed();
        return InnerStream.BeginRead(buffer, offset, count, callback, state);
    }

    /// <inheritdoc />
    public override IAsyncResult BeginWrite(
        byte[] buffer,
        int offset,
        int count,
        AsyncCallback? callback,
        object? state
    )
    {
        ThrowIfDisposed();
        return InnerStream.BeginWrite(buffer, offset, count, callback, state);
    }

    /// <inheritdoc />
    public sealed override void Close()
    {
        base.Close();
    }

    /// <inheritdoc />
    public override void CopyTo(Stream destination, int bufferSize)
    {
        ThrowIfDisposed();
        InnerStream.CopyTo(destination, bufferSize);
    }

    /// <inheritdoc />
    public override Task CopyToAsync(
        Stream destination,
        int bufferSize,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfDisposed();
        return InnerStream.CopyToAsync(destination, bufferSize, cancellationToken);
    }

    /// <inheritdoc />
    public sealed override async ValueTask DisposeAsync()
    {
        try
        {
            if (Interlocked.Exchange(ref _disposeState, 1) == 0)
            {
                await DisposeAsyncCore();
            }
        }
        finally
        {
            await base.DisposeAsync();
            GC.SuppressFinalize(this);
        }
    }

    /// <inheritdoc />
    public override int EndRead(IAsyncResult asyncResult)
    {
        ThrowIfDisposed();
        return InnerStream.EndRead(asyncResult);
    }

    /// <inheritdoc />
    public override void EndWrite(IAsyncResult asyncResult)
    {
        ThrowIfDisposed();
        InnerStream.EndWrite(asyncResult);
    }

    /// <inheritdoc />
    public override void Flush()
    {
        ThrowIfDisposed();
        InnerStream.Flush();
    }

    /// <inheritdoc />
    public override Task FlushAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return InnerStream.FlushAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        ThrowIfDisposed();
        return InnerStream.Read(buffer, offset, count);
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        ThrowIfDisposed();
        return InnerStream.Read(buffer);
    }

    /// <inheritdoc />
    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfDisposed();
        return InnerStream.ReadAsync(buffer, offset, count, cancellationToken);
    }

    /// <inheritdoc />
    public override ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfDisposed();
        return InnerStream.ReadAsync(buffer, cancellationToken);
    }

    /// <inheritdoc />
    public override int ReadByte()
    {
        ThrowIfDisposed();
        return InnerStream.ReadByte();
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        ThrowIfDisposed();
        return InnerStream.Seek(offset, origin);
    }

    /// <inheritdoc />
    public override void SetLength(long value)
    {
        ThrowIfDisposed();
        InnerStream.SetLength(value);
    }

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        ThrowIfDisposed();
        InnerStream.Write(buffer, offset, count);
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        ThrowIfDisposed();
        InnerStream.Write(buffer);
    }

    /// <inheritdoc />
    public override Task WriteAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfDisposed();
        return InnerStream.WriteAsync(buffer, offset, count, cancellationToken);
    }

    /// <inheritdoc />
    public override ValueTask WriteAsync(
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfDisposed();
        return InnerStream.WriteAsync(buffer, cancellationToken);
    }

    /// <inheritdoc />
    public override void WriteByte(byte value)
    {
        ThrowIfDisposed();
        InnerStream.WriteByte(value);
    }

    /// <inheritdoc />
    protected sealed override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && Interlocked.Exchange(ref _disposeState, 1) == 0)
            {
                DisposeCore();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Asynchronously disposes resources once, disposing <see cref="InnerStream"/> unless <see cref="LeaveOpen"/> is <see langword="true"/>.
    /// </summary>
    protected virtual ValueTask DisposeAsyncCore()
    {
        return LeaveOpen ? ValueTask.CompletedTask : InnerStream.DisposeAsync();
    }

    /// <summary>
    /// Synchronously disposes resources once, disposing <see cref="InnerStream"/> unless <see cref="LeaveOpen"/> is <see langword="true"/>.
    /// </summary>
    protected virtual void DisposeCore()
    {
        if (!LeaveOpen)
        {
            InnerStream.Dispose();
        }
    }

    /// <summary>
    /// Throws <see cref="ObjectDisposedException"/> if this wrapper has been disposed.
    /// </summary>
    protected void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
    }
}
