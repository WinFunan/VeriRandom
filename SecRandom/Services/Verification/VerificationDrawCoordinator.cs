using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SecRandom.Core;
using SecRandom.Core.Abstraction.Services;
using SecRandom.Core.Enums;
using SecRandom.Core.Enums.Configs;
using SecRandom.Core.Models.Verification;
using SecRandom.Core.Services.Config;
using SecRandom.Core.Services.Draw;
using SecRandom.Core.Services.Draw.Exceptions;
using SecRandom.Core.Services.Linkage;
using SecRandom.Core.Services.Orchestration;
using SecRandom.Core.Services.Profiles;
using SecRandom.Core.Services.Verification;
using SecRandom.Shared.Models.Profile;
using SecRandom.Shared.Models.Verification;

namespace SecRandom.Services.Verification;

public sealed class VerificationDrawCoordinator(
    DrawEngine drawEngine,
    IVerificationKernel kernel,
    DrawProofExportService proofExporter,
    DrawProofAttestationService attestationService,
    ProofChainStore chainStore,
    IProfileService profileService,
    MainConfigHandler configHandler,
    IWitnessClient witnessClient,
    ILogger<VerificationDrawCoordinator> logger,
    BeaconEntropyProvider beaconEntropy,
    RandomOrgCredentialStore randomOrgCredentials)
{
    public bool IsEnabled => true;

    /// <summary>
    ///     Returns <see langword="null"/> when the frozen pool has no drawable weight at all (for example
    ///     when every remaining member is still inside the post-draw shield window). That is a normal
    ///     outcome, not an error: callers surface it as <c>DrawStatus.NoEligibleCandidates</c>.
    /// </summary>
    public async Task<VerificationDrawOutcome<Student>?> DrawStudentsAsync(
        int count,
        IReadOnlyCollection<Student> candidates,
        DrawSettingsType drawSettingsType,
        DrawProofExportContext exportContext,
        Guid? parentProofId = null,
        string courseName = "",
        string? historyGroup = null,
        CancellationToken cancellationToken = default,
        DrawMode? drawModeOverride = null,
        string? channel = null)
    {
        var verificationMode = configHandler.Data.General.Verification.Mode;
        var includeInternalRules = verificationMode != VerificationMode.FormalNotarized;
        var rosterDigest = ComputeStudentRosterDigest(exportContext.ListName, profileService.StudentListConfig);
        historyGroup = ResolveHistoryGroup(historyGroup, courseName);
        VerificationDrawInput input;
        try
        {
            input = drawEngine.CreateStudentVerificationInput(count, candidates, drawSettingsType, courseName,
                includeInternalRules, rosterDigest, historyGroup, drawModeOverride);
        }
        catch (NoEligibleCandidatesException exception)
        {
            logger.LogWarning(exception,
                "点名抽取没有可抽取的成员：请求数量={Count}，名单={ListName}。",
                count, exportContext.ListName);
            return null;
        }

        return await DrawAsync(
                input, candidates, exportContext, parentProofId, verificationMode,
                channel: channel ?? "roll-call",
                settingsType: drawSettingsType.ToString(),
                rosterKind: "student",
                rosterEntryCount: profileService.StudentListConfig?.Data.Students.Count ?? 0,
                rosterDigest: rosterDigest,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies a draw whose candidate order was decided by an orchestration rule. The order itself is
    ///     part of the proof input, so a replay must not re-sort it.
    /// </summary>
    public async Task<VerificationDrawOutcome<Student>?> DrawOrchestratedStudentsAsync(
        IReadOnlyList<Student> ordered,
        int round,
        int roundCount,
        DrawProofExportContext exportContext,
        string courseName = "",
        string? historyGroup = null,
        CancellationToken cancellationToken = default,
        string channel = "roll-call")
    {
        ArgumentNullException.ThrowIfNull(ordered);
        if (configHandler.Data.General.Verification.Mode == VerificationMode.FormalNotarized)
            throw new InvalidOperationException("Online draw does not support orchestrated draws.");
        if (ordered.Count == 0)
            return null;

        var verificationMode = configHandler.Data.General.Verification.Mode;
        var rosterDigest = ComputeStudentRosterDigest(exportContext.ListName, profileService.StudentListConfig);
        historyGroup = ResolveHistoryGroup(historyGroup, courseName);
        var history = new Dictionary<Guid, (int Count, DateTime? LastDrawn)>(ordered.Count);
        foreach (var entry in drawEngine.GetStudentHistoryFigures(ordered, courseName, historyGroup))
            history[entry.Key] = (entry.Value.Count, entry.Value.LastDrawn);
        var input = OrchestrationVerification.CreateStudentInput(
            ordered, round, roundCount, history, rosterDigest, courseName, historyGroup);
        return await DrawAsync(
                input, ordered, exportContext, null, verificationMode,
                channel: channel,
                settingsType: DrawSettingsType.RollCall.ToString(),
                rosterKind: "student",
                rosterEntryCount: profileService.StudentListConfig?.Data.Students.Count ?? 0,
                rosterDigest: rosterDigest,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Returns <see langword="null"/> when the frozen prize pool has no drawable weight at all.
    /// </summary>
    public async Task<VerificationDrawOutcome<Prize>?> DrawPrizesAsync(
        int count,
        IReadOnlyDictionary<string, int> temporaryCounts,
        IReadOnlyCollection<Prize> prizes,
        DrawProofExportContext exportContext,
        string? historyGroup = null,
        CancellationToken cancellationToken = default,
        string courseName = "")
    {
        var verificationMode = configHandler.Data.General.Verification.Mode;
        var includeInternalRules = verificationMode != VerificationMode.FormalNotarized;
        var rosterDigest = ComputePrizeRosterDigest(exportContext.ListName, profileService.PrizeListConfig);
        historyGroup = ResolveHistoryGroup(historyGroup, courseName);
        VerificationDrawInput input;
        try
        {
            input = drawEngine.CreatePrizeVerificationInput(count, temporaryCounts, includeInternalRules, rosterDigest, historyGroup);
        }
        catch (NoEligibleCandidatesException exception)
        {
            logger.LogWarning(exception,
                "抽奖没有可抽取的奖品：请求数量={Count}，奖池={ListName}。",
                count, exportContext.ListName);
            return null;
        }

        return await DrawAsync(
                input, prizes, exportContext, null, verificationMode,
                channel: "lottery",
                settingsType: DrawSettingsType.Lottery.ToString(),
                rosterKind: "prize",
                rosterEntryCount: profileService.PrizeListConfig?.Data.Prizes.Count ?? 0,
                rosterDigest: rosterDigest,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies a "no roster" number draw. The tickets are synthetic records generated from the committed
    ///     inclusive range, so there is no roster behind them and no roster digest is emitted.
    /// </summary>
    public async Task<VerificationDrawOutcome<Student>?> DrawNumberStudentsAsync(
        int count,
        int rangeStart,
        int rangeEnd,
        IReadOnlyCollection<Student> tickets,
        DrawProofExportContext exportContext,
        CancellationToken cancellationToken = default)
    {
        var verificationMode = configHandler.Data.General.Verification.Mode;
        var input = drawEngine.CreateNumberVerificationInput(count, rangeStart, rangeEnd);
        return await DrawAsync(
                input, tickets, exportContext, null, verificationMode,
                channel: "number",
                settingsType: string.Empty,
                rosterKind: "number",
                rosterEntryCount: 0,
                rosterDigest: string.Empty,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Prize-side counterpart of <see cref="DrawNumberStudentsAsync" /> for the lottery page's number mode.
    /// </summary>
    public async Task<VerificationDrawOutcome<Prize>?> DrawNumberPrizesAsync(
        int count,
        int rangeStart,
        int rangeEnd,
        IReadOnlyCollection<Prize> tickets,
        DrawProofExportContext exportContext,
        CancellationToken cancellationToken = default)
    {
        var verificationMode = configHandler.Data.General.Verification.Mode;
        var input = drawEngine.CreateNumberVerificationInput(count, rangeStart, rangeEnd);
        return await DrawAsync(
                input, tickets, exportContext, null, verificationMode,
                channel: "number",
                settingsType: string.Empty,
                rosterKind: "number",
                rosterEntryCount: 0,
                rosterDigest: string.Empty,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Commits the roster the draw was taken from so that renaming someone afterwards cannot silently
    ///     re-point a winning record id at a different person. The digest is omitted when the active profile
    ///     is not the list the caller drew from, so a stale profile can never produce a wrong commitment —
    ///     and an omission is always logged, because a proof without a digest cannot be told apart from one
    ///     that was never meant to carry it.
    /// </summary>
    private string ComputeStudentRosterDigest(string listName, StudentListConfig? config)
    {
        if (config is null || string.IsNullOrWhiteSpace(listName)
            || !string.Equals(config.Name, listName, StringComparison.Ordinal))
        {
            logger.LogWarning(
                "抽取证明未绑定名单摘要：活动名单={ActiveListName}，本次抽取名单={DrawnListName}。该证明无法把中奖记录编号还原到具体成员。",
                config?.Name, listName);
            return string.Empty;
        }

        return RosterDigest.Compute(config.Data);
    }

    private string? ResolveHistoryGroup(string? requestedGroup, string courseName)
    {
        var settings = configHandler.Data.EffectiveLinkageSettings;
        return CourseHistoryGroupPolicy.ResolveReadGroup(
            requestedGroup,
            courseName,
            CourseRosterBindingResolver.ResolveHistoryGroup(
                settings.CourseRosterBindings, settings.DataSource, courseName),
            configHandler.Data.General.HistoryGroups.LegacyCourseIsolationEnabled);
    }

    private string ComputePrizeRosterDigest(string listName, PrizeListConfig? config)
    {
        if (config is null || string.IsNullOrWhiteSpace(listName)
            || !string.Equals(config.Name, listName, StringComparison.Ordinal))
        {
            logger.LogWarning(
                "抽取证明未绑定奖池摘要：活动奖池={ActiveListName}，本次抽取奖池={DrawnListName}。该证明无法把中奖记录编号还原到具体奖品。",
                config?.Name, listName);
            return string.Empty;
        }

        return RosterDigest.Compute(config.Data);
    }

    private async Task<VerificationDrawOutcome<TCandidate>> DrawAsync<TCandidate>(
        VerificationDrawInput input,
        IReadOnlyCollection<TCandidate> records,
        DrawProofExportContext exportContext,
        Guid? parentProofId,
        VerificationMode verificationMode,
        string channel,
        string settingsType,
        string rosterKind,
        int rosterEntryCount,
        string rosterDigest,
        CancellationToken cancellationToken)
        where TCandidate : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        var recordLookup = records.ToDictionary(GetRecordId);
        var inputHash = VerificationWireCodec.ComputeInputHash(input);
        DrawProof proof;
        VerificationKernelResult result;
        // Declared at method scope: the ordinary branch fills it, and Complete(...) needs it either way.
        DrawProofBeacon? beacon = null;
        ClassProgressFallback? classProgressFallback = null;
        var prioritizeClassProgress = configHandler.Data.General.Verification.PrioritizeClassProgress;
        if (verificationMode == VerificationMode.FormalNotarized)
        {
            var head = chainStore.Read();
            var request = CreateFormalNotarizationRequest(
                input, Guid.NewGuid(), parentProofId, inputHash,
                WitnessClient.ToBase64Url(VerificationSeedDerivation.CreateCsprngNonce()),
                channel, settingsType, rosterKind, rosterEntryCount, rosterDigest,
                head.HeadIndex, head.HeadHash);
            var notarized = prioritizeClassProgress
                ? await TryNotarizeWithinClassBudgetAsync(request, cancellationToken).ConfigureAwait(false)
                : await witnessClient.NotarizeAsync(request, cancellationToken).ConfigureAwait(false);
            if (notarized is not null)
            {
                proof = notarized;
                result = VerificationWireCodec.DecodeDrawResponse(GetResponse(proof));
                var replay = kernel.Draw(input, WitnessClient.DeriveFormalSeed(proof));
                if (!replay.Winners.SequenceEqual(result.Winners)
                    || !result.Winners.Select(winner => winner.RecordId).SequenceEqual(proof.Result.WinnerRecordIds))
                    throw new InvalidDataException("Online draw result does not replay from its locked evidence.");
            }
            else
            {
                // The switch is on and the strongest source did not answer in time. The world moves on with a
                // weaker source, and the proof says so by being OfflineReproducible with the recorded source.
                var entropy = await AcquireClassProgressEntropyAsync(
                    ClassProgressEntropySource.FormalNotarization, cancellationToken).ConfigureAwait(false);
                result = kernel.Draw(input, entropy.Seed);
                proof = CreateProof(input, inputHash, entropy.Seed, result, VerificationProofMode.OfflineReproducible,
                    parentProofId, null);
                beacon = entropy.Beacon;
                classProgressFallback = new ClassProgressFallback(
                    ClassProgressEntropySource.FormalNotarization, entropy.Source);
            }
        }
        else
        {
            // The beacon toggle is an ordinary-mode entropy source: it replaces the local CSPRNG seed
            // with a published pulse so the operator cannot inject custom entropy. The proof stays
            // OfflineReproducible because the seed is still reproducible from the recorded pulse.
            byte[] seed;
            if (verificationMode == VerificationMode.Ordinary && beaconEntropy.IsEnabled)
            {
                if (prioritizeClassProgress)
                {
                    var entropy = await AcquireClassProgressEntropyAsync(
                        ClassProgressEntropySource.Beacon, cancellationToken).ConfigureAwait(false);
                    seed = entropy.Seed;
                    beacon = entropy.Beacon;
                    if (entropy.Source != ClassProgressEntropySource.Beacon)
                        classProgressFallback = new ClassProgressFallback(ClassProgressEntropySource.Beacon, entropy.Source);
                }
                else
                {
                    var reservation = await beaconEntropy.ReserveAsync(cancellationToken).ConfigureAwait(false);
                    seed = reservation.Seed;
                    beacon = reservation.Beacon;
                }
            }
            else
            {
                seed = VerificationSeedDerivation.CreateCsprngSeed();
            }

            result = kernel.Draw(input, seed);
            proof = CreateProof(input, inputHash, seed, result, VerificationProofMode.OfflineReproducible, parentProofId, null);
        }
        return Complete(records, recordLookup, result, proof, exportContext, FreezeWeights(input), beacon,
            input.GateEvidence, classProgressFallback);
    }

    public void Publish<TCandidate>(VerificationDrawOutcome<TCandidate> outcome)
        where TCandidate : class
    {
        ArgumentNullException.ThrowIfNull(outcome);
        var exported = proofExporter.Save(outcome.Proof, outcome.ExportContext, outcome.Beacon, outcome.GateEvidence);
        if (outcome.Proof.Mode == VerificationProofMode.OfflineReproducible)
            attestationService.Request(exported.Proof, exported.Path);
    }

    private sealed record ClassProgressEntropy(
        byte[] Seed,
        DrawProofBeacon? Beacon,
        ClassProgressEntropySource Source);

    /// <summary>
    ///     One online-draw attempt bounded by the class-progress budget. A timeout is not an error the
    ///     caller sees: it means "fall back". The abandoned request may still complete on the server, but the
    ///     draw does not use that result, so nothing locally claims the two match.
    /// </summary>
    private async Task<DrawProof?> TryNotarizeWithinClassBudgetAsync(
        FormalNotarizationRequest request,
        CancellationToken cancellationToken)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(ClassProgressEntropyPolicy.StageBudget);
        try
        {
            return await witnessClient.NotarizeAsync(request, budget.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception,
                "「优先保障课堂进行」：在线抽取在 {BudgetMs} 毫秒内没有完成，本次抽取改用外部熵源",
                ClassProgressEntropyPolicy.StageBudget.TotalMilliseconds);
            return null;
        }
    }

    /// <summary>
    ///     Walks the class-progress ladder. Every external stage gets its own one-second budget; the local
    ///     CSPRNG is last and cannot fail, so this method always returns. The proof records only the source that
    ///     really produced the seed — a degraded draw must not read like a beacon-sourced one.
    /// </summary>
    private async Task<ClassProgressEntropy> AcquireClassProgressEntropyAsync(
        ClassProgressEntropySource start,
        CancellationToken cancellationToken)
    {
        // random.org needs an API key, so it is offered only when one is configured.
        var randomOrgAvailable = randomOrgCredentials.Load() is not null;
        var configuredBeacon = beaconEntropy.CurrentSource;

        foreach (var stage in ClassProgressEntropyPolicy.FallbackAfter(start, randomOrgAvailable))
        {
            if (stage == ClassProgressEntropySource.Beacon
                && configuredBeacon.Kind == BeaconSourceKind.RandomOrgEntropy)
            {
                // The configured beacon already *is* random.org; trying it twice would only spend the quota twice.
                continue;
            }

            if (stage == ClassProgressEntropySource.LocalCsprng)
            {
                logger.LogWarning(
                    "「优先保障课堂进行」：外部熵源都不可用，本次抽取使用本地随机数种子，可信度可能受影响");
                return new ClassProgressEntropy(VerificationSeedDerivation.CreateCsprngSeed(), null, stage);
            }

            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(ClassProgressEntropyPolicy.StageBudget);
            try
            {
                var source = stage == ClassProgressEntropySource.Beacon
                    ? configuredBeacon
                    : BeaconSourceCatalog.RandomOrg;
                var reservation = await beaconEntropy.ReserveAsync(source, budget.Token).ConfigureAwait(false);
                logger.LogInformation("「优先保障课堂进行」：本次抽取已回退到 {Source}",
                    ClassProgressEntropyPolicy.IdOf(stage));
                return new ClassProgressEntropy(reservation.Seed, reservation.Beacon, stage);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception,
                    "「优先保障课堂进行」：{Source} 在 {BudgetMs} 毫秒内不可用，继续回退",
                    ClassProgressEntropyPolicy.IdOf(stage),
                    ClassProgressEntropyPolicy.StageBudget.TotalMilliseconds);
            }
        }

        // Unreachable with today's policy (it always ends with the local source), kept so the method is total.
        return new ClassProgressEntropy(
            VerificationSeedDerivation.CreateCsprngSeed(), null, ClassProgressEntropySource.LocalCsprng);
    }

    private static IReadOnlyDictionary<Guid, double> FreezeWeights(VerificationDrawInput input)
    {
        // 提交侧的权重快照必须取自 proof 冻结输入，避免与证明分叉；同一记录多次出现（奖品库存）取首个权重。
        return input.Candidates
            .GroupBy(candidate => candidate.RecordId)
            .ToDictionary(group => group.Key, group => group.First().WeightMicros / 1_000_000d);
    }

    private VerificationDrawOutcome<TCandidate> Complete<TCandidate>(
        IReadOnlyCollection<TCandidate> records,
        IReadOnlyDictionary<Guid, TCandidate> recordLookup,
        VerificationKernelResult result,
        DrawProof proof,
        DrawProofExportContext exportContext,
        IReadOnlyDictionary<Guid, double> frozenWeights,
        DrawProofBeacon? beacon,
        GateEvidenceSnapshot? gateEvidence,
        ClassProgressFallback? classProgressFallback)
        where TCandidate : class
    {
        var winners = result.Winners.Select(winner => recordLookup.TryGetValue(winner.RecordId, out var record)
            ? record
            : throw new InvalidDataException("Verification kernel returned a record outside the frozen pool."))
            .ToList();
        return new VerificationDrawOutcome<TCandidate>(
            winners, proof, frozenWeights, exportContext, beacon, gateEvidence, classProgressFallback);
    }

    /// <summary>
    ///     Builds the online-draw request the witness expects. Kept internal and side-effect free so the required
    ///     algorithm specification, candidate-pool commitment, roster binding and context can be tested without a
    ///     live service; <see cref="DrawAsync" /> only adds the lock-chain position.
    /// </summary>
    internal static FormalNotarizationRequest CreateFormalNotarizationRequest(
        VerificationDrawInput input,
        Guid proofId,
        Guid? parentProofId,
        byte[] inputHash,
        string clientNonce,
        string channel,
        string settingsType,
        string rosterKind,
        int rosterEntryCount,
        string rosterDigest,
        long? chainIndex,
        string? chainHash)
    {
        if (input.SamplingMode == VerificationSamplingMode.SequentialOrder)
            throw FormalNotarizationException.UnsupportedForOrchestration();
        if (input.Kind != VerificationDrawKind.Number && string.IsNullOrWhiteSpace(rosterDigest))
            throw FormalNotarizationException.RosterDigestMissing();
        if (!VerificationAlgorithmSpecificationRegistry.TryResolve(
                input.Kind, input.SamplingMode, input.AlgorithmProfile, out var specification))
            throw FormalNotarizationException.AlgorithmUnsupported();

        var candidatePoolCommitment = VerificationWireCodec.ComputeCandidatePoolCommitment(input);
        return new FormalNotarizationRequest
        {
            ProofId = proofId,
            ParentProofId = parentProofId,
            InputHash = WitnessClient.ToBase64Url(inputHash),
            ZeroSeedRequest = WitnessClient.ToBase64Url(VerificationWireCodec.EncodeDrawRequest(input, new byte[32])),
            AuditPayload = WitnessClient.ToBase64Url(input.AuditPayload),
            ClientNonce = clientNonce,
            AlgorithmSpecId = specification.Id,
            AlgorithmSpecHash = specification.Hash,
            AlgorithmEngineVersion = VerificationWireCodec.GetFormalEngineVersion(input.SamplingMode),
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            CandidatePoolCommitment = candidatePoolCommitment,
            RosterDigest = rosterDigest,
            Context = BuildFormalContext(
                input, channel, settingsType, rosterKind, rosterEntryCount, rosterDigest, candidatePoolCommitment),
            EntropySource = "server-csprng",
            ChainIndex = chainIndex,
            ChainHash = chainHash
        };
    }

    /// <summary>
    ///     Builds the readable context the witness signs into an online draw. It contains only enumerations, counts,
    ///     and the existing de-identified roster digest — never a name, student number, course, group, or path.
    /// </summary>
    private static DrawProofContext BuildFormalContext(
        VerificationDrawInput input,
        string channel,
        string settingsType,
        string rosterKind,
        int rosterEntryCount,
        string rosterDigest,
        string candidatePoolCommitment)
    {
        var drawableCount = input.Candidates.Count(candidate => candidate.IsGuaranteed || candidate.WeightMicros > 0);
        var zeroWeightCount = input.Candidates.Count(candidate => !candidate.IsGuaranteed && candidate.WeightMicros == 0);
        var guaranteedCount = input.Candidates.Count(candidate => candidate.IsGuaranteed);

        return new DrawProofContext
        {
            Channel = channel,
            SettingsType = settingsType,
            DrawMode = input.DrawModeToken,
            SamplingMode = input.SamplingMode.ToString(),
            AlgorithmProfile = input.AlgorithmProfile.ToString(),
            RequestedCount = input.Count,
            Pool = new DrawProofPool
            {
                CandidateCount = input.Candidates.Count,
                DrawableCount = drawableCount,
                ZeroWeightCount = zeroWeightCount,
                GuaranteedCount = guaranteedCount,
                ExcludedCount = input.ExcludedCandidateCount
            },
            Scope = new DrawProofScope { History = input.HistoryScope },
            Roster = new DrawProofRoster
            {
                Kind = rosterKind,
                EntryCount = rosterEntryCount,
                DigestFormat = RosterDigest.FormatV3,
                Digest = rosterDigest
            },
            Environment = new DrawProofEnvironment
            {
                AppVersion = GlobalConstants.Version,
                PlatformFamily = GetPlatformFamily(),
                TimeZoneOffsetMinutes =
                    (int)TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.Now).TotalMinutes
            },
            CandidatePoolCommitment = candidatePoolCommitment,
            SessionId = Guid.NewGuid()
        };
    }

    private static string GetPlatformFamily() =>
        OperatingSystem.IsWindows() ? "windows"
        : OperatingSystem.IsLinux() ? "linux"
        : OperatingSystem.IsMacOS() ? "macos"
        : OperatingSystem.IsAndroid() ? "android"
        : OperatingSystem.IsIOS() ? "ios"
        : "unknown";

    private static DrawProof CreateProof(
        VerificationDrawInput input,
        byte[] inputHash,
        byte[] seed,
        VerificationKernelResult result,
        VerificationProofMode mode,
        Guid? parentProofId,
        DrawProofWitness? witness)
    {
        var payload = VerificationWireCodec.EncodeProofPayload(input, seed, result.Winners);
        return new DrawProof
        {
            ParentProofId = parentProofId,
            Mode = mode,
            AlgorithmId = VerificationWireCodec.GetAlgorithmId(input.AlgorithmProfile),
            // The engine version belongs to the sampling mode: an orchestrated (sequential-order) proof is a 3.6.0
            // record and the witness rejects it as 3.5.0. A single constant here made orchestration attestation
            // impossible even though the proof itself replays.
            AlgorithmEngineVersion = VerificationWireCodec.GetEngineVersion(input.SamplingMode),
            InputHash = WitnessClient.ToBase64Url(inputHash),
            Payload = WitnessClient.ToBase64Url(payload),
            AuditPayload = WitnessClient.ToBase64Url(input.AuditPayload),
            Result = new DrawProofResult { WinnerRecordIds = result.Winners.Select(winner => winner.RecordId).ToList() },
            Witness = witness
        };
    }

    private static Guid GetRecordId<TCandidate>(TCandidate candidate) where TCandidate : class
    {
        return candidate switch
        {
            Student student when student.RecordId != Guid.Empty => student.RecordId,
            Prize prize when prize.RecordId != Guid.Empty => prize.RecordId,
            Student student => EnsureRecordId(student),
            Prize prize => EnsureRecordId(prize),
            _ => throw new ArgumentException("Verification only supports student and prize records.", nameof(candidate))
        };
    }

    private static Guid EnsureRecordId(Student student)
    {
        ProfileRecordIdentity.EnsureRecordId(student);
        return student.RecordId;
    }

    private static Guid EnsureRecordId(Prize prize)
    {
        ProfileRecordIdentity.EnsureRecordId(prize);
        return prize.RecordId;
    }

    private static byte[] GetResponse(DrawProof proof)
    {
        var payload = WitnessClient.FromBase64Url(proof.Payload);
        if (payload.Length < 49 || !payload.AsSpan(0, 4).SequenceEqual("SRDQ"u8))
            throw new InvalidDataException("Online draw payload has an invalid request frame.");

        var candidateCount = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(13, 4));
        var requestLength = checked(49 + (int)candidateCount * 45);
        if (requestLength >= payload.Length)
            throw new InvalidDataException("Online draw payload has no response frame.");

        return payload[requestLength..];
    }

}

public sealed record VerificationDrawOutcome<TCandidate>(
    IReadOnlyList<TCandidate> Winners,
    DrawProof Proof,
    IReadOnlyDictionary<Guid, double> FrozenWeights,
    DrawProofExportContext ExportContext,
    DrawProofBeacon? Beacon = null,
    GateEvidenceSnapshot? GateEvidence = null,
    ClassProgressFallback? ClassProgressFallback = null);
