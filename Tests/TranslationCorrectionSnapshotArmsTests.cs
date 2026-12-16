// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Two items of the transfer card's acceptance that were not closed for the slice "deliver a verified
// correction to an existing translation unit". The basis is the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, section R34-FB, items 1 and 4.
//
// What is closed here, in human terms.
//
// Item 1 of the card. The arms "before" and "after" must be obtained by SAVING AND LOADING
// a snapshot of the state and not by two independently trained cold machines. The card
// names this verbatim: "Create A/B through SaveCheckpointAsync/LoadCheckpointAsync and
// not through the metadata ExportAsync/ImportAsync". The former published slice of tests did
// not do this: it read the answers before the delivery and after the delivery on ONE live machine, that is,
// it had no "before" arm as a restored state at all.
//
// Item 4 of the card. The snapshot of the state AFTER the delivery must be read in a NEW process
// where there was no training at all, and must give both verified right translations.
//
// How "an arm through a load" differs from a second cold machine, and how the test sees
// this. A second cold machine trained by the same eight lessons would give the same
// eight right training answers, and the substitution could not be told apart. Therefore what is checked
// below is not only WHAT the loaded arm answers but also that it answers with
// EXACTLY the same texts that the live machine gave before the delivery, character for character, on both
// rows being corrected, and that its retention of the eight learned rows is full at the same time.
// A cold untrained machine cannot fulfil both these conditions at once: without the eight
// lessons it would have no retention, while a second training would not reproduce the former
// wrong answers as a consequence of a LOAD but only as a consequence of a repeated training.
//
// What these tests do NOT prove.
//   * The general feedback mechanism is not declared ready: one pair is delivered to one
//     assigned unit.
//   * An automatic link of the pair's producer with the domain recipient is not created here.
//   * There is no generalisation on held-out data here: the two corrected rows become training
//     rows after the correction, and reading them again is reading a learned correction.
//   * The idempotency of a repeated delivery of one lesson identifier stays an explicitly open
//     prerequisite: the recipient's contract for this is not named yet.
//
// The historical observations of the card. The card names the former wrong answers "Анна закрыла окно" (Anna
// closed the window) and "Борис закрыл дверь" (Boris closed the door). Today's product answers differently:
// "Анна не открыла дверь" (Anna did not open the door) on both rows being corrected. Therefore the verbatim text
// of the former answer is NOT made an expectation; what is made an expectation is the equality of the loaded "before" arm's answer
// to the actual answer of the live machine before the delivery.

namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;
using Xunit.Abstractions;

// R34FbSnapshotArmsFixture is the common harness of both arms: the training data, the rows being
// corrected, the assembly of lessons, reading by the real product reader and the paths of the snapshots.
// It is moved out separately because TWO different classes of tests use it, and the class
// of the fresh load must stay without a single call of training.
internal static class R34FbSnapshotArmsFixture
{
    // Topic is the topic of the request. The topic is a part of the address of the unit's exact memory, so it is one and
    // the same in training and in reading; this slice does not introduce new topics.
    internal const string Topic = "general";

    // DesignatedDirection is the direction of the assigned trainable unit: English→Russian.
    internal const TranslationDirection DesignatedDirection = TranslationDirection.EN_RU;

    // EvidenceCheckpointFileName is the name of the saved snapshot of the state AFTER the delivery,
    // which the test of the fresh load reads in a new process.
    internal const string EvidenceCheckpointFileName = "after-delivery.checkpoint.json";

    // TrainRows is the training set of eight rows, verbatim the same as in experiment P4201.
    internal static readonly (string Id, string SourceEn, string GoldRu)[] TrainRows =
    [
        ("t1", "Anna opened the door", "Анна открыла дверь"),
        ("t2", "Anna closed the window", "Анна закрыла окно"),
        ("t3", "Boris opened the window", "Борис открыл окно"),
        ("t4", "Boris closed the door", "Борис закрыл дверь"),
        ("t5", "Anna did not open the door", "Анна не открыла дверь"),
        ("t6", "Anna did not close the window", "Анна не закрыла окно"),
        ("t7", "Boris did not open the window", "Борис не открыл окно"),
        ("t8", "Boris did not close the door", "Борис не закрыл дверь")
    ];

