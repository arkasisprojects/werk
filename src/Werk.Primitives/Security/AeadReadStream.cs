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
/// Provides a read-only, optionally seekable <see cref="Stream"/> that decrypts and authenticates chunked AES-256-GCM data formatted according to <see cref="AeadFormat"/>.
/// </summary>
/// <remarks>
/// Instances are not thread-safe for concurrent I/O operations.
/// After any cryptographic or I/O failure, the stream enters a permanently faulted or poisoned state and throws <see cref="InvalidOperationException"/> on subsequent operations.
/// </remarks>
public sealed partial class AeadReadStream : Stream
{
    private const int PacketLookaheadSize = AeadFormat.PacketSize + 1;
    private const int RentedBufferSize = AeadFormat.HeaderSize + PacketLookaheadSize;

    private readonly Stream _baseStream;
    private readonly AesGcm _aesGcm;
    private readonly bool _leaveOpen;
    private readonly long _payloadStartPosition;
    private readonly byte[] _noncePrefix = new byte[AeadFormat.NoncePrefixSize];

    private byte[]? _packetBuffer;
    private int _maxBufferUsed;
    private int _prefetchedBytes;
    private byte _lookaheadByte;
    private bool _hasLookaheadByte;
    private int _packetValidBytes;
    private int _packetPosition;
    private long _nextPacketIndex;
    private long _bufferedPacketIndex = -1;
    private int _disposeState;
    private bool _endOfStreamReached;
    private bool _finalPacketAuthenticated;
    private long _logicalPosition;
    private bool _isFaulted;
    private bool _isPoisoned;
    private int _deferredSeekOffset;

    private AeadReadStream(
        Stream baseStream,
        AesGcm aesGcm,
        byte[] packetBuffer,
        int prefetchedBytes,
        ReadOnlySpan<byte> noncePrefix,
        byte version,
        uint keyId,
        long payloadStartPosition,
        bool leaveOpen
    )
    {
        _baseStream = baseStream;
        _aesGcm = aesGcm;
        _packetBuffer = packetBuffer;
        _maxBufferUsed = prefetchedBytes;
        _prefetchedBytes = prefetchedBytes;
        noncePrefix.CopyTo(_noncePrefix);
        Version = version;
        KeyId = keyId;
        _payloadStartPosition = payloadStartPosition;
        _leaveOpen = leaveOpen;
    }

    /// <summary>
    /// Gets the format version read from the stream header.
    /// </summary>
    public byte Version { get; }

    /// <summary>
    /// Gets the key identifier read from the stream header.
    /// </summary>
    public uint KeyId { get; }

    /// <inheritdoc />
    public override bool CanRead => Volatile.Read(ref _disposeState) == 0;

    /// <inheritdoc />
    public override bool CanSeek => Volatile.Read(ref _disposeState) == 0 && _baseStream.CanSeek;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <summary>
    /// Gets the total decrypted plaintext length in bytes when the underlying stream supports seeking.
    /// </summary>
    /// <remarks>
    /// For empty encrypted streams (single 16-byte tag), reading <see cref="Length"/> also authenticates the final packet.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="NotSupportedException">The underlying stream does not support seeking.</exception>
    /// <exception cref="CryptographicException">The encrypted stream length is truncated, malformed, or fails authentication.</exception>
    public override long Length
    {
        get
        {
            ThrowIfDisposedOrFaulted();

            if (!_baseStream.CanSeek)
            {
                throw new NotSupportedException();
            }

            long plaintextLength = ComputePlaintextLength(out uint finalPacketIndex);
            if (plaintextLength == 0 && !_finalPacketAuthenticated)
            {
                AuthenticateFinalPacket(finalPacketIndex);
            }

            return plaintextLength;
        }
    }

    /// <summary>
    /// Gets or sets the logical decrypted byte position when the underlying stream supports seeking.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="NotSupportedException">The underlying stream does not support seeking.</exception>
    /// <exception cref="IOException">The assigned position is negative.</exception>
    public override long Position
    {
        get
        {
            ThrowIfDisposedOrFaulted();
            return _baseStream.CanSeek ? _logicalPosition : throw new NotSupportedException();
        }
        set
        {
            ThrowIfDisposedOrFaulted();
            _ = Seek(value, SeekOrigin.Begin);
        }
    }

    /// <inheritdoc />
    public override bool CanTimeout =>
        Volatile.Read(ref _disposeState) == 0 && _baseStream.CanTimeout;

