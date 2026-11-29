using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Security.Fido2;
using SecRandom.Core.Services.Orchestration;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Profile;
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
        var proof = TestProofFactory.CreateOrdinaryProof();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        var (attestStatus, attestBody) = await PostWithRetryAsync(
            http, "v1/proofs/attest",
            () => JsonContent.Create(proof, options: JsonOptions), clientId, cancellationToken);
        Assert.True(attestStatus is >= 200 and < 300,
            $"witness returned {attestStatus}: {attestBody}");

        var envelope = JsonSerializer.Deserialize<WitnessAttestationResponse>(attestBody, JsonOptions)
                       ?? throw new InvalidDataException("The witness returned an empty attestation response.");
        var receipt = ReadReceipt(envelope.Token);
        Assert.Equal(proof.ProofId, receipt.ProofId);
        Assert.Equal(WitnessClient.ComputeAttestedProofHash(proof), receipt.ProofHash);
        Assert.Equal(proof.Mode, receipt.Mode);
        Assert.NotNull(envelope.Chain);
        Assert.Equal("genesis", envelope.Chain!.Status);

        var own = CreateOwnProof(proof);
        var (ownStatus, ownBody) = await PostWithRetryAsync(
            http, "v1/own-proofs/attest",
            () => JsonContent.Create(own, options: JsonOptions), clientId, cancellationToken);
        Assert.True(ownStatus is >= 200 and < 300, $"witness returned {ownStatus}: {ownBody}");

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
    [Fact]
    public async Task AttestsAnOrchestratedProofAgainstTheLiveService()
    {
        if (Environment.GetEnvironmentVariable("VERIRANDOM_WITNESS_LIVE") != "1")
            Assert.Skip("Set VERIRANDOM_WITNESS_LIVE=1 to run the live witness smoke test.");

        var cancellationToken = TestContext.Current.CancellationToken;
        var input = OrchestrationVerification.CreateStudentInput(
            [
                new Student { RecordId = Guid.NewGuid(), Id = "1", Name = "甲" },
                new Student { RecordId = Guid.NewGuid(), Id = "2", Name = "乙" }
            ],
            round: 1,
            roundCount: 1);
        var proof = TestProofFactory.CreateProof(input);
        var clientId = Guid.NewGuid().ToString("D");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        var (status, body) = await PostWithRetryAsync(
            http, "v1/proofs/attest",
            () => JsonContent.Create(proof, options: JsonOptions), clientId, cancellationToken);
        Assert.True(status is >= 200 and < 300, $"witness returned {status}: {body}");

        var envelope = JsonSerializer.Deserialize<WitnessAttestationResponse>(body, JsonOptions)
                       ?? throw new InvalidDataException("The witness returned an empty attestation response.");
        var receipt = ReadReceipt(envelope.Token);
        Assert.Equal(proof.ProofId, receipt.ProofId);
        Assert.Equal(WitnessClient.ComputeAttestedProofHash(proof), receipt.ProofHash);
        Assert.Equal("genesis", envelope.Chain!.Status);
    }

    private static async Task<(int StatusCode, string Body)> GetWithRetryAsync(
        HttpClient http,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var statusCode = 0;
        var body = string.Empty;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            TimeSpan? retryAfter = null;
            try
            {
                using var response = await http.GetAsync(
                    new Uri(new Uri(WitnessClient.WitnessServiceUrl), relativePath), cancellationToken);
                statusCode = (int)response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.IsSuccessStatusCode)
                    return (statusCode, body);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    retryAfter = RateLimitWait(response);
            }
            catch (HttpRequestException) when (attempt < 3)
            {
                // A transient connection failure is retried; the last attempt is allowed to surface.
            }

            if (attempt >= 3)
                break;

            var wait = retryAfter ?? TimeSpan.FromMilliseconds(500);
            if (wait > TimeSpan.FromSeconds(60))
                wait = TimeSpan.FromSeconds(60);
            await Task.Delay(wait, cancellationToken);
        }

        return (statusCode, body);
    }

    /// <summary>
    ///     Posts a proof, waiting out a <c>429</c> or a transient network failure once instead of failing the smoke
    ///     test: the witness protects its signing endpoint with a rate limit, and a sandbox exit proxy can drop one
    ///     connection. A persistent failure is still reported.
    /// </summary>
    private static async Task<(int StatusCode, string Body)> PostWithRetryAsync(
        HttpClient http,
        string relativePath,
        Func<HttpContent> contentFactory,
        string clientId,
        CancellationToken cancellationToken)
    {
        var statusCode = 0;
        var body = string.Empty;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            TimeSpan? retryAfter = null;
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    new Uri(new Uri(WitnessClient.WitnessServiceUrl), relativePath))
                {
                    Content = contentFactory()
                };
                request.Headers.Add("X-SecRandom-Client-Id", clientId);
                using var response = await http.SendAsync(request, cancellationToken);
                statusCode = (int)response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt == 2)
                    return (statusCode, body);

                retryAfter = RateLimitWait(response);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < 2)
            {
                // A single dropped connection or proxy timeout is retried once.
            }
            catch (HttpRequestException) when (attempt < 2)
            {
                // Same for a connectivity failure that never produced a response.
            }

            var wait = retryAfter ?? TimeSpan.FromSeconds(1);
            if (wait > TimeSpan.FromSeconds(60))
                wait = TimeSpan.FromSeconds(60);
            await Task.Delay(wait, cancellationToken);
        }

        return (statusCode, body);
    }

    private static TimeSpan RateLimitWait(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header?.Delta is { } delta && delta > TimeSpan.Zero)
            return delta;
        if (header?.Date is { } date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero)
                return wait;
        }

        return TimeSpan.FromSeconds(10);
    }

    /// <summary>
    ///     Verifies a receipt exactly like production does. This host's CNG provider cannot import a P-256 key,
    ///     so the call also exercises the managed (BouncyCastle) fallback instead of skipping verification.
    /// </summary>
    private static WitnessReceipt ReadReceipt(string token) => WitnessClient.VerifyToken<WitnessReceipt>(token);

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
