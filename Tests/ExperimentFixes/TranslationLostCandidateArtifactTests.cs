// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// What is checked here, in human terms.
//
// This is the section about saving a losing trained candidate: plan one hundred and thirty-nine,
// section R117-03; audit one hundred and thirty-eight, finding F01.
//
// What was wrong, by the code. A publication refusal on a base mismatch in
// 27.TranslationDomain/TranslationMachine.cs said verbatim "the trained candidate
// is saved" (former line 147), while the neighbouring comment in former lines 375-377
// honestly admitted the reverse: "the trained candidate stays in a private copy and simply
// goes out of scope". The private copy of the trained state (former lines
// 281-294) was passed only into the conditional publication in former lines 363-373 and on a
// refusal disappeared together with the call frame. The refusal in former lines 378-380 returned the code
// "the state version changed" without a pointer, a descriptor or a path. That is, the message
// promised a checkpoint that nobody created, and the training already paid for
// was silently lost.
//
// Why the ordinary saving path is unfit here. The ordinary SaveCheckpointAsync calls
// ExportCheckpoint, and that one reads the CURRENT published version. After a lost
// compare-and-swap the current version is the WINNER, so the ordinary path would write
// the winner under the candidate's name. The candidate's record must be built from its
// own version holder and its own private copy of the runtime.
//
// What it became. The candidate is named as a separate quantity before the publication attempt, its actual
// state is assembled by the same clean assembly as the ordinary export and is saved
// as a record with a verifiable pointer. The word "saved" is uttered only after
// the write is confirmed by re-reading the bytes from disk. A refusal of the storage is a separate
// named refusal CANDIDATE_PERSISTENCE_FAILED, and in this case the word "saved" is not
// uttered at all. The losing candidate is not brought into the state that won.
//
// On the red run on the former logic. The former rules below are written as separate
// functions with the prefix Prior: this is a REPRODUCTION of the former defect and not a copy of the new
// rule. Each red check requires two things at once: on the same
// input the former rule gives a WRONG answer, while the current product path gives a right one.
//
// Red in substance, that is, on the former code they were bound to fail:
//   1. "the losing candidate is readable after the refusal": the former code did not create a record
//      at all, there was nothing to read;
//   2. "without a store the refusal says directly that the candidate is NOT saved": the former phrase
//      said "saved" on any path;
//   3. "a storage error gives its own refusal code and does not say 'saved'": the former code
//      had no such refusal and still promised that it was preserved;
//   4. "the record carries the actual state, the base, the winner, the expense and the reason":
//      the former code carried nothing of this.
// The positive controls "a legitimate single publication passes" and "on success no candidate
// record is created" are green both before and after: the former logic let them through too, and
// the change does not break them.
//
// The controlled synchronization point is not a fake writer. A late conflict arises
// only when a foreign publication passes BETWEEN the reading of the base and the compare-and-swap.
// The observation barrier gives this point definitely and not by waiting for a time; the assembly
// of the candidate, the conditional publication and the writing of the candidate go by the real product path.
//
// What these checks do NOT prove, and I do not claim it. First: an early refusal by a
// version number named by the caller is a separate path, it is not checked here and
// does not count as a proof of a late conflict. Second: the path of a flat training batch does not change
// the memory of the units, so in substance there is no candidate record there, and this is checked
// separately as an honest refusal and not as a save. Third: an ordinary product
// consumer of its own concurrent acceptance from the same section of the plan is not created here.
//
// There was no run: the build and the tests are forbidden by the policy in this environment; I did not launch them and
// do not call them green.
public sealed class TranslationLostCandidateArtifactTests
{
    /// <summary>The winner's training pair: it is published and must stay alive.</summary>
    private const string WinnerSource = "Он проверил файл";
    private const string WinnerTarget = "He checked the file";

    /// <summary>The winner's rejected variant: the same sentence in a wrong tense.</summary>
    private const string WinnerRejected = "He checks the file [WRONG: tense]";

    /// <summary>The loser's training pair: it is what the candidate record must preserve.</summary>
    private const string LoserSource = "Он удалил файл";
    private const string LoserTarget = "He deleted the file";

    /// <summary>The loser's rejected variant: the same sentence in a wrong tense.</summary>
    private const string LoserRejected = "He deletes the file [WRONG: tense]";

    // ── The former rules, reproduced to prove the redness ───────────────────────

