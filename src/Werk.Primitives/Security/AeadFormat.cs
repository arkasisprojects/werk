using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Werk.Primitives.Security;

/// <summary>
/// Defines the binary stream format constants and default protocol label for streaming AEAD encryption.
/// </summary>
/// <remarks>
/// Binary stream structure:
/// <code>
/// +------------------+---------+---------+-----+-------------+
/// | Header (37 B)    | Chunk 0 | Chunk 1 | ... | Final Chunk |
/// +------------------+---------+---------+-----+-------------+
///
/// Header (37 bytes, plaintext):
///   [0]       Version     (1 byte)  : Format version (0x01).
///   [1..4]    KeyId       (4 bytes) : Little-endian UInt32 key identifier (&gt; 0).
///   [5..36]   Salt        (32 bytes): Per-stream random salt.
///
/// Chunk (16..65,536 bytes):
///   [0..N-1]  Ciphertext  (N bytes) : AES-256-GCM encrypted payload.
///                                     - Non-final chunks: N = 65,520 (65,536-byte packet).
///                                     - Final chunk:      N = 1..65,520, or 0 when the stream is empty.
///   [N..N+15] Tag         (16 bytes): AES-256-GCM authentication tag.
///
/// Key derivation (HKDF-SHA256 -&gt; 39 bytes):
///   IKM  = MasterKey (32 B)
///   Salt = Header.Salt (32 B)
///   Info = ProtocolLabel (default "WERK-AEAD", 9 B) || Version (1 B) || KeyId (4 B LE) || AssociatedData
///   OKM  = SessionKey [0..31] (32 B) || NoncePrefix [32..38] (7 B)
///
/// Per-chunk nonce (12 bytes):
///   [0..6]    NoncePrefix (7 bytes) : HKDF-derived prefix.
///   [7..10]   ChunkIndex  (4 bytes) : Big-endian UInt32 zero-based chunk index.
///   [11]      FinalFlag   (1 byte)  : 0x00 for non-final chunks, 0x01 for the final chunk.
/// </code>
/// </remarks>
public static partial class AeadFormat
{
    /// <summary>
    /// Represents the current binary stream format version (<c>1</c>).
    /// </summary>
    public const byte CurrentVersion = 1;

    /// <summary>
    /// Represents the size in bytes of the header format version field.
    /// </summary>
    public const int VersionSize = sizeof(byte);

    /// <summary>
    /// Represents the size in bytes of the header little-endian key identifier field.
    /// </summary>
    public const int KeyIdSize = sizeof(uint);

    /// <summary>
    /// Represents the size in bytes of the per-stream random HKDF salt.
    /// </summary>
    public const int SaltSize = 32;

    /// <summary>
    /// Represents the size in bytes of the AES-256 master and derived session keys.
    /// </summary>
    public const int KeySize = 32;

    /// <summary>
    /// Represents the size in bytes of the HKDF-derived per-chunk nonce prefix.
    /// </summary>
    public const int NoncePrefixSize = 7;

    /// <summary>
    /// Represents the size in bytes of the AES-GCM per-chunk nonce.
    /// </summary>
    public const int NonceSize = 12;

    /// <summary>
    /// Represents the size in bytes of the AES-GCM authentication tag appended to each chunk.
    /// </summary>
    public const int TagSize = 16;

    /// <summary>
    /// Represents the size in bytes of a full encrypted packet including ciphertext and authentication tag.
    /// </summary>
    public const int PacketSize = 64 * 1024;

    /// <summary>
    /// Represents the maximum plaintext payload size in bytes per chunk (<see cref="PacketSize"/> minus <see cref="TagSize"/>).
    /// </summary>
    public const int ChunkSize = PacketSize - TagSize;

    /// <summary>
    /// Represents the total plaintext header size in bytes (<see cref="VersionSize"/> + <see cref="KeyIdSize"/> + <see cref="SaltSize"/>).
    /// </summary>
    public const int HeaderSize = VersionSize + KeyIdSize + SaltSize;

    /// <summary>
    /// Represents the maximum permitted length in bytes for associated data mixed into key derivation.
    /// </summary>
    public const int MaxAssociatedDataLength = 65536;

    /// <summary>
    /// Represents the maximum permitted length in bytes for the HKDF protocol label.
    /// </summary>
    public const int MaxProtocolLabelLength = 256;

    private const int DerivedMaterialSize = KeySize + NoncePrefixSize;

    /// <summary>
    /// Gets the default UTF-8 protocol label (<c>"WERK-AEAD"</c>) used as the HKDF domain-separation prefix.
    /// </summary>
    public static ReadOnlySpan<byte> DefaultProtocolLabel => "WERK-AEAD"u8;

