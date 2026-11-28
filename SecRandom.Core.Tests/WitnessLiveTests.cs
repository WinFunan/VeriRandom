using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Security.Fido2;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Manual smoke test against the live witness service. It is skipped unless
///     <c>VERIRANDOM_WITNESS_LIVE=1</c> is set, so CI never depends on the network.
/// </summary>
public sealed class WitnessLiveTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) }
    };

    [Fact]
    public async Task AttestsAProofAndItsReferenceNodeAgainstTheLiveService()
    {
        if (Environment.GetEnvironmentVariable("VERIRANDOM_WITNESS_LIVE") != "1")
            Assert.Skip("Set VERIRANDOM_WITNESS_LIVE=1 to run the live witness smoke test.");

        var cancellationToken = TestContext.Current.CancellationToken;
        var clientId = Guid.NewGuid().ToString("D");
        var proof = CreateProof();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        using var attestRequest = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(new Uri(WitnessClient.WitnessServiceUrl), "v1/proofs/attest"))
        {
            Content = JsonContent.Create(proof, options: JsonOptions)
        };
        attestRequest.Headers.Add("X-SecRandom-Client-Id", clientId);
        using var attestResponse = await http.SendAsync(attestRequest, cancellationToken);
        var attestBody = await attestResponse.Content.ReadAsStringAsync(cancellationToken);
        Assert.True(attestResponse.IsSuccessStatusCode,
            $"witness returned {(int)attestResponse.StatusCode}: {attestBody}");

        var envelope = JsonSerializer.Deserialize<WitnessAttestationResponse>(attestBody, JsonOptions)
                       ?? throw new InvalidDataException("The witness returned an empty attestation response.");
        var receipt = ReadReceipt(envelope.Token);
        Assert.Equal(proof.ProofId, receipt.ProofId);
        Assert.Equal(WitnessClient.ComputeAttestedProofHash(proof), receipt.ProofHash);
        Assert.Equal(proof.Mode, receipt.Mode);
        Assert.NotNull(envelope.Chain);
        Assert.Equal("genesis", envelope.Chain!.Status);

        var own = CreateOwnProof(proof);
        using var ownRequest = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(new Uri(WitnessClient.WitnessServiceUrl), "v1/own-proofs/attest"))
        {
            Content = JsonContent.Create(own, options: JsonOptions)
        };
        ownRequest.Headers.Add("X-SecRandom-Client-Id", clientId);
        using var ownResponse = await http.SendAsync(ownRequest, cancellationToken);
        var ownBody = await ownResponse.Content.ReadAsStringAsync(cancellationToken);
        Assert.True(ownResponse.IsSuccessStatusCode, $"witness returned {(int)ownResponse.StatusCode}: {ownBody}");

        var ownEnvelope = JsonSerializer.Deserialize<WitnessAttestationResponse>(ownBody, JsonOptions)
                          ?? throw new InvalidDataException("The witness returned an empty own-proof response.");
        var ownReceipt = ReadReceipt(ownEnvelope.Token);
        Assert.Equal(own.ProofId, ownReceipt.ProofId);
        Assert.Equal("server-own-anchor", ownReceipt.Role);
        Assert.Equal(WitnessClient.TrustedReceiptKeys[0].KeyId, ownEnvelope.KeyId);

        // The service advertises the key this build ships. A silent key rotation would make every new
        // receipt unverifiable, so the smoke test compares the published material with the constant.
        var (keysStatus, keysBody) = await GetWithRetryAsync(http, "v1/keys", cancellationToken);
        Assert.Equal(200, keysStatus);
        using var keysDocument = JsonDocument.Parse(keysBody);
        Assert.Equal(WitnessClient.TrustedReceiptKeys[0].KeyId, keysDocument.RootElement.GetProperty("keyId").GetString());
        Assert.Equal(
            WitnessClient.TrustedReceiptKeys[0].PublicKey,
            keysDocument.RootElement.GetProperty("publicKey").GetString());

        // Both chains must be recorded for this client: the Up head is what a later "behind" report is
        // compared against, and the Own head is what the reference-node anchor advanced.
        var (chainsStatus, chainsBody) =
            await GetWithRetryAsync(http, $"v1/chains/{clientId}", cancellationToken);
        Assert.Equal(200, chainsStatus);
        using var chainsDocument = JsonDocument.Parse(chainsBody);
        var chainRoot = chainsDocument.RootElement;
        Assert.Equal(clientId, chainRoot.GetProperty("clientId").GetString());
        var upHead = chainRoot.GetProperty("up");
        var ownHead = chainRoot.GetProperty("own");
        Assert.True(upHead.GetProperty("headIndex").GetInt64() >= 1);
        Assert.Equal(proof.Chain!.SelfHash, upHead.GetProperty("headHash").GetString());
        Assert.True(ownHead.GetProperty("headIndex").GetInt64() >= 1);
        Assert.Equal(own.Chain.SelfHash, ownHead.GetProperty("headHash").GetString());
    }

    /// <summary>
    ///     Reads a GET endpoint, retrying briefly. A local HTTP proxy in front of the service occasionally
    ///     answers a keep-alive request with a stale IIS 403 for a path that works on the next connection, so
    ///     a single flake must not turn the smoke test red; a persistent failure still fails the assertion.
    /// </summary>
    private static async Task<(int StatusCode, string Body)> GetWithRetryAsync(
        HttpClient http,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var statusCode = 0;
        var body = string.Empty;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var response = await http.GetAsync(
                    new Uri(new Uri(WitnessClient.WitnessServiceUrl), relativePath), cancellationToken);
                statusCode = (int)response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.IsSuccessStatusCode)
                    return (statusCode, body);
            }
            catch (HttpRequestException) when (attempt < 3)
            {
                // A transient connection failure is retried; the last attempt is allowed to surface.
            }

            if (attempt < 3)
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        return (statusCode, body);
    }

    /// <summary>
    ///     Verifies a receipt whenever this machine can import the witness's P-256 key. A development
    ///     environment whose CNG provider cannot open a key store (the repository's known "EC unavailable"
    ///     baseline) can still run the HTTP half of this smoke test, but only reads the payload.
    /// </summary>
    private static WitnessReceipt ReadReceipt(string token)
    {
        if (!CanVerifySignatures())
        {
            var payload = WitnessClient.FromBase64Url(token.Split('.')[0]);
            return JsonSerializer.Deserialize<WitnessReceipt>(payload, JsonOptions)
                   ?? throw new InvalidDataException("Witness token payload is invalid.");
        }

        return WitnessClient.VerifyToken<WitnessReceipt>(token);
    }

    private static bool CanVerifySignatures()
    {
        try
        {
            using var probe = ECDsa.Create();
            probe.ImportSubjectPublicKeyInfo(
                Convert.FromBase64String(WitnessClient.TrustedReceiptKeys[0].PublicKey), out _);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static DrawProof CreateProof()
    {
        var audit = Encoding.UTF8.GetBytes(
            """{"format":"secrandom-anonymous-audit/v2","operation":"roll-call","requestedCount":1,"candidateCount":3}""");
        var input = new VerificationDrawInput
        {
            Kind = VerificationDrawKind.Student,
            SamplingMode = VerificationSamplingMode.HistoryBalancedWeighted,
            AlgorithmProfile = VerificationAlgorithmProfile.StudentFairNoRepeat,
            Count = 1,
            Candidates =
            [
                new VerificationCandidate(Guid.Parse("11111111-1111-1111-1111-111111111111"), 0, 1_000_000, false),
                new VerificationCandidate(Guid.Parse("22222222-2222-2222-2222-222222222222"), 0, 1_000_000, false),
                new VerificationCandidate(Guid.Parse("33333333-3333-3333-3333-333333333333"), 0, 1_000_000, false)
            ],
            AuditPayload = audit
        };

        var seed = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        var drawn = new ManagedVerificationKernel().Draw(input, seed);
        var payload = VerificationWireCodec.EncodeProofPayload(input, seed, drawn.Winners);
        var proof = new DrawProof
        {
            Format = "secrandom-draw-proof/v1",
            ProofId = Guid.NewGuid(),
            Mode = VerificationProofMode.OfflineReproducible,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            AlgorithmEngineVersion = VerificationWireCodec.GetEngineVersion(input.SamplingMode),
            InputHash = Base64Url.Encode(VerificationWireCodec.ComputeInputHash(input)),
            Payload = Base64Url.Encode(payload),
            AuditPayload = Base64Url.Encode(input.AuditPayload),
            Result = new DrawProofResult
            {
                WinnerRecordIds = drawn.Winners.Select(winner => winner.RecordId).ToArray()
            }
        };

        var proofHash = WitnessClient.ComputeAttestedProofHash(proof);
        return proof with
        {
            Chain = new DrawProofChain
            {
                FormatVersion = 1,
                Index = 1,
                PrevHash = string.Empty,
                SelfHash = ProofChainStore.ComputeSelfHash(1, string.Empty, proofHash)
            }
        };
    }

    private static OwnProof CreateOwnProof(DrawProof proof)
    {
        var beacon = new DrawProofBeacon
        {
            PulseIndex = 123,
            Sequence = 0
        };
        var selfHash = OwnProofChainStore.ComputeSelfHash(
            1, string.Empty, proof.Chain.Index, proof.Chain.SelfHash, beacon.PulseIndex, beacon.Sequence);
        return new OwnProof
        {
            ProofId = proof.ProofId,
            CreatedAtUtc = proof.CreatedAtUtc,
            Up = new OwnProofUpReference
            {
                ChainIndex = proof.Chain.Index,
                ChainHash = proof.Chain.SelfHash,
                ProofHash = WitnessClient.ComputeAttestedProofHash(proof)
            },
            Beacon = beacon,
            Chain = new OwnProofChain
            {
                FormatVersion = 1,
                Index = 1,
                PrevHash = string.Empty,
                SelfHash = selfHash
            }
        };
    }
}
