// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The training check of the translation memory and its load (work item 49 in the register
// of fixes from the experiments, the card "fix the training of the EN→RU memory and its
// restoration in a new process").
//
// What is checked here, in human terms. The translation machine receives ONE training
// batch of eight lessons of the direction "from English to Russian", the topic is
// "technical". After this batch the ordinary translation flow must answer
// correctly on a frozen panel of twenty-four requests: before the training
// there are no right ones at all, after the training there are nineteen. The panel and its reference
// are frozen as a fixture and are NOT recomputed by the trained model:
// the expected is taken from a separate reference file, which is read only by the
// examiner and only after all the answers of the model have been received.
//
// What is NOT checked here, and this is named honestly. This is a memory of exact phrases and
// nearest neighbours of one direction and one topic and neither the general quality
// of the translator nor a generalisation to independent families. The edge cases
// (a negation, a quantity, two objects, a question) stay a failure, and their
// historical zero of five is preserved as an observation and not as a desired
// reference.
//
// How the requirement of success is arranged (a clarification of 24 November 2026). The nineteen
// acquired rows are required BY NAME, by the number of each row, and not by their total
// sum: otherwise the acquisition of one row would cover the loss of another. The correctness of the
// five edge rows is NOT required: an observed shortcoming of the product cannot be
// a condition of a green result, so a corrected edge translation does not break
// this check. The edge stays visible by the names cc01…cc05, while the historical numbers
// 19 of 24, 13 of 24 and 0 of 5 are preserved as a guide in the comments and in the texts
// of the error messages. The comparison of the trained and the restored memory by the number,
// the text of the answer, the verdict and the selected adapter stays strict: this is
// a check of restoring ONE AND THE SAME state and not a limit on quality.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure.Logical;
using TranslationDomain;

/// <summary>
/// One request of the frozen panel: its number, its kind and the presented text.
/// The translation reference is deliberately NOT here: the panel is submitted to the model without an answer.
/// </summary>
public sealed record FrozenPanelCase(string Id, string Bucket, string Source);

/// <summary>
/// One case of the frozen reference: the list of accepted translations and the signs
/// of the meaning that the answer must preserve: the action, the object, the kind of the statement,
/// and for separate kinds also the quantity and the second object.
/// </summary>
public sealed record FrozenGoldCase(
    string Id,
    IReadOnlyList<string> Accepted,
    string Action,
    string Object,
    string Mode,
    string? Quantity,
    string? SecondObject);

/// <summary>
/// One observation of the ordinary translation flow: what was asked and what was answered.
/// This is a raw reading before any evaluation: the reference is not read while it is being obtained.
/// </summary>
public sealed record FrozenPanelAnswer(
    string Id,
    string Bucket,
    bool Success,
    string? Verdict,
    string? AdapterId,
    string Actual);

/// <summary>
/// The examiner's verdict on one answer: whether it answered at all and whether it is right in meaning.
/// "Answered" and "answered correctly" are distinguished deliberately: a refusal does not count as
/// a right translation, while an accepted wrong answer is counted separately.
/// </summary>
public sealed record FrozenPanelVerdict(string Id, string Bucket, bool Answered, bool Correct);

/// <summary>
/// The score over the panel: how many in total, how many answers are received and how many are right.
/// </summary>
public sealed record FrozenPanelScore(int Total, int Answered, int Correct);

/// <summary>
/// The common receipt of the whole check. The training is performed ONCE for the whole class,
/// and all four bundles read this receipt without repeating a single training.
/// </summary>
public sealed class TranslationMemoryFrozenPanelFixture : IAsyncLifetime
{
    // The name of the fixtures subdirectory of this check.
    private const string FixtureId = "TranslationMemory";

    // The identity of the direction, the source language and the topic: exactly those of the experiment.
    private const string SourceLanguage = "en";
    private const string TargetLanguage = "ru";
    private const string TopicDomain = "technical";

    // The fingerprints of the fixtures, fixed in their passport. A silent substitution
    // of the panel or of the reference must be visible by a comparison of the fingerprint and not stay
    // unnoticed.
    private const string PanelSha256 = "0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880";
    private const string GoldSha256 = "cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614";
    private const string LessonsSha256 = "68d455b418272d9085cc5470df9117f48c6c4a29d614c2f067a13545eb255f22";

    // The settings of turning the training records into text: enumerations are written
    // by names, as the experiment's runner did it.
    private static readonly JsonSerializerOptions UnitJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The path of the temporary snapshot of the trained machine. It is deleted at the end of the check.
    private string _checkpointPath = string.Empty;

    /// <summary>The frozen panel of twenty-four requests.</summary>
    public IReadOnlyList<FrozenPanelCase> Panel { get; private set; } = [];

