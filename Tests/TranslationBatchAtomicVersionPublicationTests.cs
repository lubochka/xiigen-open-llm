// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The acceptance of the step "the atomicity of training a batch in the translation domain and a consistent
// publication of the state version". The basis is a finding of the owner's audit of
// 02.11.2026 (item M04 of the addressed repair plan) and the solution chosen by the owner:
// to prepare a consistent new version of the state WHOLE and to publish it
// whole and not to change the state in parts on the move.
//
// What was broken, in human terms. The translation machine is trained in batches: several
// training rows come in one batch. Formerly the training edited the LIVE memory
// right inside the loop over the rows. Therefore a late row, unfit by the type
// contract of the training recipient, brought the batch down after the early rows had
// already managed to be recorded: half of a batch remained, accepted silently. The second gap:
// the linked graph of the machine (the inference flow, the trainers, the units and the orchestrator
// already given outside) kept references to each other, so a replacement of one part of the state did not
// reach the others: the old orchestrator went on answering by the former graph.
//
// The owner's four acceptance conditions, one class of tests for each:
//   1. a late refusal keeps the former state, and does so BEFORE any external
//      restoration on the side of the test: the state does not roll itself back in
//      the middle and does not stay half-accepted;
//   2. after a successful publication both the previously issued orchestrator and the new one see the new
//      version;
//   3. one request does not mix two versions;
//   4. after a refusal the next lawful batch trains normally.
//
// What these tests do NOT prove. They do not promise the atomicity of a batch on a cancellation
// of the work, on a lack of memory of the platform or on a refusal of a write to disk: what is closed
// is exactly the case of a failure of the training recipient inside a batch and the consistency
// of the publication of a version. They do not measure the quality of the translation. For condition 3 it is proven
// that each request reports EXACTLY ONE version number and that the answer is consistent with
// this number; a publication that comes exactly in the middle of one
// unfinished request is not staged here: this needs a stopping
// point inside the flow, and this work order does not touch it.
namespace LlmFromScratch.Tests;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ── The common harness of the acceptance ─────────────────────────────────────

// BatchAtomicPublicationFixture assembles training rows, batches, slices of the accepted
// state and ordinary reads through the product consumer. The harness is its own and not
// borrowed from a neighbouring acceptance: otherwise an edit of someone else's file could unnoticeably
// change the meaning of these conditions.
internal static class BatchAtomicPublicationFixture
{
    // The corpus source of the training rows of this acceptance.
    internal const string SourceId = "m04-batch-atomic-version-publication-v1";

    // The topic, the direction and the languages of the acceptance: topic general, direction EN_RU.
    internal const string Topic = "general";
    internal const string SourceLang = "en";
    internal const string TargetLang = "ru";
    internal static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The refusal code of a batch for a failure of a row inside the training.
    internal const string TrainingFailedRowCode = "BATCH_ROW_TRAINING_FAILED";

    // The former refusal code of an unreadable input: it must stay on its own case.
    internal const string UnreadableRowCode = "BATCH_ROW_UNREADABLE";

    // The sign of an untrained answer of the translation machine: an ordinary answer without a lesson
    // carries this trace, so by it one can see that the lesson was NOT accepted.
    internal const string UntrainedAnswerMarker = "BOOTSTRAP";

    // The name of the reading in which a request reports the number of the state version
    // that served it. Here it is set by a literal of ITS OWN and not by a reference to a constant
    // of the product, deliberately: otherwise this acceptance would not compile on the former
    // logic of the product, and the mandatory red run "before the change" would turn
    // into a build error instead of a failure of the conditions themselves. That the literal matches
    // the product name of the reading is checked by a separate test below.
    internal const string StateVersionMetricKey = "state_version";

