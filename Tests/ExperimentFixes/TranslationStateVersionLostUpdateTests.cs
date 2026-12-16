// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

// What is checked here, in human terms.
//
// The most dangerous finding of the audit by its consequences: it loses already done work SILENTLY.
//
// What was wrong. Publishing a new version of the state was a blind replacement of a reference.
// The consistency of each SEPARATE publication was preserved (a reader never saw
// a half-ready graph), but this did not prevent a lost update. Two writers read version
// seven; each prepared its own version eight; each published it consistently. The result
// of the first writer disappeared without a trace and without a refusal. An atomic replacement of a reference
// by itself does not save from a lost update.
//
// The second half of the finding is separate. The accuracy measured on ONE version was written over
// the freshest one. The argument was reasonable (not to throw back a publication that went through during
// the measurement), but the consequence is worse than the disease: the number was attributed to a version that nobody measured.
//
// What it became. The publication is conditional on the base that was read: it happens only if the version is still
// the one from which the writer prepared the change. Otherwise there is a refusal that names both versions, the live
// state does not change, and a repeated training is NOT launched automatically: this is a separate
// decision of the caller. The record of a measurement is bound to the version that was measured.
//
// A correction of 3 November 2026 (the repair section R117-03). Formerly here and in the refusal itself stood
// "the trained candidate is saved". This was a promise without a write: the private copy of the trained
// state simply went out of scope. Now the fate of the candidate is named by a separate
// phrase and only upon the fact of a confirmed write; saving the candidate that lost and its
// restoration are checked in TranslationLostCandidateArtifactTests.cs. These four tests
// prove the refusal of the publication and that the live state is unchanged, but they do NOT prove that the candidate
// is kept safe.
//
// The negative checks go through the REAL publication mechanism. There is no fake seam here: the version
// number is read from a public property of the machine, and the condition on the version is an ordinary optional argument
// of the product training and evaluation methods that any caller can use and not
// only a test. Otherwise the test would prove only itself.
//
// There was no run: direct build and test run commands are forbidden by the project's permission
// policy, and I did not bypass the ban with an intermediary shell.
public sealed class TranslationStateVersionLostUpdateTests
{
    // Enumerations in the training examples are written as words, as the product constructor writes them.
    private static readonly JsonSerializerOptions JsonOptions =
        new() { Converters = { new JsonStringEnumConverter() } };

    // The training row by which an ordinary reader answers afterwards.
    private const string FirstWriterSource = "Он проверил файл";
    private const string FirstWriterTarget = "He checked the file";

    // ── Test 1: two writers from one version ──────────────────────────────

    [Fact]
    public async Task SecondWriterFromTheSameVersion_IsRefusedAndTheFirstWritersWorkSurvives()
    {
        var machine = new TranslationMachine();

        // Both writers read ONE and the same version of the state.
        var sharedBaseVersion = machine.CurrentStateVersion;

        // The first writer publishes its version: it manages to be first.
        var firstWriter = await machine.TrainStructuredBatchAsync(
            BatchOf("lost-update-first", FirstWriterSource, FirstWriterTarget),
            expectedStateVersion: sharedBaseVersion);
        Assert.True(firstWriter.IsSuccess, firstWriter.ErrorMessage);

        // The version has moved ahead by exactly one publication.
        Assert.Equal(sharedBaseVersion + 1, machine.CurrentStateVersion);

        // The second writer prepared its work from THE SAME version it had read and publishes it later.
        var secondWriter = await machine.TrainStructuredBatchAsync(
            BatchOf("lost-update-second", "Он удалил файл", "He deleted the file"),
            expectedStateVersion: sharedBaseVersion);

        // A refusal and not a silent overwriting of the first one's work.
        Assert.False(secondWriter.IsSuccess);
        Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", secondWriter.ErrorCode);
        // The reason names BOTH versions: the base that was read and the one that is published now.
        Assert.Contains(sharedBaseVersion.ToString(), secondWriter.ErrorMessage);
        Assert.Contains((sharedBaseVersion + 1).ToString(), secondWriter.ErrorMessage);

        // The work of the first writer is INTACT and is read by an ORDINARY reader and not by a check of the state.
        var answer = await AskThroughOrdinaryPath(machine, FirstWriterSource);
        Assert.Equal(FirstWriterTarget, answer.FinalHumanResult);
        // The version did not move with the refusal of the second writer: there was no publication.
        Assert.Equal(sharedBaseVersion + 1, machine.CurrentStateVersion);
    }

    // ── Test 2: a measurement is not attributed to another version ──────────────────

    [Fact]
    public async Task MeasurementTakenForOneVersion_IsNotRecordedAgainstAnotherVersion()
    {
        var machine = new TranslationMachine();

        // The caller is going to measure a SPECIFIC version and remembers its number.
        var versionToMeasure = machine.CurrentStateVersion;

        // Between the decision to measure and the measurement itself someone else's publication goes through.
        var publication = await machine.TrainStructuredBatchAsync(
            BatchOf("measure-shift", FirstWriterSource, FirstWriterTarget));
        Assert.True(publication.IsSuccess, publication.ErrorMessage);
        Assert.NotEqual(versionToMeasure, machine.CurrentStateVersion);

        // A measurement of the version that was going to be measured is no longer possible.
        //
        // Why the measurement WITH A VERSION is named here and not the ordinary one. This test was written
        // against the former form, where the version number was accepted by the very member of the trainable machine's
        // contract as a third optional argument. The product removed that form deliberately: a method with an extra
        // argument does NOT implement the interface member, and because of this the translation domain stopped
        // building. Therefore the contract member has stayed with exactly two arguments, and the measurement with
        // a named version has received a name of its own. Not one of the expectations below is touched:
        // the same refusal, the same reason code and the same two version numbers in the message are checked.
        var evaluation = await machine.EvaluateAtVersionAsync(
            new LearningEvaluationSet<TranslationDomain>(
                EvaluationId: "measure-shift-eval",
                DomainTag: TranslationMachine.DomainTag,
                EvaluationItems: [new LearningEvaluationItem("i1", FirstWriterSource, FirstWriterTarget)]),
            expectedStateVersion: versionToMeasure);

        // A refusal that names BOTH identities of the version and not a number attributed to the wrong state.
        Assert.False(evaluation.IsSuccess);
        Assert.Equal("MEASURED_STATE_VERSION_CHANGED", evaluation.ErrorCode);
        Assert.Contains(versionToMeasure.ToString(), evaluation.ErrorMessage);
        Assert.Contains(machine.CurrentStateVersion.ToString(), evaluation.ErrorMessage);
    }

