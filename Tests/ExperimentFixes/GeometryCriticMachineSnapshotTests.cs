// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DesignConversionDomain;

// Acceptance cases of the transfer: one shared geometric memory survives until the choice of the machine
// flow and answers at the ordinary entry of the service.
//
// What exactly is checked. Formerly the input of the flow contained no geometry at all, and the factory of the machine
// snapshot, with any trained weights, created ANOTHER flow into which the passed critic did not
// get. Here the memory is installed on the machine, the service is created AFTER this, and the memory's answer is visible
// in the evidence of the service's answer.
//
// What these cases do NOT assert, and this is more important than the assertions:
//   * a nearest-neighbour memory (KNN: K-Nearest Neighbours, the nearest-neighbour method) is NOT
//     an architectural pattern of the project; it is permissible exactly as an internal detail
//     of the critic's logical unit, and it is not called a trained visual model here;
//   * generalisation to new families of layouts is not proven: four lessons of one family were learned;
//   * restoring the memory from a checkpoint is not proven and not claimed;
//   * the cost of the connection is not measured;
//   * the agreement of the units of measurement between the four lessons and the two readings is ensured by construction
//     in this check, while for an arbitrary real candidate this piece does not prove it.
public sealed class GeometryCriticMachineSnapshotTests
{
    // The button of the lessons: one and the same rectangle in all four lessons, the lower layer.
    private const double LessonButtonLeft = 0.0;
    private const double LessonButtonTop = 0.0;
    private const double LessonButtonWidth = 100.0;
    private const double LessonButtonHeight = 40.0;
    private const int ButtonLayer = 1;
    private const int OverlayLayer = 2;

    // The displacement of the exam: both shapes are shifted by these numbers, while the labels stay the same.
    private const double ExamShiftX = 200.0;
    private const double ExamShiftY = 300.0;

    // The viewport identity of the lessons. It deliberately differs from the viewport identity of the reading: the text
    // of the feature is computed from the shift and the ratios between the two shapes, not from the edge of the canvas, and
    // the viewport identity is not part of it. This difference is the honest limit that the
    // report must name: the agreement of the units here is ensured by the construction of the check.
    private const string LessonViewportId = "lesson-viewport";

    // Case 1 (the main one, red on the former logic). ONE training on four lessons, then TWO
    // readings through the ordinary entry of the service: the first scene answers "Block", the third "Pass".
    //
    // Why this was inexpressible before. The service did not fill in the geometry at any entry, and on
    // the branch of a new flow the critic's weight wrapper created the inner critic itself, without a memory.
    [Fact]
    public async Task TrainedGeometryMemory_AnswersBlockForFirstSceneAndPassForThirdThroughService()
    {
        // ONE training on four lessons: "Block, Block, Pass, Pass".
        var memory = TrainFourLessonsOnce();

        // A machine with FOREIGN trained weights: this is a real accepted machine preparation,
        // and it is exactly what leads the flow snapshot onto the branch of a NEW flow.
        var machine = await TrainMachineWithForeignLearnedWeightsAsync();

        // The actual values of the snapshot condition BEFORE the reading: the critic's weights, the improver's weights and the
        // presence of a policy scorer. Without this measurement "the branch of a new flow" would be a conviction, not a fact.
        var facts = ReadBranchFacts(machine);
        Assert.True(facts.CriticWeightCount > 0, facts.Branch);
        Assert.False(facts.PolicyAuthorityLoaded, facts.Branch);
        Assert.Equal(NewFlowWithCriticWrapperBranch, facts.Branch);

        // The first reading: the overlay is exactly on the button and above it; "Block" is expected from the first lesson.
        var firstRead = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-exam-scene-1",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 0.0),
            referenceScene: UnlearnedReferenceSceneJson());

