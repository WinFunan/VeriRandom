using System.Security.Cryptography;
using System.Text;
using SecRandom.Core.Services.Security.Fido2;

namespace SecRandom.Services.RosterTransfer.Relay;

/// <summary>
///     Human-transcribable lookup code for the sync relay. It is only a lookup key: the payload key is derived
///     from it with Argon2id, and the relay only ever sees <see cref="HashHex" />.
/// </summary>
internal static class RelaySessionCode
{
    public const int Length = 12;
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Create()
    {
        Span<char> chars = stackalloc char[Length];
        for (var index = 0; index < chars.Length; index++)
            chars[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(chars);
    }

    public static string Normalize(string? code) =>
        new((code ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static bool IsValid(string? code)
    {
        var normalized = Normalize(code);
        return normalized.Length == Length && normalized.All(Alphabet.Contains);
    }

    /// <summary>Groups the code as XXXX-XXXX-XXXX for display only.</summary>
    public static string Format(string code)
    {
        var normalized = Normalize(code);
        if (normalized.Length != Length)
            return normalized;
        return string.Join('-', normalized.Chunk(4).Select(chunk => new string(chunk)));
    }

    public static string HashHex(string code)
    {
        var normalized = Normalize(code);
        if (!IsValid(normalized))
            throw new InvalidDataException("The session code must contain 12 letters or digits.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }

    public static byte[] HashBytes(string code) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(code)));
}
