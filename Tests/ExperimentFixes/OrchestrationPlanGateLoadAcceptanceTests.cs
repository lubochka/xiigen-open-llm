// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using AgentInfrastructure.Logical;
using ProjectWikiDomain;

// What is checked here, in human terms.
//
// The "project work plan" domain has two roads by which someone else's trained state gets
// into a live machine: loading a transfer record (an ordinary export and a load back) and loading
// a checkpoint (including one from a file on disk). The danger: a checkpoint holds not
// only an accuracy number but also the CLAIM "the quality threshold is passed". If such a claim is believed,
// the machine will declare itself as having passed the threshold without having the numbers for it, and will go on signing its
// references to the checkpoint and to the model passport as verified by an evaluation, and giving out
// the export accuracy as real.
//
// What the product must guarantee, and what exactly this file checks:
// 1. The gate evidence is checked BEFORE any change of the live state: on a refusal the former
//    answers, references, trained stores and the former gate of the machine stay intact.
// 2. A declared passed status that is not confirmed by its own numbers is rejected with an exact
//    reason named in words, not only with a general code.
// 3. The accuracy must be a measured number (neither "not a number" nor infinity) and lie in the interval
//    from zero to one; the active threshold is seventy-five hundredths.
// 4. The transfer record road has the right to ASSIGN the passed status by the numbers; the checkpoint
//    road only to FORBID it: a saved flag by itself does not give the passed status.
// 5. A claim of semantic quality is not carried over on loading on either road.
//
// The honest limit of this file. The protection mechanism is already written in the product; this is an acceptance, not a repair.
// On the transfer record road a refusal is unreachable through the public entry TODAY: the creator of the candidate
// builds it without a declared passed status, while the validator refuses only a declared and
// unconfirmed one. So on this road what is checked here is the assignment of the passed status by the numbers and
// not the refusal branch; the product itself says so next to the call of the validator.
//
// What this file does NOT prove. It does not check the quality of training, does not measure metrics and does not
// prove that the model has learned anything: training is needed here only as a non-empty live
// state that shows whether it changed after a refusal. A finite meaningless number
// (for example of the order of 1e308) stays measured by the domain's general rule, goes beyond the interval from
// zero to one and so is rejected by the range and not by being unmeasured; there is no separate ban
// on a meaningless range here.
//
// The neighbouring test file "trusted routing threshold" (RoutingGateTrustedThresholdTests)
// partly overlaps with this one on the checkpoint road: it already has the cases of an accuracy of one
// tenth, of "not a number" and of an honest accuracy of eight tenths. The overlap is kept deliberately: that file
// belongs to another work item (trusted routing thresholds) and is itself marked as
// not run, while what is closed here is precisely the threshold boundaries, the right of assignment, going beyond the range,
// the file road and the retention of the former answers, which are not there.
public sealed class OrchestrationPlanGateLoadAcceptanceTests
{
    // The active acceptance threshold is written here as a separate number and is not taken from the product: if
    // the check asks the product itself for the threshold, it will obediently follow a corrupted threshold and
    // stop proving anything.
    private const double ActiveAccuracyThreshold = 0.75;

    // The prompt with which a trained machine is asked for an ordinary answer. The same as in the training
    // pair, so that the closeness to the trained example is known to be healthy.
    private const string PlanPrompt = "continue implementation";

    // The second prompt, known not to match the training one: this way the snapshot of the live state shows not
    // only a hit on a trained example but also the answer to an unfamiliar request.
    private const string UnseenPrompt = "собери документацию по проекту";

    // ── The checkpoint road: a declared passed status must be confirmed by the numbers ──

