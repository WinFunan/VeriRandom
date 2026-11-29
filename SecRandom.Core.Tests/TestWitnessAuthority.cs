using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Sec;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     A local stand-in for the witness service's signing key. It signs the same receipt shape with BouncyCastle,
///     so tests can run the full submit → parse → verify path without the network or the production private key.
/// </summary>
internal sealed class TestWitnessAuthority
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) }
    };

    private readonly Org.BouncyCastle.Crypto.AsymmetricCipherKeyPair _keyPair;

    internal TestWitnessAuthority()
    {
        var generator = new ECKeyPairGenerator();
        generator.Init(new ECKeyGenerationParameters(SecObjectIdentifiers.SecP256r1, new SecureRandom()));
        _keyPair = generator.GenerateKeyPair();
    }

    internal string KeyId => "test-witness";

    internal string PublicKeyBase64 => Convert.ToBase64String(
        SubjectPublicKeyInfoFactory.CreateSubjectPublicKeyInfo(_keyPair.Public).GetDerEncoded());

    internal string CreateToken(WitnessReceipt receipt)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(receipt, JsonOptions);
        var signer = new ECDsaSigner();
        signer.Init(true, _keyPair.Private);
        // ECDsaSigner consumes the digest; the witness signs ECDSA-P256-SHA256.
        var signature = signer.GenerateSignature(SHA256.HashData(payload));
        var der = new DerSequence(new DerInteger(signature[0]), new DerInteger(signature[1])).GetDerEncoded();
        return WitnessClient.ToBase64Url(payload) + "." + WitnessClient.ToBase64Url(der);
    }

    internal WitnessReceipt CreateReceipt(DrawProof proof) => new()
    {
        ProofId = proof.ProofId,
        InputHash = proof.InputHash,
        PayloadHash = WitnessClient.ToBase64Url(SHA256.HashData(WitnessClient.FromBase64Url(proof.Payload))),
        AuditPayloadHash = WitnessClient.ToBase64Url(SHA256.HashData(WitnessClient.FromBase64Url(proof.AuditPayload))),
        ProofHash = WitnessClient.ComputeAttestedProofHash(proof),
        Mode = proof.Mode,
        KeyId = KeyId,
        Role = "server-replay",
        AttestedAtUtc = DateTimeOffset.UtcNow
    };
}

internal enum SimulatedWitnessBehaviour
{
    Success,
    RejectReplay,
    RateLimitOnce
}

/// <summary>
///     Minimal HTTP surface of the witness service: parses the posted proof, replays it with the same kernel the
///     service uses, and answers with a signed receipt (or the error shape the service returns).
/// </summary>
internal sealed class SimulatedWitnessHandler(TestWitnessAuthority authority, SimulatedWitnessBehaviour behaviour)
    : HttpMessageHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) }
    };

    internal int AttestCalls { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (!path.EndsWith("/v1/proofs/attest", StringComparison.Ordinal))
            return Json(HttpStatusCode.NotFound, new { error = "not_found" });

        AttestCalls++;
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        var proof = JsonSerializer.Deserialize<DrawProof>(body, JsonOptions)
                    ?? throw new InvalidDataException("The simulated service received an unreadable proof.");

        if (behaviour == SimulatedWitnessBehaviour.RateLimitOnce && AttestCalls == 1)
        {
            var limited = Json(HttpStatusCode.TooManyRequests, new { error = "rate_limited" });
            limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
            return limited;
        }

        if (behaviour == SimulatedWitnessBehaviour.RejectReplay)
            return Json(HttpStatusCode.BadRequest,
                new { error = "replay_mismatch", detail = "recorded winners do not match the replay" });

        if (!VerificationWireCodec.TryDecodeProofPayload(
                WitnessClient.FromBase64Url(proof.Payload), out var input, out var seed, out var recorded))
            return Json(HttpStatusCode.BadRequest, new { error = "payload_undecodable" });

        // Mirror the real service: the engine version must match the sampling mode it committed (3.5.0 sampled,
        // 3.6.0 orchestrated, 3.7.0 group uniform).
        var expectedEngine = VerificationWireCodec.GetEngineVersion(input.SamplingMode);
        if (!string.Equals(proof.AlgorithmEngineVersion, expectedEngine, StringComparison.Ordinal))
            return Json(HttpStatusCode.BadRequest, new
            {
                error = "algorithm_engine_mismatch",
                detail = $"sampling mode {input.SamplingMode} requires engine version {expectedEngine}"
            });

        var replayed = new ManagedVerificationKernel().Draw(input, seed);
        if (!recorded.Winners.Select(winner => winner.RecordId)
                .SequenceEqual(replayed.Winners.Select(winner => winner.RecordId)))
            return Json(HttpStatusCode.BadRequest, new { error = "replay_mismatch" });

        var receipt = authority.CreateReceipt(proof);
        return Json(HttpStatusCode.OK, new
        {
            token = authority.CreateToken(receipt),
            keyId = authority.KeyId,
            chain = new
            {
                status = "genesis",
                headIndex = proof.Chain?.Index ?? 1,
                headHash = proof.Chain?.SelfHash ?? string.Empty,
                breaks = 0
            }
        });
    }

    private static HttpResponseMessage Json<T>(HttpStatusCode status, T value) =>
        new(status) { Content = JsonContent.Create(value, options: JsonOptions) };
}
