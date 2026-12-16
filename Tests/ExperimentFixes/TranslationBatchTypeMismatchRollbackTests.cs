// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "a training batch is applied whole or not at all".
// The basis is experiment one hundred and six, candidate two: the case "one legitimate row
// plus one with a value outside the enumeration in one batch" stayed unmeasured.
//
// What is checked here, in human terms. The translation machine learns by batches: several
// training rows come in one batch, each carries an input and the right
// answer as JSON text (JavaScript Object Notation, a text format of writing
// data). Before the training the machine makes a pre-pass and checks that the texts
// are READABLE as a document at all. But the recipient of the training reads from this
// document not simply a text but a typed contract: for the field "concept" only
// a list of known values is permitted. A row that parses as a document
// but carries a value outside this list in the field "concept" passes the pre-pass and
// crashes already INSIDE the training loop, while the rows before it are by that moment already
// trained. A partial memory is left, although the pre-pass's own comment
// says directly: a lesson must not be applied either partially or whole.
//
// The solution chosen by the architect: not to repeat the parsing of types in the machine and not
// to add a check hook to the recipient's contract, but to take a snapshot of the trained
// state before the first trainable row of the batch and to roll back to it on any
// failure inside the training, returning a REFUSAL and not an exception. The refusal carries the identity
// of the row and the real reason of the original failure under its own code, distinguishable from the code
// of an unreadable input.
//
// Two classes of checks in this file:
//   this class is the NEW behaviour. On the unchanged product code it must
//     fail on the values (an exception instead of a refusal, a changed memory);
//   the class of control checks next to it is the POSITIVE and regression control.
//     It must be green both before the change and after it, so it is not a proof
//     of the new behaviour and does not claim to be one.
//
// What these checks do NOT prove. They do not promise the atomicity of a batch on
// a cancellation, with a shortage of the platform's memory or with a refusal of a write to disk: exactly
// the case of a failure of the training recipient inside the batch loop is closed. They do not check
// the quality of translation and say nothing about the training metrics. The rollback
// restores the SET of identities of training rows, but the order of their addition in
// the live list becomes sorted after the rollback; this does not affect the behaviour,
// because the list is read only by a search for a match, and the signature
// is compared between two exports, which are both sorted.
namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using LlmFromScratch.Tests.ExperimentFixes;
using TranslationDomain;

// ── The common harness of both classes of checks ─────────────────────────────────────

// TranslationBatchRollbackFixture assembles training rows, batches, snapshots
// of the state and ordinary readings through the product flow. It is moved out separately so that
// the class of the new behaviour and the class of the control use ONE harness and not
// one check gets its own, more convenient version of the data.
internal static class TranslationBatchRollbackFixture
{
    // The corpus source of the training rows of this acceptance.
    internal const string SourceId = "p106-candidate-2-batch-rollback-v1";

    // The topic, the direction and the languages of the acceptance: topic general, direction EN_RU.
    internal const string Topic = "general";
    internal const string SourceLang = "en";
    internal const string TargetLang = "ru";
    internal static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The former refusal code of an unreadable input: it must stay on its own case.
    internal const string UnreadableRowCode = "BATCH_ROW_UNREADABLE";

    // The new refusal code of a failure inside the training of a batch: it differs from the former one.
    internal const string TrainingFailedRowCode = "BATCH_ROW_TRAINING_FAILED";

    // The identity of the row with a value outside the enumeration.
    internal const string OutOfEnumExampleId = "p106-out-of-enum";

    // The identity of the row with a real syntax error.
    internal const string UnreadableExampleId = "p106-unreadable";

    // A knowingly unreadable text: an unclosed bracket of the document.
    internal const string BrokenChosenJson = "{";

    // A value outside the enumeration of concepts. There is no such name in the list of known
    // concepts, so the parsing of the TYPE must refuse, while the parsing of the DOCUMENT must
    // pass. It is precisely this gap that is the defect being measured.
    internal const string OutOfEnumConceptName = "НЕ_ПОНЯТИЕ_ВНЕ_ПЕРЕЧИСЛЕНИЯ";

