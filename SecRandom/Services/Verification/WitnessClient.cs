using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;
using SecRandom.Core.Abstraction;
using SecRandom.Core.Services.Config;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Consent;
using SecRandom.Services.Config;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Services.Verification;

public sealed class WitnessClient(
    HttpClient httpClient,
    DeviceUuidStore deviceUuidStore,
    ILogger<WitnessClient> logger) : IWitnessClient
{
    /// <summary>
    ///     Receipt keys this instance trusts. Production keeps the published ring; tests replace it with a local
    ///     authority so the whole submit → parse → verify → persist path can run without the live service.
    /// </summary>
    internal IReadOnlyList<(string? KeyId, string PublicKey)> ReceiptKeyRing { get; set; } = TrustedReceiptKeys;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) }
    };

    public async Task<WitnessAttestationResult> AttestAsync(
        DrawProof proof,
        CancellationToken cancellationToken)
    {
        // The beacon anchor stays a local-only field: the service recomputes the canonical proof hash from
        // its own fixed field list, so the attestation body keeps the exact shape it had before this path
        // existed. The derived seed is still committed through the payload, so replay stays bound to it.
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(WitnessServiceUrl), "v1/proofs/attest"))
        {
            Content = JsonContent.Create(proof with { Beacon = null }, options: JsonOptions)
        };
        AddClientId(request);
        using var response = await httpClient.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw await CreateWitnessFailureAsync(response, "attestation", cancellationToken).ConfigureAwait(false);
        var envelope = await response.Content.ReadFromJsonAsync<WitnessAttestationResponse>(JsonOptions, cancellationToken)
            .ConfigureAwait(false) ?? throw new InvalidDataException("Witness service returned an empty attestation response.");
        var receipt = VerifyToken<WitnessReceipt>(envelope.Token, ReceiptKeyRing);
        // Name the fields that disagree: a bare "not bound" hides whether the client and service compute the
        // canonical hash differently (proofHash), or the receipt is simply for another draw.
        var mismatches = new List<string>();
        if (receipt.ProofId != proof.ProofId)
            mismatches.Add("proofId");
        if (receipt.InputHash != proof.InputHash)
            mismatches.Add("inputHash");
        if (receipt.PayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.Payload))))
            mismatches.Add("payloadHash");
        if (receipt.AuditPayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.AuditPayload))))
            mismatches.Add("auditPayloadHash");
        if (receipt.ProofHash != ComputeAttestedProofHash(proof))
            mismatches.Add("proofHash");
        if (receipt.Mode != proof.Mode)
            mismatches.Add("mode");
        if (mismatches.Count > 0)
            throw new InvalidDataException(
                "Server attestation is not bound to this proof: " + string.Join(", ", mismatches));

        return new WitnessAttestationResult(envelope.Token, envelope.Chain, envelope.KeyId);
    }

    /// <summary>
    ///     Anchors this draw's reference node in the witness's Own chain. The witness requires the matching Up
    ///     proof to be anchored first, so the caller submits this only after <see cref="AttestAsync" /> returned.
    ///     An <c>up_not_anchored</c> failure is transient from the caller's point of view and is retried through the
    ///     ordinary attestation queue.
    /// </summary>
    public async Task<WitnessAttestationResult> AttestOwnAsync(
        OwnProof own,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(own);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(WitnessServiceUrl), "v1/own-proofs/attest"))
        {
            Content = JsonContent.Create(own, options: JsonOptions)
        };
        AddClientId(request);
        using var response = await httpClient.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw await CreateWitnessFailureAsync(response, "own proof anchoring", cancellationToken).ConfigureAwait(false);

        var envelope = await response.Content.ReadFromJsonAsync<WitnessAttestationResponse>(JsonOptions, cancellationToken)
            .ConfigureAwait(false) ?? throw new InvalidDataException("Witness service returned an empty own-proof response.");
        var receipt = VerifyToken<WitnessReceipt>(envelope.Token, ReceiptKeyRing);
        if (receipt.ProofId != own.ProofId
            || !string.Equals(receipt.Role, "server-own-anchor", StringComparison.Ordinal))
            throw new InvalidDataException("Own proof anchor is not bound to this reference node.");

        return new WitnessAttestationResult(envelope.Token, envelope.Chain, envelope.KeyId);
    }

    public async Task<DrawProof> NotarizeAsync(
        FormalNotarizationRequest request,
        CancellationToken cancellationToken)
    {
        // Formal notarization has no fallback, so a device-level refusal must be reported here rather than left to
        // each caller: the mode can be turned on once and the switch turned on later, and the draw must then fail
        // instead of quietly posting a locked request.
        if (IAppHost.TryGetService<MainConfigHandler>() is { } configHandler
            && !SectlTrafficPolicy.IsEgressAllowed(configHandler))
            throw new InvalidOperationException("SECTL 联网已被禁用，正式公证暂时不可用");

        var lockedRequest = FromBase64Url(request.ZeroSeedRequest);
        if (lockedRequest.Length < 49 || !lockedRequest.AsSpan(17, 32).SequenceEqual(new byte[32])
            || VerificationWireCodec.ComputeCandidatePoolCommitmentFromRequest(lockedRequest) != request.CandidatePoolCommitment)
            throw new InvalidDataException("Formal notarization request is not the committed zero-seed candidate pool.");
        if (lockedRequest.Length >= 17 && lockedRequest.AsSpan(0, 4).SequenceEqual("SRDQ"u8))
        {
            logger.LogDebug(
                "提交正式公证锁定请求：ProofId={ProofId}，协议版本={Version}，抽取种类={DrawKind}，抽样策略={SamplingMode}，算法配置={AlgorithmProfile}，请求数量={Count}，候选数={CandidateCount}，帧长度={FrameLength}。",
                request.ProofId,
                BinaryPrimitives.ReadUInt16LittleEndian(lockedRequest[4..]),
                lockedRequest[6],
                lockedRequest[7],
                lockedRequest[8],
                BinaryPrimitives.ReadUInt32LittleEndian(lockedRequest[9..]),
                BinaryPrimitives.ReadUInt32LittleEndian(lockedRequest[13..]),
                lockedRequest.Length);
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(NotaryServiceUrl), "v1/notarizations"))
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        AddClientId(httpRequest);
        using var response = await httpClient.SendAsync(httpRequest, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw new HttpRequestException($"Formal notarization failed with {(int)response.StatusCode}: {error}", null, response.StatusCode);
        }
        var envelope = await response.Content.ReadFromJsonAsync<FormalNotarizationResponse>(JsonOptions, cancellationToken)
            .ConfigureAwait(false) ?? throw new InvalidDataException("Witness service returned an empty notarization response.");
        var proof = envelope.Proof;
        var receipt = VerifyToken<WitnessReceipt>(proof.Witness?.Receipt
            ?? throw new InvalidDataException("Formal notarization did not include a receipt."), ReceiptKeyRing);
        if (proof.Format != DrawProof.FormatV3
            || proof.ProofId != request.ProofId || proof.ParentProofId != request.ParentProofId || proof.Mode != VerificationProofMode.OnlineWitnessed
            || proof.InputHash != request.InputHash || proof.AlgorithmSpecId != request.AlgorithmSpecId
            || proof.AlgorithmSpecHash != request.AlgorithmSpecHash
            || proof.CandidatePoolCommitment != request.CandidatePoolCommitment
            || proof.AlgorithmId != request.AlgorithmId
            || proof.AlgorithmEngineVersion != request.AlgorithmEngineVersion
            || proof.Context is null
            || proof.Context.CandidatePoolCommitment != request.CandidatePoolCommitment
            || receipt.Role != "server-notary"
            || receipt.ProofId != proof.ProofId || receipt.InputHash != proof.InputHash
            || receipt.PayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.Payload)))
            || receipt.AuditPayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.AuditPayload)))
            || receipt.ProofHash != ComputeAttestedProofHash(proof)
            || receipt.AlgorithmSpecId != request.AlgorithmSpecId
            || receipt.AlgorithmSpecHash != request.AlgorithmSpecHash
            || receipt.CandidatePoolCommitment != request.CandidatePoolCommitment
            || receipt.RosterDigest != request.RosterDigest
            || receipt.Mode != proof.Mode)
            throw new InvalidDataException("Server notarization is not bound to the locked draw.");

        var payload = FromBase64Url(proof.Payload);
        if (payload.Length < 49 || !payload.AsSpan(0, 4).SequenceEqual("SRDQ"u8)
            || !FromBase64Url(proof.AuditPayload).AsSpan().SequenceEqual(FromBase64Url(request.AuditPayload))
            || !MatchesLockedRequest(payload, FromBase64Url(request.ZeroSeedRequest)))
            throw new InvalidDataException("Server notarization does not match the locked input frame.");

        var challenge = VerifyToken<FormalLockReceipt>(proof.Witness?.Challenge
            ?? throw new InvalidDataException("Formal notarization did not include a lock receipt."));
        if (challenge.Role != "server-notary-lock" || challenge.KeyId != proof.Witness.KeyId
            || challenge.ProofId != request.ProofId || challenge.ParentProofId != request.ParentProofId
            || challenge.InputHash != request.InputHash || challenge.ClientNonce != request.ClientNonce
            || challenge.RequestHash != ToBase64Url(SHA256.HashData(FromBase64Url(request.ZeroSeedRequest)))
            || challenge.AuditPayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(request.AuditPayload)))
            || challenge.CandidatePoolCommitment != request.CandidatePoolCommitment
            || challenge.RosterDigest != request.RosterDigest
            || challenge.AlgorithmSpecId != request.AlgorithmSpecId
            || challenge.AlgorithmSpecHash != request.AlgorithmSpecHash
            || challenge.AlgorithmEngineVersion != request.AlgorithmEngineVersion
            || challenge.AlgorithmId != request.AlgorithmId
            || challenge.ContextHash != ComputeContextHash(request.Context)
            || FromBase64Url(challenge.ServerNonce).Length != 32)
            throw new InvalidDataException("Formal notarization lock receipt is not bound to this request.");

        if (receipt.LockReceiptHash != ToBase64Url(SHA256.HashData(Encoding.UTF8.GetBytes(proof.Witness.Challenge)))
            || receipt.ClientNonce != challenge.ClientNonce
            || receipt.ServerNonce != challenge.ServerNonce)
            throw new InvalidDataException("Formal notarization signature does not bind its lock receipt nonce.");

        return proof;
    }

    internal static byte[] DeriveFormalSeed(DrawProof proof)
    {
        var lockReceipt = VerifyToken<FormalLockReceipt>(proof.Witness?.Challenge
            ?? throw new InvalidDataException("Formal proof does not include a lock receipt."));
        return VerificationSeedDerivation.DeriveOnline(
            FromBase64Url(proof.InputHash), lockReceipt.TicketId,
            FromBase64Url(lockReceipt.ClientNonce), FromBase64Url(lockReceipt.ServerNonce));
    }

    private static bool MatchesLockedRequest(ReadOnlySpan<byte> payload, ReadOnlySpan<byte> lockedRequest)
    {
        if (lockedRequest.Length < 49 || !lockedRequest[..4].SequenceEqual("SRDQ"u8))
            return false;

        var candidateCount = BinaryPrimitives.ReadUInt32LittleEndian(payload[13..]);
        var requestLength = checked(49 + (int)candidateCount * 45);
        if (requestLength != lockedRequest.Length || payload.Length <= requestLength)
            return false;

        var finalizedRequest = payload[..requestLength].ToArray();
        finalizedRequest.AsSpan(17, 32).Clear();
        return finalizedRequest.AsSpan().SequenceEqual(lockedRequest);
    }

    private static string ComputeContextHash(DrawProofContext? context) =>
        ToBase64Url(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(context, JsonOptions))));

    private void AddClientId(HttpRequestMessage request)
    {
        var clientId = deviceUuidStore.GetOrCreate();
        request.Headers.Add("X-SecRandom-Client-Id", clientId.ToString("D"));
    }

    private static async Task<Exception> CreateWitnessFailureAsync(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken)
    {
        var error = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var retryAfter = ReadRetryAfter(response, error);
        // Throttling at the edge is not always spelled 429: an IIS/ARR front often answers 403 or 503 with a
        // Retry-After window. Any response that names a window is treated as transient, while a bare 403 stays a
        // hard failure because it can also mean the request was refused for good.
        if (response.StatusCode == HttpStatusCode.TooManyRequests
            || (retryAfter is not null
                && response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable))
            return new WitnessRateLimitedException(
                $"Witness {operation} was rate-limited with {(int)response.StatusCode}: {error}",
                retryAfter,
                response.StatusCode);

        return new HttpRequestException(
            $"Witness {operation} failed with {(int)response.StatusCode}: {error}", null, response.StatusCode);
    }

    /// <summary>
    ///     Reads the wait window a 429 asks for. The header is authoritative; the service may also describe it in
    ///     the body (<c>retry_after_ms</c>), which is checked as a fallback because the reverse proxy sometimes
    ///     rewrites headers but never the JSON body.
    /// </summary>
    internal static TimeSpan? ReadRetryAfter(HttpResponseMessage response, string body)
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

        try
        {
            using var document = JsonDocument.Parse(body);
            foreach (var name in new[] { "retry_after_ms", "retryAfterMs", "retry_after", "retryAfter" })
            {
                if (!document.RootElement.TryGetProperty(name, out var value)
                    || value.ValueKind != JsonValueKind.Number
                    || !value.TryGetDouble(out var number))
                    continue;

                var milliseconds = name.EndsWith("ms", StringComparison.OrdinalIgnoreCase) ? number : number * 1000;
                if (milliseconds > 0 && milliseconds <= TimeSpan.FromHours(1).TotalMilliseconds)
                    return TimeSpan.FromMilliseconds(milliseconds);
            }
        }
        catch (JsonException)
        {
            // A non-JSON error body simply means no body-declared window.
        }

        return null;
    }

    internal static T VerifyToken<T>(
        string token,
        IReadOnlyList<(string? KeyId, string PublicKey)>? trustedKeys = null)
    {
        var parts = token.Split('.', StringSplitOptions.None);
        if (parts.Length != 2)
            throw new InvalidDataException("Witness token has an invalid format.");

        var payload = FromBase64Url(parts[0]);
        var signature = FromBase64Url(parts[1]);
        var keys = trustedKeys ?? TrustedReceiptKeys;
        var declaredKeyId = TryReadKeyId(payload);

        // A receipt that names a key we publish is only allowed to verify with that key. A receipt with no
        // name (SECTL notary receipts issued before the witness existed) is tried against every trusted key.
        var candidates = SelectReceiptKeys(declaredKeyId, keys);

        foreach (var key in candidates)
        {
            if (!TryVerifySignature(key.PublicKey, payload, signature))
                continue;

            return JsonSerializer.Deserialize<T>(payload, JsonOptions)
                   ?? throw new InvalidDataException("Witness token payload is invalid.");
        }

        throw new CryptographicException("Witness token signature is invalid.");
    }

    /// <summary>
    ///     Picks which trusted keys a receipt may verify with. Kept separate from the crypto so the selection
    ///     rule itself is testable on a machine whose CNG provider cannot import a P-256 key.
    /// </summary>
    internal static IReadOnlyList<(string? KeyId, string PublicKey)> SelectReceiptKeys(
        string? declaredKeyId,
        IReadOnlyList<(string? KeyId, string PublicKey)> keys)
    {
        if (declaredKeyId is null)
            return keys;

        var named = keys
            .Where(key => key.KeyId is not null
                          && string.Equals(key.KeyId, declaredKeyId, StringComparison.Ordinal))
            .ToArray();
        return named.Length > 0 ? named : keys;
    }

    private static string? TryReadKeyId(ReadOnlySpan<byte> payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload.ToArray());
            foreach (var name in new[] { "keyId", "KeyId" })
            {
                if (document.RootElement.TryGetProperty(name, out var value)
                    && value.ValueKind == JsonValueKind.String)
                    return value.GetString();
            }
        }
        catch (JsonException)
        {
            // A payload that cannot be read simply has no declared key id; signature verification still decides.
        }

        return null;
    }

    private static bool TryVerifySignature(string publicKeyBase64, ReadOnlySpan<byte> payload,
        ReadOnlySpan<byte> signature)
    {
        byte[] publicKey;
        try
        {
            publicKey = FromBase64Url(publicKeyBase64);
        }
        catch (FormatException)
        {
            return false;
        }

        var payloadBytes = payload.ToArray();
        var signatureBytes = signature.ToArray();

        try
        {
            using var verifier = ECDsa.Create();
            verifier.ImportSubjectPublicKeyInfo(publicKey, out var bytesRead);
            if (bytesRead == publicKey.Length
                && verifier.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256,
                    DSASignatureFormat.Rfc3279DerSequence))
                return true;

            if (bytesRead == publicKey.Length)
                return VerifyWithManagedProvider(publicKey, payloadBytes, signatureBytes);
        }
        catch (CryptographicException)
        {
            // Some Windows hosts ship a CNG provider that cannot open a key store at all
            // (CngHelpers.OpenStorageProvider throws before any key material is touched). A healthy receipt
            // must not be reported as invalid just because the platform provider is unavailable.
            return VerifyWithManagedProvider(publicKey, payloadBytes, signatureBytes);
        }

        return false;
    }

    /// <summary>
    ///     Verifies an ECDSA P-256/SHA-256 receipt with BouncyCastle. The witness token signature is DER, while
    ///     BouncyCastle's signer takes the fixed r‖s form, so the DER integer pair is decoded first.
    /// </summary>
    private static bool VerifyWithManagedProvider(byte[] publicKeySpki, byte[] payload, byte[] derSignature)
    {
        try
        {
            if (PublicKeyFactory.CreateKey(publicKeySpki) is not ECPublicKeyParameters publicKey)
                return false;

            var sequence = Asn1Object.FromByteArray(derSignature) as Asn1Sequence;
            if (sequence is null
                || sequence.Count != 2
                || sequence[0] is not DerInteger r
                || sequence[1] is not DerInteger s)
                return false;

            var verifier = new ECDsaSigner();
            verifier.Init(false, publicKey);
            // BouncyCastle's ECDsaSigner takes the message digest, not the message: the receipt is signed as
            // ECDSA-P256-SHA256, so hash the payload exactly like the platform verifier does.
            return verifier.VerifySignature(SHA256.HashData(payload), r.PositiveValue, s.PositiveValue);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                                              or IOException or FormatException or InvalidCastException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Re-validates the receipt already stored inside a proof. <see cref="AttestAsync" /> runs these checks
    ///     when a receipt first arrives, but any later reader has to repeat them: a token's signature alone
    ///     only proves the service issued *some* attestation, so without the binding comparison an unrelated
    ///     (yet perfectly valid) receipt would pass as evidence for this proof.
    /// </summary>
    internal static bool TryValidateStoredReceipt(DrawProof proof, out WitnessReceipt? receipt) =>
        TryValidateStoredReceipt(proof, TrustedReceiptKeys, out receipt);

    internal static bool TryValidateStoredReceipt(
        DrawProof proof,
        IReadOnlyList<(string? KeyId, string PublicKey)> trustedKeys,
        out WitnessReceipt? receipt)
    {
        ArgumentNullException.ThrowIfNull(proof);
        receipt = null;

        if (string.IsNullOrWhiteSpace(proof.Witness?.Receipt))
            return false;

        try
        {
            var parsed = VerifyToken<WitnessReceipt>(proof.Witness!.Receipt!, trustedKeys);
            if (parsed.ProofId != proof.ProofId || parsed.InputHash != proof.InputHash ||
                parsed.PayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.Payload))) ||
                parsed.AuditPayloadHash != ToBase64Url(SHA256.HashData(FromBase64Url(proof.AuditPayload))) ||
                parsed.ProofHash != ComputeAttestedProofHash(proof) ||
                parsed.Mode != proof.Mode)
                return false;

            receipt = parsed;
            return true;
        }
        catch (Exception exception) when (exception is InvalidDataException or CryptographicException
                                              or FormatException or JsonException or ArgumentException)
        {
            return false;
        }
    }

    internal static string ToBase64Url(ReadOnlySpan<byte> bytes) => Convert.ToBase64String(bytes)
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');

    internal static byte[] FromBase64Url(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
        return Convert.FromBase64String(normalized);
    }

    internal static string ComputeAttestedProofHash(DrawProof proof)
    {
        ArgumentNullException.ThrowIfNull(proof);
        ArgumentNullException.ThrowIfNull(proof.Result);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendString(hash, proof.Format);
        AppendString(hash, proof.ProofId.ToString("N"));
        AppendString(hash, proof.ParentProofId?.ToString("N"));
        AppendInt32(hash, (int)proof.Mode);
        AppendInt64(hash, proof.CreatedAtUtc.UtcDateTime.Ticks);
        AppendString(hash, proof.AlgorithmId);
        AppendString(hash, proof.AlgorithmEngineVersion);
        if (!string.IsNullOrEmpty(proof.AlgorithmSpecId)
            || !string.IsNullOrEmpty(proof.AlgorithmSpecHash)
            || !string.IsNullOrEmpty(proof.CandidatePoolCommitment))
        {
            AppendInt32(hash, 0x53504543);
            AppendString(hash, proof.AlgorithmSpecId);
            AppendString(hash, proof.AlgorithmSpecHash);
            AppendString(hash, proof.CandidatePoolCommitment);
        }
        AppendString(hash, proof.LegacyKernelVersion);
        AppendString(hash, proof.InputHash);
        AppendString(hash, proof.Payload);
        AppendString(hash, proof.AuditPayload);
        AppendInt32(hash, proof.Result.WinnerRecordIds.Count);
        foreach (var winnerRecordId in proof.Result.WinnerRecordIds)
            AppendString(hash, winnerRecordId.ToString("N"));
        AppendString(hash, proof.Witness?.Challenge);
        AppendString(hash, proof.Witness?.KeyId);
        // v2 commits the readable draw context, so the receipt covers what the file says the draw was, not only the
        // replay material. The field order below is the wire contract: the service appends exactly these values in
        // exactly this order, and a mismatch only shows up as an "attestation is not bound to this proof" failure.
        if (proof.Format is DrawProof.FormatV2 or DrawProof.FormatV3)
            AppendContext(hash, proof.Context);
        return ToBase64Url(hash.GetHashAndReset());
    }

    private static void AppendContext(IncrementalHash hash, DrawProofContext? context)
    {
        // A v2 proof without a context still has to hash deterministically, so "no context" gets its own marker
        // instead of silently shortening the stream (which would let a stripped block read as an older proof).
        if (context is null)
        {
            AppendInt32(hash, -1);
            return;
        }

        AppendInt32(hash, 0);
        AppendString(hash, context.Channel);
        AppendString(hash, context.SettingsType);
        AppendString(hash, context.DrawMode);
        AppendString(hash, context.SamplingMode);
        AppendString(hash, context.AlgorithmProfile);
        AppendInt32(hash, context.RequestedCount);
        // Every sub-object is read null-safely and a missing one hashes as zeros, exactly like the verifier's
        // AppendProofContext: a hand-edited file must produce the same digest on both sides, not an exception on
        // one and a digest on the other.
        AppendInt32(hash, context.Pool?.CandidateCount ?? 0);
        AppendInt32(hash, context.Pool?.DrawableCount ?? 0);
        AppendInt32(hash, context.Pool?.ZeroWeightCount ?? 0);
        AppendInt32(hash, context.Pool?.GuaranteedCount ?? 0);
        AppendInt32(hash, context.Pool?.ExcludedCount ?? 0);
        AppendString(hash, context.Scope?.History);
        AppendInt32(hash, context.Scope?.FilterKinds?.Count ?? 0);
        foreach (var filterKind in context.Scope?.FilterKinds ?? [])
            AppendString(hash, filterKind);
        AppendInt32(hash, context.Orchestration?.Round ?? -1);
        AppendInt32(hash, context.Orchestration?.RoundCount ?? -1);
        AppendString(hash, context.Roster?.Kind);
        AppendInt32(hash, context.Roster?.EntryCount ?? 0);
        AppendString(hash, context.Roster?.DigestFormat);
        AppendString(hash, context.Roster?.Digest);
        // Appended only when present, so a v2 proof written before the salted digest existed still hashes to the
        // same digest: v3 proofs carry no salt and therefore no extra segment at all.
        if (!string.IsNullOrEmpty(context.Roster?.DigestSalt))
            AppendString(hash, context.Roster.DigestSalt);
        if (!string.IsNullOrEmpty(context.CandidatePoolCommitment))
            AppendString(hash, context.CandidatePoolCommitment);
        AppendString(hash, context.Environment?.AppVersion);
        AppendString(hash, context.Environment?.PlatformFamily);
        AppendInt32(hash, context.Environment?.TimeZoneOffsetMinutes ?? 0);
        AppendString(hash, context.SessionId.ToString("N"));
    }

    private static void AppendString(IncrementalHash hash, string? value)
    {
        if (value is null)
        {
            AppendInt32(hash, -1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, value);
        hash.AppendData(buffer);
    }

    private static void AppendInt64(IncrementalHash hash, long value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(buffer, value);
        hash.AppendData(buffer);
    }

    /// <summary>
    ///     Ordinary-draw replay attestation, the fork's reference-chain anchors and chain queries all go to the
    ///     fork's own witness service. It is not a SECTL service, so the SECTL egress switch does not silence it;
    ///     the user's own "upload ordinary proofs" choice still does.
    /// </summary>
    internal const string WitnessServiceUrl = "https://witness.yeyixiao.com/";

    /// <summary>Formal notarization has no endpoint on the fork's witness yet, so it stays on SECTL.</summary>
    private const string NotaryServiceUrl = "https://fair.sectl.cn/";

    /// <summary>
    ///     Receipt signing keys this build accepts. The witness entry carries the key id it publishes at
    ///     <c>/v1/keys</c>; the SECTL notary entry has no advertised id for receipts issued before the fork's
    ///     witness existed, so it is tried only when no listed id matches.
    /// </summary>
    internal static readonly (string? KeyId, string PublicKey)[] TrustedReceiptKeys =
    [
        ("p256-ef512914deb4ae56",
            "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE2dY0Ga5Nenrv2cXAB8w1C9DYPux3gMdeOkKHstamzDUvovlHLNoF559nUA5OXNbCy+1aoKWgzROqK187gkfDew=="),
        (null,
            "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEcoho+hm/avirZMgRdkQak/ZpGuZtZWnXdFjvKTLj+dGa5jfkA7nsEg3H+t/ytDooxHFpWQ0I07u+CtZXgwMbog==")
    ];
}

/// <summary>
///     Raised when the witness answers <c>429 Too Many Requests</c>. Rate limiting is not a failed submission:
///     <see cref="DrawProofAttestationService" /> reschedules from <see cref="RetryAfter" /> without spending one of
///     its bounded attempts, so a classroom burst can never permanently fail a proof.
/// </summary>
public sealed class WitnessRateLimitedException(string message, TimeSpan? retryAfter, HttpStatusCode statusCode)
    : HttpRequestException(message, null, statusCode)
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
