using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using SecRandom.Core.Services.Security.Fido2;

namespace SecRandom.Services.RosterTransfer.Relay;

/// <summary>
///     End-to-end payload protection for the self-hosted sync relay. This mirrors
///     <c>VeriRandomSyncRelay.Crypto.EnvelopeCrypto</c> byte for byte:
///     quick QR 32 random bytes -> HKDF-SHA256 -> AES-128-CTR + HMAC-SHA256;
///     session code Argon2id(code, salt) -> 32-byte key -> the same HKDF split.
///     The MAC binds format, cipher, content type, the Argon2id parameters, the IV, an optional context
///     (the session-code hash) and the ciphertext, so a relay cannot move an envelope to another transfer.
/// </summary>
internal static class RelayEnvelopeCrypto
{
    public const int MasterKeySize = 32;
    public const int EncKeySize = 16;
    public const int MacKeySize = 32;
    public const int MacSize = 32;
    public const int MaxCiphertextBytes = 64 * 1024 * 1024;

    private static readonly byte[] EncInfo = Encoding.UTF8.GetBytes("verirandom-sync/v3/enc");
    private static readonly byte[] MacInfo = Encoding.UTF8.GetBytes("verirandom-sync/v3/mac");
    private static readonly byte[] RawKeyMode = Encoding.UTF8.GetBytes("raw");

    public static byte[] CreateMasterKey() => RandomNumberGenerator.GetBytes(MasterKeySize);

    /// <summary>Quick-QR path: the caller supplies the random payload key that travels in the URL fragment.</summary>
    public static RelayEnvelope Encrypt(byte[] plaintext, byte[] masterKey, string contentType)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentNullException.ThrowIfNull(masterKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        if (masterKey.Length != MasterKeySize)
            throw new InvalidDataException($"Master key must be {MasterKeySize} bytes.");
        if (plaintext.Length > MaxCiphertextBytes)
            throw new InvalidDataException("Payload is too large.");

        return EncryptCore(plaintext, masterKey, contentType, null, null);
    }

    /// <summary>
    ///     Session-code path: the payload key is derived directly from the code, and the code's hash is bound into
    ///     the MAC so the relay cannot swap envelopes between two transfers that reuse the same code.
    /// </summary>
    public static async Task<RelayEnvelope> EncryptWithPasswordAsync(
        byte[] plaintext,
        string password,
        string contentType,
        byte[]? context = null,
        RelayArgon2Parameters? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        if (string.IsNullOrEmpty(password))
            throw new InvalidDataException("Session code must not be empty.");
        if (plaintext.Length > MaxCiphertextBytes)
            throw new InvalidDataException("Payload is too large.");

        parameters ??= RelayArgon2Parameters.Default;
        parameters.Validate();
        var kdf = new RelayPasswordKdf
        {
            Kdf = RelayPasswordKdf.CurrentKdf,
            Salt = Base64Url.Encode(RandomNumberGenerator.GetBytes(16)),
            MemoryKib = parameters.MemoryKib,
            Iterations = parameters.Iterations,
            Parallelism = parameters.Parallelism
        };
        var masterKey = await Task.Run(
                () => DeriveMasterKey(password, kdf, cancellationToken),
                cancellationToken)
            .ConfigureAwait(false);
        try
        {
            return EncryptCore(plaintext, masterKey, contentType, kdf, context);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(masterKey);
        }
    }

    public static byte[] Decrypt(RelayEnvelope envelope, byte[] masterKey)
    {
        ValidateEnvelope(envelope);
        if (envelope.PasswordKdf is not null)
            throw new InvalidDataException("This transfer requires the session code.");
        if (masterKey.Length != MasterKeySize)
            throw new InvalidDataException($"Master key must be {MasterKeySize} bytes.");
        return DecryptCore(envelope, masterKey, null);
    }

    public static async Task<byte[]> DecryptWithPasswordAsync(
        RelayEnvelope envelope,
        string password,
        byte[]? context = null,
        CancellationToken cancellationToken = default)
    {
        ValidateEnvelope(envelope);
        if (envelope.PasswordKdf is null)
            throw new InvalidDataException("This transfer does not use a session code.");
        if (string.IsNullOrEmpty(password))
            throw new InvalidDataException("Session code must not be empty.");

        var masterKey = await Task.Run(
                () => DeriveMasterKey(password, envelope.PasswordKdf, cancellationToken),
                cancellationToken)
            .ConfigureAwait(false);
        try
        {
            return DecryptCore(envelope, masterKey, context);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(masterKey);
        }
    }

