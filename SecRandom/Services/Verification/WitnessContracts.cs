using System;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Services.Verification;

public sealed class WitnessReceipt
{
    public Guid ProofId { get; init; }
    public string InputHash { get; init; } = string.Empty;
    public string PayloadHash { get; init; } = string.Empty;
    public string AuditPayloadHash { get; init; } = string.Empty;
    public string ProofHash { get; init; } = string.Empty;
    public string? LockReceiptHash { get; init; }
    public string? CandidatePoolCommitment { get; init; }
    public string? RosterDigest { get; init; }
    public string? AlgorithmSpecId { get; init; }
    public string? AlgorithmSpecHash { get; init; }
    public string? ClientNonce { get; init; }
    public string? ServerNonce { get; init; }
    public VerificationProofMode Mode { get; init; }
    public string KeyId { get; init; } = string.Empty;
    public DateTimeOffset AttestedAtUtc { get; init; }
    public string? Role { get; init; }
}

public sealed class WitnessAttestationResponse
{
    public string Token { get; init; } = string.Empty;
    public string KeyId { get; init; } = string.Empty;

    // Present only when the service anchors local proof chains; older deployments omit it.
    public WitnessChainAnchor? Chain { get; init; }
}

/// <summary>
///     How the service compared this submission's chain position with what it previously recorded for the
///     same client. <c>behind</c> means the submitted chain is older than the anchor the service already
///     holds, which is what a deleted-and-rebuilt local chain looks like from the outside.
/// </summary>
public sealed class WitnessChainAnchor
{
    public string Status { get; init; } = string.Empty;
    public long? HeadIndex { get; init; }
    public string? HeadHash { get; init; }
    public int Breaks { get; init; }
}

public sealed record WitnessAttestationResult(string Receipt, WitnessChainAnchor? Chain = null, string? KeyId = null);

public sealed class FormalNotarizationRequest
{
    public Guid ProofId { get; init; }
    public Guid? ParentProofId { get; init; }
    public string InputHash { get; init; } = string.Empty;
    public string ZeroSeedRequest { get; init; } = string.Empty;
    public string AuditPayload { get; init; } = string.Empty;
    public string ClientNonce { get; init; } = string.Empty;
    public string AlgorithmSpecId { get; init; } = string.Empty;
    public string AlgorithmSpecHash { get; init; } = string.Empty;
    public string AlgorithmEngineVersion { get; init; } = string.Empty;
    public string AlgorithmId { get; init; } = string.Empty;
    public string CandidatePoolCommitment { get; init; } = string.Empty;
    public string RosterDigest { get; init; } = string.Empty;

    // Readable context for the formal proof the service builds. It is part of the request because the notarized
    // document is signed on the server: a block added only after the response could not be covered by that
    // signature.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DrawProofContext? Context { get; init; }

    /// <summary>
    ///     Entropy source for an online draw. The witness only accepts its own <c>server-csprng</c>: a client that
    ///     wants public beacon entropy must fetch and verify the pulse itself rather than ask the witness to.
    /// </summary>
    public string EntropySource { get; init; } = "server-csprng";

    // Legacy chain position fields kept on the wire contract only: this build keeps no local proof chain,
    // so they stay null and are omitted from the request. The service never used them for locking.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? ChainIndex { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ChainHash { get; init; }
}

public sealed class FormalNotarizationResponse
{
    public DrawProof Proof { get; init; } = new();
    public string TicketId { get; init; } = string.Empty;
    public string KeyId { get; init; } = string.Empty;

    /// <summary>Base64url of the 32-byte server CSPRNG contribution, committed by the lock receipt.</summary>
    public string Entropy { get; init; } = string.Empty;

    /// <summary>Base64url of the derived draw seed, so a caller can check the server used the committed material.</summary>
    public string Seed { get; init; } = string.Empty;

    public string EntropySource { get; init; } = "server-csprng";
}

public sealed class FormalLockReceipt
{
    public Guid ProofId { get; init; }
    public Guid? ParentProofId { get; init; }
    public string TicketId { get; init; } = string.Empty;
    public string InputHash { get; init; } = string.Empty;
    public string RequestHash { get; init; } = string.Empty;
    public string AuditPayloadHash { get; init; } = string.Empty;
    public string CandidatePoolCommitment { get; init; } = string.Empty;
    public string RosterDigest { get; init; } = string.Empty;
    public string ContextHash { get; init; } = string.Empty;
    public string AlgorithmSpecId { get; init; } = string.Empty;
    public string AlgorithmSpecHash { get; init; } = string.Empty;
    public string AlgorithmEngineVersion { get; init; } = string.Empty;
    public string AlgorithmId { get; init; } = string.Empty;
    public string ClientNonce { get; init; } = string.Empty;
    public string ServerNonce { get; init; } = string.Empty;
    public DateTimeOffset LockedAtUtc { get; init; }
    public string KeyId { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}

public interface IWitnessClient
{
    Task<WitnessAttestationResult> AttestAsync(
        DrawProof proof,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Anchors the reference (<c>*.ownproof.json</c>) node of an already attested draw.
    /// </summary>
    Task<WitnessAttestationResult> AttestOwnAsync(
        OwnProof own,
        CancellationToken cancellationToken);

    Task<DrawProof> NotarizeAsync(
        FormalNotarizationRequest request,
        CancellationToken cancellationToken);
}