        // The third reading: the overlay is far to the side; "Pass" is expected from the third lesson.
        var thirdRead = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-exam-scene-3",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 120.0),
            referenceScene: UnlearnedReferenceSceneJson());

        // Both readings must go through the service without a refusal.
        Assert.True(firstRead.IsSuccess, firstRead.ErrorMessage);
        Assert.True(thirdRead.IsSuccess, thirdRead.ErrorMessage);

        // The first scene: the memory's answer is "Block", and there is no "Pass" answer in it.
        Assert.Contains(BlockAnswerEvidence, firstRead.Value!.EvidenceRefs);
        Assert.DoesNotContain(PassAnswerEvidence, firstRead.Value.EvidenceRefs);

        // The third scene: the memory's answer is "Pass", and there is no "Block" answer in it.
        Assert.Contains(PassAnswerEvidence, thirdRead.Value!.EvidenceRefs);
        Assert.DoesNotContain(BlockAnswerEvidence, thirdRead.Value.EvidenceRefs);

        // The memory really was asked, and it answered from a learned lesson and did not stay silent.
        Assert.Contains(
            DesignConversionGeometryCriticMemory.AnsweredEvidence,
            firstRead.Value.EvidenceRefs);
        Assert.Contains(
            DesignConversionGeometryCriticMemory.AnsweredEvidence,
            thirdRead.Value.EvidenceRefs);
        Assert.DoesNotContain(
            DesignConversionGeometryCriticMemory.UnknownAnswerEvidence,
            firstRead.Value.EvidenceRefs);

        // The lesson that gave the answer is named: the evidence shows the source of each answer.
        Assert.Contains(
            $"{DesignConversionGeometryCriticMemory.MatchedLessonEvidencePrefix}lesson-overlay-exactly-on-button",
            firstRead.Value.EvidenceRefs);
        Assert.Contains(
            $"{DesignConversionGeometryCriticMemory.MatchedLessonEvidencePrefix}lesson-overlay-far-aside",
            thirdRead.Value.EvidenceRefs);

        // The text of the feature is visible and matches the text of the corresponding lesson WORD FOR WORD: the displacement
        // of the whole scene over the canvas did not change it, and this is exactly the meaning of the exam's displacement.
        Assert.Contains(
            $"{DesignConversionGeometryCriticMemory.FeatureEvidencePrefix}dx 0 dy 0 wr 1 hr 1 zd 1",
            firstRead.Value.EvidenceRefs);
        Assert.Contains(
            $"{DesignConversionGeometryCriticMemory.FeatureEvidencePrefix}dx 120 dy 0 wr 1 hr 1 zd 1",
            thirdRead.Value.EvidenceRefs);

        // There are exactly four learned lessons: there was one training, and the memory was not trained further on the way.
        Assert.Contains(
            $"{DesignConversionGeometryCriticMemory.LessonCountEvidencePrefix}4",
            firstRead.Value.EvidenceRefs);

        // The geometry is read from the parse of the ACTUAL candidate, and this is named by a separate mark.
        Assert.Contains(
            DesignConversionCandidateSceneGeometryReader.CandidateSceneGeometryReadEvidence,
            firstRead.Value.EvidenceRefs);

        // The pixel row is visible by its own reference together with the role, the layer and the viewport identity: without
        // the viewport identity a future step with several resolutions would end up closed.
        var elementRefs = firstRead.Value.EvidenceRefs
            .Where(reference => reference.StartsWith(
                DesignConversionRuntimeScaffoldCriticUnit.SceneGeometryElementEvidencePrefix,
                StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(2, elementRefs.Length);
        Assert.Contains(elementRefs, reference => reference.Contains("=button,", StringComparison.Ordinal));
        Assert.Contains(elementRefs, reference => reference.Contains("=overlay,", StringComparison.Ordinal));
        Assert.All(elementRefs, reference => Assert.Contains("@", reference, StringComparison.Ordinal));
        Assert.All(elementRefs, reference => Assert.Contains("layer", reference, StringComparison.Ordinal));

        // The former evidence string of a fit row stayed byte for byte the former one in form:
        // the element's identity and exactly four canvas fractions, without pixels, role, layer and viewport.
        Assert.Contains(
            firstRead.Value.EvidenceRefs,
            reference => reference.StartsWith("scene-geometry:primary-button=", StringComparison.Ordinal) &&
                         reference.Split('=')[1].Split(',').Length == 4);

        // The honest limit is said directly: the memory answered, but it did not become a trained visual
        // model, and there is no claim to training in the answer.
        //
        // This is checked by the evidence references, not by the warnings of the service's answer:
        // the warnings of a unit are not carried into the flow's result, such is the accepted former contract,
        // and this piece has no right to touch it.
        Assert.Contains(
            DesignConversionGeometryCriticMemory.AnsweredButNotTrainedVisualModelWarning,
            firstRead.Value.EvidenceRefs);
        Assert.False(firstRead.Value.DeterministicLogicClaimedAsLearning);

        // The branch of a NEW flow really was walked: the wrapper of the critic's local weights did its work,
        // and this is visible by its own marks. Without them the reading would have gone by the branch of the passed
        // flow, and the check would not prove exactly what is needed.
        Assert.Contains(
            DesignConversionMachine.LearnedInferenceAppliedEvidence,
            firstRead.Value.EvidenceRefs);
        Assert.Contains(
            DesignConversionMachine.LocalCheckpointFeatureAdjustmentEvidence,
            firstRead.Value.EvidenceRefs);
    }

    // Case 2 (a guard, green both before and after). The memory's answer does NOT move the score, the
    // "passed or did not pass" decision and the list of defects at the ordinary entry of the service: they are still
    // given only by the summary of the quality check results.
    [Fact]
    public async Task GeometryMemoryAnswer_DoesNotMoveScoreOrPassedOrDefectsThroughService()
    {
        // The same machine with foreign trained weights, the same request, one difference: the memory.
        // The branch of both machines is measured factually: both must go by the branch of a new flow.
        var machineWithoutMemory = await TrainMachineWithForeignLearnedWeightsAsync();
        var machineWithMemory = await TrainMachineWithForeignLearnedWeightsAsync();
        Assert.Equal(NewFlowWithCriticWrapperBranch, ReadBranchFacts(machineWithoutMemory).Branch);
        Assert.Equal(NewFlowWithCriticWrapperBranch, ReadBranchFacts(machineWithMemory).Branch);

        var withoutMemory = await ReadThroughServiceAsync(
            machineWithoutMemory,
            geometryCriticMemory: null,
            requestId: "geometry-critic-guard-scene",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 0.0),
            referenceScene: UnlearnedReferenceSceneJson());
        var withMemory = await ReadThroughServiceAsync(
            machineWithMemory,
            TrainFourLessonsOnce(),
            requestId: "geometry-critic-guard-scene",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 0.0),
            referenceScene: UnlearnedReferenceSceneJson());

        Assert.True(withoutMemory.IsSuccess, withoutMemory.ErrorMessage);
        Assert.True(withMemory.IsSuccess, withMemory.ErrorMessage);

        // The score, the decision and the list of defects match row for row.
        Assert.Equal(withoutMemory.Value!.Verdict.Score, withMemory.Value!.Verdict.Score);
        Assert.Equal(withoutMemory.Value.Verdict.Passed, withMemory.Value.Verdict.Passed);
        Assert.Equal(
            withoutMemory.Value.Verdict.Defects.Select(defect => defect.DefectId),
            withMemory.Value.Verdict.Defects.Select(defect => defect.DefectId));

        // And yet the memory's answer is only in the second reading: the difference between them is real.
        Assert.DoesNotContain(BlockAnswerEvidence, withoutMemory.Value.EvidenceRefs);
        Assert.Contains(BlockAnswerEvidence, withMemory.Value.EvidenceRefs);
    }

    // Case 3 (red on the former logic). An unlearned scene gets an honest "I do not know", not a
    // guessed answer. This is the boundary of an untrained scaffold: it does not pretend to know.
    [Fact]
    public async Task UnlearnedScene_AnswersHonestUnknownInsteadOfGuessing()
    {
        var memory = TrainFourLessonsOnce();
        var machine = await TrainMachineWithForeignLearnedWeightsAsync();

        // A factual measurement of the branch: the reading goes by the branch of a new flow with the critic's wrapper.
        Assert.Equal(NewFlowWithCriticWrapperBranch, ReadBranchFacts(machine).Branch);

        // A scene with a shift of forty: the memory was never given such a lesson.
        var read = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-unlearned-scene",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 40.0),
            referenceScene: UnlearnedReferenceSceneJson());

        Assert.True(read.IsSuccess, read.ErrorMessage);

        // The answer is an honest "I do not know"; neither "Block" nor "Pass" is named.
        Assert.Contains(
            DesignConversionGeometryCriticMemory.UnknownAnswerEvidence,
            read.Value!.EvidenceRefs);
        Assert.DoesNotContain(BlockAnswerEvidence, read.Value.EvidenceRefs);
        Assert.DoesNotContain(PassAnswerEvidence, read.Value.EvidenceRefs);

        // The honest mark "there is no learned match" is visible by the evidence references of the service's
        // answer; the warnings of a unit are not carried into the flow's result by the former contract.
        Assert.Contains(
            DesignConversionGeometryCriticMemory.UnknownAnswerWarning,
            read.Value.EvidenceRefs);

        // And the answer "I do not know" is not given out as a lesson: there are no marks of an answer by a lesson here.
        Assert.DoesNotContain(
            DesignConversionGeometryCriticMemory.AnsweredEvidence,
            read.Value.EvidenceRefs);
    }

    // Case 4 (the parent's requirement). Foreign trained weights are installed by the SECOND entry,
    // by installing a checkpoint, then the same single memory, then the service. The same two
    // readings with the same expectations "Block" and "Pass".
    //
    // Why there is a separate case when the branch is already proven. Installing the weights through the preparation and
    // installing them through a checkpoint are two DIFFERENT entries of the product. That one is proven does not
    // prove the other, and it is precisely the second entry that the accepted checks use.
    [Fact]
    public async Task ImportedForeignWeights_AlsoCarryGeometryMemoryThroughTheNewFlowBranch()
    {
        var memory = TrainFourLessonsOnce();

        // Foreign weights of the critic AND of the improver, installed by a checkpoint.
        var machine = ImportForeignLearnedWeights(
            criticWeightsPresent: true,
            improverWeightsPresent: true);

        // The actual values of the snapshot condition BEFORE the reading: not a conviction but a measurement.
        var facts = ReadBranchFacts(machine);
        Assert.True(facts.CriticWeightCount > 0, facts.Branch);
        Assert.True(facts.ImproverWeightCount > 0, facts.Branch);
        Assert.False(facts.PolicyAuthorityLoaded, facts.Branch);
        Assert.Equal(NewFlowWithCriticWrapperBranch, facts.Branch);

        // The same two readings as in the main case.
        var firstRead = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-imported-weights-scene-1",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 0.0),
            referenceScene: UnlearnedReferenceSceneJson());
        var thirdRead = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-imported-weights-scene-3",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 120.0),
            referenceScene: UnlearnedReferenceSceneJson());

        Assert.True(firstRead.IsSuccess, firstRead.ErrorMessage);
        Assert.True(thirdRead.IsSuccess, thirdRead.ErrorMessage);

        // The memory's answers are the former ones: the first scene is "Block", the third "Pass".
        Assert.Contains(BlockAnswerEvidence, firstRead.Value!.EvidenceRefs);
        Assert.DoesNotContain(PassAnswerEvidence, firstRead.Value.EvidenceRefs);
        Assert.Contains(PassAnswerEvidence, thirdRead.Value!.EvidenceRefs);
        Assert.DoesNotContain(BlockAnswerEvidence, thirdRead.Value.EvidenceRefs);

        // The wrapper of the critic's local weights really did its work: the branch of a new flow was walked.
        Assert.Contains(
            DesignConversionMachine.LearnedInferenceAppliedEvidence,
            firstRead.Value.EvidenceRefs);
        Assert.Contains(
            DesignConversionMachine.LocalCheckpointFeatureAdjustmentEvidence,
            firstRead.Value.EvidenceRefs);
    }

    // Case 5 (the load-bearing wiring of a new flow without the wrapper). ONLY the improver's weights are installed:
    // the critic's wrapper is then not created at all, and the memory must reach the default critic
    // by the third argument of building a NEW flow. This is a separate load-bearing wire, and without it the composition
    // "only the improver's weights" would be left without geometry.
    [Fact]
    public async Task ImproverWeightsOnly_CarryGeometryMemoryThroughTheNewFlowDefaultCritic()
    {
        var memory = TrainFourLessonsOnce();

        // Only the improver has weights: the critic has not a single one.
        var machine = ImportForeignLearnedWeights(
            criticWeightsPresent: false,
            improverWeightsPresent: true);

        // A measurement of the snapshot condition: a critic without weights, an improver with weights, no policy scorer.
        var facts = ReadBranchFacts(machine);
        Assert.Equal(0, facts.CriticWeightCount);
        Assert.True(facts.ImproverWeightCount > 0, facts.Branch);
        Assert.False(facts.PolicyAuthorityLoaded, facts.Branch);
        Assert.Equal(NewFlowWithDefaultCriticBranch, facts.Branch);

        // A reading of the first scene: the answer "Block" must come on this composition too.
        var read = await ReadThroughServiceAsync(
            machine,
            memory,
            requestId: "geometry-critic-improver-weights-only-scene-1",
            candidateScene: ExamSceneJson(overlayShiftFromButton: 0.0),
            referenceScene: UnlearnedReferenceSceneJson());

        Assert.True(read.IsSuccess, read.ErrorMessage);
        Assert.Contains(BlockAnswerEvidence, read.Value!.EvidenceRefs);
        Assert.Contains(
            DesignConversionGeometryCriticMemory.AnsweredEvidence,
            read.Value.EvidenceRefs);

        // The branch of a NEW flow is walked through the improver's local weights, not through the critic's wrapper.
        Assert.Contains(
            DesignConversionMachine.LocalCheckpointFeatureAdjustmentEvidence,
            read.Value.EvidenceRefs);
    }

    // ───────────────────── measuring the actual branch of the snapshot ─────────────────────

    // The name of the branch: a new flow, the critic is wrapped with local weights.
    private const string NewFlowWithCriticWrapperBranch =
        "new-flow-with-learned-weight-critic-wrapper";

    // The name of the branch: a new flow, there is no critic wrapper, the default critic receives the memory
    // by the third argument of building the flow.
    private const string NewFlowWithDefaultCriticBranch =
        "new-flow-with-default-scaffold-critic";

    // The name of the branch: the passed flow given back as it is, there are no weights and no policy scorer.
    private const string SuppliedFlowBranch = "supplied-flow-returned-as-is";

    // The actual values of the flow snapshot condition and the branch that follows from them.
    private sealed record SnapshotBranchFacts(
        int CriticWeightCount,      // How many critic weights are installed on the machine.
        int ImproverWeightCount,    // How many improver weights are installed on the machine.
        bool PolicyAuthorityLoaded, // Whether there is a preference policy scorer.
        string Branch);             // The branch that follows from these three values.

    // A measurement of the snapshot condition by the actual state of the machine, not by conviction.
    //
    // The weights are read from the exported checkpoint of the machine, and the presence of a policy scorer from
    // its own summary of authorities. The branch is derived by exactly the same condition that stands in
    // the flow snapshot factory.
    private static SnapshotBranchFacts ReadBranchFacts(DesignConversionMachine machine)
    {
        // The export of the checkpoint: the numbers of weights for each unit are taken from here.
        var checkpoint = machine.ExportCheckpoint();
        Assert.True(checkpoint.IsSuccess, checkpoint.ErrorMessage);

        // The number of weights of the critic and of the improver.
        var criticWeightCount = checkpoint.Value!.CriticUnit.LearnedWeights?.Count ?? 0;
        var improverWeightCount = checkpoint.Value.ImproverUnit.LearnedWeights?.Count ?? 0;

        // Whether the authority of the preference policy scorer is present.
        var policyAuthorityLoaded = machine
            .GetLoadedLearnedWeightAuthoritySummary()
            .DpoPolicyAuthorityLoaded;

        // The branch by the same condition as in the flow snapshot factory.
        var branch = criticWeightCount == 0 && improverWeightCount == 0 && !policyAuthorityLoaded
            ? SuppliedFlowBranch
            : criticWeightCount > 0 || policyAuthorityLoaded
                ? NewFlowWithCriticWrapperBranch
                : NewFlowWithDefaultCriticBranch;

        return new SnapshotBranchFacts(
            criticWeightCount,
            improverWeightCount,
            policyAuthorityLoaded,
            branch);
    }

    // Installing FOREIGN trained weights by the second entry of the product, a checkpoint.
    // The weights here are foreign, after the model of the accepted harness; no separate training of weights is
    // assigned for the sake of this check.
    private static DesignConversionMachine ImportForeignLearnedWeights(
        bool criticWeightsPresent,
        bool improverWeightsPresent)
    {
        var machine = new DesignConversionMachine();

        // A checkpoint with foreign weights of the needed units.
        var import = machine.ImportCheckpoint(new DesignConversionMachineCheckpoint(
            SchemaVersion: DesignConversionMachine.CheckpointSchemaVersion,
            MachineId: DesignConversionMachine.MachineId,
            DomainTag: DesignConversionMachine.DomainTag,
            Version: "0.1.116",
            AccuracyAfterLastBatch: 0.72,
            HasTrainingScaffoldHistory: true,
            ExportedAtUtc: DateTimeOffset.UnixEpoch,
            CriticUnit: ForeignRuntimeUnit(
                DesignConversionRuntimeScaffoldCriticUnit.UnitId,
                DesignConversionRuntimeScaffoldCriticUnit.Role,
                criticWeightsPresent,
                criticWeightsPresent
                    ? [ForeignLearnedWeight("source_kind:figma", 1.0, "source_kind_presence")]
                    : []),
            ImproverUnit: ForeignRuntimeUnit(
                DesignConversionRuntimeScaffoldImproverUnit.UnitId,
                DesignConversionRuntimeScaffoldImproverUnit.Role,
                improverWeightsPresent,
                improverWeightsPresent
                    ?
                    [
                        ForeignLearnedWeight("source_kind:figma", 0.7, "source_kind_presence"),
                        ForeignLearnedWeight(
                            "correction_category:spacing",
                            0.5,
                            "chosen_correction_category_preference")
                    ]
                    : []),
            TrainingHistory: [],
            EvidenceRefs:
            [
                DesignConversionMachine.LearnedWeightsPersistedEvidence,
                DesignConversionMachine.LearnedWeightsSanitizedFieldsEvidence
            ],
            DeterministicLogicClaimedAsLearning: false));

        // The installation must pass: otherwise the check would silently go by another branch of the snapshot.
        Assert.True(import.IsSuccess, import.ErrorMessage);
        return machine;
    }

    // One unit of the checkpoint, with foreign weights or without them.
    private static DesignConversionRuntimeUnitCheckpoint ForeignRuntimeUnit(
        string unitId,
        string unitRole,
        bool learnedWeightsPresent,
        IReadOnlyList<DesignConversionLearnedWeightCheckpoint> learnedWeights)
        => new(
            UnitId: unitId,
            UnitRole: unitRole,
            DomainTag: DesignConversionMachine.DomainTag,
            ImplementationStatus: learnedWeightsPresent
                ? "runtime_scaffold_with_local_learned_weight_artifact"
                : "runtime_scaffold_without_local_learned_weight_artifact",
            EvidenceRefs:
            [
                DesignConversionMachine.LearnedWeightsPersistedEvidence,
                DesignConversionMachine.LearnedWeightsSanitizedFieldsEvidence
            ],
            LearnedWeightsPresent: learnedWeightsPresent,
            LearnedWeights: learnedWeights);

    // One foreign weight after the model of the accepted harness.
    private static DesignConversionLearnedWeightCheckpoint ForeignLearnedWeight(
        string featureKey,
        double weight,
        string derivation)
        => new(
            FeatureKey: featureKey,
            Weight: weight,
            ObservationCount: 4,
            LastBatchId: "geometry-critic-machine-snapshot-foreign-weight-batch",
            Derivation: derivation,
            SourceIdentityHashes:
            [
                "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            ],
            EvidenceRefs:
            [
                DesignConversionMachine.LearnedWeightsPersistedEvidence,
                DesignConversionMachine.LearnedWeightsSanitizedFieldsEvidence,
                "DESIGN_CONVERSION_LEARNED_WEIGHT_NO_RAW_TREE_HTML_SCREENSHOT"
            ]);

    // ───────────────────── preparing the lessons and the memory ─────────────────────

    // ONE training on four lessons of the same single memory.
    private static DesignConversionGeometryCriticMemory TrainFourLessonsOnce()
    {
        // The only memory of this check.
        var memory = new DesignConversionGeometryCriticMemory();

        // Lesson one: the overlay is exactly on the button and above it, "Block".
        AssertLessonLearned(memory, "lesson-overlay-exactly-on-button", 0.0, 0.0, 100.0, 40.0,
            DesignConversionGeometryCriticAnswer.Block);

        // Lesson two: the overlay is shifted by ten and is narrower than the button but still covers it, "Block".
        AssertLessonLearned(memory, "lesson-overlay-shifted-ten", 10.0, 0.0, 80.0, 40.0,
            DesignConversionGeometryCriticAnswer.Block);

        // Lesson three: the overlay is far to the side on the right, "Pass".
        AssertLessonLearned(memory, "lesson-overlay-far-aside", 120.0, 0.0, 100.0, 40.0,
            DesignConversionGeometryCriticAnswer.Pass);

        // Lesson four: the overlay is far to the side on the left, "Pass".
        AssertLessonLearned(memory, "lesson-overlay-far-aside-left", -120.0, 0.0, 100.0, 40.0,
            DesignConversionGeometryCriticAnswer.Pass);

        // There are exactly four learned lessons: not one extra and not one lost.
        Assert.Equal(4, memory.LessonCount);
        return memory;
    }

    // One lesson: the button of the lessons plus the named overlay and the human answer.
    private static void AssertLessonLearned(
        DesignConversionGeometryCriticMemory memory,
        string lessonId,
        double overlayLeft,
        double overlayTop,
        double overlayWidth,
        double overlayHeight,
        DesignConversionGeometryCriticAnswer answer)
    {
        // Two rows of one lesson scene: the button below, the overlay above.
        var lesson = memory.Learn(
            lessonId,
            [
                new DesignConversionSceneElementGeometry(
                    ElementId: "primary-button",
                    Role: DesignConversionSceneElementRole.Button,
                    PixelLeft: LessonButtonLeft,
                    PixelTop: LessonButtonTop,
                    PixelWidth: LessonButtonWidth,
                    PixelHeight: LessonButtonHeight,
                    Layer: ButtonLayer,
                    ViewportId: LessonViewportId),
                new DesignConversionSceneElementGeometry(
                    ElementId: "consent-overlay",
                    Role: DesignConversionSceneElementRole.Overlay,
                    PixelLeft: overlayLeft,
                    PixelTop: overlayTop,
                    PixelWidth: overlayWidth,
                    PixelHeight: overlayHeight,
                    Layer: OverlayLayer,
                    ViewportId: LessonViewportId)
            ],
            answer);

        // The lesson must be accepted: a refusal here would mean a wrong setup of the check itself.
        Assert.True(lesson.IsSuccess, lesson.ErrorMessage);
    }

    // The evidence reference with the answer "Block".
    private static string BlockAnswerEvidence =>
        $"{DesignConversionGeometryCriticMemory.AnswerEvidencePrefix}block";

    // The evidence reference with the answer "Pass".
    private static string PassAnswerEvidence =>
        $"{DesignConversionGeometryCriticMemory.AnswerEvidencePrefix}pass";

    // ───────────────────── the scenes of the candidate and of the reference ─────────────────────

    // The parse of the ACTUAL candidate: both shapes are displaced on the canvas, the overlay is shifted
    // relative to the button by the given number. The labels of the lessons do not change with the displacement.
    private static string ExamSceneJson(double overlayShiftFromButton)
        => string.Format(
            CultureInfo.InvariantCulture,
            "{{\"elements\":[" +
            "{{\"id\":\"primary-button\",\"role\":\"button\",\"x\":{0},\"y\":{1},\"width\":{2},\"height\":{3},\"layer\":{4}}}," +
            "{{\"id\":\"consent-overlay\",\"role\":\"overlay\",\"x\":{5},\"y\":{1},\"width\":{2},\"height\":{3},\"layer\":{6}}}" +
            "]}}",
            LessonButtonLeft + ExamShiftX,
            LessonButtonTop + ExamShiftY,
            LessonButtonWidth,
            LessonButtonHeight,
            ButtonLayer,
            LessonButtonLeft + ExamShiftX + overlayShiftFromButton,
            OverlayLayer);

    // The parse of the REFERENCE layout: a deliberately different, unlearned scene. It is here only so
    // that the corruption "read the geometry from the reference instead of the candidate" turns red and does not pass quietly.
    private static string UnlearnedReferenceSceneJson()
        => "{\"elements\":[" +
           "{\"id\":\"primary-button\",\"role\":\"button\",\"x\":0,\"y\":0,\"width\":100,\"height\":40,\"layer\":1}," +
           "{\"id\":\"consent-overlay\",\"role\":\"overlay\",\"x\":0,\"y\":0,\"width\":50,\"height\":40,\"layer\":2}" +
           "]}";

    // ───────────────────── the reading path through the service ─────────────────────

    // A reading strictly by the assigned path: a ready machine in memory -> the composition of the browser
    // machine path by default -> the ordinary entry of the service. A direct call of the flow will not do here,
    // because it bypasses exactly the section that was broken.
    private static async Task<OperationResult<DesignConversionInternalEvaluationResult>>
        ReadThroughServiceAsync(
            DesignConversionMachine machine,
            DesignConversionGeometryCriticMemory? geometryCriticMemory,
            string requestId,
            string candidateScene,
            string referenceScene)
    {
        // A fake browser and a fake comparison: both are local, without a network and without a real browser.
        var browserAdapter = new LocalPngBrowserAdapter();
        var comparisonProvider = new LocalComparisonProvider(score: 0.62, passed: false);

        // The memory is installed on the machine inside the composition factory, that is, BEFORE the service is created.
        var composition = DesignConversionLocalServiceComposition.CreateBrowserBackedMachineLocalDefault(
            browserAdapter,
            machine,
            comparisonProvider,
            visualJudge: null,
            geometryCriticMemory: geometryCriticMemory);

        // The ordinary entry of the service: it is what must carry the geometry to the critic.
        return await composition.Service.EvaluateAsync(
            CreateRequest(requestId, candidateScene, referenceScene));
    }

    // A machine with FOREIGN trained weights through a real accepted preparation.
    //
    // Why it is needed. The flow snapshot gives back the passed flow as it is only when there are no weights
    // at all. These weights lead the snapshot onto the branch of a NEW flow, and it is exactly there that the geometry
    // formerly got lost. No separate training is assigned for the sake of this check: an already
    // accepted preparation is used.
    private static async Task<DesignConversionMachine> TrainMachineWithForeignLearnedWeightsAsync()
    {
        var machine = new DesignConversionMachine();
        var training = await DesignConversionLegalTeacherCapabilityTestFactory.TrainMachineStrictAsync(
            machine,
            new LearningBatch<DesignConversionDomain.DesignConversionDomain>(
                BatchId: "geometry-critic-machine-snapshot-foreign-weights-batch",
                DomainTag: DesignConversionMachine.DomainTag,
                TrainingItems:
                [
                    new LearningTrainingItem(
                        ItemId: "geometry-critic-machine-snapshot-foreign-weights-critic",
                        Prompt: JsonSerializer.Serialize(new Dictionary<string, object>
                        {
                            ["unit_id"] = DesignConversionRuntimeScaffoldCriticUnit.UnitId,
                            ["source_kind"] = "Figma",
                            ["source_manifest_hash"] = "geometry-critic-snapshot-source-manifest",
                            ["source_identity_hash"] = "geometry-critic-snapshot-source-identity",
                            ["source_structure_hash"] = "geometry-critic-snapshot-source-structure",
                            ["pair_family"] = "visual"
                        }),
                        ChosenResponse: JsonSerializer.Serialize(new Dictionary<string, object>
                        {
                            ["html"] = "<main class=\"geometry-variant-a\">Variant A</main>",
                            ["css"] = ".geometry-variant-a{display:grid;gap:16px;}"
                        }),
                        RejectedResponse: JsonSerializer.Serialize(new Dictionary<string, object>
                        {
                            ["html"] = "<main class=\"geometry-variant-b\">Variant B</main>",
                            ["css"] = ".geometry-variant-b{display:block;}"
                        }))
                ],
                SourceIds: ["geometry-critic-machine-snapshot-source-disjoint-local"]));

        // The preparation must pass: without weights the check would go to another branch of the snapshot.
        Assert.True(training.IsSuccess, training.ErrorMessage);
        Assert.True(training.Value!.RowsTrained > 0);
        return machine;
    }

    // A request to the ordinary entry of the service: two resolutions, as the responsiveness check requires.
    private static DesignConversionInternalEvaluateRequest CreateRequest(
        string id,
        string candidateScene,
        string referenceScene)
        => new(
            JobId: $"{id}-job",
            RequestId: $"{id}-request",
            SourceKind: DesignConversionSourceKind.Figma,
            Html: "<main class=\"screen\"><button>Continue</button></main>",
            Css: ".screen{display:grid;gap:16px;}",
            // The parse of the ACTUAL candidate: this is where the scene is taken from.
            DesignTreePayload: new DesignTreePayload(
                PayloadId: $"{id}-tree",
                Format: "figma-json",
                Content: candidateScene,
                Sha256: $"sha256:{Sha256Text($"{id}-tree")}",
                Metadata: new Dictionary<string, string>()),
            // The parse of the reference layout: it is not a source of geometry.
            OriginalTreePayload: new DesignTreePayload(
                PayloadId: $"{id}-original-tree",
                Format: "figma-json",
                Content: referenceScene,
                Sha256: $"sha256:{Sha256Text($"{id}-original-tree")}",
                Metadata: new Dictionary<string, string>()),
            Screenshots:
            [
                RenderArtifact($"{id}-mobile-shot", 390, 844),
                RenderArtifact($"{id}-desktop-shot", 1440, 900)
            ],
            DesignRenders:
            [
                RenderArtifact($"{id}-mobile-render", 390, 844),
                RenderArtifact($"{id}-desktop-render", 1440, 900)
            ],
            Budget: new DesignConversionBudgetMetadata(
                UserId: "user-redacted",
                Tier: "internal",
                MaxImprovementCandidates: 3,
                MaxRenderQaRuns: 2,
                BudgetUsd: 0.50m,
                Metadata: new Dictionary<string, string>()),
            RenderResolutions:
            [
                new RenderQaResolution("mobile", 390, 844, 1.0),
                new RenderQaResolution("desktop", 1440, 900, 1.0)
            ],
            AiTeacherEvidenceRefs: ["teacher:none"],
            DeterministicEvidenceRefs: new Dictionary<string, string>
            {
                ["fixture"] = "geometry-critic-machine-snapshot"
            },
            Provenance: new Dictionary<string, string>
            {
                ["source"] = "geometry-critic-machine-snapshot-test"
            });

    // The expected rendering for one resolution.
    private static DesignRenderArtifact RenderArtifact(string id, int width, int height)
        => new(
            ArtifactId: id,
            Kind: "design-render",
            Width: width,
            Height: height,
            Uri: $"artifact://geometry-critic-machine-snapshot/{id}.png",
            Sha256: $"sha256:{Sha256Text(id)}",
            Metadata: new Dictionary<string, string>());

    // The fingerprint of a string in lower case: one and the same form on any machine.
    private static string Sha256Text(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // A fake browser: it draws a local image file, without a network and without a real browser.
    private sealed class LocalPngBrowserAdapter : IDesignConversionBrowserProcessAdapter
    {
        public async Task<OperationResult<DesignConversionBrowserCaptureResult>> CaptureScreenshotAsync(
            DesignConversionBrowserCaptureRequest request,
            CancellationToken cancellationToken = default)
        {
            // The physical size of the screenshot, taking the pixel density ratio into account.
            var physicalWidth = (int)Math.Round(
                request.Resolution.Width * request.Resolution.DeviceScaleFactor,
                MidpointRounding.AwayFromZero);
            var physicalHeight = (int)Math.Round(
                request.Resolution.Height * request.Resolution.DeviceScaleFactor,
                MidpointRounding.AwayFromZero);

            // A local rendering to a file: a separate folder for each call so that the calls do not interfere.
            var render = await new DeterministicLocalDesignConversionPngRenderProvider(Path.Combine(
                    Path.GetTempPath(),
                    "llm_mvp_core",
                    "geometry-critic-machine-snapshot",
                    Guid.NewGuid().ToString("N")))
                .RenderAsync(
                    new DesignConversionRenderRequest(
                        RenderRequestId: $"{request.CaptureRequestId}:geometry-critic-png",
                        RequestId: request.RequestId,
                        Html: request.DocumentHtml,
                        Css: "body{margin:0}.geometry-critic-proof{color:#123456;background:#f8fafc}",
                        Resolution: new RenderQaResolution(
                            $"{request.Resolution.ResolutionId}-physical",
                            physicalWidth,
                            physicalHeight,
                            1.0),
                        Metadata: request.Metadata),
                    cancellationToken);

            // The rendering failed: the refusal is passed on as it is, not hidden.
            if (!render.IsSuccess)
                return render.MapError<DesignConversionBrowserCaptureResult>();

            // The fingerprint of the screenshot without the prefix of the fingerprint kind.
            var sha = render.Value!.Image.Sha256["sha256:".Length..];

            // The ready screenshot: it becomes the actual image of the candidate.
            return OperationResult<DesignConversionBrowserCaptureResult>.Ok(
                new DesignConversionBrowserCaptureResult(
                    ScreenshotUri: render.Value.Image.Uri,
                    ScreenshotSha256: sha,
                    ElapsedMs: 8,
                    Metadata: new Dictionary<string, string>
                    {
                        ["browser_adapter_kind"] = "geometry-critic-snapshot-fake-browser-adapter",
                        ["browser_process_boundary"] = "fake_adapter_inspectable_local_png_no_real_browser"
                    },
                    Warnings: []));
        }
    }

    // A fake comparison: it gives the set score and one defect when the check is not passed.
    private sealed class LocalComparisonProvider(double score, bool passed) : IDesignConversionComparisonProvider
    {
        public Task<OperationResult<DesignConversionQaComparisonArtifact>> CompareAsync(
            DesignConversionQaComparisonRequest request,
            CancellationToken cancellationToken = default)
        {
            // The fingerprint of the difference: it identifies the comparison and does not depend on the machine.
            var diffSha = Sha256Text(string.Join(
                "|",
                request.ComparisonRequestId,
                request.Expected.Sha256,
                request.Actual.Sha256,
                score.ToString("0.###", CultureInfo.InvariantCulture),
                passed));

            // The list of defects: it is empty when the check is passed.
            IReadOnlyList<VisualDefect> defects = passed
                ? Array.Empty<VisualDefect>()
                :
                [
                    new VisualDefect(
                        DefectId: $"{request.ComparisonRequestId}:spacing",
                        Category: "spacing",
                        Severity: "minor",
                        Description: "Geometry critic snapshot comparison test defect.",
                        X: 10,
                        Y: 12,
                        Width: 24,
                        Height: 16,
                        EvidenceImageIds: [request.Expected.ImageId, request.Actual.ImageId])
                ];

            // The outcome of the comparison: it is what gives the score and the decision, not the geometry.
            var verdict = new VisualVerdict(
                VerdictId: $"{request.ComparisonRequestId}:geometry-critic-verdict",
                Score: score,
                Defects: defects,
                EvidenceRefs: [$"geometry-critic-comparison:{request.ComparisonRequestId}"],
                Passed: passed);

            // The ready comparison artifact for the critic's input.
            return Task.FromResult(OperationResult<DesignConversionQaComparisonArtifact>.Ok(
                new DesignConversionQaComparisonArtifact(
                    ArtifactId: $"{request.ComparisonRequestId}:geometry-critic-artifact",
                    ComparisonRequestId: request.ComparisonRequestId,
                    Expected: request.Expected,
                    Actual: request.Actual,
                    Verdict: verdict,
                    DiffImageUri: $"artifact://geometry-critic-machine-snapshot/diff/{diffSha}.json",
                    DiffImageSha256: $"sha256:{diffSha}",
                    Metrics: new Dictionary<string, double>
                    {
                        ["visual_distance"] = 1.0 - score
                    },
                    EvidenceRefs: ["geometry-critic-comparison-provider"])));
        }
    }
}