    // ExamRows are the two rows of experiment P4201 being corrected and their verified right answers.
    // The right answer is kept here, in the test harness, and not in the product function of
    // choosing an answer.
    internal static readonly (string Id, string SourceEn, string GoldRu)[] ExamRows =
    [
        ("e5", "Anna did not open the window", "Анна не открыла окно"),
        ("e7", "Boris did not open the door", "Борис не открыл дверь")
    ];

    // LessonJson is the settings of writing the training texts: enumerations are written as words, as the
    // training recipient reads them.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // WorkingCheckpointDirectory is the working folder of the snapshots of this run. It lies OUTSIDE
    // the version store: a test run has no right to edit tracked evidence.
    internal static string WorkingCheckpointDirectory
        => Path.Combine(Path.GetTempPath(), "r34fb-attempt-0002");

    // EvidenceDirectory is the evidence folder of this attempt inside the project's working directory.
    internal static string EvidenceDirectory
        => Path.Combine(FindRepositoryRoot(), "artifacts", "fbe", "R34-FB", "attempt-0002");

    // EvidenceCheckpointPath is the full path of the saved snapshot of the state AFTER the delivery.
    internal static string EvidenceCheckpointPath
        => Path.Combine(EvidenceDirectory, EvidenceCheckpointFileName);

    // FindRepositoryRoot finds the root of the project's working directory by two marks at once:
    // the file of the agent rules and the evidence folder. One mark is not enough: a folder with a similar name could
    // be met higher in the tree.
    internal static string FindRepositoryRoot()
    {
        // The search begins from the folder of the built tests and goes up the tree.
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            // The root is recognised when both the file of the agent rules and the evidence folder are next to it.
            if (File.Exists(Path.Combine(current.FullName, "AGENTS.md"))
                && Directory.Exists(Path.Combine(current.FullName, "artifacts")))
            {
                return current.FullName;
            }

            // Otherwise a climb one level higher.
            current = current.Parent;
        }

