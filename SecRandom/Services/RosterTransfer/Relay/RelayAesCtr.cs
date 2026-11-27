using System.Security.Cryptography;

namespace SecRandom.Services.RosterTransfer.Relay;

/// <summary>
///     AES-128 in counter mode, matching <c>VeriRandomSyncRelay.Crypto.AesCtr</c>: .NET has no CTR mode, so the
///     counter blocks are encrypted with AES-ECB and XORed with the input. The counter is a full 128-bit
///     big-endian integer starting at the IV.
/// </summary>
internal static class RelayAesCtr
{
    public const int BlockSize = 16;
    public const int KeySize = 16;
    public const int IvSize = 16;

    public static byte[] Transform(ReadOnlySpan<byte> input, ReadOnlySpan<byte> key, ReadOnlySpan<byte> iv)
    {
        if (key.Length != KeySize)
            throw new InvalidDataException("AES-128-CTR requires a 16-byte key.");
        if (iv.Length != IvSize)
            throw new InvalidDataException("AES-128-CTR requires a 16-byte IV.");

        using var aes = Aes.Create();
        aes.Key = key.ToArray();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;

        var output = new byte[input.Length];
        var counter = iv.ToArray();
        Span<byte> keystream = stackalloc byte[BlockSize];
        var offset = 0;
        while (offset < input.Length)
        {
            aes.EncryptEcb(counter, keystream, PaddingMode.None);
            var block = Math.Min(BlockSize, input.Length - offset);
            for (var index = 0; index < block; index++)
                output[offset + index] = (byte)(input[offset + index] ^ keystream[index]);
            offset += block;
            IncrementCounter(counter);
        }

        CryptographicOperations.ZeroMemory(keystream);
        CryptographicOperations.ZeroMemory(counter);
        return output;
    }

    private static void IncrementCounter(Span<byte> counter)
    {
        for (var index = counter.Length - 1; index >= 0; index--)
        {
            if (++counter[index] != 0)
                break;
        }
    }
}