    // ── Test 3: on a refusal the live state is intact and there was no new training ──
    // That the candidate itself is kept safe is not proven by this test: it is checked by the write
    // of the candidate that lost in TranslationLostCandidateArtifactTests.cs.

    [Fact]
    public async Task WhenPublicationIsRefused_LiveStateIsUntouchedAndNoRetrainingHappens()
    {
        var machine = new TranslationMachine();
        var baseVersion = machine.CurrentStateVersion;

        // One legitimate publication: it is with it that the state will be compared.
        var accepted = await machine.TrainStructuredBatchAsync(
            BatchOf("refusal-base", FirstWriterSource, FirstWriterTarget));
        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);

        // The fingerprint of the live state AFTER the legitimate publication.
        var before = machine.ExportCheckpoint();
        Assert.True(before.IsSuccess, before.ErrorMessage);
        var fingerprintBefore = Fingerprint(before.Value!);

        // The refused attempt: the condition on the version no longer holds.
        var refused = await machine.TrainStructuredBatchAsync(
            BatchOf("refusal-attempt", "Он удалил файл", "He deleted the file"),
            expectedStateVersion: baseVersion);
        Assert.False(refused.IsSuccess);
        Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", refused.ErrorCode);

        // The live state is the same as a whole: there is not one lesson of the refused batch in it.
        var after = machine.ExportCheckpoint();
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.Equal(fingerprintBefore, Fingerprint(after.Value!));

        // There was no repeated training: the training history has not grown, the version number has not moved.
        Assert.Single(after.Value!.TrainingHistory);
        Assert.Equal(baseVersion + 1, machine.CurrentStateVersion);

        // The lesson of the legitimate publication is still read by an ordinary reader.
        var answer = await AskThroughOrdinaryPath(machine, FirstWriterSource);
        Assert.Equal(FirstWriterTarget, answer.FinalHumanResult);
    }

    // ── Test 4: a legitimate single publication passes (green before and after) ─

    [Fact]
    public async Task LawfulSinglePublication_StillPasses()
    {
        var machine = new TranslationMachine();
        var baseVersion = machine.CurrentStateVersion;

        // One writer, the named condition on the version holds.
        var published = await machine.TrainStructuredBatchAsync(
            BatchOf("lawful-single", FirstWriterSource, FirstWriterTarget),
            expectedStateVersion: baseVersion);

        Assert.True(published.IsSuccess, published.ErrorMessage);
        // The version has grown by exactly one publication.
        Assert.Equal(baseVersion + 1, machine.CurrentStateVersion);
        // The lesson is in place and is read by the ordinary way.
        var answer = await AskThroughOrdinaryPath(machine, FirstWriterSource);
        Assert.Equal(FirstWriterTarget, answer.FinalHumanResult);
        // The former call without a condition on the version passes too: the contract is not broken.
        var withoutCondition = await machine.TrainStructuredBatchAsync(
            BatchOf("lawful-no-condition", "Он открыл файл", "He opened the file"));
        Assert.True(withoutCondition.IsSuccess, withoutCondition.ErrorMessage);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // BatchOf assembles a batch by the real product constructor from one ready pair.
    private static TranslationLearningBatch BatchOf(string batchId, string source, string target)
        => TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            batchId,
            [
                new TranslationTrainReadyPair(
                    Id: batchId + "-p01",
                    Source: "simulation",
                    Direction: "RU_EN",
                    PairFamily: "tense",
                    Prompt: "Переведи",
                    ASide: source,
                    Chosen: target,
                    Rejected: target.Replace("checked", "checks") + " [WRONG: tense]",
                    ValidationOutcome: "train_ready",
                    ValidationErrors: [],
                    VerifiedRuleTags: ["TENSE_PAST"])
            ],
            signatureMode: TranslationSignatureMode.ExactPair);

    // AskThroughOrdinaryPath asks the machine through its own orchestrator: it is precisely
    // the state under check that answers and not a separate newly trained object.
    private static async Task<LogicalOrchestratorResult> AskThroughOrdinaryPath(
        TranslationMachine machine,
        string userRequest)
    {
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        var answer = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: "lost-update-" + Guid.NewGuid().ToString("N"),
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: userRequest,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "ru",
                ["target_language"] = "en",
                ["topic_domain"] = "general"
            }));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        return answer.Value!;
    }

    // Fingerprint takes the fingerprint of the whole state; the time of writing the file is excluded deliberately:
    // it is the wall clock and not a trained state.
    private static string Fingerprint(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(
            checkpoint with { ExportedAtUtc = DateTimeOffset.UnixEpoch },
            JsonOptions);
}