        // Without the root the evidence paths cannot be built, and another folder must not be silently substituted.
        throw new InvalidOperationException("Корень рабочего каталога проекта не найден.");
    }

    // ColdMachineWithEightLessonsAsync creates a cold translation machine and trains it
    // with the eight common lessons through the already existing product entry of training.
    internal static async Task<TranslationMachine> ColdMachineWithEightLessonsAsync()
    {
        // A cold machine: no state from the past checks.
        var machine = new TranslationMachine();
        // The parser is the product one, the same whose signature the recipient of the training reads.
        var tokenizer = new TranslationSemanticTokenizer();
        // The eight lessons are assembled into one batch.
        var examples = TrainRows
            .Select(r => BuildSeedLesson($"t-enru-{r.Id}", r.SourceEn, r.GoldRu, tokenizer))
            .ToList();
        var batch = new TranslationLearningBatch(
            BatchId: "r34fb-a0002-base-eight",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["T-ENRU"]);
        // The batch is fed into the existing receiver of batch training.
        var result = await machine.TrainStructuredBatchAsync(batch);
        // Without an accepted batch any further measurement is meaningless.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return machine;
    }

    // BuildSeedLesson assembles ONE initial lesson of the executing unit exactly in the
    // form that the training recipient reads. The rejected side here is
    // the untranslated source, because an initial lesson had no given answer
    // yet; in a product correction the actually given answer stands there.
    internal static TranslationLearningExample BuildSeedLesson(
        string lessonId,
        string sourceEn,
        string goldRu,
        TranslationSemanticTokenizer tokenizer)
    {
        // The structural signature is taken from the product semantic parser.
        var sequence = tokenizer.Tokenize(sourceEn, "en");
        // The input of the lesson: the source text, the language of the source and the topic of the query.
        var input = new ExecutorInput(sourceEn, "en", Topic);
        // The good side: the verified right translation without invented correspondences.
        var chosen = new ExecutorOutput(goldRu, 0.93, null, null);
        // The rejected side of the initial lesson: the untranslated source.
        var rejected = new ExecutorOutput(sourceEn, 0.31, null, null);

        return new TranslationLearningExample(
            ExampleId: lessonId,
            UnitId: TranslationUnitIds.ExecutorFor(DesignatedDirection),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(input, LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, LessonJson),
            RejectedType: "t_enru_untranslated_source",
            SemanticSignature: sequence.Signature,
            SourceId: "T-ENRU",
            HeldOut: false);
    }

    // ReadThroughProductAsync reads the answer by the REAL product reader: the orchestrator of the translation
    // machine, the routing flow, the trained adapter of the direction and the output
    // of the executing unit. The harness does not read the internal dictionary.
    internal static async Task<string> ReadThroughProductAsync(
        TranslationMachine machine,
        string sourceText,
        string probeId)
    {
        // The orchestrator is given out by the machine itself: the product has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        // The user's request with its own direction and topic.
        var request = new LogicalOrchestratorRequest(
            RunId: $"r34fb-a0002-{probeId}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = Topic
            });

        // The answer is taken from the human field of the orchestrator's result.
        var result = await orchestrator.Value!.RunAsync(request);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.FinalHumanResult;
    }

    // CountCorrectTrainRowsAsync counts how many of the eight training rows are read
    // right by the real product reader. This is a measure of the retention of what was learned.
    internal static async Task<int> CountCorrectTrainRowsAsync(
        TranslationMachine machine,
        string probePrefix)
    {
        // The counter of right answers on the training rows.
        var correct = 0;
        foreach (var row in TrainRows)
        {
            var answer = await ReadThroughProductAsync(machine, row.SourceEn, $"{probePrefix}-{row.Id}");
            if (string.Equals(answer, row.GoldRu, StringComparison.Ordinal))
                correct++;
        }

        return correct;
    }

    // DeliverVerifiedCorrectionAsync delivers ONE confirmed correction to the assigned
    // unit through the product adapter of a confirmed correction. The types are taken directly,
    // without a search by name: on the published product they already exist.
    internal static Task<AgentInfrastructure.OperationResult<LearningBatchResult>> DeliverVerifiedCorrectionAsync(
        TranslationMachine machine,
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer)
    {
        // The record of a confirmed correction: the provenance of the verification is named in human
        // words, the confidence of the verification is not invented and stays zero.
        var correction = new TranslationVerifiedCorrection(
            LessonId: lessonId,
            Direction: DesignatedDirection,
            TopicDomain: Topic,
            SourceText: sourceText,
            ActualRejectedAnswer: actualRejectedAnswer,
            VerifiedCorrectAnswer: verifiedCorrectAnswer,
            VerifiedAnswerConfidence: 0.0,
            VerificationProvenance: "InternalResultExaminer: missing predicate 'не'");

        // The delivery goes through the product adapter into the existing training receiver.
        return new TranslationCorrectionLearningAdapter().DeliverAsync(machine, correction);
    }
}

// TranslationCorrectionSnapshotArmsTests is item 1 of the acceptance: the "before" arm is obtained by
// LOADING a saved snapshot of the state and not by a second cold training.
public sealed class TranslationCorrectionSnapshotArmsTests
{
    // _output prints the panel of the arms: the request, the answer before the delivery, the answer after the delivery and
    // the answer of the loaded "before" arm.
    private readonly ITestOutputHelper _output;

