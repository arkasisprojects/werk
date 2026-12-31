using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Werk.Primitives.Errors;

namespace Werk.Primitives.Security;

/// <summary>
/// Provides a write-only <see cref="Stream"/> that encrypts data into chunked AES-256-GCM packets formatted according to <see cref="AeadFormat"/>.
/// </summary>
/// <remarks>
/// Call <see cref="Complete"/> or <see cref="CompleteAsync"/> before disposal to surface final-packet I/O errors explicitly; call <see cref="Abort"/> to suppress finalizing on disposal.
/// Instances are not thread-safe for concurrent writes, and <see cref="Flush"/>/<see cref="FlushAsync"/> do not emit incomplete chunks.
/// After any write or flush failure, the stream enters a permanently faulted state and throws <see cref="InvalidOperationException"/> on subsequent operations.
/// </remarks>
public sealed partial class AeadWriteStream : Stream
{
    private const int RentedBufferSize = AeadFormat.HeaderSize + AeadFormat.PacketSize;

    private readonly Stream _baseStream;
    private readonly AesGcm _aesGcm;
    private readonly bool _leaveOpen;
    private readonly byte[] _noncePrefix = new byte[AeadFormat.NoncePrefixSize];

    private byte[]? _packetBuffer;
    private int _packetPosition;
    private int _maxBufferUsed = AeadFormat.HeaderSize;
    private long _nextPacketIndex;
    private int _disposeState;
    private bool _headerPending;
    private bool _isAborted;
    private bool _isFaulted;

    private AeadWriteStream(
        Stream baseStream,
        AesGcm aesGcm,
        byte[] packetBuffer,
        ReadOnlySpan<byte> noncePrefix,
        byte version,
        uint keyId,
        bool leaveOpen
    )
    {
        _baseStream = baseStream;
        _aesGcm = aesGcm;
        _packetBuffer = packetBuffer;
        noncePrefix.CopyTo(_noncePrefix);
        Version = version;
        KeyId = keyId;
        _leaveOpen = leaveOpen;
        _headerPending = true;
    }

    /// <summary>
    /// Gets the format version written to the stream header.
    /// </summary>
    public byte Version { get; }

    /// <summary>
    /// Gets the key identifier written to the stream header.
    /// </summary>
    public uint KeyId { get; }

    /// <summary>
    /// Gets a value indicating whether the final authenticated packet has been written.
    /// </summary>
    public bool IsCompleted { get; private set; }

    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => Volatile.Read(ref _disposeState) == 0;

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override long Length => throw new NotSupportedException();

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <exception cref="NotSupportedException">Always thrown on get and set.</exception>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override bool CanTimeout =>
        Volatile.Read(ref _disposeState) == 0 && _baseStream.CanTimeout;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> because this stream is write-only.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown on get and set.</exception>
    public override int ReadTimeout
    {
        get => throw new InvalidOperationException();
        set => throw new InvalidOperationException();
    }

    /// <inheritdoc />
    public override int WriteTimeout
    {
        get
        {
            ThrowIfDisposedOrFaulted();
            return _baseStream.WriteTimeout;
        }
        set
        {
            ThrowIfDisposedOrFaulted();
            _baseStream.WriteTimeout = value;
        }
    }