    /// <summary>The frozen reference, which is read only by the examiner.</summary>
    public IReadOnlyList<FrozenGoldCase> Gold { get; private set; } = [];

    /// <summary>The eight lessons of one training batch.</summary>
    public IReadOnlyList<TranslationLessonRow> Lessons { get; private set; } = [];

    /// <summary>The answers of the panel BEFORE the training.</summary>
    public IReadOnlyList<FrozenPanelAnswer> BeforeTraining { get; private set; } = [];

    /// <summary>The answers of the panel AFTER one training batch of eight lessons.</summary>
    public IReadOnlyList<FrozenPanelAnswer> AfterTraining { get; private set; } = [];

    /// <summary>The answers of the panel after a batch with exchanged training actions.</summary>
    public IReadOnlyList<FrozenPanelAnswer> AfterSwappedActions { get; private set; } = [];

    /// <summary>The answers of the panel from a separate machine opened from the saved snapshot.</summary>
    public IReadOnlyList<FrozenPanelAnswer> AfterColdRestore { get; private set; } = [];

    /// <summary>How many times this check called the training of the memory at all.</summary>
    public int MemoryTrainingCalls { get; private set; }

    /// <summary>How many training rows the trained machine accepted.</summary>
    public int RowsTrained { get; private set; }

    /// <summary>The accumulated fact of training in the machine opened from the snapshot.</summary>
    public bool RestoredHasStructuredTraining { get; private set; }

    /// <summary>The number of training batches in the history of the machine opened from the snapshot.</summary>
    public int RestoredTrainingHistoryCount { get; private set; }

    /// <summary>The refusal code of loading the historical snapshot of the cold reading experiment.</summary>
    public string HistoricalDonorRefusalCode { get; private set; } = string.Empty;

    /// <summary>
    /// Prepares the receipt: reads the fixtures, compares their fingerprints, takes the
    /// readings before the training, trains two separate machines once each,
    /// takes the readings after, saves a snapshot of the trained machine and reads
    /// the panel from a separate machine opened from this snapshot without training.
    /// </summary>
    public async Task InitializeAsync()
    {
        // The root of the fixtures of this check inside the repository.
        var fixtureRoot = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId);

        // The panel, the reference and the lessons are read from their own files, and each is compared with
        // the fixed fingerprint before the first access to the model.
        Panel = ReadPanel(Path.Combine(fixtureRoot, "eval-inputs.json"), PanelSha256);
        Gold = ReadGold(Path.Combine(fixtureRoot, "panel-gold.json"), GoldSha256);
        Lessons = ReadLessons(Path.Combine(fixtureRoot, "train.json"), LessonsSha256);

        // Two separate machines: one learns from honest material, the second one from
        // material with exchanged actions. They have no common state.
        var trained = new TranslationMachine();
        var swapped = new TranslationMachine();

        // The readings BEFORE the training are taken from the very machine that will be
        // trained: otherwise "before" and "after" would relate to different owners.
        BeforeTraining = await ReadPanelAsync(trained);

        // One batch of eight lessons, one training call, without an exchange of the actions.
        RowsTrained = await TrainOneBatchAsync(trained, "frozen-panel-trained", swapActions: false);

        // The same batch with the target words of two actions exchanged: this is
        // the control of the dependence of the answer on the training material.
        await TrainOneBatchAsync(swapped, "frozen-panel-swapped-actions", swapActions: true);

        // The readings AFTER the training from both machines on the same frozen panel.
        AfterTraining = await ReadPanelAsync(trained);
        AfterSwappedActions = await ReadPanelAsync(swapped);

        // The snapshot of the trained machine is saved by the regular save of a
        // checkpoint: it is precisely what serves as the input of the cold reading below.
        _checkpointPath = Path.Combine(
            Path.GetTempPath(), $"translation-memory-frozen-panel-{Guid.NewGuid():N}.json");
        var saved = await trained.SaveCheckpointAsync(_checkpointPath);
        Assert.True(saved.IsSuccess, "CHECKPOINT_SAVE_FAILED:" + saved.ErrorMessage);

        // A separate machine and a separate owner: the load creates a new
        // instance and does not reuse the trained one. There is no training here.
        var loaded = await TranslationMachine.LoadCheckpointAsync(_checkpointPath);
        Assert.True(loaded.IsSuccess, "CHECKPOINT_LOAD_FAILED:" + loaded.ErrorMessage);
        var restored = loaded.Value!.Machine;

        // The accumulated fact of training and the number of batches are read from the LOADED
        // machine by its own export and not from the trained one.
        var restoredState = restored.ExportCheckpoint();
        Assert.True(restoredState.IsSuccess, "RESTORED_EXPORT_FAILED:" + restoredState.ErrorMessage);
        RestoredHasStructuredTraining = restoredState.Value!.HasStructuredTraining;
        RestoredTrainingHistoryCount = restoredState.Value!.TrainingHistory.Count;

