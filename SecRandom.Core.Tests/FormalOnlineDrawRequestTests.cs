using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SecRandom.Core.Enums;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Verification;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Pins the request shape the witness's online-draw endpoint requires. The endpoint rejects a legacy
///     notarization body, so a missing specification, pool commitment, context, roster digest or entropy source
///     would turn every formal draw into an opaque 400.
/// </summary>
public sealed class FormalOnlineDrawRequestTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) }
    };

    [Fact]
    public void RequestCarriesTheAlgorithmSpecificationContextAndRosterBinding()
    {
        var input = CreateInput();
        var commitment = VerificationWireCodec.ComputeCandidatePoolCommitment(input);

        var request = VerificationDrawCoordinator.CreateFormalNotarizationRequest(
            input,
            Guid.NewGuid(),
            parentProofId: Guid.NewGuid(),
            VerificationWireCodec.ComputeInputHash(input),
            clientNonce: WitnessClient.ToBase64Url(RandomNumberGenerator.GetBytes(32)),
            channel: "roll-call",
            settingsType: DrawSettingsType.RollCall.ToString(),
            rosterKind: "student",
            rosterEntryCount: input.Candidates.Count,
            rosterDigest: "test-roster-digest",
            chainIndex: 7,
            chainHash: "test-chain-hash");

        Assert.True(VerificationAlgorithmSpecificationRegistry.TryResolve(
            input.Kind, input.SamplingMode, input.AlgorithmProfile, out var specification));
        Assert.Equal("server-csprng", request.EntropySource);
        Assert.Equal(specification.Id, request.AlgorithmSpecId);
        Assert.Equal(specification.Hash, request.AlgorithmSpecHash);
        Assert.Equal(VerificationWireCodec.GetFormalEngineVersion(input.SamplingMode), request.AlgorithmEngineVersion);
        Assert.Equal(VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile), request.AlgorithmId);
        Assert.Equal(commitment, request.CandidatePoolCommitment);
        Assert.Equal("test-roster-digest", request.RosterDigest);
        Assert.Equal("test-roster-digest", request.Context?.Roster.Digest);
        Assert.Equal("student", request.Context?.Roster.Kind);
        Assert.Equal(RosterDigest.FormatV3, request.Context?.Roster.DigestFormat);
        Assert.Equal(commitment, request.Context?.CandidatePoolCommitment);
        Assert.Equal(input.Count, request.Context?.RequestedCount);
        Assert.Equal("roll-call", request.Context?.Channel);
        Assert.NotNull(request.Context?.SessionId);

        var zeroSeedRequest = WitnessClient.FromBase64Url(request.ZeroSeedRequest);
        Assert.Equal(new byte[32], zeroSeedRequest.AsSpan(17, 32).ToArray());
        Assert.Equal(
            commitment,
            VerificationWireCodec.ComputeCandidatePoolCommitmentFromRequest(zeroSeedRequest));
        Assert.Equal(WitnessClient.ToBase64Url(VerificationWireCodec.ComputeInputHash(input)), request.InputHash);
    }

    [Fact]
    public void RequestSerializesTheFieldsTheWitnessRequires()
    {
        var input = CreateInput();
        var request = VerificationDrawCoordinator.CreateFormalNotarizationRequest(
            input,
            Guid.NewGuid(),
            parentProofId: null,
            VerificationWireCodec.ComputeInputHash(input),
            clientNonce: WitnessClient.ToBase64Url(RandomNumberGenerator.GetBytes(32)),
            channel: "roll-call",
            settingsType: DrawSettingsType.RollCall.ToString(),
            rosterKind: "student",
            rosterEntryCount: input.Candidates.Count,
            rosterDigest: "test-roster-digest",
            chainIndex: null,
            chainHash: null);

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(request, JsonOptions));
        var root = document.RootElement;
        Assert.Equal("server-csprng", root.GetProperty("entropySource").GetString());
        Assert.Equal(request.AlgorithmSpecId, root.GetProperty("algorithmSpecId").GetString());
        Assert.Equal(request.CandidatePoolCommitment, root.GetProperty("candidatePoolCommitment").GetString());
        Assert.Equal("test-roster-digest", root.GetProperty("rosterDigest").GetString());
        Assert.Equal("roll-call", root.GetProperty("context").GetProperty("channel").GetString());
        Assert.Equal(
            request.CandidatePoolCommitment,
            root.GetProperty("context").GetProperty("candidatePoolCommitment").GetString());
    }

    private static VerificationDrawInput CreateInput()
    {
        var candidates = Enumerable.Range(0, 3)
            .Select(_ => new VerificationCandidate(Guid.NewGuid(), 0, 1_000_000, false))
            .ToArray();
        return new VerificationDrawInput
        {
            Kind = VerificationDrawKind.Student,
            SamplingMode = VerificationSamplingMode.HistoryBalancedWeighted,
            AlgorithmProfile = VerificationAlgorithmProfile.StudentFairNoRepeat,
            Count = 1,
            Candidates = candidates,
            AuditPayload = Encoding.UTF8.GetBytes(
                """{"format":"secrandom-anonymous-audit/v2","operation":"roll-call","requestedCount":1,"candidateCount":3}"""),
            DrawModeToken = "no-repeat",
            HistoryScope = "global"
        };
    }
}