    /// <inheritdoc />
    public override int ReadTimeout
    {
        get
        {
            ThrowIfDisposedOrFaulted();
            return _baseStream.ReadTimeout;
        }
        set
        {
            ThrowIfDisposedOrFaulted();
            _baseStream.ReadTimeout = value;
        }
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> because this stream is read-only.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown on get and set.</exception>
    public override int WriteTimeout
    {
        get => throw new InvalidOperationException();
        set => throw new InvalidOperationException();
    }

    /// <summary>
    /// Reads and validates the encrypted stream header, resolves the master key for the embedded <see cref="KeyId"/>, derives session key material, and returns a decrypting stream.
    /// </summary>
    /// <param name="inputStream">The readable encrypted source stream.</param>
    /// <param name="keyResolver">Asynchronous callback resolving the 32-byte master key for the header's key identifier.</param>
    /// <param name="associatedData">Context-binding associated data that must match the value used during encryption.</param>
    /// <param name="leaveOpen"><see langword="true"/> to leave <paramref name="inputStream"/> open when disposing the returned stream.</param>
    /// <param name="protocolLabel">Optional HKDF protocol label overriding <see cref="AeadFormat.DefaultProtocolLabel"/>; must match the label used during encryption.</param>
    /// <param name="cancellationToken">A token to cancel header reading or key resolution.</param>
    /// <returns>A task producing the initialized <see cref="AeadReadStream"/>.</returns>
    /// <remarks>
    /// <paramref name="inputStream"/> is not disposed if creation fails.
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="inputStream"/> is not readable, <paramref name="protocolLabel"/> is empty, or the resolved master key is not <see cref="AeadFormat.KeySize"/> bytes long.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="associatedData"/> or <paramref name="protocolLabel"/> exceeds the permitted maximum length.</exception>
    /// <exception cref="CryptographicException">The header is truncated, uses an unsupported version, or contains key identifier <c>0</c>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public static Task<AeadReadStream> CreateAsync(
        Stream inputStream,
        Func<uint, CancellationToken, Task<ReadOnlyMemory<byte>>> keyResolver,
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

        return !inputStream.CanRead
                ? throw new ArgumentException("Stream is not readable.", nameof(inputStream))
            : associatedData.Length > AeadFormat.MaxAssociatedDataLength
                ? throw new ArgumentOutOfRangeException(
                    nameof(associatedData),
                    "Associated data length exceeds maximum permitted safety threshold."
                )
            : Core();

        async Task<AeadReadStream> Core()
        {
            byte[] packetBuffer = ArrayPool<byte>.Shared.Rent(RentedBufferSize);
            byte[]? keyMaterial = null;
            AesGcm? aesGcm = null;
            bool success = false;
            bool ioFaulted = false;

            try
            {
                int read;
                try
                {
                    read = await inputStream.ReadAtLeastAsync(
                        packetBuffer.AsMemory(0, RentedBufferSize),
                        AeadFormat.HeaderSize,
                        throwOnEndOfStream: false,
                        cancellationToken
                    );
                }
                catch
                {
                    ioFaulted = true;
                    throw;
                }

                if (read < AeadFormat.HeaderSize)
                {
                    throw new CryptographicException("Encrypted stream header is incomplete.");
                }

                ReadOnlySpan<byte> headerSpan = packetBuffer.AsSpan(0, AeadFormat.HeaderSize);
                byte version = headerSpan[0];
                if (version != AeadFormat.CurrentVersion)
                {
                    throw new CryptographicException(
                        $"Unsupported encrypted stream version: {version}."
                    );
                }

                uint keyId = BinaryPrimitives.ReadUInt32LittleEndian(
                    headerSpan.Slice(AeadFormat.VersionSize, AeadFormat.KeyIdSize)
                );
                if (keyId == 0)
                {
                    throw new CryptographicException("Invalid key id in stream header.");
                }

                ReadOnlyMemory<byte> masterKey = await keyResolver(keyId, cancellationToken);
                AeadFormat.ValidateMasterKey(masterKey.Span);

                ReadOnlySpan<byte> saltSpan = packetBuffer.AsSpan(
                    AeadFormat.VersionSize + AeadFormat.KeyIdSize,
                    AeadFormat.SaltSize
                );
                keyMaterial = protocolLabel is { } label
                    ? AeadFormat.DeriveKeyMaterial(
                        version,
                        masterKey.Span,
                        keyId,
                        saltSpan,
                        associatedData.Span,
                        label.Span
                    )
                    : AeadFormat.DeriveKeyMaterial(
                        version,
                        masterKey.Span,
                        keyId,
                        saltSpan,
                        associatedData.Span
                    );

                int prefetchedBytes = read - AeadFormat.HeaderSize;
                long payloadStartPosition = inputStream.CanSeek
                    ? inputStream.Position - prefetchedBytes
                    : 0;

                if (prefetchedBytes > 0)
                {
                    packetBuffer
                        .AsSpan(AeadFormat.HeaderSize, prefetchedBytes)
                        .CopyTo(packetBuffer);
                    CryptographicOperations.ZeroMemory(
                        packetBuffer.AsSpan(prefetchedBytes, AeadFormat.HeaderSize)
                    );
                }
                else
                {
                    CryptographicOperations.ZeroMemory(
                        packetBuffer.AsSpan(0, AeadFormat.HeaderSize)
                    );
                }

                aesGcm = new(keyMaterial.AsSpan(0, AeadFormat.KeySize), AeadFormat.TagSize);

                AeadReadStream stream = new(
                    inputStream,
                    aesGcm,
                    packetBuffer,
                    prefetchedBytes,
                    keyMaterial.AsSpan(AeadFormat.KeySize, AeadFormat.NoncePrefixSize),
                    version,
                    keyId,
                    payloadStartPosition,
                    leaveOpen
                );

                success = true;
                return stream;
            }
            finally
            {
                if (keyMaterial is not null)
                {
                    AeadFormat.DisposeKeyMaterial(keyMaterial);
                }

                if (!success)
                {
                    CryptographicOperations.ZeroMemory(packetBuffer.AsSpan(0, RentedBufferSize));
                    if (!ioFaulted)
                    {
                        ArrayPool<byte>.Shared.Return(packetBuffer);
                    }

                    aesGcm?.Dispose();
                }
            }
        }
    }

