using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SecRandom.Core.Enums.Configs;
using SecRandom.Core.Services;
using SecRandom.Core.Services.Config;
using SecRandom.Core.Services.Orchestration;
using SecRandom.Core.Services.Verification;
using SecRandom.Services.Config;
using SecRandom.Services.Verification;
using SecRandom.Shared;
using SecRandom.Shared.Models.Profile;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     End-to-end simulation of ordinary proof submission without the network: the real <see cref="WitnessClient" />
///     talks to an in-process service that replays the proof and signs a receipt, and the real
///     <see cref="DrawProofAttestationService" /> queue persists it. This pins the whole path the user sees:
///     submit → receipt verification → saved proof → status reported to the verification page.
/// </summary>
public sealed class WitnessSubmissionSimulationTests : IDisposable
{
    private readonly string _dataRoot = Path.Combine(
        Path.GetTempPath(),
        "SecRandom",
        "witness-submission-tests",
        Guid.NewGuid().ToString("N"));

    public WitnessSubmissionSimulationTests()
    {
        ResetDataRootForTests();
        ConfigureDataRootForTests(_dataRoot);
    }

    public void Dispose()
    {
        ResetDataRootForTests();
        if (Directory.Exists(_dataRoot))
            Directory.Delete(_dataRoot, recursive: true);
    }

    [Fact]
    public async Task OrdinaryProofIsSubmittedPersistedAndTheReceiptValidates()
    {
        using var provider = CreateProvider();
        var (witness, handler) = CreateWitness(provider, SimulatedWitnessBehaviour.Success);
        var service = CreateService(provider, witness);

        var proof = TestProofFactory.CreateOrdinaryProof();
        var path = PathFor("simulation-success.srproof.json");
        Export(provider, path, proof);
        service.Request(proof, path);

        var status = await service.RetryNowAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, handler.AttestCalls);
        Assert.Equal(0, status.PendingCount);
        Assert.Equal(0, status.FailedCount);
        Assert.Equal(0, status.ConflictCount);
        Assert.Equal(0, status.ChainAlertCount);
        Assert.False(status.HasIssues);
        Assert.Null(status.LastError);

