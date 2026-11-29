using System.Text;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Builds a production-shaped proof (v2 format, the engine version that belongs to the recorded sampling mode,
///     a local chain node) so submission and replay tests exercise the same bytes a real draw writes instead of a
///     hand-written stub.
/// </summary>
internal static class TestProofFactory
{
    internal static DrawProof CreateOrdinaryProof() => CreateProof(CreateOrdinaryInput());

    internal static VerificationDrawInput CreateOrdinaryInput()
    {
        var audit = Encoding.UTF8.GetBytes(
            """{"format":"secrandom-anonymous-audit/v2","operation":"roll-call","requestedCount":1,"candidateCount":3}""");
        return new VerificationDrawInput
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
    }

    internal static DrawProof CreateProof(VerificationDrawInput input, string format = DrawProof.FormatV2)
    {
        var seed = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        var drawn = new ManagedVerificationKernel().Draw(input, seed);
        var payload = VerificationWireCodec.EncodeProofPayload(input, seed, drawn.Winners);
        var proof = new DrawProof
        {
            Format = format,
            ProofId = Guid.NewGuid(),
            Mode = VerificationProofMode.OfflineReproducible,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            // The engine version follows the sampling mode (3.5.0 sampled, 3.6.0 orchestrated, 3.7.0 group uniform).
            AlgorithmEngineVersion = VerificationWireCodec.GetEngineVersion(input.SamplingMode),
            InputHash = WitnessClient.ToBase64Url(VerificationWireCodec.ComputeInputHash(input)),
            Payload = WitnessClient.ToBase64Url(payload),
            AuditPayload = WitnessClient.ToBase64Url(input.AuditPayload),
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
}
