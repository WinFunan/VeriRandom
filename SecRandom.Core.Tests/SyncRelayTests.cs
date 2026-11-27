using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using SecRandom.Services.RosterTransfer;
using SecRandom.Services.RosterTransfer.Relay;
using SecRandom.Shared;

namespace SecRandom.Core.Tests;

/// <summary>
///     Wire compatibility with the self-hosted sync relay.
///     The two reference envelopes below were produced by the relay's own
///     <c>VeriRandomSyncRelay.Crypto.EnvelopeCrypto</c> (Konscious Argon2id); decrypting them here proves the
///     HKDF split, AES-128-CTR counter, HMAC layout and Argon2id parameters all match, which a round-trip test
///     alone could never show.
/// </summary>
public sealed class SyncRelayTests : IDisposable
{
    private const string QuickEnvelopeJson = """
        {
          "format": "verirandom-sync-envelope/v3",
          "cipher": "aes-128-ctr-hmac-sha256",
          "content_type": "roster",
          "iv": "1VA82q3dr26-N2OTD8rX-g",
          "mac": "7UIsDSS0LBW5B5cM9unwy1FzR1gnhCIm1WeGQ-LM-Wg",
          "ciphertext": "uSw4hg-yXKqfkcYTS1T-6q0KwruWJOBOrQM",
          "password_kdf": null
        }
        """;

    private const string SessionEnvelopeJson = """
        {
          "format": "verirandom-sync-envelope/v3",
          "cipher": "aes-128-ctr-hmac-sha256",
          "content_type": "settings",
          "iv": "BZuSbSPHld9bCZgnJzagDg",
          "mac": "_Qspl1oBcKkgapNW1PhfoiARP9pKQuApRj-YPxiOBwc",
          "ciphertext": "qfJ8h66pr-p0QSYD5nNWpBpwjbbU736ARvo",
          "password_kdf": {
            "kdf": "argon2id",
            "salt": "Z5xJ60s8cNRPog87kLJ99A",
            "memory_kib": 65536,
            "iterations": 3,
            "parallelism": 4
          }
        }
        """;

    private const string ReferencePlaintext = "verirandom-relay-parity/v1";
    private const string ReferenceSessionCode = "ABCDEFGHJKLM";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _dataRoot = Path.Combine(
        Path.GetTempPath(), "SecRandom", "sync-relay-tests", Guid.NewGuid().ToString("N"));

    public SyncRelayTests()
    {
        GetUtilsMethod("ResetDataRootForTests").Invoke(null, null);
        GetUtilsMethod("ConfigureDataRoot").Invoke(null, [_dataRoot]);
    }

    [Fact]
    public void QuickEnvelopeFromTheRelayDecrypts()
    {
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(QuickEnvelopeJson, JsonOptions)!;
        var key = Enumerable.Range(0, 32).Select(index => (byte)index).ToArray();

        var plaintext = RelayEnvelopeCrypto.Decrypt(envelope, key);

        Assert.Equal(ReferencePlaintext, Encoding.UTF8.GetString(plaintext));
    }

    [Fact]
    public async Task PasswordEnvelopeFromTheRelayDecrypts()
    {
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(SessionEnvelopeJson, JsonOptions)!;

        var plaintext = await RelayEnvelopeCrypto.DecryptWithPasswordAsync(
            envelope,
            ReferenceSessionCode,
            RelaySessionCode.HashBytes(ReferenceSessionCode),
            TestContext.Current.CancellationToken);

        Assert.Equal(ReferencePlaintext, Encoding.UTF8.GetString(plaintext));
    }