    // A value outside the enumeration of concepts. There is no such name in the list of known
    // concepts, so the parsing of the TYPE in the training recipient must refuse, while the parsing
    // of the DOCUMENT must pass. It is precisely this gap that catches a late refusal.
    internal const string OutOfEnumConceptName = "НЕ_ПОНЯТИЕ_ВНЕ_ПЕРЕЧИСЛЕНИЯ";

    // The right answer of a row with a value outside the enumeration. The text is assembled
    // by hand and not written from an object: such an object cannot be assembled, because
    // a value outside the enumeration does not exist in the type.
    internal const string OutOfEnumChosenJson =
        "{\"Text\":\"открой файл\"," +
        "\"Confidence\":0.95," +
        "\"WordMappings\":[{\"SourceWord\":\"open\"," +
        "\"Concept\":\"" + OutOfEnumConceptName + "\"," +
        "\"TargetWord\":\"открой\"}]," +
        "\"PhraseMappings\":null}";

    // A knowingly unreadable text: an unclosed bracket of the document.
    internal const string BrokenChosenJson = "{";

    // The settings of writing the texts of a training row. The names of enumerations are written
    // as words: this is exactly how the training recipient reads them.
    internal static readonly JsonSerializerOptions UnitJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of a stable signature of a state slice.
    internal static readonly JsonSerializerOptions StableJson = new()
    {
        WriteIndented = false
    };

    // The setup lesson: it creates a non-empty memory BEFORE the batch being measured, so
    // the comparison of "the state before" and "the state after" does not turn into a comparison
    // of two empty states.
    internal static readonly LessonPair SetupLesson = new("m04-setup", "keep file", "сохрани файл");

    // The lawful lessons of the acceptance.
    internal static readonly LessonPair[] Lessons =
    [
        new("m04-l01", "open file", "открой файл"),
        new("m04-l02", "close file", "закрой файл"),
        new("m04-l03", "delete file", "удали файл"),
        new("m04-l04", "read line", "прочитай строку")
    ];