    // The constructor receives the test's output receiver from the test runner.
    public TranslationCorrectionSnapshotArmsTests(ITestOutputHelper output)
    {
        // We keep the output receiver: the panel must get into the log of the run.
        _output = output;
    }

    // Item 1. The snapshot of the state is saved BEFORE the delivery; the delivery is performed; then
    // the saved "before" snapshot is LOADED, and both requests again answer with exactly those
    // wrong texts that were there before the delivery. Along the way a snapshot of the state
    // AFTER the delivery is saved: the test of the fresh load reads it in a new process.
    [Fact]
    public async Task Decisive07_BeforeArmComesFromLoadingTheSavedSnapshotNotFromSecondColdTraining()
    {
        // The working folder of the snapshots of this run lies outside the version store.
        Directory.CreateDirectory(R34FbSnapshotArmsFixture.WorkingCheckpointDirectory);
        var beforePath = Path.Combine(
            R34FbSnapshotArmsFixture.WorkingCheckpointDirectory, "before-delivery.checkpoint.json");
        var afterPath = Path.Combine(
            R34FbSnapshotArmsFixture.WorkingCheckpointDirectory, "after-delivery.checkpoint.json");

        // A live machine with the eight common lessons: this is the only machine trained in the experiment.
        var live = await R34FbSnapshotArmsFixture.ColdMachineWithEightLessonsAsync();

        // The answers BEFORE the delivery are read by the real product reader and remembered
        // verbatim: it is precisely with them that the loaded "before" arm will be compared.
        var liveBefore = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            liveBefore[row.Id] = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                live, row.SourceEn, $"decisive07-live-before-{row.Id}");
            // Before the delivery the answer does not equal the verified right one: otherwise there is nothing to correct.
            Assert.NotEqual(row.GoldRu, liveBefore[row.Id]);
        }

        // The retention of what was learned before the delivery is full: all eight training rows are right.
        Assert.Equal(
            R34FbSnapshotArmsFixture.TrainRows.Length,
            await R34FbSnapshotArmsFixture.CountCorrectTrainRowsAsync(live, "decisive07-live-before"));

        // SAVING the snapshot of the state BEFORE the delivery by the standard product saving path.
        var savedBefore = await live.SaveCheckpointAsync(beforePath);
        Assert.True(savedBefore.IsSuccess, savedBefore.ErrorMessage);
        Assert.True(File.Exists(beforePath));

        // The delivery of two confirmed corrections to the assigned unit of the live machine.
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            var delivered = await R34FbSnapshotArmsFixture.DeliverVerifiedCorrectionAsync(
                live,
                lessonId: $"r34fb-a0002-correction-{row.Id}",
                sourceText: row.SourceEn,
                actualRejectedAnswer: liveBefore[row.Id],
                verifiedCorrectAnswer: row.GoldRu);
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            // The lesson is accepted by PRECISELY the assigned unit and is not silently skipped.
            Assert.Contains(
                TranslationUnitIds.ExecutorFor(R34FbSnapshotArmsFixture.DesignatedDirection),
                delivered.Value!.PromotedUnitIds);
        }

        // The "after" arm is the same live machine after the delivery: both answers became
        // the verified right ones.
        var liveAfter = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            liveAfter[row.Id] = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                live, row.SourceEn, $"decisive07-live-after-{row.Id}");
            Assert.Equal(row.GoldRu, liveAfter[row.Id]);
        }

        // SAVING the snapshot of the state AFTER the delivery: the test of the fresh load reads it.
        var savedAfter = await live.SaveCheckpointAsync(afterPath);
        Assert.True(savedAfter.IsSuccess, savedAfter.ErrorMessage);
        Assert.True(File.Exists(afterPath));

        // LOADING the saved "before" snapshot by the standard product loading path. This is precisely
        // the "before" arm: the state is restored from the snapshot, there is no second training here.
        var loadedBeforeArm = await TranslationMachine.LoadCheckpointAsync(beforePath);
        Assert.True(loadedBeforeArm.IsSuccess, loadedBeforeArm.ErrorMessage);
        var beforeArm = loadedBeforeArm.Value!.Machine;
        // The loaded arm is ANOTHER machine object and not the same live reference.
        Assert.NotSame(live, beforeArm);

        // Both requests on the loaded "before" arm answer with exactly the texts that the live
        // machine gave BEFORE the delivery, character for character.
        _output.WriteLine("Панель плеч через сохранение и загрузку слепка состояния:");
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            var answerOnBeforeArm = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                beforeArm, row.SourceEn, $"decisive07-loaded-before-{row.Id}");

            _output.WriteLine($"  запрос:                      {row.SourceEn}");
            _output.WriteLine($"  живой ответ до доставки:     {liveBefore[row.Id]}");
            _output.WriteLine($"  живой ответ после доставки:  {liveAfter[row.Id]}");
            _output.WriteLine($"  ответ плеча «до» из слепка:  {answerOnBeforeArm}");
            _output.WriteLine($"  проверенный правильный:      {row.GoldRu}");

            // The "before" arm returned the former wrong answer verbatim.
            Assert.Equal(liveBefore[row.Id], answerOnBeforeArm);
            // And it still does not equal the verified right one.
            Assert.NotEqual(row.GoldRu, answerOnBeforeArm);
            // And it does not equal the answer of the "after" arm: the arms are really different.
            Assert.NotEqual(liveAfter[row.Id], answerOnBeforeArm);
        }

        // The loaded "before" arm is a RESTORED trained state and not a cold
        // machine: its retention of the eight learned rows is full. A cold machine without
        // the eight lessons cannot fulfil this condition.
        Assert.Equal(
            R34FbSnapshotArmsFixture.TrainRows.Length,
            await R34FbSnapshotArmsFixture.CountCorrectTrainRowsAsync(beforeArm, "decisive07-loaded-before"));

        // The "after" arm loaded from its own snapshot gives the verified right
        // answers: saving and loading carry over precisely the delivered lesson.
        var loadedAfterArm = await TranslationMachine.LoadCheckpointAsync(afterPath);
        Assert.True(loadedAfterArm.IsSuccess, loadedAfterArm.ErrorMessage);
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            var answerOnAfterArm = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                loadedAfterArm.Value!.Machine, row.SourceEn, $"decisive07-loaded-after-{row.Id}");
            Assert.Equal(row.GoldRu, answerOnAfterArm);
        }

        // The live machine after all the loads is still in the "after" state: a load into
        // other machines did not touch its state.
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            var stillAfter = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                live, row.SourceEn, $"decisive07-live-still-after-{row.Id}");
            Assert.Equal(row.GoldRu, stillAfter);
        }

        // The paths of the saved snapshots are printed: the evidence of the run is taken by them.
        _output.WriteLine($"слепок «до»:    {Path.GetFullPath(beforePath)}");
        _output.WriteLine($"слепок «после»: {Path.GetFullPath(afterPath)}");
    }
}

