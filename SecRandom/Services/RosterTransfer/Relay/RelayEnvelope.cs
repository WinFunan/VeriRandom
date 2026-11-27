using System.Text.Json.Serialization;

namespace SecRandom.Services.RosterTransfer.Relay;

/// <summary>
///     Wire envelope of the self-hosted sync relay (protocol v3). The relay stores this document verbatim and
///     never sees a payload key or a password, so it must stay byte-compatible with
///     <c>VeriRandomSyncRelay.Crypto.TransferEnvelope</c> (same property names, same constants).
/// </summary>
internal sealed class RelayEnvelope
{
    public const string CurrentFormat = "verirandom-sync-envelope/v3";
    public const string CurrentCipher = "aes-128-ctr-hmac-sha256";

    [JsonPropertyName("format")]
    public string Format { get; init; } = CurrentFormat;

    [JsonPropertyName("cipher")]
    public string Cipher { get; init; } = CurrentCipher;

    [JsonPropertyName("content_type")]
    public string ContentType { get; init; } = string.Empty;

    [JsonPropertyName("iv")]
    public string Iv { get; init; } = string.Empty;

    [JsonPropertyName("mac")]
    public string Mac { get; init; } = string.Empty;

    [JsonPropertyName("ciphertext")]
    public string Ciphertext { get; init; } = string.Empty;

    /// <summary>Null for quick-QR transfers (key travels in the URL fragment); present for session codes.</summary>
    [JsonPropertyName("password_kdf")]
    public RelayPasswordKdf? PasswordKdf { get; init; }
}

/// <summary>Argon2id parameters; the salt is random per transfer and is not secret.</summary>
internal sealed class RelayPasswordKdf
{
    public const string CurrentKdf = "argon2id";

    [JsonPropertyName("kdf")]
    public string Kdf { get; init; } = CurrentKdf;

    [JsonPropertyName("salt")]
    public string Salt { get; init; } = string.Empty;

    [JsonPropertyName("memory_kib")]
    public int MemoryKib { get; init; }

    [JsonPropertyName("iterations")]
    public int Iterations { get; init; }

    [JsonPropertyName("parallelism")]
    public int Parallelism { get; init; }
}

/// <summary>Argon2id bounds the relay also enforces, so a crafted envelope cannot demand unbounded work.</summary>
internal sealed record RelayArgon2Parameters(int MemoryKib, int Iterations, int Parallelism)
{
    public const int MinMemoryKib = 8 * 1024;
    public const int MaxMemoryKib = 256 * 1024;
    public const int MinIterations = 1;
    public const int MaxIterations = 10;
    public const int MinParallelism = 1;
    public const int MaxParallelism = 8;

    /// <summary>64 MiB, 3 passes, 4 lanes — the relay's default.</summary>
    public static RelayArgon2Parameters Default { get; } = new(64 * 1024, 3, 4);

    public void Validate()
    {
        if (MemoryKib is < MinMemoryKib or > MaxMemoryKib)
            throw new InvalidDataException(
                $"Argon2id memory must be between {MinMemoryKib} and {MaxMemoryKib} KiB.");
        if (Iterations is < MinIterations or > MaxIterations)
            throw new InvalidDataException(
                $"Argon2id iterations must be between {MinIterations} and {MaxIterations}.");
        if (Parallelism is < MinParallelism or > MaxParallelism)
            throw new InvalidDataException(
                $"Argon2id parallelism must be between {MinParallelism} and {MaxParallelism}.");
    }
}