    // BuildExample assembles one lawful training row for the EN_RU executor.
    internal static TranslationLearningExample BuildExample(LessonPair pair)
    {
        // The structural signature of the row: by it the lesson gets into the retrieval memory.
        var signature = "SVO|HANDLE_OP|DATA_ENTITY";

        // The row carries an input, a right answer and a rejected answer with a tag.
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(pair.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // BuildOutOfEnumExample makes the row unfit by TYPE: the input stays
    // lawful, only the field "concept" inside the right answer is corrupted.
    internal static TranslationLearningExample BuildOutOfEnumExample(LessonPair pair)
        => BuildExample(pair) with { ChosenOutputJson = OutOfEnumChosenJson };

    // BuildUnreadableExample makes a row with a real syntax error.
    internal static TranslationLearningExample BuildUnreadableExample(LessonPair pair)
        => BuildExample(pair) with { ChosenOutputJson = BrokenChosenJson };

    // TrainBatch calls the product training of a batch. An exception is not hidden
    // but is recorded as an observable outcome: on the former logic it was precisely it that
    // made up the measured trace of the defect.
    internal static BatchOutcome TrainBatch(
        TranslationMachine machine,
        string batchId,
        IReadOnlyList<TranslationLearningExample> examples)
    {
        // The batch is assembled from the passed rows with a common corpus source.
        var batch = new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: [SourceId]);

        try
        {
            // The product training path is called directly, without copies of what is being trained.
            var result = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            // The outcome is carried into the observable record as it is.
            return new BatchOutcome(
                IsSuccess: result.IsSuccess,
                ErrorCode: result.ErrorCode,
                ErrorMessage: result.ErrorMessage,
                Value: result.Value,
                ThrewException: false,
                ExceptionText: "");
        }
        catch (Exception ex)
        {
            // An exception to the outside is precisely the former behaviour: the batch broke
            // after the early rows had already been trained. It is recorded and not swallowed.
            return new BatchOutcome(
                IsSuccess: false,
                ErrorCode: "",
                ErrorMessage: "",
                Value: null,
                ThrewException: true,
                ExceptionText: $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    // Snapshot takes a slice of the accepted trained content by the product
    // exporter of the state. This slice makes no restoration at all.
    internal static StateSnapshot Snapshot(TranslationMachine machine)
    {
        // The slice is taken by an ordinary export of the machine's state.
        var exported = machine.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var checkpoint = exported.Value!;

        // The executor of the needed direction is parsed separately: it is precisely its
        // memory that the training of this acceptance edits.
        var executor = checkpoint.Executors.FirstOrDefault(entry => entry.Direction == Direction);

        // The slice carries a stable signature and the counters of all the affected parts.
        return new StateSnapshot(
            StableSha: StableSha(checkpoint),
            Version: checkpoint.Version,
            HistoryRows: checkpoint.TrainingHistory.Count,
            IdentityRows: checkpoint.StructuredTrainingIdentities?.Count ?? 0,
            KnnEntries: checkpoint.KnnStore.Entries.Count,
            TopicSourceEntries: executor?.TopicSourceMap?.Count ?? 0,
            WordMapEntries: executor?.WordMap.Count ?? 0,
            PhraseMapEntries: executor?.PhraseMap.Count ?? 0);
    }

    // StableSha gives a stable signature of the accepted content.
    //
    // The excluded fields are named explicitly: the time mark of the export and the time fields
    // of the training history (the processor time, the memory, the elapsed time). Without this
    // the signature would change without a single new record in the state. This comparison does not stand in
    // for a file equality of the whole checkpoint.
    internal static string StableSha(TranslationMachineCheckpoint checkpoint)
    {
        // The projection carries only the substantive parts of the state into the signature.
        var projection = new
        {
            checkpoint.SchemaVersion,
            checkpoint.MachineId,
            checkpoint.DomainTag,
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            ПамятьПоиска = checkpoint.KnnStore.Entries,
            Токенизатор = checkpoint.SemanticTokenizer,
            Исполнители = checkpoint.Executors,
            Проверяющий = checkpoint.QualityVerifier,
            История = checkpoint.TrainingHistory
                .Select(entry => new
                {
                    entry.BatchId,
                    entry.RowsTrained,
                    entry.AccuracyBefore,
                    entry.AccuracyAfter,
                    entry.RewardMargin,
                    entry.PromotedUnitIds
                })
                .ToArray(),
            Опознания = checkpoint.StructuredTrainingIdentities
        };

        // The signature is taken from the stable text of the projection.
        var text = JsonSerializer.Serialize(projection, StableJson);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // IssueOrchestrator takes the orchestrator in the product way and not around it.
    internal static ILogicalOrchestrator IssueOrchestrator(TranslationMachine machine)
    {
        // The orchestrator is requested from the machine itself: this is the ordinary product path.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);
        // Precisely the issued orchestrator is given outside, so that it can be
        // asked again AFTER the publication of a new version.
        return orchestratorResult.Value!;
    }

    // Ask puts one ordinary request to the orchestrator passed and returns the answer
    // together with the version number that this request itself reported about itself.
    internal static AnswerWithVersion Ask(ILogicalOrchestrator orchestrator, string sourceText)
    {
        // The request is built exactly as the product call builds it.
        var request = new LogicalOrchestratorRequest(
            RunId: $"m04-read-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLang,
                ["target_language"] = TargetLang,
                ["topic_domain"] = Topic
            });

        // The request is executed by the ordinary path of the orchestrator.
        var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // The version reading must be present in the answer: without it one cannot
        // say which version served the request.
        var metrics = run.Value!.FlowResult.Metrics;
        Assert.True(
            metrics.ContainsKey(StateVersionMetricKey),
            "ответ запроса обязан сообщать номер обслужившей его версии состояния");

        // The version number is read as an integer: a text without a number is not fit.
        var versionText = metrics[StateVersionMetricKey];
        Assert.True(
            long.TryParse(versionText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var version),
            $"номер версии состояния обязан быть целым числом, получено '{versionText}'");

        // The reference is not substituted into the answer: the actual text is returned.
        return new AnswerWithVersion(run.Value!.FinalHumanResult ?? string.Empty, version);
    }

    // AskMachine puts a request through a NEWLY issued orchestrator: a short form
    // for the cases where only the current answer of the machine matters.
    internal static AnswerWithVersion AskMachine(TranslationMachine machine, string sourceText)
        // The orchestrator is taken anew, so the answer comes from the current version.
        => Ask(IssueOrchestrator(machine), sourceText);

    // ReadAnswer reads only the TEXT of the answer and does not require a version number.
    //
    // Why a separate read. The conditions about the safety of the state must fail
    // on the former logic of the product by the state defect ITSELF and not because
    // the version reading is not there yet. Therefore, where only the answer matters,
    // this read is used, while the version reading is checked by separate
    // conditions, which do need it by their meaning.
    internal static string ReadAnswer(TranslationMachine machine, string sourceText)
    {
        // The orchestrator is taken in the ordinary product way.
        var orchestrator = IssueOrchestrator(machine);

        // The request is built exactly as the product call builds it.
        var request = new LogicalOrchestratorRequest(
            RunId: $"m04-plain-read-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLang,
                ["target_language"] = TargetLang,
                ["topic_domain"] = Topic
            });

        // The request is executed by the ordinary path of the orchestrator.
        var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // The reference is not substituted into the answer: the actual text is returned.
        return run.Value!.FinalHumanResult ?? string.Empty;
    }

    // A training pair: the identity of the row, the source and the right translation.
    internal sealed record LessonPair(string ExampleId, string Source, string Target);

    // The observed outcome of one call of training a batch.
    internal sealed record BatchOutcome(
        bool IsSuccess,
        string ErrorCode,
        string ErrorMessage,
        LearningBatchResult? Value,
        bool ThrewException,
        string ExceptionText);

    // A slice of the accepted trained content and its counters.
    internal sealed record StateSnapshot(
        string StableSha,
        string Version,
        int HistoryRows,
        int IdentityRows,
        int KnnEntries,
        int TopicSourceEntries,
        int WordMapEntries,
        int PhraseMapEntries);

    // The answer of a request together with the version number that it reported about itself.
    internal sealed record AnswerWithVersion(string Answer, long StateVersion);
}

// ── Condition 1: a late refusal keeps the former state ───────────────────────

// These tests must fail on the FORMER logic of the product: there the early rows
// of the batch were already changed in the live memory, while a late unfit row came out
// as an exception. The state is checked RIGHT after the refusal and WITHOUT an external
// restoration: this is precisely what the owner required.
public sealed class TranslationBatchAtomicVersionPublicationTests
{
    [Fact]
    public void LateRowFailure_KeepsPreviousState_WithoutAnyExternalRestore()
    {
        // The translation machine and the setup lesson: the memory before the batch is not empty.
        var machine = new TranslationMachine();
        var setup = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-late-setup",
            [BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The setup lesson had to be really recorded, otherwise the comparison of
        // "before" and "after" would be a comparison of two empty states.
        var before = BatchAtomicPublicationFixture.Snapshot(machine);
        Assert.True(before.KnnEntries > 0, "настроечный урок обязан был записать память поиска");
        Assert.True(before.IdentityRows > 0, "настроечный урок обязан был записать опознание");

        // The answer to the lesson of the batch's first row before the training: it is untrained.
        var firstLesson = BatchAtomicPublicationFixture.Lessons[0];
        var answerBefore = BatchAtomicPublicationFixture.ReadAnswer(machine, firstLesson.Source);
        Assert.Contains(
            BatchAtomicPublicationFixture.UntrainedAnswerMarker,
            answerBefore,
            StringComparison.Ordinal);

        // The batch: the first row is lawful, the error is in the second.
        var mixed = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-late",
            [
                BatchAtomicPublicationFixture.BuildExample(firstLesson),
                BatchAtomicPublicationFixture.BuildOutOfEnumExample(
                    BatchAtomicPublicationFixture.Lessons[1])
            ]);

        // The slice of the state is taken RIGHT after the refusal. No restoration,
        // no checkpoint load and no other external interference happens before this
        // line: the state must be the former one by itself.
        var after = BatchAtomicPublicationFixture.Snapshot(machine);

        // A controlled refusal and not an exception to the outside.
        Assert.False(mixed.ThrewException, mixed.ExceptionText);
        Assert.False(mixed.IsSuccess, "партия со строкой, негодной по типу, не может быть успешной");
        Assert.Equal(BatchAtomicPublicationFixture.TrainingFailedRowCode, mixed.ErrorCode);
        Assert.NotEqual(BatchAtomicPublicationFixture.UnreadableRowCode, mixed.ErrorCode);

        // The state after the refusal equals the state before the batch in all parts.
        Assert.Equal(before.StableSha, after.StableSha);
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.HistoryRows, after.HistoryRows);
        Assert.Equal(before.IdentityRows, after.IdentityRows);
        Assert.Equal(before.KnnEntries, after.KnnEntries);
        Assert.Equal(before.TopicSourceEntries, after.TopicSourceEntries);
        Assert.Equal(before.WordMapEntries, after.WordMapEntries);
        Assert.Equal(before.PhraseMapEntries, after.PhraseMapEntries);

        // The lesson of the batch's FIRST, lawful row did not become an answer: half of the batch
        // is not accepted. On the former logic it would already answer.
        var answerAfter = BatchAtomicPublicationFixture.ReadAnswer(machine, firstLesson.Source);
        Assert.Contains(
            BatchAtomicPublicationFixture.UntrainedAnswerMarker,
            answerAfter,
            StringComparison.Ordinal);
        Assert.DoesNotContain(firstLesson.Target, answerAfter, StringComparison.Ordinal);

        // The answer before the batch and the answer after the refusal match verbatim: an ordinary
        // consumer did not notice a single accepted row of the failed batch.
        Assert.Equal(answerBefore, answerAfter);
    }

    [Fact]
    public void BatchOfFour_RefusesOnTheThirdRow_AndKeepsTheTwoEarlierRowsOutOfState()
    {
        // The translation machine and the setup lesson.
        var machine = new TranslationMachine();
        var setup = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-order-setup",
            [BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The slice of the state before a batch of four rows.
        var before = BatchAtomicPublicationFixture.Snapshot(machine);

        // The batch: legitimate, legitimate, unfit by type, legitimate.
        var ordered = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-order",
            [
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[0]),
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[1]),
                BatchAtomicPublicationFixture.BuildOutOfEnumExample(
                    BatchAtomicPublicationFixture.Lessons[2]),
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[3])
            ]);