// TranslationCorrectionFreshLoadTests is item 4 of the acceptance: the snapshot of the state AFTER the delivery
// is read in a NEW process where there was no training at all.
//
// Why this class is separate and why it reads saved evidence. The test must
// prove that nobody created the trained state in its process. Therefore the class
// is moved out separately (it can be selected by a narrow filter into a run process of its own),
// and it reads a snapshot written EARLIER and by ANOTHER process: the evidence file
// artifacts/fbe/R34-FB/attempt-0002/after-delivery.checkpoint.json. There is not a single call
// of training in this class, and this is visible from its whole source.
public sealed class TranslationCorrectionFreshLoadTests
{
    // _output prints the panel of the fresh load: the process number, the time the snapshot was written,
    // the time the process started and both answers read.
    private readonly ITestOutputHelper _output;

    // The constructor receives the test's output receiver from the test runner.
    public TranslationCorrectionFreshLoadTests(ITestOutputHelper output)
    {
        // We keep the output receiver: the panel must get into the log of the run.
        _output = output;
    }

    // Item 4. The saved snapshot of the state AFTER the delivery is loaded in a process that
    // performed no training, and both requests are read by the real product reader: both
    // answers must be the verified right ones, and the eight learned rows must be retained.
    [Fact]
    public async Task Decisive08_FreshLoadWithoutAnyTrainingInThisProcessReturnsBothVerifiedTranslations()
    {
        // The path of the saved evidence, the snapshot of the state AFTER the delivery.
        var checkpointPath = R34FbSnapshotArmsFixture.EvidenceCheckpointPath;

        // Without the snapshot file there is nothing to prove, and it is forbidden to replace it by training in this
        // process: then the test would stop being a test of a fresh load.
        Assert.True(
            File.Exists(checkpointPath),
            $"Слепок состояния после доставки не найден: {checkpointPath}. " +
            "Его записывает проверка плеч " +
            $"{nameof(TranslationCorrectionSnapshotArmsTests)}." +
            $"{nameof(TranslationCorrectionSnapshotArmsTests.Decisive07_BeforeArmComesFromLoadingTheSavedSnapshotNotFromSecondColdTraining)}, " +
            "после чего файл сохраняется в папку улик этой попытки.");

        // The time the snapshot was written and the time THIS process started are read as a proof
        // that the state was created by another, earlier process.
        var checkpointWrittenUtc = File.GetLastWriteTimeUtc(checkpointPath);
        using var thisProcess = Process.GetCurrentProcess();
        var processStartedUtc = thisProcess.StartTime.ToUniversalTime();

        _output.WriteLine("Панель свежей загрузки слепка состояния в новом процессе:");
        _output.WriteLine($"  номер этого процесса:        {thisProcess.Id}");
        _output.WriteLine($"  процесс начался (UTC):       {processStartedUtc:O}");
        _output.WriteLine($"  слепок записан (UTC):        {checkpointWrittenUtc:O}");
        _output.WriteLine($"  файл слепка:                 {checkpointPath}");

        // The snapshot was written STRICTLY earlier than this process started: so the trained state
        // was not created here. This is precisely the machine-checkable sign of a "new process".
        Assert.True(
            checkpointWrittenUtc < processStartedUtc,
            $"Слепок записан в {checkpointWrittenUtc:O}, а процесс начался в {processStartedUtc:O}: " +
            "файл не старше процесса, поэтому утверждать, что состояние пришло из другого " +
            "процесса, нельзя.");

        // LOADING the snapshot by the standard product loading path. This path makes no repetitions
        // of training: there is not a single call of training in this class.
        var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
        Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
        var restored = loaded.Value!.Machine;

        // Both corrected requests are read by the real product reader.
        foreach (var row in R34FbSnapshotArmsFixture.ExamRows)
        {
            var answer = await R34FbSnapshotArmsFixture.ReadThroughProductAsync(
                restored, row.SourceEn, $"decisive08-fresh-load-{row.Id}");

            _output.WriteLine($"  запрос:                      {row.SourceEn}");
            _output.WriteLine($"  ответ после свежей загрузки: {answer}");
            _output.WriteLine($"  проверенный правильный:      {row.GoldRu}");

            // Both translations must be the verified right ones.
            Assert.Equal(row.GoldRu, answer);
        }

        // The retention of what was learned is also carried over by the load: all eight training rows are right.
        var retained = await R34FbSnapshotArmsFixture.CountCorrectTrainRowsAsync(
            restored, "decisive08-fresh-load");
        _output.WriteLine($"  удержано учебных строк:      {retained} из {R34FbSnapshotArmsFixture.TrainRows.Length}");
        Assert.Equal(R34FbSnapshotArmsFixture.TrainRows.Length, retained);
    }
}