    /// <summary>
    /// Prepares a random per-stream salt, derives session key material, and returns an encrypting write stream.
    /// </summary>
    /// <param name="outputStream">The writable destination stream.</param>
    /// <param name="keyId">The non-zero key identifier written to the header.</param>
    /// <param name="masterKey">The 32-byte master key used for HKDF key derivation.</param>
    /// <param name="associatedData">Context-binding associated data mixed into key derivation.</param>
    /// <param name="leaveOpen"><see langword="true"/> to leave <paramref name="outputStream"/> open when disposing the returned stream.</param>
    /// <param name="protocolLabel">Optional HKDF protocol label overriding <see cref="AeadFormat.DefaultProtocolLabel"/>; must match the label used during decryption.</param>
    /// <param name="cancellationToken">A token to cancel creation before initialization starts.</param>
    /// <returns>A task producing the initialized <see cref="AeadWriteStream"/>.</returns>
    /// <remarks>
    /// The header and packets are emitted lazily when a full chunk flushes or when <see cref="Complete"/> or <see cref="CompleteAsync"/> is called.
    /// <paramref name="outputStream"/> is not disposed if creation fails.
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="outputStream"/> is not writable, <paramref name="masterKey"/> is not 32 bytes, or <paramref name="protocolLabel"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="keyId"/> is zero, or <paramref name="associatedData"/> or <paramref name="protocolLabel"/> exceeds its maximum permitted length.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public static Task<AeadWriteStream> CreateAsync(
        Stream outputStream,
        uint keyId,
        ReadOnlyMemory<byte> masterKey,
        ReadOnlyMemory<byte> associatedData,
        bool leaveOpen = false,
        ReadOnlyMemory<byte>? protocolLabel = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (protocolLabel is { } customLabel)
        {
            AeadFormat.ValidateProtocolLabel(customLabel.Span);
        }

        if (!outputStream.CanWrite)
        {
            throw new ArgumentException("Stream is not writable.", nameof(outputStream));
        }

        AeadFormat.ValidateKeyId(keyId);
        AeadFormat.ValidateMasterKey(masterKey.Span);

        if (associatedData.Length > AeadFormat.MaxAssociatedDataLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(associatedData),
                "Associated data length exceeds maximum permitted safety threshold."
            );
        }

        byte[] packetBuffer = ArrayPool<byte>.Shared.Rent(RentedBufferSize);
        byte[]? keyMaterial = null;
        AesGcm? aesGcm = null;
        bool success = false;