    /// <summary>
    /// Asynchronously zeroes pooled buffers, disposes cryptographic state, and disposes the underlying stream unless created with <c>leaveOpen: true</c>.
    /// </summary>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        try
        {
            if (Interlocked.Exchange(ref _disposeState, 1) == 0)
            {
                try
                {
                    if (!_leaveOpen)
                    {
                        try
                        {
                            await _baseStream.DisposeAsync();
                        }
                        catch (Exception) when (_isFaulted) { }
                    }
                }
                finally
                {
                    DisposeCore();
                }
            }
        }
        finally
        {
            await base.DisposeAsync();
        }
    }

    /// <summary>
    /// Decrypts all remaining packets and writes the plaintext bytes synchronously to <paramref name="destination"/>.
    /// </summary>
    /// <param name="destination">The writable destination stream.</param>
    /// <param name="bufferSize">Buffer size validated per <see cref="Stream.CopyTo(Stream, int)"/> contract (packets are copied from the internal AEAD buffer).</param>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet is truncated, malformed, or fails authentication.</exception>
    public override void CopyTo(Stream destination, int bufferSize)
    {
        ValidateCopyToArguments(destination, bufferSize);
        ThrowIfDisposedOrFaulted();

        while (true)
        {
            if (_packetPosition >= _packetValidBytes)
            {
                if (_endOfStreamReached || !FetchNextPacket())
                {
                    break;
                }
            }

            int available = _packetValidBytes - _packetPosition;
            destination.Write(_packetBuffer.AsSpan(_packetPosition, available));
            _packetPosition += available;
            _logicalPosition += available;
        }
    }

    /// <summary>
    /// Asynchronously decrypts all remaining packets and writes the plaintext bytes to <paramref name="destination"/>.
    /// </summary>
    /// <param name="destination">The writable destination stream.</param>
    /// <param name="bufferSize">Buffer size validated per <see cref="Stream.CopyToAsync(Stream, int, CancellationToken)"/> contract (packets are copied from the internal AEAD buffer).</param>
    /// <param name="cancellationToken">A token to cancel reading or writing.</param>
    /// <returns>A task representing the asynchronous copy operation.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet is truncated, malformed, or fails authentication.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override async Task CopyToAsync(
        Stream destination,
        int bufferSize,
        CancellationToken cancellationToken = default
    )
    {
        ValidateCopyToArguments(destination, bufferSize);
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposedOrFaulted();

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_packetPosition >= _packetValidBytes)
            {
                if (_endOfStreamReached)
                {
                    break;
                }

                if (_baseStream.CanSeek)
                {
                    long streamLength = ComputePlaintextLength(out uint finalPacketIndex);
                    if (_logicalPosition >= streamLength)
                    {
                        if (!_finalPacketAuthenticated)
                        {
                            await AuthenticateFinalPacketAsync(finalPacketIndex, cancellationToken);
                        }

                        _endOfStreamReached = true;
                        break;
                    }
                }

                bool hasData;
                try
                {
                    _packetPosition = 0;
                    _packetValidBytes = 0;
                    _bufferedPacketIndex = -1;

                    int totalRead = TryBeginPacketRead(out int buffered, out int remaining)
                        ? buffered
                            + await _baseStream.ReadAtLeastAsync(
                                _packetBuffer.AsMemory(buffered, remaining),
                                remaining,
                                throwOnEndOfStream: false,
                                cancellationToken
                            )
                        : buffered;

                    hasData = ProcessFetchedBytes(totalRead);
                }
                catch (CryptographicException)
                {
                    _isPoisoned = true;
                    throw;
                }
                catch (Exception ex) when (!ex.IsCritical)
                {
                    _isFaulted = true;
                    throw;
                }

                if (!hasData)
                {
                    break;
                }
            }

            int available = _packetValidBytes - _packetPosition;
            await destination.WriteAsync(
                _packetBuffer.AsMemory(_packetPosition, available),
                cancellationToken
            );
            _packetPosition += available;
            _logicalPosition += available;
        }
    }

    /// <summary>
    /// Reads and returns the next decrypted byte, or <c>-1</c> at end of stream.
    /// </summary>
    /// <returns>The unsigned byte cast to <see cref="int"/>, or <c>-1</c> at end of stream.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet fails decryption or authentication.</exception>
    public override int ReadByte()
    {
        byte b = 0;
        return Read(new Span<byte>(ref b)) == 1 ? b : -1;
    }

    /// <summary>
    /// Reads decrypted plaintext bytes synchronously into the specified slice of <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The destination byte array.</param>
    /// <param name="offset">The zero-based byte offset in <paramref name="buffer"/>.</param>
    /// <param name="count">The maximum number of bytes to read.</param>
    /// <returns>The total number of plaintext bytes read, or <c>0</c> at end of stream.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet fails decryption or authentication.</exception>
    public override int Read(byte[] buffer, int offset, int count)
    {
        ValidateBufferArguments(buffer, offset, count);
        return Read(buffer.AsSpan(offset, count));
    }

    /// <summary>
    /// Reads decrypted plaintext bytes synchronously into <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The destination span.</param>
    /// <returns>The total number of plaintext bytes read, or <c>0</c> at end of stream.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet fails decryption or authentication.</exception>
    public override int Read(Span<byte> buffer)
    {
        ThrowIfDisposedOrFaulted();

        if (buffer.IsEmpty)
        {
            return 0;
        }

        int totalRead = 0;
        while (!buffer.IsEmpty)
        {
            if (_packetPosition >= _packetValidBytes)
            {
                if (
                    _endOfStreamReached
                    || (totalRead > 0 && !_baseStream.CanSeek)
                    || !FetchNextPacket()
                )
                {
                    break;
                }
            }

            int copied = CopyFromBufferedPacket(buffer);
            buffer = buffer[copied..];
            totalRead += copied;
        }

        return totalRead;
    }

    /// <summary>
    /// Asynchronously reads decrypted plaintext bytes into the specified slice of <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The destination byte array.</param>
    /// <param name="offset">The zero-based byte offset in <paramref name="buffer"/>.</param>
    /// <param name="count">The maximum number of bytes to read.</param>
    /// <param name="cancellationToken">A token to cancel the read operation.</param>
    /// <returns>A task producing the total number of plaintext bytes read, or <c>0</c> at end of stream.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet fails decryption or authentication.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        ValidateBufferArguments(buffer, offset, count);
        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <summary>
    /// Asynchronously reads decrypted plaintext bytes into <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The destination memory region.</param>
    /// <param name="cancellationToken">A token to cancel the read operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> producing the total number of plaintext bytes read, or <c>0</c> at end of stream.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="CryptographicException">A packet fails decryption or authentication.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
    public override ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposedOrFaulted();

        if (buffer.IsEmpty)
        {
            return new(0);
        }

        int available = _packetValidBytes - _packetPosition;
        return available > 0
            && (buffer.Length <= available || _endOfStreamReached || !_baseStream.CanSeek)
                ? new(CopyFromBufferedPacket(buffer.Span))
            : available <= 0 && _endOfStreamReached ? new(0)
            : ReadSlowPathAsync(buffer, cancellationToken);
    }

    /// <summary>
    /// Seeks to the specified logical plaintext offset when the underlying stream supports seeking.
    /// </summary>
    /// <param name="offset">The byte offset relative to <paramref name="origin"/>.</param>
    /// <param name="origin">The reference origin for <paramref name="offset"/>.</param>
    /// <returns>The new logical plaintext position.</returns>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The stream is faulted or poisoned from a previous error.</exception>
    /// <exception cref="NotSupportedException">The underlying stream does not support seeking.</exception>
    /// <exception cref="IOException">The computed position is negative or overflows <see cref="long"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="origin"/> is not a valid <see cref="SeekOrigin"/> value.</exception>
    /// <exception cref="CryptographicException">The encrypted stream length is truncated or malformed.</exception>
    public override long Seek(long offset, SeekOrigin origin)
    {
        ThrowIfDisposedOrFaulted();

        if (!_baseStream.CanSeek)
        {
            throw new NotSupportedException();
        }

        if (
            (origin == SeekOrigin.Begin && offset == _logicalPosition)
            || (origin == SeekOrigin.Current && offset == 0)
        )
        {
            return _logicalPosition;
        }

        long targetOffset;
        uint packetIndex;
        int inChunkOffset;
        long streamLength = Length;

        try
        {
            targetOffset = checked(
                origin switch
                {
                    SeekOrigin.Begin => offset,
                    SeekOrigin.Current => _logicalPosition + offset,
                    SeekOrigin.End => streamLength + offset,
                    _ => throw new ArgumentOutOfRangeException(nameof(origin)),
                }
            );
            if (targetOffset < 0)
            {
                throw new IOException("Cannot seek before the beginning of the stream.");
            }

            if (targetOffset == _logicalPosition)
            {
                return _logicalPosition;
            }

            if (targetOffset >= streamLength)
            {
                ClearBufferedPacketState();
                _logicalPosition = targetOffset;
                _endOfStreamReached = _finalPacketAuthenticated;
                return _logicalPosition;
            }

            packetIndex = checked((uint)(targetOffset / AeadFormat.ChunkSize));
            inChunkOffset = (int)(targetOffset % AeadFormat.ChunkSize);
        }
        catch (OverflowException)
        {
            throw new IOException("Seek offset out of range.");
        }

        if (_bufferedPacketIndex == packetIndex && inChunkOffset < _packetValidBytes)
        {
            _packetPosition = inChunkOffset;
            _logicalPosition = targetOffset;
            return _logicalPosition;
        }

        long physicalOffset = _payloadStartPosition + ((long)packetIndex * AeadFormat.PacketSize);

        _baseStream.Position = physicalOffset;
        ClearBufferedPacketState();
        _nextPacketIndex = packetIndex;
        _logicalPosition = targetOffset;
        _endOfStreamReached = false;
        _deferredSeekOffset = inChunkOffset;

        return _logicalPosition;
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="offset">Unused.</param>
    /// <param name="count">Unused.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="offset">Unused.</param>
    /// <param name="count">Unused.</param>
    /// <param name="cancellationToken">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override Task WriteAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken = default
    )
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="buffer">Unused.</param>
    /// <param name="cancellationToken">Unused.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override ValueTask WriteAsync(
        ReadOnlyMemory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="value">Unused.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override void WriteByte(byte value)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> because this stream is read-only.
    /// </summary>
    /// <param name="value">Unused.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Performs no operation because this stream is read-only.
    /// </summary>
    public override void Flush() { }

    /// <summary>
    /// Returns a completed task (or a canceled task if <paramref name="cancellationToken"/> is already canceled) because this stream is read-only.
    /// </summary>
    /// <param name="cancellationToken">A token checked for pre-cancellation.</param>
    /// <returns>A completed or canceled task.</returns>
    public override Task FlushAsync(CancellationToken cancellationToken = default)
    {
        return cancellationToken.IsCancellationRequested
            ? Task.FromCanceled(cancellationToken)
            : Task.CompletedTask;
    }

    /// <summary>
    /// Zeroes pooled buffers, disposes cryptographic state, and disposes the underlying stream unless created with <c>leaveOpen: true</c>.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Stream.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (Interlocked.Exchange(ref _disposeState, 1) == 0 && disposing)
            {
                try
                {
                    if (!_leaveOpen)
                    {
                        try
                        {
                            _baseStream.Dispose();
                        }
                        catch (Exception) when (_isFaulted) { }
                    }
                }
                finally
                {
                    DisposeCore();
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    private int CopyFromBufferedPacket(Span<byte> destination)
    {
        int available = _packetValidBytes - _packetPosition;
        int toCopy = Math.Min(available, destination.Length);

        _packetBuffer.AsSpan(_packetPosition, toCopy).CopyTo(destination);
        _packetPosition += toCopy;
        _logicalPosition += toCopy;
        return toCopy;
    }

    private void ClearBufferedPacketState()
    {
        _packetValidBytes = 0;
        _packetPosition = 0;
        _bufferedPacketIndex = -1;
        _deferredSeekOffset = 0;
        _prefetchedBytes = 0;
        _hasLookaheadByte = false;
        _lookaheadByte = 0;
    }

    private long ComputePlaintextLength(out uint finalPacketIndex)
    {
        long encryptedPayloadLength = _baseStream.Length - _payloadStartPosition;
        if (encryptedPayloadLength < AeadFormat.TagSize)
        {
            _isPoisoned = true;
            throw new CryptographicException("Encrypted stream is definitively truncated.");
        }

        if (encryptedPayloadLength == AeadFormat.TagSize)
        {
            finalPacketIndex = 0;
            return 0;
        }

        long packetSize = AeadFormat.PacketSize;
        long remainderBytes = encryptedPayloadLength % packetSize;

        if (remainderBytes == 0)
        {
            long totalPackets = encryptedPayloadLength / packetSize;
            if (totalPackets - 1 > uint.MaxValue)
            {
                _isPoisoned = true;
                throw new CryptographicException("Maximum packet count exceeded.");
            }

            finalPacketIndex = (uint)(totalPackets - 1);
            return totalPackets * AeadFormat.ChunkSize;
        }

        if (remainderBytes <= AeadFormat.TagSize)
        {
            _isPoisoned = true;
            throw new CryptographicException(
                "Encrypted stream is definitively truncated or malformed."
            );
        }

        long fullPacketCount = encryptedPayloadLength / packetSize;
        if (fullPacketCount > uint.MaxValue)
        {
            _isPoisoned = true;
            throw new CryptographicException("Maximum packet count exceeded.");
        }

        finalPacketIndex = (uint)fullPacketCount;
        return (fullPacketCount * AeadFormat.ChunkSize) + (remainderBytes - AeadFormat.TagSize);
    }

    private void AuthenticateFinalPacket(uint finalPacketIndex)
    {
        try
        {
            if (
                _prefetchedBytes > 0
                && finalPacketIndex == 0
                && _nextPacketIndex == 0
                && _logicalPosition == 0
            )
            {
                _ = ProcessFetchedBytes(ReadPacketWithLookahead());
                _packetPosition = _packetValidBytes;
                return;
            }

            ClearBufferedPacketState();
            long savedBasePosition = _baseStream.Position;
            try
            {
                _baseStream.Position =
                    _payloadStartPosition + ((long)finalPacketIndex * AeadFormat.PacketSize);

                int read = _baseStream.ReadAtLeast(
                    _packetBuffer.AsSpan(0, PacketLookaheadSize),
                    PacketLookaheadSize,
                    throwOnEndOfStream: false
                );
                VerifyFetchedFinalPacket(read, finalPacketIndex);
            }
            finally
            {
                _baseStream.Position = savedBasePosition;
            }
        }
        catch (CryptographicException)
        {
            _isPoisoned = true;
            throw;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private async Task AuthenticateFinalPacketAsync(
        uint finalPacketIndex,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            if (
                _prefetchedBytes > 0
                && finalPacketIndex == 0
                && _nextPacketIndex == 0
                && _logicalPosition == 0
            )
            {
                cancellationToken.ThrowIfCancellationRequested();
                int totalRead = TryBeginPacketRead(out int buffered, out int remaining)
                    ? buffered
                        + await _baseStream.ReadAtLeastAsync(
                            _packetBuffer.AsMemory(buffered, remaining),
                            remaining,
                            throwOnEndOfStream: false,
                            cancellationToken
                        )
                    : buffered;
                _ = ProcessFetchedBytes(totalRead);
                _packetPosition = _packetValidBytes;
                return;
            }

            ClearBufferedPacketState();
            long savedBasePosition = _baseStream.Position;
            try
            {
                _baseStream.Position =
                    _payloadStartPosition + ((long)finalPacketIndex * AeadFormat.PacketSize);

                int read = await _baseStream.ReadAtLeastAsync(
                    _packetBuffer.AsMemory(0, PacketLookaheadSize),
                    PacketLookaheadSize,
                    throwOnEndOfStream: false,
                    cancellationToken
                );
                VerifyFetchedFinalPacket(read, finalPacketIndex);
            }
            finally
            {
                _baseStream.Position = savedBasePosition;
            }
        }
        catch (CryptographicException)
        {
            _isPoisoned = true;
            throw;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private void VerifyFetchedFinalPacket(int read, uint finalPacketIndex)
    {
        if (read > _maxBufferUsed)
        {
            _maxBufferUsed = read;
        }

        if (read is < AeadFormat.TagSize or > AeadFormat.PacketSize)
        {
            throw new CryptographicException("Encrypted stream final packet is invalid.");
        }

        int dataLength = read - AeadFormat.TagSize;
        if (dataLength == 0 && finalPacketIndex > 0)
        {
            throw new CryptographicException("Invalid empty trailing packet in non-empty stream.");
        }

        _bufferedPacketIndex = -1;
        _packetValidBytes = 0;
        _packetPosition = 0;
        VerifyPacket(dataLength, finalPacketIndex, isFinalPacket: true);
        _finalPacketAuthenticated = true;
    }

    private async ValueTask<int> ReadSlowPathAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        int totalRead = 0;

        while (!buffer.IsEmpty)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                if (totalRead > 0)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
            }

            if (_packetPosition >= _packetValidBytes)
            {
                if (_endOfStreamReached || (totalRead > 0 && !_baseStream.CanSeek))
                {
                    break;
                }

                if (_baseStream.CanSeek)
                {
                    long streamLength = ComputePlaintextLength(out uint finalPacketIndex);
                    if (_logicalPosition >= streamLength)
                    {
                        if (!_finalPacketAuthenticated)
                        {
                            await AuthenticateFinalPacketAsync(finalPacketIndex, cancellationToken);
                        }

                        _endOfStreamReached = true;
                        break;
                    }
                }

                bool hasData;
                try
                {
                    _packetPosition = 0;
                    _packetValidBytes = 0;
                    _bufferedPacketIndex = -1;

                    int fetched = TryBeginPacketRead(out int buffered, out int remaining)
                        ? buffered
                            + await _baseStream.ReadAtLeastAsync(
                                _packetBuffer.AsMemory(buffered, remaining),
                                remaining,
                                throwOnEndOfStream: false,
                                cancellationToken
                            )
                        : buffered;
                    hasData = ProcessFetchedBytes(fetched);
                }
                catch (CryptographicException)
                {
                    _isPoisoned = true;
                    throw;
                }
                catch (Exception ex) when (!ex.IsCritical)
                {
                    _isFaulted = true;
                    throw;
                }

                if (!hasData)
                {
                    break;
                }
            }

            int copied = CopyFromBufferedPacket(buffer.Span);
            buffer = buffer[copied..];
            totalRead += copied;
        }

        return totalRead;
    }

    private void DisposeCore()
    {
        byte[]? packetBuffer = _packetBuffer;
        _packetBuffer = null;
        _lookaheadByte = 0;
        _hasLookaheadByte = false;

        try
        {
            CryptographicOperations.ZeroMemory(_noncePrefix.AsSpan());

            if (packetBuffer is not null)
            {
                int bytesToZero = _isFaulted || _isPoisoned ? RentedBufferSize : _maxBufferUsed;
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

    private bool FetchNextPacket()
    {
        if (_baseStream.CanSeek && !_endOfStreamReached)
        {
            long streamLength = ComputePlaintextLength(out uint finalPacketIndex);
            if (_logicalPosition >= streamLength)
            {
                if (!_finalPacketAuthenticated)
                {
                    AuthenticateFinalPacket(finalPacketIndex);
                }

                _endOfStreamReached = true;
                return false;
            }
        }

        try
        {
            _packetPosition = 0;
            _packetValidBytes = 0;
            _bufferedPacketIndex = -1;

            int read = ReadPacketWithLookahead();
            return ProcessFetchedBytes(read);
        }
        catch (CryptographicException)
        {
            _isPoisoned = true;
            throw;
        }
        catch (Exception ex) when (!ex.IsCritical)
        {
            _isFaulted = true;
            throw;
        }
    }

    private bool ProcessFetchedBytes(int read)
    {
        if (read > _maxBufferUsed)
        {
            _maxBufferUsed = read;
        }

        if (read == 0)
        {
            throw new CryptographicException(
                "Encrypted stream was truncated before the final packet."
            );
        }

        bool isFinalPacket;
        int packetBytes;

        if (read == PacketLookaheadSize)
        {
            isFinalPacket = false;
            packetBytes = AeadFormat.PacketSize;
            _lookaheadByte = (_packetBuffer ?? throw new ImpossibleStateException())[
                AeadFormat.PacketSize
            ];
            _hasLookaheadByte = true;
        }
        else
        {
            isFinalPacket = true;
            packetBytes = read;
        }

        if (packetBytes < AeadFormat.TagSize)
        {
            throw new CryptographicException("Encrypted stream ended mid-packet tag.");
        }

        int dataLength = packetBytes - AeadFormat.TagSize;
        if (dataLength > AeadFormat.ChunkSize)
        {
            throw new CryptographicException($"Invalid packet payload length: {dataLength}.");
        }

        if (dataLength == 0 && _nextPacketIndex > 0)
        {
            throw new CryptographicException("Invalid empty trailing packet in non-empty stream.");
        }

        DecryptInternal(dataLength, isFinalPacket);
        _endOfStreamReached = isFinalPacket;

        if (_deferredSeekOffset > 0)
        {
            if (_deferredSeekOffset > _packetValidBytes)
            {
                throw new CryptographicException("Encrypted stream length changed unexpectedly.");
            }

            _packetPosition = _deferredSeekOffset;
            _deferredSeekOffset = 0;
        }

        return _packetPosition < _packetValidBytes;
    }

    private void ThrowIfDisposedOrFaulted()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposeState) == 1, this);

        if (_isFaulted || _isPoisoned)
        {
            throw new InvalidOperationException(
                "The stream is in a faulted state due to a previous error."
            );
        }
    }

    private int PrepareBufferedPrefix()
    {
        byte[] packetBuffer = _packetBuffer ?? throw new ImpossibleStateException();

        if (_prefetchedBytes > 0)
        {
            int count = _prefetchedBytes;
            _prefetchedBytes = 0;
            return count;
        }

        if (_hasLookaheadByte)
        {
            packetBuffer[0] = _lookaheadByte;
            _lookaheadByte = 0;
            _hasLookaheadByte = false;
            return 1;
        }

        return 0;
    }

    private bool TryBeginPacketRead(out int buffered, out int remaining)
    {
        buffered = PrepareBufferedPrefix();
        remaining = PacketLookaheadSize - buffered;
        if (remaining <= 0 || (_baseStream.CanSeek && _baseStream.Position >= _baseStream.Length))
        {
            remaining = 0;
            return false;
        }

        return true;
    }

    private int ReadPacketWithLookahead()
    {
        return TryBeginPacketRead(out int buffered, out int remaining)
            ? buffered
                + _baseStream.ReadAtLeast(
                    _packetBuffer.AsSpan(buffered, remaining),
                    remaining,
                    throwOnEndOfStream: false
                )
            : buffered;
    }

    private void VerifyPacket(int dataLength, uint packetIndex, bool isFinalPacket)
    {
        ReadOnlySpan<byte> cipherText = _packetBuffer.AsSpan(0, dataLength);
        ReadOnlySpan<byte> tag = _packetBuffer.AsSpan(dataLength, AeadFormat.TagSize);
        Span<byte> nonce = stackalloc byte[AeadFormat.NonceSize];

        AeadFormat.WriteNonce(nonce, _noncePrefix, packetIndex, isFinalPacket);
        _aesGcm.Decrypt(nonce, cipherText, tag, _packetBuffer.AsSpan(0, dataLength), []);
    }

    private void DecryptInternal(int dataLength, bool isFinalPacket)
    {
        if (
            _nextPacketIndex > uint.MaxValue
            || (!isFinalPacket && _nextPacketIndex == uint.MaxValue)
        )
        {
            throw new CryptographicException("Maximum packet count exceeded.");
        }

        uint currentIndex = (uint)_nextPacketIndex;
        VerifyPacket(dataLength, currentIndex, isFinalPacket);

        _bufferedPacketIndex = currentIndex;
        _nextPacketIndex++;
        _packetValidBytes = dataLength;

        if (isFinalPacket)
        {
            _finalPacketAuthenticated = true;
        }
    }
}