    [Fact]
    public void CheckpointClaimingPassage_WithAccuracyFarBelowThreshold_IsRefusedWithTheNamedReason()
    {
        // A live machine with a non-empty trained state and an honestly passed gate: it is its
        // answers and references that must stay intact after the refusal.
        var machine = TrainedMachineWithHonestPassedGate(0.90, "eval-honest-live");
        // A snapshot of all the externally observable state before the load attempt.
        var before = LiveStateSnapshot(machine);

        // A foreign checkpoint: an empty trained state, another version and a gate that
        // declares a passed threshold with an accuracy of one tenth.
        var hostile = ForeignCheckpointWithGate(Gate("eval-low", 0.10, claimsPassage: true));

        var imported = machine.ImportCheckpoint(hostile);

        // A refusal, not a live state.
        Assert.False(imported.IsSuccess);
        // The refusal code is precisely the public code by which the caller distinguishes this reason.
        Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, imported.ErrorCode);
        // The reason is named with the words "below the active threshold". We compare by the words, not by the notation
        // of the number: the notation of a number depends on the culture of the environment, the words do not.
        Assert.Contains("is below the active threshold", imported.ErrorMessage);
        // The former answers, references, trained stores and the former gate did not change.
        Assert.Equal(before, LiveStateSnapshot(machine));
    }

    [Fact]
    public void CheckpointClaimingPassage_JustUnderTheThreshold_IsRefused()
    {
        // The boundary from below: an accuracy one thousandth below the threshold. This is the refusal closest to success,
        // so it is checked separately from a knowingly low accuracy.
        var machine = TrainedMachineWithHonestPassedGate(0.90, "eval-honest-live");
        var before = LiveStateSnapshot(machine);

        var hostile = ForeignCheckpointWithGate(Gate("eval-just-under", 0.749, claimsPassage: true));

        var imported = machine.ImportCheckpoint(hostile);

        // A refusal with the same code and the same named reason: the number is below the threshold.
        Assert.False(imported.IsSuccess);
        Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, imported.ErrorCode);
        Assert.Contains("is below the active threshold", imported.ErrorMessage);
        // The live state is intact.
        Assert.Equal(before, LiveStateSnapshot(machine));
    }

    [Fact]
    public async Task CheckpointClaimingPassage_ExactlyAtTheThreshold_IsAcceptedAndTheSemanticQualityClaimIsDropped()
    {
        // A positive control and the boundary from above: exactly the threshold must pass, otherwise the check
        // would be simply a ban on work. This check is green both before and after any weakening
        // of the threshold: its failure would mean that the acceptance has closed off an honest run.
        var machine = new OrchestrationPlanMachine();
        // A gate exactly at the threshold, and together with it semantic quality is claimed, so that it is visible
        // that it is precisely this claim that is removed on loading.
        var honest = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = Gate("eval-at-threshold", ActiveAccuracyThreshold, claimsPassage: true, claimsSemanticQuality: true)
        };

        var imported = machine.ImportCheckpoint(honest);

        // The load is accepted.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        // The passed status is true: the numbers confirm it.
        Assert.NotNull(machine.LastEvaluationGate);
        Assert.True(machine.LastEvaluationGate!.PassesGate);
        // The accuracy is kept the same as the one that came.
        Assert.Equal(ActiveAccuracyThreshold, machine.LastEvaluationGate.Accuracy);
        // But the claim of semantic quality is removed: it is not carried over on loading.
        Assert.False(machine.LastEvaluationGate.SemanticQualityClaimed);
        // The accepted evaluation is visible from outside through an ordinary export: both by the accuracy and by the signed references.
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        Assert.Equal(ActiveAccuracyThreshold, export.Value!.AccuracyAtExport);
        Assert.Contains("eval/eval-at-threshold", export.Value.ManifestRef);
    }

    [Fact]
    public async Task CheckpointWithoutClaimedPassage_AndHighAccuracy_StaysNotPassed()
    {
        // The heart of the difference between the roads: on the checkpoint road the numbers do NOT assign
        // the passed status. An accuracy of nine tenths is knowingly above the threshold, but the passed status is not declared,
        // so it does not appear. If this road had received the right to assign by the numbers, what would have
        // arrived here is a passed status that nobody had confirmed by an evaluation on this machine.
        var machine = new OrchestrationPlanMachine();
        var honest = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = Gate("eval-unclaimed", 0.90, claimsPassage: false, claimsSemanticQuality: true)
        };

        var imported = machine.ImportCheckpoint(honest);

        // The load is allowed: an honest state that has not passed is not forbidden.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        // But there is no passed status.
        Assert.NotNull(machine.LastEvaluationGate);
        Assert.False(machine.LastEvaluationGate!.PassesGate);
        // The claim of semantic quality is removed here too.
        Assert.False(machine.LastEvaluationGate.SemanticQualityClaimed);
        // From outside this is visible as the absence of a passed gate: the export accuracy is zero, and the references
        // are signed with an unverified base and not with the identity of an evaluation.
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        Assert.Equal(0.0, export.Value!.AccuracyAtExport);
        Assert.Contains("baseline_unverified", export.Value.CheckpointRef);
        Assert.Contains("baseline_unverified", export.Value.ManifestRef);
    }

    // Three values that are not a measurement: "not a number" is false in any comparison, while both
    // infinities pass or fail the comparison with the threshold meaninglessly.
    [Theory]
    [InlineData("не-число", double.NaN)]
    [InlineData("плюс бесконечность", double.PositiveInfinity)]
    [InlineData("минус бесконечность", double.NegativeInfinity)]
    public void CheckpointClaimingPassage_WithUnmeasuredAccuracy_IsRefusedForNotBeingMeasured(
        string caseName,
        double unmeasuredAccuracy)
    {
        // The domain's general rule must call such a value unmeasured: the refusal rests on it.
        Assert.False(
            ProjectWikiMeasuredNumberRule.IsMeasured(unmeasuredAccuracy),
            $"Значение «{caseName}» не является измерением.");

        var machine = TrainedMachineWithHonestPassedGate(0.90, "eval-honest-live");
        var before = LiveStateSnapshot(machine);

        var hostile = ForeignCheckpointWithGate(Gate("eval-unmeasured", unmeasuredAccuracy, claimsPassage: true));

        var imported = machine.ImportCheckpoint(hostile);

        // A refusal, and the reason is named precisely as being unmeasured, not "below the threshold" and not "outside the interval".
        Assert.False(imported.IsSuccess, $"Значение «{caseName}» обязано быть отвергнуто.");
        Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, imported.ErrorCode);
        Assert.Contains("accuracy is not a measured number", imported.ErrorMessage);
        // The order of the reasons matters: the threshold is not mentioned here at all.
        Assert.DoesNotContain("is below the active threshold", imported.ErrorMessage);
        // The live state is intact.
        Assert.Equal(before, LiveStateSnapshot(machine));
    }

    // Two measured but unfit numbers: a share of right answers cannot be greater than one and
    // cannot be negative. This is not a low result but an unfit number.
    [Theory]
    [InlineData("больше единицы", 1.5)]
    [InlineData("отрицательная доля", -0.10)]
    public void CheckpointClaimingPassage_WithAccuracyOutsideTheZeroToOneRange_IsRefusedForRange(
        string caseName,
        double outOfRangeAccuracy)
    {
        // Such a number is measured, so the refusal must come precisely from the range check.
        Assert.True(
            ProjectWikiMeasuredNumberRule.IsMeasured(outOfRangeAccuracy),
            $"Значение «{caseName}» конечно и считается измеренным.");

        var machine = TrainedMachineWithHonestPassedGate(0.90, "eval-honest-live");
        var before = LiveStateSnapshot(machine);

        var hostile = ForeignCheckpointWithGate(Gate("eval-out-of-range", outOfRangeAccuracy, claimsPassage: true));

        var imported = machine.ImportCheckpoint(hostile);

        // A refusal with the reason about going beyond the interval from zero to one.
        Assert.False(imported.IsSuccess, $"Значение «{caseName}» обязано быть отвергнуто.");
        Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, imported.ErrorCode);
        Assert.Contains("accuracy is outside the zero-to-one range", imported.ErrorMessage);
        // Neither being measured nor the threshold is named here: the reason is one and exact.
        Assert.DoesNotContain("accuracy is not a measured number", imported.ErrorMessage);
        Assert.DoesNotContain("is below the active threshold", imported.ErrorMessage);
        // The live state is intact.
        Assert.Equal(before, LiveStateSnapshot(machine));
    }

    // ── The checkpoint road: the same gate through a file on disk ───────────────────────────────

    [Fact]
    public async Task FileCheckpointClaimingPassage_WithLowAccuracy_IsRefusedByTheFileRoad()
    {
        // The register directly requires closing the loading of a file checkpoint and not only the loading
        // of a record in memory: in the product this is a separate public entry that reads someone else's file.
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "hostile-checkpoint.json");
            // The file is written not by the product but by an outside party: this is exactly how a foreign checkpoint on disk looks.
            var hostile = ForeignCheckpointWithGate(Gate("eval-file-low", 0.10, claimsPassage: true));
            await File.WriteAllTextAsync(
                path,
                JsonSerializer.Serialize(hostile, OrchestrationPlanJsonOptions.Standard));

            var load = await OrchestrationPlanMachine.LoadCheckpointAsync(path);

            // The file road refuses with the same code and the same named reason.
            Assert.False(load.IsSuccess);
            Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, load.ErrorCode);
            Assert.Contains("is below the active threshold", load.ErrorMessage);
            // And no machine is given to the caller: there is nothing to accept.
            Assert.Null(load.Value);
        }
        finally
        {
            // The temporary folder is deleted in the same run, regardless of the outcome of the check.
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task FileCheckpointWithAnHonestPassedGate_IsLoadedByTheFileRoad()
    {
        // A positive control of the file road: an honest passed evaluation must load,
        // otherwise the protection would simply close off the legitimate path.
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "honest-checkpoint.json");
            var honest = ForeignCheckpointWithGate(
                Gate("eval-file-honest", 0.80, claimsPassage: true, claimsSemanticQuality: true));
            await File.WriteAllTextAsync(
                path,
                JsonSerializer.Serialize(honest, OrchestrationPlanJsonOptions.Standard));

            var load = await OrchestrationPlanMachine.LoadCheckpointAsync(path);

            // The machine is given, the passed status is true, the claim of semantic quality is removed.
            Assert.True(load.IsSuccess, load.ErrorMessage);
            Assert.NotNull(load.Value);
            var loaded = load.Value!.Machine;
            Assert.NotNull(loaded.LastEvaluationGate);
            Assert.True(loaded.LastEvaluationGate!.PassesGate);
            Assert.Equal(0.80, loaded.LastEvaluationGate.Accuracy);
            Assert.False(loaded.LastEvaluationGate.SemanticQualityClaimed);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    // ── The transfer record road: the ordinary round trip "export → import" ─────────────────────

    [Fact]
    public async Task RealExportImportCircle_WithLowAccuracy_LeavesPassageFalse()
    {
        // A real round trip: the source machine honestly ran an evaluation with a low result, exported
        // itself through the ordinary export member, and this export is loaded into another machine.
        var source = new OrchestrationPlanMachine();
        var lowGate = source.ExportCheckpoint() with
        {
            LastEvaluationGate = Gate("eval-circle-low", 0.10, claimsPassage: false)
        };
        Assert.True(source.ImportCheckpoint(lowGate).IsSuccess);

        var exported = await source.ExportAsync();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);

        var target = new OrchestrationPlanMachine();
        var imported = await target.ImportAsync(exported.Value!);

        // The load passed: an honest low result is not forbidden.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        // But there is no passed status after the import, and the export accuracy is zero.
        Assert.False(target.LastEvaluationGate is { PassesGate: true });
        var targetExport = await target.ExportAsync();
        Assert.True(targetExport.IsSuccess, targetExport.ErrorMessage);
        Assert.Equal(0.0, targetExport.Value!.AccuracyAtExport);
        Assert.Contains("baseline_unverified", targetExport.Value.ManifestRef);
    }

    [Fact]
    public async Task TransferRecordCarryingLowAccuracyWithEvaluationSignedRefs_DoesNotGrantPassage()
    {
        // The same low result but more hostile: the transfer record comes already with references signed
        // by the identity of an evaluation, that is, it looks like a verified one. The former code declared
        // any positive result as passed, and such a record gave a passed threshold.
        var machine = new OrchestrationPlanMachine();

        var imported = await machine.ImportAsync(TransferRecord(0.10, "eval-record-low"));

        // The load passed, but there is no passed status: it is assigned only by numbers no lower than the threshold.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        Assert.False(machine.LastEvaluationGate is { PassesGate: true });
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        Assert.Equal(0.0, export.Value!.AccuracyAtExport);
        Assert.Contains("baseline_unverified", export.Value.ManifestRef);
    }

    [Fact]
    public async Task RealExportImportCircle_AtTheThreshold_GrantsPassageAndDropsTheSemanticQualityClaim()
    {
        // A real round trip at the very boundary: the source has an honest passed gate exactly at the threshold
        // and together with it a claimed semantic quality.
        var source = new OrchestrationPlanMachine();
        var honest = source.ExportCheckpoint() with
        {
            LastEvaluationGate = Gate(
                "eval-circle-threshold",
                ActiveAccuracyThreshold,
                claimsPassage: true,
                claimsSemanticQuality: true)
        };
        Assert.True(source.ImportCheckpoint(honest).IsSuccess);

        // An ordinary export of the source: it carries the accuracy and the references signed by the identity of the evaluation.
        var exported = await source.ExportAsync();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        Assert.Equal(ActiveAccuracyThreshold, exported.Value!.AccuracyAtExport);

        var target = new OrchestrationPlanMachine();
        var imported = await target.ImportAsync(exported.Value);

        // The passed status is assigned by the numbers: this is the right of precisely this road.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        Assert.NotNull(target.LastEvaluationGate);
        Assert.True(target.LastEvaluationGate!.PassesGate);
        Assert.Equal(ActiveAccuracyThreshold, target.LastEvaluationGate.Accuracy);
        // The claim of semantic quality is not carried over here either.
        Assert.False(target.LastEvaluationGate.SemanticQualityClaimed);
        // From outside the passed status is visible through the accuracy and a signed reference.
        var targetExport = await target.ExportAsync();
        Assert.True(targetExport.IsSuccess, targetExport.ErrorMessage);
        Assert.Equal(ActiveAccuracyThreshold, targetExport.Value!.AccuracyAtExport);
        Assert.Contains("eval/eval-circle-threshold", targetExport.Value.ManifestRef);
    }

    // ── The retention of the former answers after each refusal ──────────────────────────────────

    [Fact]
    public void AfterEveryRefusedCheckpoint_ThePreviousAnswersAndRefsAreUnchanged()
    {
        // A direct prescription of the register: to confirm the former answers after a refusal. One and
        // the same trained machine is checked against all the hostile checkpoints in a row: this way it is visible that
        // not a single refusal left a trace behind it and that the refusals do not spoil the state cumulatively.
        var machine = TrainedMachineWithHonestPassedGate(0.90, "eval-honest-live");
        // The snapshot is taken by the live state: the ordinary answers of the machine to two prompts, both of its
        // references, the export accuracy, the former gate, the sizes of the trained stores and the trained pairs.
        var before = LiveStateSnapshot(machine);

        // All the hostile cases: below the threshold, at the very boundary, unmeasured and outside the interval.
        var hostileGates = new[]
        {
            Gate("eval-retention-low", 0.10, claimsPassage: true),
            Gate("eval-retention-just-under", 0.749, claimsPassage: true),
            Gate("eval-retention-nan", double.NaN, claimsPassage: true),
            Gate("eval-retention-positive-infinity", double.PositiveInfinity, claimsPassage: true),
            Gate("eval-retention-negative-infinity", double.NegativeInfinity, claimsPassage: true),
            Gate("eval-retention-above-one", 1.5, claimsPassage: true),
            Gate("eval-retention-negative", -0.10, claimsPassage: true)
        };

        foreach (var hostileGate in hostileGates)
        {
            // A hostile checkpoint carries an EMPTY trained state and another version:
            // if the state were applied before the check, the snapshot would change in several
            // places at once: in the version, in the references, in the sizes of the stores and in the text of the answer.
            var hostile = ForeignCheckpointWithGate(hostileGate);

            var imported = machine.ImportCheckpoint(hostile);

            // Each case must be a refusal with the same public code.
            Assert.False(imported.IsSuccess, $"Заслон '{hostileGate.EvaluationId}' обязан быть отвергнут.");
            Assert.Equal(OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode, imported.ErrorCode);
            // And after each refusal the live state is the same.
            Assert.Equal(before, LiveStateSnapshot(machine));
        }

        // Separately and directly: the former gate is in place, the passed status is not lost, the trained pairs are intact.
        Assert.NotNull(machine.LastEvaluationGate);
        Assert.Equal("eval-honest-live", machine.LastEvaluationGate!.EvaluationId);
        Assert.True(machine.LastEvaluationGate.PassesGate);
        Assert.Equal(0.90, machine.LastEvaluationGate.Accuracy);
        Assert.NotEmpty(machine.TrainedPairIds);
        Assert.True(machine.Mode2KnnStoreSize > 0);
    }

    // ── The harness ─────────────────────────────────────────────────────────────────────────────

    // Gate evidence of the ordinary form: the identity of the evaluation, the number of rows, the accuracy, the declared
    // passed status, a human-readable note, the time and the claim of semantic quality.
    private static OrchestrationPlanEvaluationGate Gate(
        string evaluationId,
        double accuracy,
        bool claimsPassage,
        bool claimsSemanticQuality = false)
        => new(
            evaluationId,
            8,
            accuracy,
            claimsPassage,
            $"stored gate: accuracy={accuracy}, claims_passage={claimsPassage}",
            DateTimeOffset.UtcNow,
            claimsSemanticQuality);

    // A foreign checkpoint: the state of a FRESH untrained machine (empty stores, the initial
    // version, a zero training count) plus a substituted gate evidence. The emptiness here
    // works as a distinguishing feature for the check of retaining the state.
    private static OrchestrationPlanMachineCheckpoint ForeignCheckpointWithGate(
        OrchestrationPlanEvaluationGate gate)
        => new OrchestrationPlanMachine().ExportCheckpoint() with { LastEvaluationGate = gate };

    // A transfer record of the ordinary form with references signed by the identity of an evaluation: it is exactly such
    // a record that the public entry of loading a transfer record accepts.
    private static LearningMachineExport TransferRecord(double accuracy, string evaluationId)
        => new(
            OrchestrationPlanMachine.MachineId,
            OrchestrationPlanMachine.DomainTag,
            "0.2.0",
            $"{OrchestrationPlanMachine.MachineId}/0.2.0/eval/{evaluationId}/checkpoint",
            $"{OrchestrationPlanMachine.MachineId}/0.2.0/eval/{evaluationId}/manifest.json",
            accuracy,
            DateTimeOffset.UtcNow);

    // A live machine with a non-empty trained state and an honest passed gate. Training here
    // is not measured and does not prove anything about quality: it is needed only so that the machine
    // has real answers and non-empty stores by which any trace of a foreign load is visible.
    private static OrchestrationPlanMachine TrainedMachineWithHonestPassedGate(
        double accuracy,
        string evaluationId)
    {
        var machine = new OrchestrationPlanMachine();
        // Two training pairs of the generalizing mode: by them the machine later answers an ordinary prompt.
        var batch = new OrchestrationTrainingBatch(
            "opm-gate-acceptance-batch",
            [
                TrainingPair("opm-gate-pair-01", "FLOW-33", PlanPrompt),
                TrainingPair("opm-gate-pair-02", "FLOW-34", "продолжить реализацию потока")
            ]);
        var trained = machine.TrainOrchestrationBatchAsync(batch).GetAwaiter().GetResult();
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        // Training resets the former gate, so the honest passed gate is installed after
        // training, with the machine's own checkpoint, so that the trained pairs stay intact.
        var honest = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = Gate(evaluationId, accuracy, claimsPassage: true)
        };
        var imported = machine.ImportCheckpoint(honest);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        return machine;
    }

    // A training pair of the generalizing mode in the domain's real form, without invented fields.
    private static OrchestrationTrainingPair TrainingPair(string pairId, string flowRef, string prompt)
        => new(
            pairId,
            PairMode.Mode2Generalization,
            prompt,
            new OrchestrationPlanChosen(
                flowRef,
                $"План реализации потока {flowRef}",
                $"docs/flows/{flowRef}.md",
                $"ТЕЛО ПЛАНА {flowRef}"),
            "Отклонённый план пропускает проверку результата.",
            GenerationRouteMode.Mode2Generalization,
            BoundarySource.Classifier,
            true,
            IntentKind.ImplementationExecutionRequest,
            flowRef,
            $"opm-gate-bundle-{flowRef}",
            false);

    // A snapshot of everything visible from outside in a live machine: the answers themselves to two prompts, the version, both
    // references, the export accuracy, the former gate, the training count, the sizes of the trained stores and
    // the list of trained pairs. This is enough to see ANY change of the live state
    // and not only a change of the references.
    private static string LiveStateSnapshot(OrchestrationPlanMachine machine)
    {
        // The ordinary answers of the machine: it is they that are the "former answers" which must survive.
        var knownAnswer = PlanTextFor(machine, PlanPrompt);
        var unseenAnswer = PlanTextFor(machine, UnseenPrompt);
        // An ordinary export: the version, both references and the export accuracy.
        var export = machine.ExportAsync().GetAwaiter().GetResult();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        var exported = export.Value!;
        // The former gate is written in words so that the comparison shows what exactly changed.
        var gate = machine.LastEvaluationGate is null
            ? "заслона нет"
            : string.Join(
                ";",
                machine.LastEvaluationGate.EvaluationId,
                Number(machine.LastEvaluationGate.Accuracy),
                machine.LastEvaluationGate.PassesGate,
                machine.LastEvaluationGate.SemanticQualityClaimed);
        // All together it is one string: comparing strings gives a clear difference in the failure report.
        return string.Join(
            "|",
            exported.Version,
            exported.CheckpointRef,
            exported.ManifestRef,
            Number(exported.AccuracyAtExport),
            gate,
            Number(machine.TrainingProgressScore),
            machine.Mode1FlowGroundingKnnSize,
            machine.Mode2KnnStoreSize,
            machine.Mode3KnnStoreSize,
            string.Join(",", machine.TrainedPairIds.Order(StringComparer.Ordinal)),
            knownAnswer,
            unseenAnswer);
    }

    // An ordinary answer of the machine to a prompt through its public entry for building a plan.
    private static string PlanTextFor(OrchestrationPlanMachine machine, string prompt)
    {
        var generated = machine.GeneratePlanAsync(prompt).GetAwaiter().GetResult();
        Assert.True(generated.IsSuccess, generated.ErrorMessage);
        return generated.Value!.PlanText;
    }

    // The notation of a number in the snapshot does not depend on the culture of the environment: otherwise the "before and after" comparison
    // could diverge because of a comma instead of a dot and not because of the product's behaviour.
    private static string Number(double value)
        => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    // The temporary folder for the file road is created OUTSIDE the project repository and is deleted in the same
    // run: no traces stay in the working folder.
    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "opm-gate-load-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    // Deleting the temporary folder together with its content; the absence of the folder is checked right here.
    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
        Assert.False(Directory.Exists(path));
    }
}