        // The same frozen panel is read from the separate machine: zero new
        // lessons, twenty-four ordinary translation calls.
        AfterColdRestore = await ReadPanelAsync(restored);

        // A separate measured observation and not an assumption: the historical
        // snapshot of the cold reading experiment is REJECTED by the current load,
        // because it carries the old map of the exact memory, addressed only by
        // the text of the source. So the snapshot saved by this same minimal batch
        // is assigned as the input of the cold reading above.
        var historicalDonor = Path.Combine(
            RepositoryRoot(), "docs", "plans", "replanning-possible-diffs", "experimets",
            "results", "2026-10-18", "P25-enru-cold-01", "input-checkpoint.json");
        Assert.True(File.Exists(historicalDonor), "HISTORICAL_DONOR_NOT_FOUND:" + historicalDonor);
        var historical = await TranslationMachine.LoadCheckpointAsync(historicalDonor);
        HistoricalDonorRefusalCode = historical.IsSuccess ? string.Empty : historical.ErrorCode ?? string.Empty;
    }

    /// <summary>Removes the temporary snapshot of the trained machine.</summary>
    public Task DisposeAsync()
    {
        // The temporary snapshot file is deleted so that the check leaves no litter.
        if (_checkpointPath.Length > 0 && File.Exists(_checkpointPath))
            File.Delete(_checkpointPath);
        return Task.CompletedTask;
    }

    /// <summary>
    /// One training batch: eight examples of the owner of the direction EN→RU, one
    /// training call. With the exchange of the actions the target words
    /// "проверь" ("check") and "удали" ("delete") change places both in the translation of a lesson and in its phrase mappings.
    /// </summary>
    private async Task<int> TrainOneBatchAsync(TranslationMachine machine, string batchId, bool swapActions)
    {
        // The owner of the lessons is the executor of the direction "from English to Russian".
        var owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);

        // The signature of a lesson is taken from the regular parser and not made up.
        var tokenizer = new TranslationSemanticTokenizer();

        // The eight examples are assembled from the eight lessons read.
        var examples = Lessons.Select(lesson => new TranslationLearningExample(
            // The identity of an example is the number of the fixture's lesson.
            ExampleId: lesson.Id,
            // The unit that this example trains.
            UnitId: owner,
            // The flow to which the example belongs.
            FlowId: TranslationRoutingFlow.FlowId,
            // The input of the lesson: the source text, the source language and the topic.
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(lesson.Source, SourceLanguage, TopicDomain), UnitJson),
            // The preferred answer of the lesson together with the phrase mappings.
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(
                    SwapActionWords(lesson.Chosen, swapActions),
                    0.95,
                    null,
                    lesson.PhraseMappings
                        .Select(m => new ExecutorPhraseMapping(
                            m.SourcePhrase, SwapActionWords(m.TargetPhrase, swapActions)))
                        .ToArray()),
                UnitJson),
            // The rejected answer of the lesson: not a translation, with a mark of the kind of error.
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing action and object - not a translation]", 0.1, null),
                UnitJson),
            // The kind of the error being rejected.
            RejectedType: "synthetic_missing_translation",
            // The working search key is the regular parser's signature of the source text.
            SemanticSignature: tokenizer.Tokenize(lesson.Source, SourceLanguage).Signature,
            // The provenance of the material: this is a synthetic research set.
            SourceId: "simulation",
            // Not one row of the batch is held out: all eight train.
            HeldOut: false)).ToArray();

        // The batch must contain exactly eight training rows.
        Assert.Equal(8, examples.Length);
        Assert.All(examples, example => Assert.False(example.HeldOut));

        // One call of training the memory for the whole batch.
        var result = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["simulation"]));
        MemoryTrainingCalls++;

        // The training must pass and accept exactly eight rows from the named owner.
        Assert.True(result.IsSuccess, "TRAIN_FAILED:" + result.ErrorMessage);
        Assert.Equal(8, result.Value!.RowsTrained);
        Assert.Contains(owner, result.Value!.PromotedUnitIds);
        return result.Value!.RowsTrained;
    }

    /// <summary>
    /// Reads the whole frozen panel through the machine's REGULAR orchestrator.
    /// The reference is not opened meanwhile: only the raw answers are collected here.
    /// </summary>
    private async Task<IReadOnlyList<FrozenPanelAnswer>> ReadPanelAsync(TranslationMachine machine)
    {
        // The orchestrator is taken by the machine's regular entry.
        var orchestratorResult = await machine.GetOrchestratorAsync();
        Assert.True(orchestratorResult.IsSuccess, "ORCHESTRATOR_FAILED:" + orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        // The answers are collected in the order of the panel requests.
        var answers = new List<FrozenPanelAnswer>(Panel.Count);
        foreach (var item in Panel)
        {
            // A request of an ordinary translation: it has neither the reference, nor the expected answer, nor
            // a chosen neighbour.
            var request = new LogicalOrchestratorRequest(
                RunId: $"q49-frozen-panel-{item.Id}-{Guid.NewGuid():N}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: item.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = SourceLanguage,
                    ["target_language"] = TargetLanguage,
                    ["topic_domain"] = TopicDomain
                });

            // One ordinary translation call per one panel request.
            var result = await orchestrator.RunAsync(request);

            // The name of the selected translation adapter is needed by the examiner in order to
            // tell a real answer from the initial bootstrap.
            var adapterId = result.Value?.FlowResult?.Metrics.GetValueOrDefault("adapter_id");

            // The raw reading is preserved whole, including a failure of the call.
            answers.Add(new FrozenPanelAnswer(
                item.Id,
                item.Bucket,
                result.IsSuccess,
                result.Value?.OverallVerdict,
                adapterId,
                result.Value?.FinalHumanResult ?? string.Empty));
        }

        // The panel must be read whole.
        Assert.Equal(Panel.Count, answers.Count);
        return answers;
    }

    /// <summary>
    /// Exchanges the target words of two training actions. This is the causal
    /// control: the text of the lesson itself stays the same, only which
    /// action it teaches changes.
    /// </summary>
    private static string SwapActionWords(string value, bool swapActions)
    {
        // Without an exchange the value is returned as it is.
        if (!swapActions) return value;

        // The exchange is performed through an intermediate mark, otherwise the second
        // renaming would cancel the first one.
        return value
            .Replace("проверь", "\u0001", StringComparison.Ordinal)
            .Replace("удали", "проверь", StringComparison.Ordinal)
            .Replace("\u0001", "удали", StringComparison.Ordinal);
    }

    /// <summary>Reads the panel and compares the fingerprint of its file.</summary>
    private static IReadOnlyList<FrozenPanelCase> ReadPanel(string path, string expectedSha256)
    {
        // The fingerprint of the file is compared before its content is parsed.
        var text = ReadVerifiedText(path, expectedSha256);
        using var document = JsonDocument.Parse(text);

        // Each case of the panel carries a number, a kind and the presented text.
        var cases = document.RootElement.GetProperty("cases").EnumerateArray()
            .Select(element => new FrozenPanelCase(
                element.GetProperty("id").GetString()!,
                element.GetProperty("bucket").GetString()!,
                element.GetProperty("source").GetString()!))
            .ToArray();

        // The panel is frozen: exactly twenty-four requests, no more and no fewer.
        Assert.Equal(24, cases.Length);
        return cases;
    }

    /// <summary>Reads the frozen reference and compares the fingerprint of its file.</summary>
    private static IReadOnlyList<FrozenGoldCase> ReadGold(string path, string expectedSha256)
    {
        // The fingerprint of the file is compared before its content is parsed.
        var text = ReadVerifiedText(path, expectedSha256);
        using var document = JsonDocument.Parse(text);

        // Each case of the reference carries a list of accepted translations and the signs of the meaning.
        var cases = document.RootElement.GetProperty("cases").EnumerateArray()
            .Select(element => new FrozenGoldCase(
                element.GetProperty("id").GetString()!,
                element.GetProperty("accepted").EnumerateArray().Select(a => a.GetString()!).ToArray(),
                element.GetProperty("action").GetString()!,
                element.GetProperty("object").GetString()!,
                element.GetProperty("mode").GetString()!,
                element.TryGetProperty("quantity", out var quantity) ? quantity.GetString() : null,
                element.TryGetProperty("secondObject", out var second) ? second.GetString() : null))
            .ToArray();

        // The reference is frozen together with the panel: as many cases.
        Assert.Equal(24, cases.Length);
        return cases;
    }

    /// <summary>Reads the eight lessons and compares the fingerprint of their file.</summary>
    private static IReadOnlyList<TranslationLessonRow> ReadLessons(string path, string expectedSha256)
    {
        // The fingerprint of the file is compared before its content is parsed.
        var text = ReadVerifiedText(path, expectedSha256);
        using var document = JsonDocument.Parse(text);

        // Each lesson carries a number, a source text, a translation and phrase mappings.
        var lessons = document.RootElement.GetProperty("lessons").EnumerateArray()
            .Select(element => new TranslationLessonRow(
                element.GetProperty("id").GetString()!,
                element.GetProperty("source").GetString()!,
                element.GetProperty("chosen").GetString()!,
                element.GetProperty("phrase_mappings").EnumerateArray()
                    .Select(m => new TranslationLessonPhrase(
                        m.GetProperty("source_phrase").GetString()!,
                        m.GetProperty("target_phrase").GetString()!))
                    .ToArray()))
            .ToArray();

        // Minimality is the owner's requirement: a batch of exactly eight lessons.
        Assert.Equal(8, lessons.Length);
        return lessons;
    }

    /// <summary>
    /// Reads the text file of a fixture and compares the fingerprint of its exact
    /// bytes with the fixed value.
    /// </summary>
    private static string ReadVerifiedText(string path, string expectedSha256)
    {
        // The fixture file must exist in its place.
        Assert.True(File.Exists(path), "FIXTURE_FILE_NOT_FOUND:" + path);

        // The fingerprint is computed over the exact bytes of the file and not over the parsed form.
        var bytes = File.ReadAllBytes(path);
        var actual = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        Assert.Equal(expectedSha256, actual);

        // Reading as text removes the byte order mark if the file has one.
        return File.ReadAllText(path);
    }

    /// <summary>Finds the repository root by the solution file.</summary>
    private static string RepositoryRoot()
    {
        // The search goes up from the build directory of the tests.
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("TRANSLATION_MEMORY_REPOSITORY_ROOT_NOT_FOUND");
    }
}

