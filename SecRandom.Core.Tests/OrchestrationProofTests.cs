using System.Text;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Orchestration;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Profile;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Orchestrated draws commit a pre-arranged order, not a random result. The proof therefore has to carry the
///     orchestration engine version (3.6.0) or the witness rejects it, must still replay locally, and must declare
///     that it is not a fair/random draw so the replay window can warn about what a success actually means.
/// </summary>
public sealed class OrchestrationProofTests
{
    [Fact]
    public void AnOrchestratedInputDeclaresThatItIsNotAFairRandomDraw()
    {
        var input = CreateOrchestratedInput();

        Assert.Equal(VerificationSamplingMode.SequentialOrder, input.SamplingMode);
        Assert.Equal(VerificationAlgorithmProfile.StudentOrchestrated, input.AlgorithmProfile);
        Assert.Equal("orchestrated", input.DrawModeToken);

        var audit = AnonymizedAuditPayload.TryParse(input.AuditPayload);
        Assert.NotNull(audit?.Fairness);
        Assert.False(audit!.Fairness!.FairDraw);
        Assert.Equal("orchestrated", audit.Fairness.RepeatMode);
        Assert.Equal(nameof(VerificationAlgorithmProfile.StudentOrchestrated), audit.Fairness.AlgorithmProfile);
    }

    [Fact]
    public void AnOrchestratedProofUsesTheEngineVersionTheWitnessRequires()
    {
        var input = CreateOrchestratedInput();

        Assert.Equal(
            VerificationWireCodec.OrchestratedAlgorithmEngineVersion,
            VerificationWireCodec.GetEngineVersion(input.SamplingMode));
    }

    [Fact]
    public void AnOrchestratedProofReplaysLocallyWithItsOwnEngineVersion()
    {
        var input = CreateOrchestratedInput();
        var seed = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        var payload = VerificationWireCodec.EncodeProofPayload(
            input, seed, new ManagedVerificationKernel().Draw(input, seed).Winners);
        var engineVersion = VerificationWireCodec.GetEngineVersion(input.SamplingMode);

        var replay = ProofReplayService.Replay(payload, VerificationProofMode.OfflineReproducible, engineVersion);

        Assert.Equal(ProofReplayStatus.Reproduced, replay.Status);
        Assert.True(replay.IsReproduced);
    }

    [Fact]
    public void AnOrchestratedProofIsRejectedWhenItClaimsTheSampledEngineVersion()
    {
        // This is the regression that made orchestration attestation impossible: the writer stamped 3.5.0 while the
        // witness requires 3.6.0 for a sequential-order record.
        var input = CreateOrchestratedInput();
        var seed = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        var payload = VerificationWireCodec.EncodeProofPayload(
            input, seed, new ManagedVerificationKernel().Draw(input, seed).Winners);

        var replay = ProofReplayService.Replay(
            payload,
            VerificationProofMode.OfflineReproducible,
            VerificationWireCodec.AlgorithmEngineVersion);

        Assert.Equal(ProofReplayStatus.UnsupportedFormat, replay.Status);
    }

    [Fact]
    public void AnOrchestratedProofsInputCommitmentIsStillChecked()
    {
        var input = CreateOrchestratedInput();
        var seed = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        var winners = new ManagedVerificationKernel().Draw(input, seed).Winners;
        var engineVersion = VerificationWireCodec.GetEngineVersion(input.SamplingMode);
        var proof = new DrawProof
        {
            Format = DrawProof.FormatV2,
            ProofId = Guid.NewGuid(),
            Mode = VerificationProofMode.OfflineReproducible,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            AlgorithmEngineVersion = engineVersion,
            InputHash = WitnessClient.ToBase64Url(VerificationWireCodec.ComputeInputHash(input)),
            Payload = WitnessClient.ToBase64Url(VerificationWireCodec.EncodeProofPayload(input, seed, winners)),
            AuditPayload = WitnessClient.ToBase64Url(input.AuditPayload),
            Result = new DrawProofResult
            {
                WinnerRecordIds = winners.Select(winner => winner.RecordId).ToArray()
            }
        };

        var report = ProofConsistency.Check(proof);

        Assert.True(report.InputHashCheckable);
        Assert.DoesNotContain(ProofConsistencyIssue.InputHashMismatch, report.Issues);
        Assert.True(report.ResultMatchesPayload);
        Assert.Empty(report.Issues);
    }

    private static VerificationDrawInput CreateOrchestratedInput()
    {
        var students = new List<Student>
        {
            new() { RecordId = Guid.NewGuid(), Id = "1", Name = "甲" },
            new() { RecordId = Guid.NewGuid(), Id = "2", Name = "乙" }
        };
        return OrchestrationVerification.CreateStudentInput(students, round: 1, roundCount: 1);
    }
}