        try
        {
            Span<byte> headerSpan = packetBuffer.AsSpan(0, AeadFormat.HeaderSize);
            headerSpan[0] = AeadFormat.CurrentVersion;
            BinaryPrimitives.WriteUInt32LittleEndian(
                headerSpan.Slice(AeadFormat.VersionSize, AeadFormat.KeyIdSize),
                keyId
            );

            Span<byte> saltSpan = headerSpan.Slice(
                AeadFormat.VersionSize + AeadFormat.KeyIdSize,
                AeadFormat.SaltSize
            );
            RandomNumberGenerator.Fill(saltSpan);

            keyMaterial = protocolLabel is { } label
                ? AeadFormat.DeriveKeyMaterial(
                    AeadFormat.CurrentVersion,
                    masterKey.Span,
                    keyId,
                    saltSpan,
                    associatedData.Span,
                    label.Span
                )
                : AeadFormat.DeriveKeyMaterial(
                    AeadFormat.CurrentVersion,
                    masterKey.Span,
                    keyId,
                    saltSpan,
                    associatedData.Span
                );

            aesGcm = new(keyMaterial.AsSpan(0, AeadFormat.KeySize), AeadFormat.TagSize);

            AeadWriteStream stream = new(
                outputStream,
                aesGcm,
                packetBuffer,
                keyMaterial.AsSpan(AeadFormat.KeySize, AeadFormat.NoncePrefixSize),
                AeadFormat.CurrentVersion,
                keyId,
                leaveOpen
            );

            success = true;
            return Task.FromResult(stream);
        }
        finally
        {
            if (keyMaterial is not null)
            {
                AeadFormat.DisposeKeyMaterial(keyMaterial);
            }

            if (!success)
            {
                CryptographicOperations.ZeroMemory(packetBuffer.AsSpan(0, AeadFormat.HeaderSize));
                ArrayPool<byte>.Shared.Return(packetBuffer);
                aesGcm?.Dispose();
            }
        }
    }

    /// <summary>
    /// Marks the stream as aborted so disposal skips writing the final authenticated packet and suppresses underlying dispose errors.
    /// </summary>
    public void Abort()
    {
        if (Volatile.Read(ref _disposeState) == 0 && !IsCompleted)
        {
            _isAborted = true;
        }
    }

    /// <summary>
    /// Encrypts and writes the final authenticated packet synchronously if the stream has not already been completed.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    public void Complete()
    {
        ThrowIfCannotComplete();

        if (!IsCompleted)
        {
            WritePendingFinalPacket();
        }
    }

    /// <summary>
    /// Encrypts and writes the final authenticated packet asynchronously if the stream has not already been completed.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel final packet writing.</param>
    /// <returns>A task representing the asynchronous completion operation.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfCannotComplete();

        return IsCompleted ? Task.CompletedTask : WritePendingFinalPacketAsync(cancellationToken);
    }

    /// <summary>
    /// Asynchronously finalizes the stream if still active, zeroes sensitive buffers, and disposes resources.
    /// </summary>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous dispose operation.</returns>
    /// <remarks>
    /// Emits the final authenticated packet unless the stream is already completed, aborted, or faulted, and disposes the underlying stream unless created with <c>leaveOpen: true</c>.
    /// </remarks>
    public override async ValueTask DisposeAsync()
    {
        try
        {
            if (Interlocked.Exchange(ref _disposeState, 1) == 0)
            {
                try
                {
                    if (!IsCompleted && !_isFaulted && !_isAborted)
                    {
                        await WritePendingFinalPacketAsync(CancellationToken.None);
                    }
                }
                finally
                {
                    try
                    {
                        if (!_leaveOpen)
                        {
                            try
                            {
                                await _baseStream.DisposeAsync();
                            }
                            catch (Exception) when (_isFaulted || _isAborted) { }
                        }
                    }
                    finally
                    {
                        DisposeCore();
                    }
                }
            }
        }
        finally
        {
            await base.DisposeAsync();
        }
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override int ReadByte()
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="offset">Unused.</param>
    /// <param name="count">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override int Read(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override int Read(Span<byte> buffer)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="offset">Unused.</param>
    /// <param name="count">Unused.</param>
    /// <param name="cancellationToken">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="cancellationToken">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="offset">Unused.</param>
    /// <param name="origin">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Buffers and encrypts a single plaintext byte synchronously.
    /// </summary>
    /// <param name="value">The byte to write.</param>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted, completed, or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    public override void WriteByte(byte value)
    {
        Write(new ReadOnlySpan<byte>(in value));
    }

    /// <summary>
    /// Buffers and encrypts plaintext bytes synchronously, flushing full <see cref="AeadFormat.ChunkSize"/> chunks to the underlying stream.
    /// </summary>
    /// <param name="buffer">The source byte array.</param>
    /// <param name="offset">The zero-based byte offset in <paramref name="buffer"/>.</param>
    /// <param name="count">The number of bytes to write.</param>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted, completed, or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    public override void Write(byte[] buffer, int offset, int count)
    {
        ValidateBufferArguments(buffer, offset, count);
        Write(buffer.AsSpan(offset, count));
    }

    /// <summary>
    /// Buffers and encrypts plaintext bytes synchronously, flushing full <see cref="AeadFormat.ChunkSize"/> chunks to the underlying stream.
    /// </summary>
    /// <param name="buffer">The source plaintext span.</param>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted, completed, or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        ThrowIfCannotWrite();

        while (!buffer.IsEmpty)
        {
            if (_packetPosition == AeadFormat.ChunkSize)
            {
                FlushBufferedChunk();
            }

            if (_packetPosition == 0 && buffer.Length > AeadFormat.ChunkSize)
            {
                FlushDirectChunk(buffer[..AeadFormat.ChunkSize]);
                buffer = buffer[AeadFormat.ChunkSize..];
                continue;
            }

            int spaceRemaining = AeadFormat.ChunkSize - _packetPosition;
            int bytesToCopy = Math.Min(spaceRemaining, buffer.Length);

            buffer[..bytesToCopy].CopyTo(GetPlaintextWriteSpan());
            _packetPosition += bytesToCopy;
            RecordBufferUsage();
            buffer = buffer[bytesToCopy..];
        }
    }

    /// <summary>
    /// Asynchronously buffers and encrypts plaintext bytes, flushing full <see cref="AeadFormat.ChunkSize"/> chunks to the underlying stream.
    /// </summary>
    /// <param name="buffer">The source byte array.</param>
    /// <param name="offset">The zero-based byte offset in <paramref name="buffer"/>.</param>
    /// <param name="count">The number of bytes to write.</param>
    /// <param name="cancellationToken">A token to cancel the write operation.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted, completed, or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override Task WriteAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        ValidateBufferArguments(buffer, offset, count);
        return WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <summary>
    /// Asynchronously buffers and encrypts plaintext bytes, flushing full <see cref="AeadFormat.ChunkSize"/> chunks to the underlying stream.
    /// </summary>
    /// <param name="buffer">The source plaintext memory region.</param>
    /// <param name="cancellationToken">A token to cancel the write operation.</param>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous write operation.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is aborted, completed, or faulted.</exception>
    /// <exception cref="CryptographicException">The maximum packet count has been exceeded.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override ValueTask WriteAsync(
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfCannotWrite();

        if (buffer.IsEmpty)
        {
            return ValueTask.CompletedTask;
        }

        int spaceRemaining = AeadFormat.ChunkSize - _packetPosition;
        if (spaceRemaining >= buffer.Length)
        {
            buffer.Span.CopyTo(GetPlaintextWriteSpan());
            _packetPosition += buffer.Length;
            RecordBufferUsage();
            return ValueTask.CompletedTask;
        }

        return WriteSlowPathAsync(buffer, cancellationToken);
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is write-only.
    /// </summary>
    /// <param name="value">Unused.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Flushes the underlying output stream without emitting an incomplete AEAD chunk.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted from a previous error.</exception>
    public override void Flush()
    {
        ThrowIfDisposedOrFaulted();

        try
        {
            _baseStream.Flush();
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    /// <summary>
    /// Asynchronously flushes the underlying output stream without emitting an incomplete AEAD chunk.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel flushing.</param>
    /// <returns>A task representing the asynchronous flush operation.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted from a previous error.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposedOrFaulted();

        try
        {
            await _baseStream.FlushAsync(cancellationToken);
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    /// <summary>
    /// Finalizes the stream if still active, zeroes sensitive buffers, and disposes resources.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Stream.Dispose()"/>.</param>
    /// <remarks>
    /// Emits the final authenticated packet unless the stream is already completed, aborted, or faulted, and disposes the underlying stream unless created with <c>leaveOpen: true</c>.
    /// </remarks>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (Interlocked.Exchange(ref _disposeState, 1) == 0 && disposing)
            {
                try
                {
                    if (!IsCompleted && !_isFaulted && !_isAborted)
                    {
                        WritePendingFinalPacket();
                    }
                }
                finally
                {
                    try
                    {
                        if (!_leaveOpen)
                        {
                            try
                            {
                                _baseStream.Dispose();
                            }
                            catch (Exception) when (_isFaulted || _isAborted) { }
                        }
                    }
                    finally
                    {
                        DisposeCore();
                    }
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    private void RecordBufferUsage()
    {
        int used = (_headerPending ? AeadFormat.HeaderSize : 0) + _packetPosition;
        if (used > _maxBufferUsed)
        {
            _maxBufferUsed = used;
        }
    }

    private Span<byte> GetPlaintextWriteSpan()
    {
        int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
        return _packetBuffer.AsSpan(
            headerOffset + _packetPosition,
            AeadFormat.ChunkSize - _packetPosition
        );
    }

    private async ValueTask WriteSlowPathAsync(
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            while (!buffer.IsEmpty)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_packetPosition == AeadFormat.ChunkSize)
                {
                    int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
                    int wireBytes = PreparePacket(
                        _packetBuffer.AsSpan(headerOffset, _packetPosition),
                        isFinalPacket: false
                    );
                    _packetPosition = 0;
                    _headerPending = false;
                    await _baseStream.WriteAsync(
                        _packetBuffer.AsMemory(0, wireBytes),
                        cancellationToken
                    );
                }

                if (_packetPosition == 0 && buffer.Length > AeadFormat.ChunkSize)
                {
                    int wireBytes = PreparePacket(
                        buffer.Span[..AeadFormat.ChunkSize],
                        isFinalPacket: false
                    );
                    _headerPending = false;
                    await _baseStream.WriteAsync(
                        _packetBuffer.AsMemory(0, wireBytes),
                        cancellationToken
                    );
                    buffer = buffer[AeadFormat.ChunkSize..];
                    continue;
                }

                int spaceRemaining = AeadFormat.ChunkSize - _packetPosition;
                int bytesToCopy = Math.Min(spaceRemaining, buffer.Length);

                buffer.Span[..bytesToCopy].CopyTo(GetPlaintextWriteSpan());
                _packetPosition += bytesToCopy;
                RecordBufferUsage();
                buffer = buffer[bytesToCopy..];
            }
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private void DisposeCore()
    {
        byte[]? packetBuffer = _packetBuffer;
        _packetBuffer = null;

        try
        {
            CryptographicOperations.ZeroMemory(_noncePrefix.AsSpan());

            if (packetBuffer is not null)
            {
                int bytesToZero = _isFaulted ? RentedBufferSize : _maxBufferUsed;
                CryptographicOperations.ZeroMemory(packetBuffer.AsSpan(0, bytesToZero));

                if (!(_leaveOpen && _isFaulted))
                {
                    ArrayPool<byte>.Shared.Return(packetBuffer);
                }
            }
        }
        finally
        {
            _aesGcm.Dispose();
        }
    }

    private void FlushBufferedChunk()
    {
        int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
        FlushDirectChunk(_packetBuffer.AsSpan(headerOffset, _packetPosition));
    }

    private void FlushDirectChunk(ReadOnlySpan<byte> plaintext)
    {
        try
        {
            int wireBytes = PreparePacket(plaintext, isFinalPacket: false);
            _packetPosition = 0;
            _headerPending = false;
            _baseStream.Write(_packetBuffer.AsSpan(0, wireBytes));
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private void WritePendingFinalPacket()
    {
        try
        {
            int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
            int wireBytes = PreparePacket(
                _packetBuffer.AsSpan(headerOffset, _packetPosition),
                isFinalPacket: true
            );
            _packetPosition = 0;
            _headerPending = false;
            _baseStream.Write(_packetBuffer.AsSpan(0, wireBytes));
            IsCompleted = true;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private async Task WritePendingFinalPacketAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
            int wireBytes = PreparePacket(
                _packetBuffer.AsSpan(headerOffset, _packetPosition),
                isFinalPacket: true
            );
            _packetPosition = 0;
            _headerPending = false;
            await _baseStream.WriteAsync(_packetBuffer.AsMemory(0, wireBytes), cancellationToken);
            IsCompleted = true;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private int PreparePacket(ReadOnlySpan<byte> plaintext, bool isFinalPacket)
    {
        if (
            _nextPacketIndex > uint.MaxValue
            || (!isFinalPacket && _nextPacketIndex == uint.MaxValue)
        )
        {
            throw new CryptographicException("Maximum packet count exceeded.");
        }

        if (!isFinalPacket && plaintext.Length != AeadFormat.ChunkSize)
        {
            throw new InvalidOperationException(
                "Only full packets may be emitted before the final packet is known."
            );
        }

        int headerOffset = _headerPending ? AeadFormat.HeaderSize : 0;
        int dataSize = plaintext.Length;
        Span<byte> payloadSpan = _packetBuffer.AsSpan(headerOffset, dataSize + AeadFormat.TagSize);
        Span<byte> cipherTextSpan = payloadSpan[..dataSize];
        Span<byte> tagSpan = payloadSpan.Slice(dataSize, AeadFormat.TagSize);
        Span<byte> nonce = stackalloc byte[AeadFormat.NonceSize];

        AeadFormat.WriteNonce(nonce, _noncePrefix, (uint)_nextPacketIndex, isFinalPacket);

        int wireBytes = headerOffset + dataSize + AeadFormat.TagSize;
        if (wireBytes > _maxBufferUsed)
        {
            _maxBufferUsed = wireBytes;
        }

        _aesGcm.Encrypt(nonce, plaintext, cipherTextSpan, tagSpan, []);

        _nextPacketIndex++;
        return wireBytes;
    }

    private void ThrowIfCannotComplete()
    {
        ThrowIfDisposedOrFaulted();

        if (_isAborted)
        {
            throw new InvalidOperationException("Cannot complete an aborted AEAD stream.");
        }
    }

    private void ThrowIfCannotWrite()
    {
        ThrowIfDisposedOrFaulted();

        if (_isAborted)
        {
            throw new InvalidOperationException("Cannot write to an aborted AEAD stream.");
        }

        if (IsCompleted)
        {
            throw new InvalidOperationException("Cannot write to a completed AEAD stream.");
        }
    }

    private void ThrowIfDisposedOrFaulted()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposeState) == 1, this);

        if (_isFaulted)
        {
            throw new InvalidOperationException(
                "The stream is in a faulted state due to a previous error."
            );
        }
    }
}