    [Fact]
    public async Task WrongSessionCodeFailsAuthentication()
    {
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(SessionEnvelopeJson, JsonOptions)!;

        await Assert.ThrowsAsync<InvalidDataException>(() => RelayEnvelopeCrypto.DecryptWithPasswordAsync(
            envelope,
            "ZZZZZZZZZZZZ",
            RelaySessionCode.HashBytes("ZZZZZZZZZZZZ"),
            TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task EnvelopeWithoutTheSessionContextFailsAuthentication()
    {
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(SessionEnvelopeJson, JsonOptions)!;

        await Assert.ThrowsAsync<InvalidDataException>(() => RelayEnvelopeCrypto.DecryptWithPasswordAsync(
            envelope,
            ReferenceSessionCode,
            context: null,
            TestContext.Current.CancellationToken));
    }

    [Fact]
    public void TamperedMacIsRejected()
    {
        var envelope = JsonSerializer.Deserialize<RelayEnvelope>(QuickEnvelopeJson, JsonOptions)!;
        var key = Enumerable.Range(0, 32).Select(index => (byte)index).ToArray();
        var mac = SecRandom.Core.Services.Security.Fido2.Base64Url.Decode(envelope.Mac);
        mac[0] ^= 0xFF;
        var tampered = new RelayEnvelope
        {
            ContentType = envelope.ContentType,
            Iv = envelope.Iv,
            Mac = SecRandom.Core.Services.Security.Fido2.Base64Url.Encode(mac),
            Ciphertext = envelope.Ciphertext
        };

        Assert.Throws<InvalidDataException>(() => RelayEnvelopeCrypto.Decrypt(tampered, key));
    }

    [Fact]
    public void QuickRoundTripPreservesThePayload()
    {
        var key = RelayEnvelopeCrypto.CreateMasterKey();
        var payload = RandomNumberGenerator.GetBytes(4096);

        var envelope = RelayEnvelopeCrypto.Encrypt(payload, key, "all-data");
        var decrypted = RelayEnvelopeCrypto.Decrypt(envelope, key);

        Assert.Equal(payload, decrypted);
        Assert.Null(envelope.PasswordKdf);
        Assert.Equal("all-data", envelope.ContentType);
    }

    [Fact]
    public async Task PasswordRoundTripPreservesThePayload()
    {
        var code = RelaySessionCode.Create();
        var payload = RandomNumberGenerator.GetBytes(1024);
        var context = RelaySessionCode.HashBytes(code);

        var envelope = await RelayEnvelopeCrypto.EncryptWithPasswordAsync(
            payload, code, "text-library", context, cancellationToken: TestContext.Current.CancellationToken);
        var decrypted = await RelayEnvelopeCrypto.DecryptWithPasswordAsync(
            envelope, code, context, TestContext.Current.CancellationToken);

        Assert.Equal(payload, decrypted);
        Assert.NotNull(envelope.PasswordKdf);
        Assert.Equal(RelayArgon2Parameters.Default.MemoryKib, envelope.PasswordKdf!.MemoryKib);
    }

    [Fact]
    public void SessionCodesStayInsideTheUnambiguousAlphabet()
    {
        for (var iteration = 0; iteration < 200; iteration++)
        {
            var code = RelaySessionCode.Create();
            Assert.Equal(RelaySessionCode.Length, code.Length);
            Assert.All(code, character => Assert.Contains(character, RelaySessionCode.Alphabet));
            Assert.True(RelaySessionCode.IsValid(code));
            Assert.False(RelaySessionCode.IsValid(code[..^1]));
        }

        Assert.Equal("ABCD-EFGH-JKLM", RelaySessionCode.Format("abcd efgh jklm"));
        Assert.Equal("ABCDEFGHJKLM", RelaySessionCode.Normalize("abc-def-ghj-klm"));
        Assert.Equal(
            "3f63d25fcb898ecfd6c2e2322bfdb11f44fe17dd0dc359e70b7246224bb223e9",
            RelaySessionCode.HashHex(ReferenceSessionCode));
    }

    [Theory]
    [InlineData("https://relay.example.com", "https://relay.example.com")]
    [InlineData("https://relay.example.com/", "https://relay.example.com")]
    [InlineData("https://relay.example.com/secrandom/", "https://relay.example.com/secrandom")]
    [InlineData("http://127.0.0.1:5227", "http://127.0.0.1:5227")]
    [InlineData("http://localhost:5227", "http://localhost:5227")]
    public void RelayAddressesAreNormalized(string input, string expected)
    {
        Assert.True(SyncRelayEndpointPolicy.TryValidate(input, out var normalized, out _));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("relay.example.com")]
    [InlineData("ftp://relay.example.com")]
    [InlineData("http://relay.example.com")]
    [InlineData("https://user:pass@relay.example.com")]
    [InlineData("https://relay.example.com?token=1")]
    [InlineData("https://relay.example.com/#fragment")]
    public void InvalidRelayAddressesAreRejected(string input)
    {
        Assert.False(SyncRelayEndpointPolicy.TryValidate(input, out _, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void RelayAddressStorePersistsAndResets()
    {
        var path = Path.Combine(_dataRoot, "endpoint.json");
        var store = new FileSyncRelayEndpointStore(NullLogger<FileSyncRelayEndpointStore>.Instance, path);
        Assert.False(store.IsCustom);

        Assert.True(store.TryUpdate("https://relay.example.com/api/", out var error), error);
        Assert.True(store.IsCustom);
        Assert.Equal("https://relay.example.com/api", store.Current);

        var reloaded = new FileSyncRelayEndpointStore(NullLogger<FileSyncRelayEndpointStore>.Instance, path);
        Assert.True(reloaded.IsCustom);
        Assert.Equal("https://relay.example.com/api", reloaded.Current);

        Assert.False(reloaded.TryUpdate("http://relay.example.com", out _));
        Assert.Equal("https://relay.example.com/api", reloaded.Current);

        reloaded.ResetToDefault();
        Assert.False(reloaded.IsCustom);
        Assert.False(File.Exists(path));
    }

    public void Dispose()
    {
        GetUtilsMethod("ResetDataRootForTests").Invoke(null, null);
        if (Directory.Exists(_dataRoot))
            Directory.Delete(_dataRoot, recursive: true);
    }

    private static System.Reflection.MethodInfo GetUtilsMethod(string name) =>
        typeof(Utils).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
        ?? throw new InvalidOperationException($"Utils.{name} was not found.");
}