    /// <summary>
    /// The FORMER phrase of the publication refusal: it asserted that the candidate is preserved on ANY
    /// path, regardless of whether anyone had written even one byte. It is reproduced
    /// here only for comparison.
    /// </summary>
    private static string PriorRefusalSentence()
        => "Публикация отменена: живое состояние не менялось, обученный кандидат сохранён, " +
           "повторное обучение автоматически не запускается."; // A promise without a write.

    /// <summary>
    /// The FORMER behaviour of the storage: no records of losing candidates were created at all,
    /// so their number was always zero. It is reproduced here only for comparison.
    /// </summary>
    private static int PriorPersistedCandidateCount()
        => 0; // The candidate went out of scope and was lost.

    /// <summary>
    /// The FORMER refusal code with any fate of the candidate, including the impossibility of saving it:
    /// a separate refusal of the storage did not exist. It is reproduced only for comparison.
    /// </summary>
    private static string PriorErrorCodeForAnyCandidateFate()
        => "STATE_VERSION_CHANGED_DURING_TRAINING"; // A refusal of the storage was indistinguishable from a refusal of the publication.

    // ── Positive controls: green both before the change and after ───────────────

    [Fact]
    public async Task Lawful_single_publication_still_passes()
    {
        var machine = new TranslationMachine();
        var baseVersion = machine.CurrentStateVersion;

        // One writer without a competitor: the publication must pass as before.
        var published = await machine.TrainStructuredBatchAsync(WinnerBatch("candidate-lawful"));

        Assert.True(published.IsSuccess, published.ErrorMessage);
        Assert.Equal(baseVersion + 1, machine.CurrentStateVersion);

        // The lesson is in place and is read by the product's ordinary road.
        var answer = await AskThroughOrdinaryPath(machine, WinnerSource);
        Assert.Equal(WinnerTarget, answer.FinalHumanResult);
    }

    [Fact]
    public async Task Successful_publication_writes_no_candidate_artifact()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            // A store is assigned, but a successful publication has nothing to write.
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var published = await machine.TrainStructuredBatchAsync(WinnerBatch("candidate-no-artifact"));

            Assert.True(published.IsSuccess, published.ErrorMessage);
            // Not a single record of a loser: a record appears only on the fact of a refusal.
            Assert.Empty(Directory.GetFiles(directory, "lost-candidate-*.json"));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Red case 1: the losing candidate is readable after the refusal ────────────