    internal static void ValidateKeyId(uint keyId)
    {
        if (keyId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(keyId), "Key ids must be greater than 0.");
        }
    }

    internal static void ValidateMasterKey(ReadOnlySpan<byte> masterKey)
    {
        if (masterKey.Length != KeySize)
        {
            throw new ArgumentException(
                $"Master keys must be exactly {KeySize} bytes long.",
                nameof(masterKey)
            );
        }
    }

    internal static void ValidateProtocolLabel(ReadOnlySpan<byte> protocolLabel)
    {
        if (protocolLabel.IsEmpty)
        {
            throw new ArgumentException("Protocol label must not be empty.", nameof(protocolLabel));
        }

        if (protocolLabel.Length > MaxProtocolLabelLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(protocolLabel),
                $"Protocol label length exceeds maximum permitted limit of {MaxProtocolLabelLength} bytes."
            );
        }
    }

    internal static byte[] DeriveKeyMaterial(
        byte version,
        ReadOnlySpan<byte> masterKey,
        uint keyId,
        ReadOnlySpan<byte> salt,
        ReadOnlySpan<byte> associatedData
    )
    {
        return DeriveKeyMaterial(
            version,
            masterKey,
            keyId,
            salt,
            associatedData,
            DefaultProtocolLabel
        );
    }

    internal static byte[] DeriveKeyMaterial(
        byte version,
        ReadOnlySpan<byte> masterKey,
        uint keyId,
        ReadOnlySpan<byte> salt,
        ReadOnlySpan<byte> associatedData,
        ReadOnlySpan<byte> protocolLabel
    )
    {
        ValidateVersion(version);
        ValidateMasterKey(masterKey);
        ValidateKeyId(keyId);
        ValidateSalt(salt);
        ValidateProtocolLabel(protocolLabel);

        if (associatedData.Length > MaxAssociatedDataLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(associatedData),
                "Associated data length exceeds maximum permitted safety threshold."
            );
        }

        byte[] keyMaterial = ArrayPool<byte>.Shared.Rent(DerivedMaterialSize);
        bool success = false;

        try
        {
            int infoLength = protocolLabel.Length + VersionSize + KeyIdSize + associatedData.Length;

            byte[]? rentedInfo = null;
            Span<byte> infoSpan =
                infoLength <= 256
                    ? stackalloc byte[infoLength]
                    : (rentedInfo = ArrayPool<byte>.Shared.Rent(infoLength)).AsSpan(0, infoLength);

            try
            {
                protocolLabel.CopyTo(infoSpan);
                infoSpan[protocolLabel.Length] = version;
                BinaryPrimitives.WriteUInt32LittleEndian(
                    infoSpan.Slice(protocolLabel.Length + VersionSize, KeyIdSize),
                    keyId
                );
                associatedData.CopyTo(
                    infoSpan.Slice(
                        protocolLabel.Length + VersionSize + KeyIdSize,
                        associatedData.Length
                    )
                );

                HKDF.DeriveKey(
                    HashAlgorithmName.SHA256,
                    masterKey,
                    keyMaterial.AsSpan(0, DerivedMaterialSize),
                    salt,
                    infoSpan
                );

                success = true;
                return keyMaterial;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(infoSpan);
                if (rentedInfo is not null)
                {
                    ArrayPool<byte>.Shared.Return(rentedInfo);
                }
            }
        }
        finally
        {
            if (!success)
            {
                DisposeKeyMaterial(keyMaterial);
            }
        }
    }

    internal static void DisposeKeyMaterial(byte[] keyMaterial)
    {
        if (keyMaterial.Length < DerivedMaterialSize)
        {
            throw new ArgumentException(
                $"Key material buffer must be at least {DerivedMaterialSize} bytes long.",
                nameof(keyMaterial)
            );
        }

        CryptographicOperations.ZeroMemory(keyMaterial.AsSpan(0, DerivedMaterialSize));
        ArrayPool<byte>.Shared.Return(keyMaterial);
    }

    internal static void WriteNonce(
        Span<byte> destination,
        ReadOnlySpan<byte> noncePrefix,
        uint packetIndex,
        bool isFinalPacket
    )
    {
        if (destination.Length != NonceSize)
        {
            throw new ArgumentException(
                $"Nonce destination must be exactly {NonceSize} bytes long.",
                nameof(destination)
            );
        }

        if (noncePrefix.Length != NoncePrefixSize)
        {
            throw new ArgumentException(
                $"Nonce prefix must be exactly {NoncePrefixSize} bytes long.",
                nameof(noncePrefix)
            );
        }

        noncePrefix.CopyTo(destination[..NoncePrefixSize]);
        BinaryPrimitives.WriteUInt32BigEndian(
            destination.Slice(NoncePrefixSize, sizeof(uint)),
            packetIndex
        );
        destination[NonceSize - 1] = isFinalPacket ? (byte)0x01 : (byte)0x00;
    }

    private static void ValidateVersion(byte version)
    {
        if (version != CurrentVersion)
        {
            throw new ArgumentOutOfRangeException(
                nameof(version),
                $"Unsupported AEAD format version: {version}."
            );
        }
    }

    private static void ValidateSalt(ReadOnlySpan<byte> salt)
    {
        if (salt.Length != SaltSize)
        {
            throw new ArgumentException(
                $"Salts must be exactly {SaltSize} bytes long.",
                nameof(salt)
            );
        }
    }
}