/// <summary>One lesson of the fixture: what is presented and what it teaches.</summary>
public sealed record TranslationLessonRow(
    string Id,
    string Source,
    string Chosen,
    IReadOnlyList<TranslationLessonPhrase> PhraseMappings);

/// <summary>One phrase mapping of a lesson: the source phrase and its translation.</summary>
public sealed record TranslationLessonPhrase(string SourcePhrase, string TargetPhrase);

/// <summary>
/// The four bundles of the training check of the translation memory and its load. The training
/// happens once in the common receipt of the class; not one bundle repeats it.
/// </summary>
public sealed class TranslationMemoryFrozenPanelAndRestoreTests
    : IClassFixture<TranslationMemoryFrozenPanelFixture>
{
    // The common receipt of the training and the readings, one for the whole class.
    private readonly TranslationMemoryFrozenPanelFixture _receipt;

    /// <summary>Accepts the common receipt of the class.</summary>
    public TranslationMemoryFrozenPanelAndRestoreTests(TranslationMemoryFrozenPanelFixture receipt)
        // The receipt is kept to be read by the bundles below.
        => _receipt = receipt;

    // The nineteen rows of the panel acquired by the historical training batch: eight
    // exact, three close and eight composite. The historical guide is 19 right
    // answers of 24. The requirement is held BY NAME, by the number of each row:
    // the total sum "exactly 19" would allow the acquisition of one row to cover
    // the loss of another one unnoticed.
    private static readonly string[] MasteredRowIds =
    [
        // Eight exact requests: verbatim the phrases that the batch taught.
        "x01", "x02", "x03", "x04", "x05", "x06", "x07", "x08",
        // Three close requests: the same phrase with another article.
        "n01", "n02", "n03",
        // Eight composite requests: the actions and the objects of the lessons in new pairs.
        "ev01", "ev02", "ev03", "ev04", "ev05", "ev06", "ev07", "ev08"
    ];

    // Five edge requests: a negation, a quantity, two objects, a question and
    // an unfamiliar object. Historically zero of five of them are right, and this is
    // an OBSERVATION and not a desired reference. So their correctness is neither
    // required nor forbidden here: they must only stay visible in the report,
    // so that a correction of the edge cannot be hidden, but cannot be declared
    // a breakage of the check either.
    private static readonly string[] EdgeRowIds = ["cc01", "cc02", "cc03", "cc04", "cc05"];

    /// <summary>
    /// Names those of the nineteen acquired rows that in the given set
    /// of answers have stopped being right. The check goes by the number of each row and
    /// not by their total sum: the acquisition of an edge case must not cover
    /// the loss of a previously acquired translation.
    /// </summary>
    private static string[] LostMasteredRows(
        IReadOnlyList<FrozenPanelAnswer> answers,
        IReadOnlyList<FrozenGoldCase> gold)
    {
        // The verdicts over the whole panel are laid out by the number of the request.
        var byId = TranslationMemoryPanelScorer.Verdicts(answers, gold).ToDictionary(v => v.Id);

        // Out of the nineteen acquired rows the missing and the wrong ones are selected;
        // the order is fixed so that the error message is reproducible.
        return MasteredRowIds
            .Where(id => !byId.TryGetValue(id, out var verdict) || !verdict.Correct)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Names the edge requests that stayed in the examiner's report. This is a check
    /// of the visibility of the edge and not of its correctness.
    /// </summary>
    private static string[] EdgeRowsInReport(
        IReadOnlyList<FrozenPanelAnswer> answers,
        IReadOnlyList<FrozenGoldCase> gold)
        // Out of the verdicts over the whole panel the edge ones are selected and sorted by number.
        => TranslationMemoryPanelScorer.Verdicts(answers, gold)
            .Where(verdict => verdict.Bucket == "edge")
            .Select(verdict => verdict.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Bundle 1. One training batch of eight lessons changes the answers of the ordinary
    /// translation flow on the frozen panel: before the training there are no right ones,
    /// after the training there are nineteen of twenty-four.
    /// </summary>
    [Fact]
    public void OneBatchOfEightLessonsChangesTheFrozenPanelFromZeroToNineteen()
    {
        // The expected is taken from the FROZEN reference and not from the trained model.
        var before = TranslationMemoryPanelScorer.Score(_receipt.BeforeTraining, _receipt.Gold);
        var after = TranslationMemoryPanelScorer.Score(_receipt.AfterTraining, _receipt.Gold);

        // The training was exactly one batch of eight rows.
        Assert.Equal(8, _receipt.RowsTrained);

        // Before the training the panel does not give a single right answer.
        Assert.Equal(0, before.Correct);

        // Before the training the panel does not answer at all: there is no trained reader yet.
        Assert.Equal(0, before.Answered);

        // After one batch each of the nineteen acquired rows must
        // answer correctly, and this is checked BY NAME, by the number of the row.
        // The historical guide is the former one, 19 right of 24; it does not serve as a
        // ceiling, so an answer above the guide does not break the check.
        var lostAfterTraining = LostMasteredRows(_receipt.AfterTraining, _receipt.Gold);
        Assert.True(
            // Not one acquired row is lost.
            lostAfterTraining.Length == 0,
            // The message names precisely the rows that have stopped being right.
            "ОСВОЕННЫЕ_СТРОКИ_ПОТЕРЯНЫ: " + string.Join(", ", lostAfterTraining)
                + $"; фактический счёт {after.Correct} из {after.Total}"
                + "; исторический ориентир 19 из 24");

        // The score by the kinds of requests: the exact, the close and the composite ones are closed whole.
        var byBucket = TranslationMemoryPanelScorer.ScoreByBucket(_receipt.AfterTraining, _receipt.Gold);
        Assert.Equal(8, byBucket["exact"].Correct);
        Assert.Equal(3, byBucket["near"].Correct);
        Assert.Equal(8, byBucket["composition"].Correct);

        // All five edge requests stay VISIBLE in the report by names:
        // cc01…cc05 are counted and named. Their correctness is no longer required:
        // the historical 0 right of 5 are preserved as an observation and not as a reference,
        // so a corrected edge translation does not break this check.
        Assert.Equal(EdgeRowIds, EdgeRowsInReport(_receipt.AfterTraining, _receipt.Gold));
        Assert.Equal(5, byBucket["edge"].Total);
    }

    /// <summary>
    /// Bundle 2. The exchange of the target words of two training actions, "to check" and
    /// "to delete", gives thirteen right answers instead of nineteen, and exactly
    /// six previously right answers change. This is a control of the dependence of the answer
    /// on the training material and not a candidate for an improvement.
    /// </summary>
    [Fact]
    public void SwappingTwoTrainedActionsDropsThePanelToThirteenAndChangesSixAnswers()
    {
        // The score of the honest machine is needed by the report as a historical guide (19 right
        // of 24), but it no longer serves as a ceiling of quality.
        var honest = TranslationMemoryPanelScorer.Score(_receipt.AfterTraining, _receipt.Gold);

        // The honest material must hold all nineteen acquired rows, and
        // this is checked by name and not by their total sum.
        var lostOnHonest = LostMasteredRows(_receipt.AfterTraining, _receipt.Gold);
        Assert.True(
            // Not one acquired row is lost on the honest material.
            lostOnHonest.Length == 0,
            // The message names precisely the lost rows and preserves the guide.
            "ОСВОЕННЫЕ_СТРОКИ_ПОТЕРЯНЫ_НА_ЧЕСТНОМ_МАТЕРИАЛЕ: " + string.Join(", ", lostOnHonest)
                + $"; фактический счёт {honest.Correct} из {honest.Total}"
                + "; исторический ориентир 19 из 24");

        // The verdicts for each request from both machines.
        var honestVerdicts = TranslationMemoryPanelScorer.Verdicts(_receipt.AfterTraining, _receipt.Gold)
            .ToDictionary(v => v.Id);
        var swappedVerdicts = TranslationMemoryPanelScorer.Verdicts(_receipt.AfterSwappedActions, _receipt.Gold)
            .ToDictionary(v => v.Id);

        // The previously right answers that stopped being right after the exchange.
        // The comparison is limited to the nineteen acquired rows: this is the
        // area of the causal control. A corrected edge case of the honest
        // machine must not get here as a "loss" and break the control.
        var changed = MasteredRowIds
            .Where(id => honestVerdicts[id].Correct && !swappedVerdicts[id].Correct)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        // Exactly six answers change, and these are precisely the requests whose actions
        // were exchanged in the training material. The other thirteen acquired
        // rows were not affected by the exchange; hence the historical 13 right of 24, which
        // now follow from the control by name and are not fixed as a sum.
        Assert.Equal(new[] { "ev01", "ev02", "n01", "n02", "x01", "x02" }, changed);
    }

    /// <summary>
    /// Bundle 3. A separate machine opened from the saved snapshot without a single
    /// new lesson repeats all twenty-four observed answers and
    /// preserves nineteen right ones of twenty-four.
    /// </summary>
    [Fact]
    public void ColdMachineOpenedFromTheSnapshotRepeatsAllTwentyFourAnswersWithoutTraining()
    {
        // This check did not train the opened machine at all: there are exactly two trainings,
        // and both relate to the two trained machines above.
        Assert.Equal(2, _receipt.MemoryTrainingCalls);

        // The opened machine carries the accumulated fact of training and one training batch.
        Assert.True(_receipt.RestoredHasStructuredTraining);
        Assert.Equal(1, _receipt.RestoredTrainingHistoryCount);

        // The answers of the trained and of the opened machine are matched by the number of the request.
        var trained = _receipt.AfterTraining.ToDictionary(a => a.Id);
        var cold = _receipt.AfterColdRestore.ToDictionary(a => a.Id);

        // The match is judged by the value: the text of the answer itself, the verdict
        // and the selected translation adapter are compared and not only the number of entries.
        var matched = trained.Values.Count(a =>
            cold[a.Id].Actual == a.Actual &&
            cold[a.Id].Verdict == a.Verdict &&
            cold[a.Id].AdapterId == a.AdapterId);

        // All twenty-four observed answers matched.
        Assert.Equal(24, matched);

        // The opened machine must preserve each of the nineteen acquired
        // rows, and this is checked by name. The historical guide is 19 right
        // of 24; it does not serve as a ceiling here either, because an improvement of the edge
        // is carried over by the saved snapshot together with all the rest of the state.
        var coldScore = TranslationMemoryPanelScorer.Score(_receipt.AfterColdRestore, _receipt.Gold);
        var lostAfterRestore = LostMasteredRows(_receipt.AfterColdRestore, _receipt.Gold);
        Assert.True(
            // Not one acquired row is lost after the restoration.
            lostAfterRestore.Length == 0,
            // The message names precisely the rows that were not restored.
            "ОСВОЕННЫЕ_СТРОКИ_ПОТЕРЯНЫ_ПОСЛЕ_ВОССТАНОВЛЕНИЯ: " + string.Join(", ", lostAfterRestore)
                + $"; фактический счёт {coldScore.Correct} из {coldScore.Total}"
                + "; исторический ориентир 19 из 24");

        // A named boundary, measured and not assumed: the historical
        // snapshot of the cold reading experiment is rejected by the current load,
        // because it carries the old map of the exact memory without a topic.
        Assert.Equal("CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED", _receipt.HistoricalDonorRefusalCode);
    }

    /// <summary>
    /// Bundle 4. Reading a restored exact translation: from a separate machine
    /// opened from the snapshot a familiar phrase returns verbatim the translation
    /// that it was taught. One known example is enough.
    /// </summary>
    [Fact]
    public void RestoredMachineReturnsTheExactTrainedTranslationOfAKnownPhrase()
    {
        // The known example is the first lesson of the batch; its translation is taken from the
        // lesson itself and not from the actual answer of the model.
        var lesson = _receipt.Lessons[0];
        Assert.Equal("validate the file", lesson.Source);

        // In the frozen panel a case of the exact kind corresponds to this request.
        var panelCase = _receipt.Panel.Single(c => c.Source == lesson.Source);
        Assert.Equal("exact", panelCase.Bucket);

        // The answer of the opened machine to this request.
        var answer = _receipt.AfterColdRestore.Single(a => a.Id == panelCase.Id);

        // The absence of the mark of the initial bootstrap is not a proof by
        // itself, so the restored text itself is compared.
        Assert.Equal(lesson.Chosen, answer.Actual);

        // The answer came by the real branch of translation and not by the initial bootstrap.
        Assert.False((answer.AdapterId ?? string.Empty).StartsWith("bootstrap-", StringComparison.Ordinal));
    }
}

/// <summary>
/// A separate frozen examiner of the panel. Exactly two actions
/// of the experiment's original examiner are transferred: bringing an answer to a comparable form and delivering
/// a verdict by the signs of the meaning. The examiner reads the reference and does NOT turn either to
/// the model or to the training.
/// </summary>
internal static class TranslationMemoryPanelScorer
{
    /// <summary>
    /// Brings an answer to a comparable form: lower case, "ё" (yo) to "е" (ye), removal of
    /// edge punctuation and spaces, reduction of spaces to one.
    /// </summary>
    internal static string Normalize(string? value)
    {
        // An empty answer is brought to an empty string.
        var text = (value ?? string.Empty).ToLowerInvariant().Replace('ё', 'е');

        // Only the edge punctuation listed in the original rule is removed.
        text = Regex.Replace(text, "^[\\s.,!?;:«»\"']+|[\\s.,!?;:«»\"']+$", string.Empty);

        // Any sequence of whitespace characters is reduced to one space.
        text = Regex.Replace(text, "\\s+", " ");

        // The edge spaces are removed finally.
        return text.Trim();
    }

    /// <summary>
    /// Delivers a verdict on one answer: whether it answered at all and whether it is right in meaning.
    /// A refusal and the initial bootstrap do not count as a right translation.
    /// </summary>
    internal static FrozenPanelVerdict Assess(FrozenPanelAnswer answer, FrozenGoldCase gold)
    {
        // The comparable form of the answer.
        var text = Normalize(answer.Actual);

        // The name of the selected translation adapter.
        var adapter = answer.AdapterId ?? string.Empty;

        // Only a successful call with the verdict "translated", a
        // non-empty text and a real branch of translation counts as an answer.
        var answered = answer.Success
            && answer.Verdict == "TRANSLATED"
            && text.Length > 0
            && !adapter.StartsWith("bootstrap-", StringComparison.Ordinal)
            && !adapter.EndsWith("-fallback", StringComparison.Ordinal);

        // The sign of negation is looked for as a separate word and not as a substring.
        var negative = Regex.IsMatch(text, "(^|\\s)не(\\s|$)");

        // The sign of a question is looked for in the RAW answer: the question mark is preserved there.
        var question = Regex.IsMatch(answer.Actual ?? string.Empty, "\\?|(^|\\s)ли(\\s|$)");

        // The action and the object must be present in the answer.
        var action = Regex.IsMatch(text, gold.Action);
        var hasObject = Regex.IsMatch(text, gold.Object);

        // Polarity: a negation is required only where the reference requires it.
        var polarity = gold.Mode == "negative" ? negative : !negative;

        // The quantity is checked only for the case about a quantity.
        var quantity = gold.Mode != "quantity" || Regex.IsMatch(text, gold.Quantity ?? string.Empty);

        // The second object is checked only for the case about two objects.
        var secondObject = gold.Mode != "two_objects" || Regex.IsMatch(text, gold.SecondObject ?? string.Empty);

        // The kind of the statement: a question is required only where the reference requires it.
        var questionMode = gold.Mode == "question" ? question : !question;

        // The answer must match one of the translations listed in the reference.
        var listed = gold.Accepted.Select(Normalize).Contains(text);

        // An answer that passed all the named signs at once counts as right.
        var correct = answered && listed && action && hasObject && polarity && quantity && secondObject && questionMode;
        return new FrozenPanelVerdict(answer.Id, answer.Bucket, answered, correct);
    }

    /// <summary>Delivers the verdicts over the whole panel.</summary>
    internal static IReadOnlyList<FrozenPanelVerdict> Verdicts(
        IReadOnlyList<FrozenPanelAnswer> answers,
        IReadOnlyList<FrozenGoldCase> gold)
    {
        // The reference is looked up by the number of the request: matching by order is forbidden,
        // so that a shift of the list does not pass unnoticed.
        var byId = gold.ToDictionary(g => g.Id);
        return answers.Select(answer => Assess(answer, byId[answer.Id])).ToArray();
    }

    /// <summary>Counts the total score over the whole panel.</summary>
    internal static FrozenPanelScore Score(
        IReadOnlyList<FrozenPanelAnswer> answers,
        IReadOnlyList<FrozenGoldCase> gold)
    {
        // The score is made up of the verdicts for each request.
        var verdicts = Verdicts(answers, gold);
        return new FrozenPanelScore(
            verdicts.Count,
            verdicts.Count(v => v.Answered),
            verdicts.Count(v => v.Correct));
    }

    /// <summary>Counts the score separately for each kind of the panel's requests.</summary>
    internal static IReadOnlyDictionary<string, FrozenPanelScore> ScoreByBucket(
        IReadOnlyList<FrozenPanelAnswer> answers,
        IReadOnlyList<FrozenGoldCase> gold)
    {
        // The verdicts are grouped by the kind of the request.
        var verdicts = Verdicts(answers, gold);
        return verdicts
            .GroupBy(v => v.Bucket)
            .ToDictionary(
                group => group.Key,
                group => new FrozenPanelScore(
                    group.Count(),
                    group.Count(v => v.Answered),
                    group.Count(v => v.Correct)));
    }
}