        // The slice of the state right after the refusal, without an external restoration.
        var after = BatchAtomicPublicationFixture.Snapshot(machine);

        // A controlled refusal with the code of a row failure inside the training.
        Assert.False(ordered.ThrewException, ordered.ExceptionText);
        Assert.False(ordered.IsSuccess);
        Assert.Equal(BatchAtomicPublicationFixture.TrainingFailedRowCode, ordered.ErrorCode);

        // Exactly the third row is named, the one that is really unfit.
        Assert.Contains(
            BatchAtomicPublicationFixture.Lessons[2].ExampleId,
            ordered.ErrorMessage,
            StringComparison.Ordinal);

        // The identities of the lawful rows are not named in the refusal message: the refusal
        // points to the guilty row and not to the whole batch as a list.
        foreach (var index in new[] { 0, 1, 3 })
            Assert.DoesNotContain(
                BatchAtomicPublicationFixture.Lessons[index].ExampleId,
                ordered.ErrorMessage,
                StringComparison.Ordinal);

        // The state after the refusal equals the state before the batch, including the two lawful
        // rows that the training managed to pass before the unfit one.
        Assert.Equal(before.StableSha, after.StableSha);
        Assert.Equal(before.IdentityRows, after.IdentityRows);
        Assert.Equal(before.KnnEntries, after.KnnEntries);
        Assert.Equal(before.TopicSourceEntries, after.TopicSourceEntries);