    [Fact]
    public async Task Losing_candidate_is_persisted_and_restorable_while_prior_code_only_promised_it()
    {
        // The former rule: there were no records, while the phrase promised that it was preserved.
        Assert.Equal(0, PriorPersistedCandidateCount());
        Assert.Contains("обученный кандидат сохранён", PriorRefusalSentence());

        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            // A late conflict: the winner is published exactly between the reading of the base
            // by the loser and its compare-and-swap.
            var refused = await TrainLosingLate(machine);

            // The publication is refused, but now the refusal carries a verifiable pointer.
            Assert.False(refused.IsSuccess);
            Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", refused.ErrorCode);
            Assert.Contains("Обученный кандидат сохранён и доступен для чтения", refused.ErrorMessage);

            // The record really lies on disk and is not promised by a word.
            var files = Directory.GetFiles(directory, "lost-candidate-*.json");
            Assert.Single(files);
            // The pointer in the message leads precisely to this file. The name of the file is compared and not the whole
            // path string: a temporary directory can have several equivalent spellings.
            Assert.Contains(Path.GetFileName(files[0]), refused.ErrorMessage);

            // The current rule against the former one on the same input: the number of records is no longer zero.
            Assert.NotEqual(PriorPersistedCandidateCount(), files.Length);

            // The losing candidate is read by a NEW machine and answers with its own lesson.
            var artifact = ReadArtifact(files[0]);
            var restored = new TranslationMachine();
            var imported = restored.ImportCheckpoint(artifact.CandidateCheckpoint);
            Assert.True(imported.IsSuccess, imported.ErrorMessage);

            var restoredAnswer = await AskThroughOrdinaryPath(restored, LoserSource);
            Assert.Equal(LoserTarget, restoredAnswer.FinalHumanResult);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Red case 2: without a store the refusal does not promise preservation ────────────

    [Fact]
    public async Task Refusal_without_a_store_says_not_saved_instead_of_promising_a_checkpoint()
    {
        // The former phrase promised preservation even when there was nothing to save with.
        Assert.Contains("обученный кандидат сохранён", PriorRefusalSentence());

        var machine = new TranslationMachine(); // The store is deliberately not assigned.

        var refused = await TrainLosingLate(machine);

        Assert.False(refused.IsSuccess);
        Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", refused.ErrorCode);
        // The current rule says directly: the candidate is NOT saved, and why.
        Assert.Contains("Обученный кандидат НЕ сохранён", refused.ErrorMessage);
        Assert.Contains("хранилище записей проигравших кандидатов не назначено", refused.ErrorMessage);
        // The former promise is no longer in the message in any form.
        Assert.DoesNotContain("кандидат сохранён, повторное обучение", refused.ErrorMessage);
    }

    // ── Red case 3: a storage error has its own named refusal ────────────

    [Fact]
    public async Task Storage_failure_returns_candidate_persistence_failed_and_never_claims_saved()
    {
        // The former refusal code was one and the same with any fate of the candidate.
        Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", PriorErrorCodeForAnyCandidateFate());

        // A real and not a fake storage error: the path of the directory is occupied by a FILE,
        // so the directory cannot be created, and the real store refuses by itself.
        var occupiedPath = Path.Combine(Path.GetTempPath(), "lost-candidate-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(occupiedPath, "этот путь занят файлом, а не каталогом");
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(occupiedPath)).IsSuccess);

            // The zero is named LONG: the state version number is read by the machine's public property, and
            // that one gives a long integer. Without this the type inference would take an ordinary integer from the literal, and
            // an assignment of a long number to it would not compile.
            var winnerVersionBefore = 0L; // The number of the winning version before the refused writer.
            var refused = await TrainLosingLate(machine, afterWinner: () => winnerVersionBefore = machine.CurrentStateVersion);

            // A separate named refusal, different from the publication refusal.
            Assert.False(refused.IsSuccess);
            Assert.Equal("CANDIDATE_PERSISTENCE_FAILED", refused.ErrorCode);
            Assert.NotEqual(PriorErrorCodeForAnyCandidateFate(), refused.ErrorCode);

            // The word "saved" is not uttered, and the reason is named.
            Assert.Contains("Обученный кандидат НЕ сохранён", refused.ErrorMessage);
            Assert.DoesNotContain("Обученный кандидат сохранён и доступен", refused.ErrorMessage);

            // The live state is intact: the winner is in place, the version was not shifted by the refusal.
            Assert.Equal(winnerVersionBefore, machine.CurrentStateVersion);
            var answer = await AskThroughOrdinaryPath(machine, WinnerSource);
            Assert.Equal(WinnerTarget, answer.FinalHumanResult);
        }
        finally
        {
            if (File.Exists(occupiedPath)) File.Delete(occupiedPath);
        }
    }

    // ── Red case 4: the record carries the actual state and all the circumstances ───

    [Fact]
    public async Task Artifact_carries_actual_state_base_winner_cost_and_refusal_reason()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var baseVersion = machine.CurrentStateVersion;
            long casWinner = 0;
            string? thirdState = null;
            var refused = await TrainLosingLate(machine, afterWinner: () =>
            {
                casWinner = machine.CurrentStateVersion;
                machine.AfterConditionalPublishConflictBarrier = observed =>
                {
                    machine.AfterConditionalPublishConflictBarrier = null;
                    Assert.Equal(casWinner, observed);
                    // C is published AFTER the actual CAS of A, before the message/artifact of A is created. Train C=0.
                    Assert.True(machine.ImportCheckpoint(machine.ExportCheckpoint().Value!).IsSuccess);
                    thirdState = TranslationAtomicJsonWriter.CanonicalStateIdentity(machine.ExportCheckpoint().Value!);
                };
            });
            Assert.False(refused.IsSuccess);

            var artifact = ReadArtifact(Directory.GetFiles(directory, "lost-candidate-*.json")[0]);

            // The base and the winner are named by numbers and not by the words "something has changed". Here
            // there IS a winner, so its field is filled; it happens to be empty only when
            // there was no winner at all, on the cancellation path.
            Assert.Equal(baseVersion, artifact.BaseStateVersionNumber);
            Assert.NotNull(artifact.WinningStateVersionNumber);
            Assert.Equal(casWinner, artifact.WinningStateVersionNumber!.Value);
            Assert.Equal(casWinner + 1, machine.CurrentStateVersion);
            Assert.Contains($"CAS наблюдал опубликованную версию номер {casWinner}.", artifact.RefusalReason);
            Assert.Equal(thirdState, TranslationAtomicJsonWriter.CanonicalStateIdentity(machine.ExportCheckpoint().Value!));
            Assert.NotEqual(artifact.BaseStateVersionNumber, artifact.WinningStateVersionNumber!.Value);

            // The batch, the provenance and the reason of the refusal are in place.
            Assert.Equal("candidate-loser", artifact.CandidateBatchId);
            Assert.NotEmpty(artifact.LineageExampleIdentities);
            Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", artifact.RefusalErrorCode);
            Assert.Contains("Публикация отменена", artifact.RefusalReason);

            // The expense already paid is named by a number and not by a flag "there was training".
            Assert.True(artifact.Cost.RowsTrained > 0);

            // The ACTUAL state and not a journal of lessons: the trained memory is non-empty and carries
            // precisely the loser's lesson.
            Assert.NotNull(artifact.CandidateCheckpoint);
            Assert.Contains(
                artifact.CandidateCheckpoint.StructuredTrainingIdentities,
                identity => string.Equals(identity.BatchId, "candidate-loser", StringComparison.Ordinal));

            // The live state that won does NOT contain the loser's lesson: the candidate is not
            // brought into the winner.
            var live = machine.ExportCheckpoint();
            Assert.True(live.IsSuccess, live.ErrorMessage);
            Assert.DoesNotContain(
                live.Value!.StructuredTrainingIdentities,
                identity => string.Equals(identity.BatchId, "candidate-loser", StringComparison.Ordinal));
            Assert.Contains(
                live.Value!.StructuredTrainingIdentities,
                identity => string.Equals(identity.BatchId, "candidate-winner", StringComparison.Ordinal));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Red case 5: the comparison of the restored state without the export time ─

    [Fact]
    public async Task Restored_state_parity_ignores_export_time_and_reading_the_artifact_starts_no_training()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var refused = await TrainLosingLate(machine);
            Assert.False(refused.IsSuccess);

            var liveVersionAfterRefusal = machine.CurrentStateVersion;
            var artifact = ReadArtifact(Directory.GetFiles(directory, "lost-candidate-*.json")[0]);

            // The identity of the state in the record is computed WITHOUT the export time.
            Assert.Equal(
                TranslationAtomicJsonWriter.CanonicalStateIdentity(artifact.CandidateCheckpoint),
                artifact.CandidateStateIdentity);

            // The restored state matches the candidate in its canonical composition,
            // although its export time is new.
            var restored = new TranslationMachine();
            Assert.True(restored.ImportCheckpoint(artifact.CandidateCheckpoint).IsSuccess);
            var restoredExport = restored.ExportCheckpoint();
            Assert.True(restoredExport.IsSuccess, restoredExport.ErrorMessage);
            Assert.NotEqual(artifact.CandidateCheckpoint.ExportedAtUtc, restoredExport.Value!.ExportedAtUtc);
            Assert.Equal(
                artifact.CandidateStateIdentity,
                TranslationAtomicJsonWriter.CanonicalStateIdentity(restoredExport.Value!));

            // Reading the record does not launch training: neither the version nor the history of the live machine
            // shifted from the reading itself.
            Assert.Equal(liveVersionAfterRefusal, machine.CurrentStateVersion);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Separately: the flat training path does not create a false candidate record ─────

    [Fact]
    public async Task Flat_training_path_never_writes_a_candidate_artifact()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var baseVersion = machine.CurrentStateVersion;

            // The flat training path does not change the memory of the units: the runtime stays the same live
            // object. So writing a "candidate checkpoint" here would be a lie about
            // the data: it would contain the state of the WINNER under the candidate's name.
            var flat = await machine.TrainBatchAsync(new LearningBatch<TranslationDomain>(
                BatchId: "flat-batch",
                DomainTag: TranslationMachine.DomainTag,
                TrainingItems: [new LearningTrainingItem("i1", "Переведи", LoserTarget, LoserRejected)],
                SourceIds: ["simulation"]));

            // This path does not create a single candidate record either on success or on a refusal.
            Assert.Empty(Directory.GetFiles(directory, "lost-candidate-*.json"));

            // The version is moved only by a legitimate publication; a refusal does not move it.
            if (flat.IsSuccess)
                Assert.Equal(baseVersion + 1, machine.CurrentStateVersion);
            else
                Assert.Equal(baseVersion, machine.CurrentStateVersion);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>
    /// TrainLosingLate creates a LATE conflict by the real product path: the losing
    /// writer reads the base, trains its own private copy, and exactly before its conditional
    /// publication the winner is published through the observation barrier. There is no fake writer
    /// here: both publications go by the ordinary product training method.
    /// </summary>
    private static Task<OperationResult<LearningBatchResult>> TrainLosingLate(
        TranslationMachine machine,
        Action? afterWinner = null)
    {
        // The barrier is a one-time one: it is removed BEFORE the winner is published, otherwise the publication
        // of the winner would enter the same point again and cause an endless repeat.
        machine.BeforeConditionalPublishBarrier = () =>
        {
            machine.BeforeConditionalPublishBarrier = null; // The one-time nature of the barrier.

            // The winner is published by the ordinary product method. The method completes without
            // a real wait, so getting the result synchronously is safe here.
            var winner = machine.TrainStructuredBatchAsync(WinnerBatch("candidate-winner"))
                .GetAwaiter().GetResult();
            Assert.True(winner.IsSuccess, winner.ErrorMessage);

            afterWinner?.Invoke(); // An observation of the state right after the winner.
        };

        // The losing writer: the condition on the version is not named, so there is no early
        // refusal and the conflict happens precisely on the compare-and-swap.
        return machine.TrainStructuredBatchAsync(LoserBatch("candidate-loser"));
    }

    /// <summary>Reads the saved candidate record by the same common text rule.</summary>
    private static TranslationLostCandidateArtifact ReadArtifact(string path)
    {
        var json = File.ReadAllText(path); // The actual bytes of the record from disk.
        var artifact = JsonSerializer.Deserialize<TranslationLostCandidateArtifact>(
            json, TranslationCheckpointJsonOptions.Standard); // One rule of reading and writing.
        Assert.NotNull(artifact);
        return artifact!;
    }

    /// <summary>
    /// BatchOf assembles a batch by the real product constructor. The rejected variant
    /// is passed explicitly: it must be a real near miss of the same sentence and
    /// not a mechanical addition to the right answer.
    /// </summary>
    private static TranslationLearningBatch BatchOf(
        string batchId,
        string source,
        string target,
        string rejected)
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
                    Rejected: rejected,
                    ValidationOutcome: "train_ready",
                    ValidationErrors: [],
                    VerifiedRuleTags: ["TENSE_PAST"])
            ],
            signatureMode: TranslationSignatureMode.ExactPair);

    /// <summary>The winner's batch under one name, so that the calls read shorter.</summary>
    private static TranslationLearningBatch WinnerBatch(string batchId)
        => BatchOf(batchId, WinnerSource, WinnerTarget, WinnerRejected);

    /// <summary>The loser's batch under one name, so that the calls read shorter.</summary>
    private static TranslationLearningBatch LoserBatch(string batchId)
        => BatchOf(batchId, LoserSource, LoserTarget, LoserRejected);

    /// <summary>
    /// AskThroughOrdinaryPath asks the machine through its own orchestrator: it is precisely
    /// the state being checked that answers and not a separate, newly trained object.
    /// </summary>
    private static async Task<LogicalOrchestratorResult> AskThroughOrdinaryPath(
        TranslationMachine machine,
        string userRequest)
    {
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        var answer = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: "lost-candidate-" + Guid.NewGuid().ToString("N"),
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

    /// <summary>Creates a separate temporary directory of records for one check.</summary>
    private static string NewTemporaryDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "lost-candidate-tests-" + Guid.NewGuid().ToString("N")); // A unique name per check.
        Directory.CreateDirectory(directory);                        // The directory is created in advance.
        return directory;                                            // The path is returned to the calling check.
    }

    /// <summary>Removes the temporary directory after the check without bringing it down when the cleaning is refused.</summary>
    private static void DeleteDirectory(string directory)
    {
        try { Directory.Delete(directory, recursive: true); } // The ordinary cleaning of a temporary directory.
        catch (IOException) { }                               // A file in use must not bring the check down.
        catch (UnauthorizedAccessException) { }               // A refusal of access does not bring the check down either.
    }
}