    public static void ValidateEnvelope(RelayEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (!string.Equals(envelope.Format, RelayEnvelope.CurrentFormat, StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported sync envelope format.");
        if (!string.Equals(envelope.Cipher, RelayEnvelope.CurrentCipher, StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported sync envelope cipher.");
        if (string.IsNullOrWhiteSpace(envelope.ContentType))
            throw new InvalidDataException("Sync envelope content type is missing.");

        if (Base64Url.Decode(envelope.Iv).Length != RelayAesCtr.IvSize)
            throw new InvalidDataException("Sync envelope IV is invalid.");
        if (Base64Url.Decode(envelope.Mac).Length != MacSize)
            throw new InvalidDataException("Sync envelope MAC is invalid.");
        if (envelope.Ciphertext.Length > 0)
            _ = Base64Url.Decode(envelope.Ciphertext);
        if (envelope.PasswordKdf is not null)
            ValidateKdf(envelope.PasswordKdf);
    }

    private static void ValidateKdf(RelayPasswordKdf kdf)
    {
        if (!string.Equals(kdf.Kdf, RelayPasswordKdf.CurrentKdf, StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported sync payload KDF.");
        new RelayArgon2Parameters(kdf.MemoryKib, kdf.Iterations, kdf.Parallelism).Validate();
        if (Base64Url.Decode(kdf.Salt).Length != 16)
            throw new InvalidDataException("Sync envelope Argon2id salt is invalid.");
    }

    private static RelayEnvelope EncryptCore(
        byte[] plaintext,
        byte[] masterKey,
        string contentType,
        RelayPasswordKdf? kdf,
        byte[]? context)
    {
        var (encKey, macKey) = DerivePayloadKeys(masterKey);
        try
        {
            var iv = RandomNumberGenerator.GetBytes(RelayAesCtr.IvSize);
            var ciphertext = RelayAesCtr.Transform(plaintext, encKey, iv);
            var mac = ComputeMac(macKey, contentType, iv, ciphertext, kdf, context);
            return new RelayEnvelope
            {
                Format = RelayEnvelope.CurrentFormat,
                Cipher = RelayEnvelope.CurrentCipher,
                ContentType = contentType,
                Iv = Base64Url.Encode(iv),
                Mac = Base64Url.Encode(mac),
                Ciphertext = Base64Url.Encode(ciphertext),
                PasswordKdf = kdf
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encKey);
            CryptographicOperations.ZeroMemory(macKey);
        }
    }

    private static byte[] DecryptCore(RelayEnvelope envelope, byte[] masterKey, byte[]? context)
    {
        var iv = Base64Url.Decode(envelope.Iv);
        var mac = Base64Url.Decode(envelope.Mac);
        var ciphertext = envelope.Ciphertext.Length == 0 ? [] : Base64Url.Decode(envelope.Ciphertext);
        if (ciphertext.Length > MaxCiphertextBytes)
            throw new InvalidDataException("Sync payload is too large.");

        var (encKey, macKey) = DerivePayloadKeys(masterKey);
        try
        {
            var expectedMac = ComputeMac(macKey, envelope.ContentType, iv, ciphertext, envelope.PasswordKdf, context);
            if (!CryptographicOperations.FixedTimeEquals(expectedMac, mac))
                throw new InvalidDataException("Sync payload authentication failed: wrong code or corrupted data.");
            return RelayAesCtr.Transform(ciphertext, encKey, iv);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encKey);
            CryptographicOperations.ZeroMemory(macKey);
        }
    }

    private static (byte[] EncKey, byte[] MacKey) DerivePayloadKeys(byte[] masterKey)
    {
        var encKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterKey, EncKeySize, null, EncInfo);
        var macKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterKey, MacKeySize, null, MacInfo);
        return (encKey, macKey);
    }

    private static byte[] DeriveMasterKey(string password, RelayPasswordKdf kdf, CancellationToken cancellationToken)
    {
        ValidateKdf(kdf);
        var salt = Base64Url.Decode(kdf.Salt);
        var parameters = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithSalt(salt)
            .WithMemoryAsKB(kdf.MemoryKib)
            .WithIterations(kdf.Iterations)
            .WithParallelism(kdf.Parallelism)
            .Build();
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var output = new byte[MasterKeySize];
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var generator = new Argon2BytesGenerator();
            generator.Init(parameters);
            generator.GenerateBytes(passwordBytes, output);
            cancellationToken.ThrowIfCancellationRequested();
            return output;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    private static byte[] ComputeMac(
        byte[] macKey,
        string contentType,
        byte[] iv,
        byte[] ciphertext,
        RelayPasswordKdf? kdf,
        byte[]? context)
    {
        using var buffer = new MemoryStream();
        WriteString(buffer, RelayEnvelope.CurrentFormat);
        WriteString(buffer, RelayEnvelope.CurrentCipher);
        WriteString(buffer, contentType);

        if (kdf is null)
        {
            WriteBytes(buffer, RawKeyMode);
        }
        else
        {
            WriteString(buffer, kdf.Kdf);
            WriteBytes(buffer, Base64Url.Decode(kdf.Salt));
            WriteInt32(buffer, kdf.MemoryKib);
            WriteInt32(buffer, kdf.Iterations);
            WriteInt32(buffer, kdf.Parallelism);
        }

        WriteBytes(buffer, iv);
        WriteBytes(buffer, context ?? []);
        WriteInt32(buffer, ciphertext.Length);
        buffer.Write(ciphertext);
        return HMACSHA256.HashData(macKey, buffer.ToArray());
    }

    private static void WriteString(Stream stream, string value) =>
        WriteBytes(stream, Encoding.UTF8.GetBytes(value));

    private static void WriteBytes(Stream stream, byte[] value)
    {
        WriteInt32(stream, value.Length);
        stream.Write(value);
    }

    private static void WriteInt32(Stream stream, int value)
    {
        Span<byte> buffer = stackalloc byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        stream.Write(buffer);
    }
}