    // The right answer of the row with a value outside the enumeration. The text is assembled
    // by hand and not written from an object: such an object cannot be assembled, because a value
    // outside the enumeration does not exist in the type.
    internal const string OutOfEnumChosenJson =
        "{\"Text\":\"открой файл\"," +
        "\"Confidence\":0.95," +
        "\"WordMappings\":[{\"SourceWord\":\"open\"," +
        "\"Concept\":\"" + OutOfEnumConceptName + "\"," +
        "\"TargetWord\":\"открой\"}]," +
        "\"PhraseMappings\":null}";

    // The setup lesson: it creates a non-empty memory BEFORE the batch being measured,
    // so the comparison "the memory before" and "the memory after" does not turn
    // into a trivial comparison of two empty states.
    internal static readonly LessonPair SetupLesson = new("p106-setup", "keep", "сохрани");

    // Eight legitimate lessons: the dose of the batch named by the work order for measuring the cost.
    internal static readonly LessonPair[] EightLessons =
    [
        new("p106-l01", "open file", "открой файл"),
        new("p106-l02", "close file", "закрой файл"),
        new("p106-l03", "save file", "сохрани файл"),
        new("p106-l04", "delete file", "удали файл"),
        new("p106-l05", "read line", "прочитай строку"),
        new("p106-l06", "write line", "запиши строку"),
        new("p106-l07", "start thread", "запусти поток"),
        new("p106-l08", "stop thread", "останови поток")
    ];

