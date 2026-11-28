using System.Text;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Security.Fido2;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Builds a production-shaped ordinary proof (v2 format, the application's engine version, a local chain
///     node) so submission tests exercise the same bytes a real draw writes instead of a hand-written stub.
/// </summary>
internal static class TestProofFactory
{
    internal static DrawProof CreateOrdinaryProof()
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
            Format = "secrandom-draw-proof/v2",
            ProofId = Guid.NewGuid(),
            Mode = VerificationProofMode.OfflineReproducible,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            AlgorithmEngineVersion = VerificationWireCodec.AlgorithmEngineVersion,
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
}