        var exporter = provider.GetRequiredService<DrawProofExportService>();
        Assert.True(exporter.TryRead(path, out var saved));
        Assert.NotNull(saved!.Witness?.Receipt);
        Assert.True(WitnessClient.TryValidateStoredReceipt(saved, witness.ReceiptKeyRing, out var receipt));
        Assert.Equal(proof.ProofId, receipt!.ProofId);
        Assert.Equal(proof.Mode, receipt.Mode);
        Assert.Equal(TestWitnessKeyId, receipt.KeyId);
    }

    [Fact]
    public async Task ARejectingServiceIsReportedAsAFailedSubmissionWithItsError()
    {
        using var provider = CreateProvider();
        var (witness, handler) = CreateWitness(provider, SimulatedWitnessBehaviour.RejectReplay);
        var service = CreateService(provider, witness);

        var proof = TestProofFactory.CreateOrdinaryProof();
        var path = PathFor("simulation-rejected.srproof.json");
        Export(provider, path, proof);
        service.Request(proof, path);

        ProofAttestationStatus? status = null;
        for (var attempt = 0; attempt < 6; attempt++)
            status = await service.RetryNowAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(status);
        Assert.Equal(1, status!.FailedCount);
        Assert.Equal(1, status.ReceiptFailedCount);
        Assert.Equal(0, status.TimestampFailedCount);
        Assert.True(status.HasIssues);
        Assert.Contains("replay_mismatch", status.LastError, StringComparison.Ordinal);
        Assert.Equal(6, handler.AttestCalls);

        var exporter = provider.GetRequiredService<DrawProofExportService>();
        Assert.True(exporter.TryRead(path, out var saved));
        Assert.Null(saved!.Witness?.Receipt);
    }

    [Fact]
    public async Task ARateLimitedSubmissionStaysPendingAndSucceedsOnTheNextAttempt()
    {
        using var provider = CreateProvider();
        var (witness, handler) = CreateWitness(provider, SimulatedWitnessBehaviour.RateLimitOnce);
        var service = CreateService(provider, witness);

        var proof = TestProofFactory.CreateOrdinaryProof();
        var path = PathFor("simulation-rate-limited.srproof.json");
        Export(provider, path, proof);
        service.Request(proof, path);

        var limited = await service.RetryNowAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, limited.PendingCount);
        Assert.Equal(0, limited.FailedCount);
        Assert.Equal(0, limited.ConflictCount);
        Assert.Equal(1, handler.AttestCalls);

        var succeeded = await service.RetryNowAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, succeeded.PendingCount);
        Assert.Equal(0, succeeded.FailedCount);
        Assert.False(succeeded.HasIssues);
        Assert.Equal(2, handler.AttestCalls);

        var exporter = provider.GetRequiredService<DrawProofExportService>();
        Assert.True(exporter.TryRead(path, out var saved));
        Assert.True(WitnessClient.TryValidateStoredReceipt(saved!, witness.ReceiptKeyRing, out _));
    }

    [Fact]
    public async Task AnOrchestratedProofIsSubmittedAndPersistedLikeAnyOtherProof()
    {
        using var provider = CreateProvider();
        var (witness, handler) = CreateWitness(provider, SimulatedWitnessBehaviour.Success);
        var service = CreateService(provider, witness);

        var input = OrchestrationVerification.CreateStudentInput(
            [
                new Student { RecordId = Guid.NewGuid(), Id = "1", Name = "甲" },
                new Student { RecordId = Guid.NewGuid(), Id = "2", Name = "乙" }
            ],
            round: 1,
            roundCount: 1);
        var proof = TestProofFactory.CreateProof(input);
        var path = PathFor("simulation-orchestrated.srproof.json");
        Export(provider, path, proof);
        service.Request(proof, path);

        var status = await service.RetryNowAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, handler.AttestCalls);
        Assert.Equal(0, status.PendingCount);
        Assert.Equal(0, status.FailedCount);
        Assert.False(status.HasIssues);

        var exporter = provider.GetRequiredService<DrawProofExportService>();
        Assert.True(exporter.TryRead(path, out var saved));
        Assert.True(WitnessClient.TryValidateStoredReceipt(saved!, witness.ReceiptKeyRing, out var receipt));
        Assert.Equal(proof.ProofId, receipt!.ProofId);
    }

    private const string TestWitnessKeyId = "test-witness";

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.None));
        services.AddCoreRuntimeServices();
        services.AddSingleton<ProofChainStore>();
        services.AddSingleton<OwnProofChainStore>();
        services.AddSingleton<OwnProofExportService>();
        services.AddSingleton<GateEvidenceExportService>();
        services.AddSingleton<DrawProofExportService>();
        var provider = services.BuildServiceProvider();

        var configHandler = provider.GetRequiredService<MainConfigHandler>();
        configHandler.Data.General.Verification.AttestationUpload = AttestationUploadMode.Enabled;
        return provider;
    }

    private static (WitnessClient Witness, SimulatedWitnessHandler Handler) CreateWitness(
        ServiceProvider provider,
        SimulatedWitnessBehaviour behaviour)
    {
        var authority = new TestWitnessAuthority();
        var handler = new SimulatedWitnessHandler(authority, behaviour);
        var witness = new WitnessClient(
            new HttpClient(handler),
            new DeviceUuidStore(provider.GetRequiredService<MainConfigHandler>(),
                NullLogger<DeviceUuidStore>.Instance),
            NullLogger<WitnessClient>.Instance)
        {
            ReceiptKeyRing = [(TestWitnessKeyId, authority.PublicKeyBase64)]
        };
        return (witness, handler);
    }

    private static DrawProofAttestationService CreateService(ServiceProvider provider, IWitnessClient witness) =>
        new(
            provider.GetRequiredService<MainConfigHandler>(),
            provider.GetRequiredService<DrawProofExportService>(),
            provider.GetRequiredService<OwnProofExportService>(),
            witness,
            new DisabledTimestampAuthorityClient(),
            NullLogger<DrawProofAttestationService>.Instance);

    private static void Export(ServiceProvider provider, string path, DrawProof proof) =>
        provider.GetRequiredService<DrawProofExportService>().SaveAtPath(path, proof);

    private static string PathFor(string fileName) => Utils.GetFilePath("proofs", fileName);

    private sealed class DisabledTimestampAuthorityClient : ITimestampAuthorityClient
    {
        public bool IsEnabled => false;

        public Task<string> TimestampAsync(ReadOnlyMemory<byte> hash, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Timestamps are disabled in this simulation.");
    }

    private static void ConfigureDataRootForTests(string dataRoot) =>
        GetUtilsMethod("ConfigureDataRoot").Invoke(null, [dataRoot]);

    private static void ResetDataRootForTests() =>
        GetUtilsMethod("ResetDataRootForTests").Invoke(null, null);

    private static MethodInfo GetUtilsMethod(string name) =>
        typeof(Utils).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException($"Utils.{name} was not found.");
}