    // The settings of writing the training texts: without indentation, with an encoder
    // safe for Cyrillic and with string values of enumerations.
    internal static readonly JsonSerializerOptions UnitJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of the stable signature of the state: without indentation, so that the signature
    // does not depend on line breaks.
    internal static readonly JsonSerializerOptions StableJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // Building a legitimate training row of the subject domain.
    internal static TranslationLearningExample BuildExample(LessonPair pair)
    {
        // The signature is taken from the real tokenizer and not made up.
        var signature = new TranslationSemanticTokenizer().Tokenize(pair.Source, SourceLang).Signature;

        // The row is assembled exactly in the form of a training record of the subject domain.
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(pair.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // A row with a value outside the enumeration: the input stays legitimate, only the
    // field "concept" inside the right answer is corrupted.
    internal static TranslationLearningExample BuildOutOfEnumExample(LessonPair pair)
        => BuildExample(pair) with { ExampleId = OutOfEnumExampleId, ChosenOutputJson = OutOfEnumChosenJson };

    // A row with a real syntax error: the document is not closed.
    internal static TranslationLearningExample BuildUnreadableExample(LessonPair pair)
        => BuildExample(pair) with { ExampleId = UnreadableExampleId, ChosenOutputJson = BrokenChosenJson };

    // A call of the product training of a batch. An exception is not hidden but
    // recorded as an observable outcome: on the unchanged code it is precisely what
    // makes up the measured trace of the defect.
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
            // The original behaviour of the unchanged code: a failure of the training recipient
            // interrupts the batch with an exception already after the early rows are trained.
            return new BatchOutcome(
                IsSuccess: false,
                ErrorCode: "",
                ErrorMessage: "",
                Value: null,
                ThrewException: true,
                ExceptionText: $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    // A slice of the accepted trained content of a live translation machine.
    internal static StateSnapshot Snapshot(TranslationMachine machine)
    {
        // The snapshot is taken by the product state exporter.
        var exported = machine.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var checkpoint = exported.Value!;

        // The executor of the needed direction is parsed separately: it is precisely its
        // memory that the training of this acceptance edits.
        var executor = checkpoint.Executors.FirstOrDefault(entry => entry.Direction == Direction);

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

    // The stable signature of the accepted trained content.
    //
    // The excluded fields are named explicitly: the export time mark ExportedAtUtc and
    // the time fields of the training history CpuMs, PeakRamMb, ElapsedMs. Without this
    // the signature would change without a single new record into the memory. File equality
    // of the whole checkpoint is not replaced by this comparison.
    internal static string StableSha(TranslationMachineCheckpoint checkpoint)
    {
        // A projection of the state: only the accepted trained content.
        var projection = new
        {
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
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

    // An ordinary reading of one row through the product consumer: the orchestrator.
    internal static string ReadOne(TranslationMachine machine, string sourceText)
    {
        // The orchestrator is taken in the product way and not assembled around it.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);

        // The request is built exactly as the product call builds it.
        var request = new LogicalOrchestratorRequest(
            RunId: $"p106-read-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLang,
                ["target_language"] = TargetLang,
                ["topic_domain"] = Topic
            });

        var run = orchestratorResult.Value!.RunAsync(request).GetAwaiter().GetResult();
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // The reference is not substituted into the answer: the actual text is returned.
        return run.Value!.FinalHumanResult ?? string.Empty;
    }

    // The directory of launchers of this acceptance: the same place where the script and the outputs lie.
    // Writing outside the directory of checks is not permitted by this work order.
    internal static string EvidenceDirectory()
    {
        // The root of the tree is looked for by a climb from the build directory of the test project.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Tests", "ExperimentFixes");
            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        // The root is not found: the readings are written next to the build, and this is visible by the path.
        var fallback = Path.Combine(AppContext.BaseDirectory, "p106-batch-rollback-evidence");
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    // The repository root for the common evidence sink of the experiments. The sink needs the
    // root in order to ask the repository whether it tracks files inside the assigned
    // readings directory; without the root such a question cannot be asked.
    internal static string RepositoryRootForEvidence()
    {
        // The climb goes from the build directory of the test project, as for the readings directory too.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            // The root is the directory inside which the directory of the experiment checks lies.
            if (Directory.Exists(Path.Combine(directory.FullName, "Tests", "ExperimentFixes")))
                return directory.FullName;

            // Not this directory: we climb one level up.
            directory = directory.Parent;
        }

        // The root is not found: we return the build directory, and then the sink decides by the content.
        return AppContext.BaseDirectory;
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
}

// ── The new behaviour: a batch whole or not at all ─────────────────────────────────

// These checks must FAIL on the unchanged product code and pass after the
// change. A check that passed before the change proves nothing.
public sealed class TranslationBatchTypeMismatchRollbackTests
{
    // The main check of the coverage, named by the work order verbatim: the batch "one
    // legitimate row plus one with a value outside the enumeration" is rejected
    // whole, and the memory after the refusal EQUALS the memory before the batch.
    [Fact]
    public void LegalRowPlusOutOfEnumRow_RejectsWholeBatch_AndLeavesMemoryEqualToBefore()
    {
        // First the gap itself is proven: a text with a value outside the enumeration
        // is readable AS A DOCUMENT. If it were not readable, the former pre-pass
        // would reject it, and there would be no defect to measure here at all.
        using (var document = JsonDocument.Parse(TranslationBatchRollbackFixture.OutOfEnumChosenJson))
        {
            // The field "concept" is in place and carries a value outside the list of known ones.
            var concept = document.RootElement
                .GetProperty("WordMappings")[0]
                .GetProperty("Concept")
                .GetString();
            Assert.Equal(TranslationBatchRollbackFixture.OutOfEnumConceptName, concept);
        }

        // The translation machine is created in the product way, with the full composition of units.
        var machine = new TranslationMachine();

        // The setup batch: one legitimate lesson creates a non-empty memory.
        var setup = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-setup",
            [TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The signature of the memory BEFORE the batch being measured.
        var before = TranslationBatchRollbackFixture.Snapshot(machine);

        // The memory before the batch is really non-empty: otherwise the comparison is worth nothing.
        Assert.True(before.KnnEntries > 0, "настроечный урок обязан был записать память");
        Assert.True(before.IdentityRows > 0, "настроечный урок обязан был записать опознание");

        // The batch being measured: the first row is legitimate, the second one carries a value outside
        // the enumeration. The order is precisely this one: on the unchanged code the first row
        // is already trained by the moment of the failure.
        var mixed = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-mixed",
            [
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[0]),
                TranslationBatchRollbackFixture.BuildOutOfEnumExample(TranslationBatchRollbackFixture.EightLessons[1])
            ]);

        // The signature of the memory AFTER the refusal, before any repair.
        var after = TranslationBatchRollbackFixture.Snapshot(machine);

        // The refusal must be a controlled one: a result envelope and not an exception.
        Assert.False(
            mixed.ThrewException,
            $"сбой внутри обучения обязан давать отказ, а не исключение: {mixed.ExceptionText}");
        Assert.False(mixed.IsSuccess, "партия со строкой вне перечисления не может быть успешной");

        // The refusal code is new and differs from the code of an unreadable input.
        Assert.Equal(TranslationBatchRollbackFixture.TrainingFailedRowCode, mixed.ErrorCode);
        Assert.NotEqual(TranslationBatchRollbackFixture.UnreadableRowCode, mixed.ErrorCode);

        // The memory after the refusal equals the memory before the batch: this is proven by the signature
        // of the state and not by words. The counters are listed separately so that
        // the failure message names what exactly has moved.
        Assert.Equal(before.StableSha, after.StableSha);
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.HistoryRows, after.HistoryRows);
        Assert.Equal(before.IdentityRows, after.IdentityRows);
        Assert.Equal(before.KnnEntries, after.KnnEntries);
        Assert.Equal(before.TopicSourceEntries, after.TopicSourceEntries);
        Assert.Equal(before.WordMapEntries, after.WordMapEntries);
        Assert.Equal(before.PhraseMapEntries, after.PhraseMapEntries);

        // A product observation of the same fact: the lesson of the first row of the rejected
        // batch did not appear in the answers. This lesson was not taught before the batch,
        // so an ordinary reading must stay in the original bootstrap wrapper.
        var answer = TranslationBatchRollbackFixture.ReadOne(
            machine,
            TranslationBatchRollbackFixture.EightLessons[0].Source);
        Assert.NotEqual(
            TranslationBatchRollbackFixture.EightLessons[0].Target,
            answer.Trim());
        Assert.Contains("BOOTSTRAP", answer, StringComparison.Ordinal);
    }

    // A refusal on a failure carries the identity of the row and the real reason of the original failure
    // and neither a general phrase nor a renaming into "unreadable input".
    [Fact]
    public void TrainingFailureRefusal_CarriesRowIdentityAndRealReason()
    {
        // The translation machine and the setup lesson.
        var machine = new TranslationMachine();
        var setup = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-reason-setup",
            [TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // A batch with one legitimate row and one unfit by type.
        var mixed = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-reason",
            [
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[0]),
                TranslationBatchRollbackFixture.BuildOutOfEnumExample(TranslationBatchRollbackFixture.EightLessons[1])
            ]);

        // A controlled refusal and not an exception.
        Assert.False(mixed.ThrewException, mixed.ExceptionText);
        Assert.False(mixed.IsSuccess);

        // The identity of precisely the bad row is present in the message.
        Assert.Contains(
            TranslationBatchRollbackFixture.OutOfEnumExampleId,
            mixed.ErrorMessage,
            StringComparison.Ordinal);

        // The real reason is passed on and not swallowed: the message shows both the kind
        // of the original failure and the very value that is not in the enumeration.
        Assert.Contains("JsonException", mixed.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains(
            TranslationBatchRollbackFixture.OutOfEnumConceptName,
            mixed.ErrorMessage,
            StringComparison.Ordinal);

        // The message does not pretend to be about an unreadable input: this is another illness.
        Assert.DoesNotContain("unreadable", mixed.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    // The order of the rows is observed: the refusal comes on the row that is
    // really bad and not on the first or on the last row of the batch.
    [Fact]
    public void BatchOfFour_RefusesOnTheThirdRow_WhichIsTheActuallyBadOne()
    {
        // The translation machine and the setup lesson.
        var machine = new TranslationMachine();
        var setup = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-order-setup",
            [TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The signature of the memory before the batch of four rows.
        var before = TranslationBatchRollbackFixture.Snapshot(machine);

        // The batch: legitimate, legitimate, unfit by type, legitimate.
        var ordered = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-order",
            [
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[0]),
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[1]),
                TranslationBatchRollbackFixture.BuildOutOfEnumExample(TranslationBatchRollbackFixture.EightLessons[2]),
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[3])
            ]);

        // The signature of the memory right after the refusal.
        var after = TranslationBatchRollbackFixture.Snapshot(machine);

        // A controlled refusal with the new code.
        Assert.False(ordered.ThrewException, ordered.ExceptionText);
        Assert.False(ordered.IsSuccess);
        Assert.Equal(TranslationBatchRollbackFixture.TrainingFailedRowCode, ordered.ErrorCode);

        // Exactly the third row is named, the one that is really bad.
        Assert.Contains(
            TranslationBatchRollbackFixture.OutOfEnumExampleId,
            ordered.ErrorMessage,
            StringComparison.Ordinal);

        // The identities of the legitimate rows are not named in the refusal message: the refusal
        // must point at the guilty row and not at the whole batch as a list.
        foreach (var index in new[] { 0, 1, 3 })
            Assert.DoesNotContain(
                TranslationBatchRollbackFixture.EightLessons[index].ExampleId,
                ordered.ErrorMessage,
                StringComparison.Ordinal);

        // The memory after the refusal equals the memory before the batch, including the two legitimate
        // rows that the training loop had time to pass before the bad one.
        Assert.Equal(before.StableSha, after.StableSha);
        Assert.Equal(before.IdentityRows, after.IdentityRows);
        Assert.Equal(before.KnnEntries, after.KnnEntries);
        Assert.Equal(before.TopicSourceEntries, after.TopicSourceEntries);
    }
}

// ── The positive and regression control ────────────────────────────────────

// These checks must be green both BEFORE the change and AFTER it. They prove
// the absence of a regression and measure the cost of the snapshot, but they are not a proof
// of the new behaviour and do not claim to be one.
public sealed class TranslationBatchTypeMismatchRollbackControlTests
{
    // A legitimate batch of eight rows still trains: there is no regression.
    [Fact]
    public void LegalBatchOfEightRows_StillTeachesEveryRow()
    {
        // The translation machine is created in the product way.
        var machine = new TranslationMachine();

        // The signature of the memory before the batch: a new machine has an empty memory.
        var before = TranslationBatchRollbackFixture.Snapshot(machine);
        Assert.Equal(0, before.KnnEntries);

        // A legitimate batch of exactly eight rows.
        var batch = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-legal-eight",
            TranslationBatchRollbackFixture.EightLessons
                .Select(TranslationBatchRollbackFixture.BuildExample)
                .ToArray());

        // The batch must pass and train all eight rows.
        Assert.False(batch.ThrewException, batch.ExceptionText);
        Assert.True(batch.IsSuccess, batch.ErrorMessage);
        Assert.Equal(8, batch.Value!.RowsTrained);

        // The memory really changed: the batch recorded the lessons and did not only
        // return a successful result envelope.
        var after = TranslationBatchRollbackFixture.Snapshot(machine);
        Assert.NotEqual(before.StableSha, after.StableSha);
        Assert.True(after.KnnEntries >= 8, $"ожидалось не меньше восьми пар памяти, получено {after.KnnEntries}");
        Assert.Equal(8, after.IdentityRows);
        Assert.Equal(8, after.TopicSourceEntries);
    }

    // A real syntax error is still rejected with the FORMER refusal
    // code: the existing readability pre-pass is preserved as it is.
    [Fact]
    public void TrulyUnreadableRow_IsStillRefusedByThePreviousRefusalCode()
    {
        // The translation machine and the setup lesson.
        var machine = new TranslationMachine();
        var setup = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-unreadable-setup",
            [TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The signature of the memory before the unfit batch.
        var before = TranslationBatchRollbackFixture.Snapshot(machine);

        // A text with an unclosed bracket really is not readable as a document.
        Assert.ThrowsAny<JsonException>(
            () => JsonDocument.Parse(TranslationBatchRollbackFixture.BrokenChosenJson));

        // The batch: a legitimate row plus a row with a real syntax error.
        var broken = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-unreadable",
            [
                TranslationBatchRollbackFixture.BuildExample(TranslationBatchRollbackFixture.EightLessons[0]),
                TranslationBatchRollbackFixture.BuildUnreadableExample(TranslationBatchRollbackFixture.EightLessons[1])
            ]);

        // The refusal is the former one: the same code and the identity of the unreadable row.
        Assert.False(broken.ThrewException, broken.ExceptionText);
        Assert.False(broken.IsSuccess);
        Assert.Equal(TranslationBatchRollbackFixture.UnreadableRowCode, broken.ErrorCode);
        Assert.Contains(
            TranslationBatchRollbackFixture.UnreadableExampleId,
            broken.ErrorMessage,
            StringComparison.Ordinal);

        // The memory did not change: the pre-pass refuses before the first record.
        var after = TranslationBatchRollbackFixture.Snapshot(machine);
        Assert.Equal(before.StableSha, after.StableSha);
    }

    // A measurement of the cost of the snapshot and the rollback with a batch of eight rows.
    //
    // This is a measurement and not a statement about cheapness. The honest limitations are named
    // in the readings file: the processor time relates to the whole process,
    // the wall-clock time depends on the load of the platform, the allocations per thread
    // relate to the call being measured.
    [Fact]
    public void SnapshotAndRollbackCost_IsMeasuredOnBatchOfEightRows()
    {
        // A translation machine trained with exactly eight legitimate rows: it is precisely
        // such a state that is captured and rolled back on the product path.
        var machine = new TranslationMachine();
        var batch = TranslationBatchRollbackFixture.TrainBatch(
            machine,
            "p106-cost-eight",
            TranslationBatchRollbackFixture.EightLessons
                .Select(TranslationBatchRollbackFixture.BuildExample)
                .ToArray());
        Assert.True(batch.IsSuccess, batch.ErrorMessage);
        Assert.Equal(8, batch.Value!.RowsTrained);

        // The warm-up: the first call pays for the one-time preparation of the runtime environment,
        // and without a warm-up it would pass off the cost of the preparation as the cost of the snapshot.
        var warmup = machine.ExportCheckpoint();
        Assert.True(warmup.IsSuccess, warmup.ErrorMessage);
        Assert.True(machine.ImportCheckpoint(warmup.Value!).IsSuccess);

        // The number of repetitions of the measurement: the cost cannot be named from one call.
        const int repeats = 25;
        var snapshotMs = new List<double>(repeats);
        var snapshotBytes = new List<long>(repeats);
        var rollbackMs = new List<double>(repeats);
        var rollbackBytes = new List<long>(repeats);

        for (var attempt = 0; attempt < repeats; attempt++)
        {
            // The cost of TAKING the snapshot: exactly the export of the trained state in memory.
            var snapshotAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
            var snapshotWatch = Stopwatch.StartNew();
            var snapshot = machine.ExportCheckpoint();
            snapshotWatch.Stop();
            snapshotBytes.Add(GC.GetAllocatedBytesForCurrentThread() - snapshotAllocatedStart);
            snapshotMs.Add(snapshotWatch.Elapsed.TotalMilliseconds);
            Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

            // The cost of the ROLLBACK: exactly the reverse load of the same snapshot in memory.
            var rollbackAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
            var rollbackWatch = Stopwatch.StartNew();
            var restored = machine.ImportCheckpoint(snapshot.Value!);
            rollbackWatch.Stop();
            rollbackBytes.Add(GC.GetAllocatedBytesForCurrentThread() - rollbackAllocatedStart);
            rollbackMs.Add(rollbackWatch.Elapsed.TotalMilliseconds);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
        }

        // The cost of the whole legitimate batch of eight rows on a fresh machine: it gives
        // the scale with which the cost of the snapshot and of the rollback can be compared at all.
        var scaleMachine = new TranslationMachine();
        var scaleExamples = TranslationBatchRollbackFixture.EightLessons
            .Select(TranslationBatchRollbackFixture.BuildExample)
            .ToArray();
        var scaleAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var scaleWatch = Stopwatch.StartNew();
        var scaleBatch = TranslationBatchRollbackFixture.TrainBatch(scaleMachine, "p106-cost-scale", scaleExamples);
        scaleWatch.Stop();
        var scaleBytes = GC.GetAllocatedBytesForCurrentThread() - scaleAllocatedStart;
        Assert.True(scaleBatch.IsSuccess, scaleBatch.ErrorMessage);

        // The readings are written to disk next to the run script: words about the cost
        // are not to be trusted, while a readings file can be read and rechecked.
        var payload = new
        {
            Назначение = "p106-candidate-2-batch-rollback",
            ЧтоИзмерено = "цена снятия снимка обученного состояния и цена откатa при партии восьми строк",
            ВремяЗаписиUtc = DateTimeOffset.UtcNow,
            ЧестныеОграниченияИзмерения = new[]
            {
                "время по стенным часам зависит от загрузки площадки и не является нижней границей",
                "выделенные байты считаются по текущему потоку и относятся к измеряемому вызову",
                "процессорное время по стадиям не делится и здесь не приводится",
                "измерено на машине перевода, обученной ровно восемью законными строками",
                "цена откатa измерена на успешной обратной загрузке, а не на пути отказа"
            },
            ПовторовИзмерения = repeats,
            СостояниеПодСнимком = new
            {
                СтрокОбучено = batch.Value!.RowsTrained,
                ПарПамяти = TranslationBatchRollbackFixture.Snapshot(machine).KnnEntries,
                Опознаний = TranslationBatchRollbackFixture.Snapshot(machine).IdentityRows
            },
            СнятиеСнимка = new
            {
                СреднееВремяМс = Math.Round(snapshotMs.Average(), 4),
                МинимальноеВремяМс = Math.Round(snapshotMs.Min(), 4),
                МаксимальноеВремяМс = Math.Round(snapshotMs.Max(), 4),
                СреднееВыделеноБайт = (long)snapshotBytes.Average(),
                МинимальноВыделеноБайт = snapshotBytes.Min(),
                МаксимальноВыделеноБайт = snapshotBytes.Max()
            },
            Откат = new
            {
                СреднееВремяМс = Math.Round(rollbackMs.Average(), 4),
                МинимальноеВремяМс = Math.Round(rollbackMs.Min(), 4),
                МаксимальноеВремяМс = Math.Round(rollbackMs.Max(), 4),
                СреднееВыделеноБайт = (long)rollbackBytes.Average(),
                МинимальноВыделеноБайт = rollbackBytes.Min(),
                МаксимальноВыделеноБайт = rollbackBytes.Max()
            },
            МасштабДляСравнения = new
            {
                ЧтоЭто = "одна законная партия восьми строк целиком, на свежей машине перевода",
                ВремяМс = Math.Round(scaleWatch.Elapsed.TotalMilliseconds, 4),
                ВыделеноБайт = scaleBytes
            }
        };

        // Where to write the readings is decided by the common evidence sink of the experiments and not by this
        // test. The assigned directory is the same as before, but if the repository already
        // tracks files inside it, the directory is recognised as a published observation:
        // then the run visibly moves to the ignored test results directory, while the
        // published receipt stays untouched to the byte. It is exactly this receipt that
        // was silently overwritten by the run of the ninth of November: the measured mean time
        // of taking the snapshot 0.0472 was replaced with 0.054, the minimum 0.0152 with 0.0393,
        // the maximum 0.4976 with 0.153.
        var evidenceSink = ExperimentEvidenceSink.ForDeclaredDirectory(
            TranslationBatchRollbackFixture.RepositoryRootForEvidence(),
            TranslationBatchRollbackFixture.EvidenceDirectory());

        // The sink gives the permitted path: the test itself writes with its own serialization.
        var path = evidenceSink.ResolvePath("run-batch-type-mismatch-rollback-gate-cost-receipt.json");

        // Recording the readings: the UTF-8 encoding without a byte order mark, line
        // breaks in the LF style, so that the whitespace check before a commit stays silent.
        var json = JsonSerializer
            .Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            })
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));

        // The readings must exist on disk: otherwise there was no measurement.
        Assert.True(File.Exists(path), $"файл показаний цены не записан: {path}");

        // The measured values must be real numbers and not emptiness.
        Assert.All(snapshotMs, value => Assert.True(double.IsFinite(value)));
        Assert.All(rollbackMs, value => Assert.True(double.IsFinite(value)));
        Assert.All(snapshotBytes, value => Assert.True(value > 0, "снимок не может стоить ноль байт"));
    }
}