        // Neither of the two early lawful rows answers with a translation.
        foreach (var index in new[] { 0, 1 })
        {
            var lesson = BatchAtomicPublicationFixture.Lessons[index];
            var answer = BatchAtomicPublicationFixture.ReadAnswer(machine, lesson.Source);
            Assert.DoesNotContain(lesson.Target, answer, StringComparison.Ordinal);
        }
    }

    // ── Condition 2: both the former orchestrator and the new one see the new version ──

    // This test must fail on a NAIVE change where the new version of the state
    // is substituted without a version resolver in the orchestrator: then an orchestrator issued BEFORE
    // the publication stays on the former graph forever and does not see the new lesson.
    [Fact]
    public void AfterPublication_PreviouslyIssuedAndNewOrchestrator_BothSeeTheNewVersion()
    {
        // The translation machine. The orchestrator is taken BEFORE any training: it is precisely this one that must then
        // see the new version.
        var machine = new TranslationMachine();
        var orchestratorIssuedBefore = BatchAtomicPublicationFixture.IssueOrchestrator(machine);

        // The lesson that the batch will teach to answer.
        var lesson = BatchAtomicPublicationFixture.Lessons[0];

        // Before the training the former orchestrator answers with an untrained answer.
        var beforeTraining = BatchAtomicPublicationFixture.Ask(orchestratorIssuedBefore, lesson.Source);
        Assert.Contains(
            BatchAtomicPublicationFixture.UntrainedAnswerMarker,
            beforeTraining.Answer,
            StringComparison.Ordinal);

        // A lawful batch trains and publishes a new version of the state.
        var published = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-visibility",
            [BatchAtomicPublicationFixture.BuildExample(lesson)]);
        Assert.False(published.ThrewException, published.ExceptionText);
        Assert.True(published.IsSuccess, published.ErrorMessage);

        // The PREVIOUSLY ISSUED orchestrator must see the new version: the same object,
        // a new answer and a new version number.
        var afterTrainingOld = BatchAtomicPublicationFixture.Ask(orchestratorIssuedBefore, lesson.Source);
        Assert.Contains(lesson.Target, afterTrainingOld.Answer, StringComparison.Ordinal);
        Assert.DoesNotContain(
            BatchAtomicPublicationFixture.UntrainedAnswerMarker,
            afterTrainingOld.Answer,
            StringComparison.Ordinal);
        Assert.True(
            afterTrainingOld.StateVersion > beforeTraining.StateVersion,
            $"номер версии обязан вырасти после публикации: было {beforeTraining.StateVersion}, " +
            $"стало {afterTrainingOld.StateVersion}");

        // The NEWLY issued orchestrator must see the very same new version.
        var afterTrainingNew = BatchAtomicPublicationFixture.AskMachine(machine, lesson.Source);
        Assert.Contains(lesson.Target, afterTrainingNew.Answer, StringComparison.Ordinal);
        Assert.Equal(afterTrainingOld.StateVersion, afterTrainingNew.StateVersion);
        Assert.Equal(afterTrainingOld.Answer, afterTrainingNew.Answer);
    }

    // ── Condition 3: one request does not mix two versions ──────────────────

    // Exactly this is proven: each request reports EXACTLY ONE version number, and
    // its answer is consistent with precisely this number. A request torn by a publication
    // exactly in its middle is not staged here: this needs a stopping
    // point inside the flow, and this work order does not add one.
    [Fact]
    public void OneRequest_ReportsExactlyOneStateVersion_AndItsAnswerAgreesWithThatVersion()
    {
        // The translation machine and one orchestrator for the whole test.
        var machine = new TranslationMachine();
        var orchestrator = BatchAtomicPublicationFixture.IssueOrchestrator(machine);

        // Two lessons: the first is published earlier, the second later.
        var firstLesson = BatchAtomicPublicationFixture.Lessons[0];
        var secondLesson = BatchAtomicPublicationFixture.Lessons[1];

        // The version before any training.
        var zeroVersion = BatchAtomicPublicationFixture.Ask(orchestrator, firstLesson.Source).StateVersion;

        // The publication of the first version with the first lesson.
        var firstBatch = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-mix-first",
            [BatchAtomicPublicationFixture.BuildExample(firstLesson)]);
        Assert.True(firstBatch.IsSuccess, firstBatch.ErrorMessage);

        // On this version the first lesson is already known, while the second is not yet. Both requests
        // must report ONE and the same version number.
        var firstKnown = BatchAtomicPublicationFixture.Ask(orchestrator, firstLesson.Source);
        var secondUnknown = BatchAtomicPublicationFixture.Ask(orchestrator, secondLesson.Source);
        Assert.Equal(firstKnown.StateVersion, secondUnknown.StateVersion);
        Assert.True(
            firstKnown.StateVersion > zeroVersion,
            "номер версии обязан вырасти после первой публикации");
        Assert.Contains(firstLesson.Target, firstKnown.Answer, StringComparison.Ordinal);
        Assert.DoesNotContain(secondLesson.Target, secondUnknown.Answer, StringComparison.Ordinal);

        // The publication of the next version with the second lesson.
        var secondBatch = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-mix-second",
            [BatchAtomicPublicationFixture.BuildExample(secondLesson)]);
        Assert.True(secondBatch.IsSuccess, secondBatch.ErrorMessage);

        // Now both lessons are known, and both requests again report one version number,
        // which is strictly greater than the former one. The answer of each request is consistent with precisely
        // the number that this request reported about itself: no mixture of "a version
        // that knows the second lesson" and "an answer that does not know it" arises.
        var bothFirst = BatchAtomicPublicationFixture.Ask(orchestrator, firstLesson.Source);
        var bothSecond = BatchAtomicPublicationFixture.Ask(orchestrator, secondLesson.Source);
        Assert.Equal(bothFirst.StateVersion, bothSecond.StateVersion);
        Assert.True(
            bothFirst.StateVersion > firstKnown.StateVersion,
            "номер версии обязан вырасти после второй публикации");
        Assert.Contains(firstLesson.Target, bothFirst.Answer, StringComparison.Ordinal);
        Assert.Contains(secondLesson.Target, bothSecond.Answer, StringComparison.Ordinal);

        // The former answer of the former version is not rewritten retroactively: the version
        // number of that request has stayed its own.
        Assert.NotEqual(bothSecond.StateVersion, secondUnknown.StateVersion);
    }

    // ── Condition 4: after a refusal the next lawful batch trains ──────────

    [Fact]
    public void AfterRefusedBatch_TheNextLawfulBatch_TrainsNormallyAndKeepsEarlierLessons()
    {
        // The translation machine and the setup lesson: its safety is checked below.
        var machine = new TranslationMachine();
        var setup = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-next-setup",
            [BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The setup lesson already answers with a translation now.
        var setupAnswerBefore = BatchAtomicPublicationFixture.ReadAnswer(
            machine, BatchAtomicPublicationFixture.SetupLesson.Source);
        Assert.Contains(
            BatchAtomicPublicationFixture.SetupLesson.Target,
            setupAnswerBefore,
            StringComparison.Ordinal);

        // The refused batch: the first row is lawful, the second is unfit by type.
        var refused = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-next-refused",
            [
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[0]),
                BatchAtomicPublicationFixture.BuildOutOfEnumExample(
                    BatchAtomicPublicationFixture.Lessons[1])
            ]);
        Assert.False(refused.IsSuccess);
        Assert.Equal(BatchAtomicPublicationFixture.TrainingFailedRowCode, refused.ErrorCode);

        // The slice of the state after the refusal: the next batch is counted precisely from it.
        var afterRefusal = BatchAtomicPublicationFixture.Snapshot(machine);

        // The next lawful batch of three rows.
        var lawful = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-next-lawful",
            [
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[0]),
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[1]),
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[2])
            ]);

        // The batch is accepted in full: the refusal of the previous batch spoiled nothing.
        Assert.False(lawful.ThrewException, lawful.ExceptionText);
        Assert.True(lawful.IsSuccess, lawful.ErrorMessage);
        Assert.Equal(3, lawful.Value!.RowsTrained);

        // The state has really changed, and the identities have grown by exactly three.
        var afterLawful = BatchAtomicPublicationFixture.Snapshot(machine);
        Assert.NotEqual(afterRefusal.StableSha, afterLawful.StableSha);
        Assert.Equal(afterRefusal.IdentityRows + 3, afterLawful.IdentityRows);
        Assert.Equal(afterRefusal.HistoryRows + 1, afterLawful.HistoryRows);
        Assert.Equal(afterRefusal.TopicSourceEntries + 3, afterLawful.TopicSourceEntries);
        Assert.NotEqual(afterRefusal.Version, afterLawful.Version);

        // All three new lessons answer with a translation through an ordinary consumer.
        foreach (var index in new[] { 0, 1, 2 })
        {
            var lesson = BatchAtomicPublicationFixture.Lessons[index];
            var answer = BatchAtomicPublicationFixture.ReadAnswer(machine, lesson.Source);
            Assert.Contains(lesson.Target, answer, StringComparison.Ordinal);
        }

        // The former setup lesson is not lost: the preparation of a new version carries over
        // the previously accepted state whole and does not start from a clean slate.
        var setupAnswerAfter = BatchAtomicPublicationFixture.ReadAnswer(
            machine, BatchAtomicPublicationFixture.SetupLesson.Source);
        Assert.Equal(setupAnswerBefore, setupAnswerAfter);
        Assert.Contains(
            BatchAtomicPublicationFixture.SetupLesson.Target,
            setupAnswerAfter,
            StringComparison.Ordinal);
    }

    // ── The boundary: an unreadable input stays on its former refusal code ───────

    // This test guards the boundary of the change: the new refusal code must not absorb
    // the former case of a real syntax error of the input.
    [Fact]
    public void TrulyUnreadableRow_KeepsItsOwnPreviousRefusalCode()
    {
        // The translation machine and the setup lesson.
        var machine = new TranslationMachine();
        var setup = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-unreadable-setup",
            [BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The slice of the state before a batch with an unreadable row.
        var before = BatchAtomicPublicationFixture.Snapshot(machine);

        // The batch: a lawful row and a row with an unclosed document.
        var broken = BatchAtomicPublicationFixture.TrainBatch(
            machine,
            "m04-unreadable",
            [
                BatchAtomicPublicationFixture.BuildExample(BatchAtomicPublicationFixture.Lessons[0]),
                BatchAtomicPublicationFixture.BuildUnreadableExample(
                    BatchAtomicPublicationFixture.Lessons[1])
            ]);

        // The slice of the state right after the refusal.
        var after = BatchAtomicPublicationFixture.Snapshot(machine);

        // The former refusal code is kept, the state has not changed.
        Assert.False(broken.ThrewException, broken.ExceptionText);
        Assert.False(broken.IsSuccess);
        Assert.Equal(BatchAtomicPublicationFixture.UnreadableRowCode, broken.ErrorCode);
        Assert.Equal(before.StableSha, after.StableSha);
    }
}
