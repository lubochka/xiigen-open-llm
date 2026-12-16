// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the remainder of R26 in the translator (the address "The remainder of R25 and R26" of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md; the row "Then · R25 / R26" of the repair plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-15/
// repair-plan.md).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// The regular handler of batch 029 takes the training history, takes one new candidate,
// trains the translator and reads the held-out rows. The admission of a contrast by a manual
// passport is already checked by a separate file. The remainder is something else: after the training nobody has ever
// asked THE SAME trained machine for both polarities of one phrase, the affirmative
// "этот важный файл уже доступен" ("this important file is already available") and its negation "этот важный файл уже не доступен" ("this important file is no longer available").
// While there is no such reading, the report cannot show whether the new lesson got to the translator:
// the held-out exam row is another, unfamiliar phrase.
//
// WHAT EXACTLY IS IN THE WAY. The handler creates the trained machine inside itself
// (27.TranslationDomain/TranslationBatch029Runner.cs:193 «var machine = new
// TranslationMachine();») and does not give it out. Only numbers, a version string
// and the results on the held-out rows get into the report. The report's field CheckpointRef comes from
// ExportAsync (:248 and :280) and is a VERSION MARK and not a path to the weights: it cannot be opened
// as a file. So reading both polarities from the same instance was
// technically impossible, neither right away nor by a cold reading.
//
// WHAT THIS FILE DOES NOT PROVE: the quality of translation in general, the work on live data,
// speed, memory and the machine's ability to understand meaning. It proves exactly one thing: what
// precisely is read from the trained instance after one admitted contrast.
//
// A CHANGE OF EXPECTATIONS ON 15 NOVEMBER. The former edition of arm B required of the product, for an
// UNPRESENTED negative command, exactly one specific wrong answer:
// the verbatim affirmative text of the familiar lesson, the absence of a negation in the answer,
// the absence of a refusal and one specific level of memory as the source. This fixed a defect
// of the setup of the experiment and not an obligation of the product: in those lessons one and the same
// placeholder served as the rejected answer, the model was not taught to distinguish "не удаляй файл" ("do not delete the file") and "удали файл" ("delete the file") as a right and
// a wrong answer, so an improvement of the free output brought down a green
// test with a fully correct admission of the pair. Now exactly three things are asserted: the admission
// of its own pair and the absence of a record of the foreign one (one to zero), the preservation of the presented
// positive lesson and the fact that precisely the requested row is read from its own
// learned cell. The actual text of the answer to an unpresented command, its source,
// the refusal flag and the actual polarity are recorded as an OBSERVATION into the output of the run and
// into the evidence file and not as an expectation.
//
// WHAT MUST NOT BE DONE HERE (a bad example, in our own words): a new
// expectation of this small test must be made neither of a known error (a verbatim affirmative answer to
// a negative question), nor of a mandatory refusal to translate, nor of a right generalisation
// ("no longer available" without a presented lesson). Any of these three variants would again
// turn an observation into a requirement on untrained behaviour. The production rule
// of translation, the threshold of near neighbours and the refusal contract are not changed by this file.

namespace LlmFromScratch.Tests;

using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

public sealed class TranslationBatch029BothPolaritiesReadoutTests
{
    // A lesson of the training history: it is already learned and comes from the corpus and not from a new batch.
    private const string HistoryId = "P65-t01";
    private const string HistorySource = "Этот важный файл уже доступен";
    private const string HistoryTarget = "This important file is already available";

    // The contrast: it differs by the single word "не" ("not"), the meaning is the reverse.
    private const string ContrastId = "P65-t02";
    private const string ContrastSource = "Этот важный файл уже не доступен";
    private const string ContrastTarget = "This important file is no longer available";

    // A separate exam row: quite another phrase, the handler needs it as a held-out one.
    private const string ExamId = "P65-t04";
    private const string ExamSource = "Открой красную папку";
    private const string ExamTarget = "Open the red folder";

    // A receipt of a manual review of the required form: exactly 64 hexadecimal characters.
    private const string ReviewReceipt =
        "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    // The distinguishing pieces of meaning: by them, and only by them, it is decided whether the answers are opposite.
    private const string AffirmativeMeaning = "already available";
    private const string NegativeMeaning = "no longer available";

    // The names of the two requested readings: by them the report finds which row exactly was asked for.
    private const string AffirmativeReadId = "history-affirmative";
    private const string NegativeReadId = "contrast-negative";

    // The output sink of the run: the observation that is no longer an expectation goes here.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The constructor receives the output sink of the run from xUnit itself.
    public TranslationBatch029BothPolaritiesReadoutTests(Xunit.Abstractions.ITestOutputHelper output)
        => _output = output;

    // ── Arm A: both polarities from the same trained instance ────────────────

    // After one admitted contrast THE SAME machine trained inside
    // the handler must give both meanings: the affirmative one of the old lesson and
    // the negative one of the new lesson. The actual text given out is checked.
    [Fact]
    public async Task ArmA_BothPolaritiesAreReadFromTheSameTrainedInstance()
    {
        var fixture = TranslationBatch029ReadoutFixture.Create();
        try
        {
            var reportResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId),
                postTrainingReads: BothPolarityReads());

            Assert.True(reportResult.IsSuccess, reportResult.ErrorMessage);
            var report = reportResult.Value!;

            // The admission is already checked earlier: the lessons of two pairs are trained, of the history and of the contrast.
            // Now there are four of them and not six: in both pairs the rejected side is written as one
            // marker without the text of a wrong translation, so the verifier lesson for them
            // is no longer created: it would require calling a right translation a wrong one.
            // The parser and executor lessons stay. The core of this check has not changed:
            // it is about the admission of its own pair and about the fact that both
            // meanings are read from the same trained machine, the affirmative one of the old lesson and the negative one of the new lesson.
            Assert.Equal(4, report.UnitExamplesTrained);

            var reads = CollectReadsExposedByTheReport(report);

            // The affirmative phrase: the answer carries "already available" and does not carry a negation.
            AssertMeaningOfRead(reads, HistorySource, AffirmativeMeaning, NegativeMeaning);

            // The negative phrase: the answer carries "no longer available" and does not carry an affirmation.
            AssertMeaningOfRead(reads, ContrastSource, NegativeMeaning, AffirmativeMeaning);

            // Both readings are performed by the product with the saved topic and the saved direction,
            // and both are answered by the exact memory by the pair "topic + source": these are the product's metrics.
            Assert.Equal(2, report.PostTrainingReads.Count);
            Assert.All(report.PostTrainingReads, read =>
            {
                Assert.Equal("general", read.TopicDomain);
                Assert.Equal("ru", read.SourceLanguage);
                Assert.Equal("en", read.TargetLanguage);
                Assert.EndsWith("-exact-source", read.AdapterId, StringComparison.Ordinal);
                Assert.False(read.BootstrapFallback);
            });

            // A verbatim match with the named expectation is an honest sign instead of a marker.
            Assert.All(report.PostTrainingReads, read => Assert.True(
                read.ExactMatch,
                $"чтение «{read.SourceText}» дало «{read.ActualTranslation}» вместо «{read.ExpectedTranslation}»"));
        }
        finally
        {
            fixture.Delete();
        }
    }

    // ── Arm C: what exactly the report returns instead of the trained machine ───────────

    // The report's CheckpointRef is a version mark and not a path to the weights: it cannot be opened by a regular
    // file reading. This is fixed separately so that no future edit
    // passes this string off as a saved model.
    [Fact]
    public async Task ArmC_ReportCheckpointRefIsNotAPathToSavedWeights()
    {
        var fixture = TranslationBatch029ReadoutFixture.Create();
        try
        {
            var reportResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId));

            Assert.True(reportResult.IsSuccess, reportResult.ErrorMessage);
            var report = reportResult.Value!;

            // The string exists, but it is neither an absolute path nor an existing file.
            Assert.False(string.IsNullOrWhiteSpace(report.CheckpointRef));
            Assert.False(Path.IsPathRooted(report.CheckpointRef));
            Assert.False(File.Exists(report.CheckpointRef));

            // A regular restoration by this string refuses, and the refusal is named exactly.
            var load = await TranslationMachine.LoadCheckpointAsync(report.CheckpointRef);
            Assert.False(load.IsSuccess);
            Assert.Equal("CHECKPOINT_NOT_FOUND", load.ErrorCode);
        }
        finally
        {
            fixture.Delete();
        }
    }

    // ── Arm D: why the marker "This" cannot be a verdict ──────────────────

    // For both polarities the product's marker extractor gives ONE AND THE SAME word, so
    // a substitution of the affirmative answer for the negative one passes the marker check. What decides are
    // the actual texts and an exact match and not the content of the marker.
    [Fact]
    public void ArmD_ProductMarkerIsIdenticalForBothPolaritiesSoItCannotBeTheVerdict()
    {
        var affirmativeMarker = TranslationStructuredBatchBuilder.ExtractProductMarker(HistoryTarget);
        var negativeMarker = TranslationStructuredBatchBuilder.ExtractProductMarker(ContrastTarget);

        // One and the same marker in translations opposite in meaning.
        Assert.Equal(affirmativeMarker, negativeMarker);

        // The substitution: an affirmative answer to a negative question passes the marker check.
        Assert.Contains(negativeMarker, HistoryTarget, StringComparison.OrdinalIgnoreCase);

        // While the check by meaning rejects the same substitution.
        Assert.DoesNotContain(NegativeMeaning, HistoryTarget, StringComparison.OrdinalIgnoreCase);
        Assert.NotEqual(ContrastTarget, HistoryTarget);
    }

    // ── Arm B: a confirmation moved to the neighbouring pair ─────────────────

    // Exactly one thing changes: the key of the manual confirmation moves from the contrast to the
    // neighbouring exam pair. What is expected is a refusal of admission precisely to the contrast,
    // the preservation of the former lesson and the reading of precisely the requested row. The number of training rows in
    // the report equals one in both cases, so by itself it does not say who
    // got the lesson: this is told by the counter of admitted rows and by the number of unit lessons.
    // The text of the answer to an unpresented negative command is not an expectation here:
    // it is recorded into the output of the run as an observation.
    [Fact]
    public async Task ArmB_ConfirmationMovedToTheNeighbourKeepsTheOldLessonAndRecordsNoNewOne()
    {
        var fixture = TranslationBatch029ReadoutFixture.Create();
        try
        {
            // Its own passport: the contrast is admitted.
            var ownResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId),
                postTrainingReads: BothPolarityReads());

            // A foreign passport: the same, but the confirmation is written out for the neighbouring pair.
            var foreignResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ExamId),
                postTrainingReads: BothPolarityReads());

            // Both launches are successful: it is the admission of the pair that must refuse and not the whole handler.
            Assert.True(ownResult.IsSuccess, ownResult.ErrorMessage);
            Assert.True(foreignResult.IsSuccess, foreignResult.ErrorMessage);
            var own = ownResult.Value!;
            var foreign = foreignResult.Value!;

            // One and the same number of training rows with a different outcome of the admission.
            Assert.Equal(own.TrainRows, foreign.TrainRows);
            Assert.Equal(1, foreign.TrainRows);

            // With its own passport one is admitted, with a foreign one not a single one.
            Assert.Equal(1, own.FilteredBatchTrainRows);
            Assert.Equal(0, foreign.FilteredBatchTrainRows);
            // With its own passport the lessons of two pairs are trained, four and not six: in both pairs
            // the rejected side is one marker without the text of a wrong translation, and a verifier
            // lesson that would teach to reject a right translation is no longer created.
            // The core of this check has not changed: it is about the admission of precisely its own pair, one to zero,
            // and about the addressing of the lesson, whose passport let the pair into the training.
            Assert.Equal(4, own.UnitExamplesTrained);
            // With a foreign passport only the one history pair gets into the training, and it has
            // two lessons and not three: the rejected side of this pair is one marker without the text
            // of a wrong translation, so a verifier lesson that would require calling
            // a right translation a wrong one is no longer created. The parser and executor lessons
            // stay. The core of this check has not changed: it is about the admission of precisely its own pair,
            // one to zero, and about the addressing of the lesson.
            Assert.Equal(2, foreign.UnitExamplesTrained);

            var foreignReads = CollectReadsExposedByTheReport(foreign);

            // Assertion 2 of 3. The former lesson is intact: the presented affirmative phrase
            // is still translated correctly and without the reverse meaning.
            AssertMeaningOfRead(foreignReads, HistorySource, AffirmativeMeaning, NegativeMeaning);

            // Assertion 3 of 3. Precisely the requested row is read, and it is read from its own
            // learned cell: the reading with the name of the familiar lesson carries the source that
            // was asked for, gives this lesson verbatim and comes from the level of exact memory by the pair
            // "topic + source". This is "that key, that lesson"; for the unpresented row
            // nothing is required here.
            var affirmativeRead = Assert.Single(foreign.PostTrainingReads
                .Where(read => string.Equals(read.ReadId, AffirmativeReadId, StringComparison.Ordinal)));
            Assert.Equal(HistorySource, affirmativeRead.SourceText);
            Assert.Equal(HistoryTarget, affirmativeRead.ActualTranslation);
            Assert.EndsWith("-exact-source", affirmativeRead.AdapterId, StringComparison.Ordinal);

            // The product read the negative row too: it is in the report under its own name and
            // with its own source. What exactly it answered to it, this test does not require.
            var negativeRead = Assert.Single(foreign.PostTrainingReads
                .Where(read => string.Equals(read.ReadId, NegativeReadId, StringComparison.Ordinal)));
            Assert.Equal(ContrastSource, negativeRead.SourceText);

            // AN OBSERVATION AND NOT AN EXPECTATION. The actual answer to an unpresented negative
            // command, its source, the refusal flag and the actual polarity are written into the output
            // of the run. The former edition required here the verbatim affirmative text, the level of
            // near neighbours as the source and the absence of a refusal; this was fixing a defect
            // of the setup of the experiment: the model was not taught to distinguish these two meanings. So an improvement
            // of the answer does not break the test, and a worsening is not hidden: the values are visible in the log.
            _output.WriteLine("НАБЛЮДЕНИЕ (не ожидание) по непредъявленной отрицательной команде:");
            _output.WriteLine($"  запрос: «{negativeRead.SourceText}»");
            _output.WriteLine($"  фактический текст ответа: «{negativeRead.ActualTranslation}»");
            _output.WriteLine($"  источник ответа по показанию продукта: «{negativeRead.AdapterId}»");
            _output.WriteLine($"  продукт отказался переводить: {(negativeRead.BootstrapFallback ? "да" : "нет")}");
            _output.WriteLine($"  фактическая полярность: {DescribeObservedPolarity(negativeRead.ActualTranslation)}");

            // Assertion 2 of 3 for its own passport: the admitted lesson is read with the reverse meaning,
            // that is, the presented pair really reached the translator.
            AssertMeaningOfRead(
                CollectReadsExposedByTheReport(own), ContrastSource, NegativeMeaning, AffirmativeMeaning);
        }
        finally
        {
            fixture.Delete();
        }
    }

    // ── Arm E: without a request nothing changes ───────────────────────────────

    // A launch without a request for readings behaves exactly as before: the list of readings is empty,
    // there is no machine file, and all the former numbers and the answers on the held-out row match
    // the launch where the readings are requested. Parsing the report as text goes on working too.
    [Fact]
    public async Task ArmE_WithoutAReadRequestTheReportAndTheBehaviourAreUnchanged()
    {
        var fixture = TranslationBatch029ReadoutFixture.Create();
        try
        {
            var withoutRequestResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId));

            var withRequestResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId),
                postTrainingReads: BothPolarityReads());

            Assert.True(withoutRequestResult.IsSuccess, withoutRequestResult.ErrorMessage);
            Assert.True(withRequestResult.IsSuccess, withRequestResult.ErrorMessage);
            var withoutRequest = withoutRequestResult.Value!;
            var withRequest = withRequestResult.Value!;

            // Without a request there is not a single reading and not a single file.
            Assert.Empty(withoutRequest.PostTrainingReads);
            Assert.Null(withoutRequest.PostTrainingCheckpointRef);
            Assert.Null(withRequest.PostTrainingCheckpointRef);

            // All the former numbers of the training and of the run match.
            Assert.Equal(withoutRequest.TrainRows, withRequest.TrainRows);
            Assert.Equal(withoutRequest.FilteredBatchTrainRows, withRequest.FilteredBatchTrainRows);
            Assert.Equal(withoutRequest.UnitExamplesTrained, withRequest.UnitExamplesTrained);
            Assert.Equal(withoutRequest.UnitExamplesHeldOut, withRequest.UnitExamplesHeldOut);
            Assert.Equal(withoutRequest.RuntimeExactAccuracy, withRequest.RuntimeExactAccuracy);
            Assert.Equal(withoutRequest.RuntimeProductAccuracy, withRequest.RuntimeProductAccuracy);
            Assert.Equal(withoutRequest.RuntimeBootstrapRate, withRequest.RuntimeBootstrapRate);
            Assert.Equal(withoutRequest.CheckpointRef, withRequest.CheckpointRef);

            // And the answers on the held-out exam row are the same.
            Assert.Equal(
                withoutRequest.HeldOutResults.Select(row => (row.PairId, row.ActualTranslation)).ToArray(),
                withRequest.HeldOutResults.Select(row => (row.PairId, row.ActualTranslation)).ToArray());

            // The former parsing of the report as text goes on working and gives an empty list of readings.
            var roundTrip = JsonSerializer.Deserialize<TranslationBatch029RunReport>(
                JsonSerializer.Serialize(withoutRequest));
            Assert.NotNull(roundTrip);
            Assert.Empty(roundTrip!.PostTrainingReads);
            Assert.Null(roundTrip.PostTrainingCheckpointRef);
            Assert.Equal(withoutRequest.UnitExamplesTrained, roundTrip.UnitExamplesTrained);
        }
        finally
        {
            fixture.Delete();
        }
    }

    // ── Arm F: a cold reading from the file of PRECISELY this machine ──────────────────

    // On request the handler saves the same trained machine by the regular file API. The file
    // is opened by another object without repeated training, and both polarities are read again.
    // This is what distinguishes a real model file from the version mark in the CheckpointRef field.
    [Fact]
    public async Task ArmF_ColdReadFromTheSavedFileOfThatSameMachineKeepsBothPolarities()
    {
        var fixture = TranslationBatch029ReadoutFixture.Create();
        try
        {
            var checkpointPath = Path.Combine(fixture.Root, "trained-machine-checkpoint.json");

            var reportResult = await TranslationBatch029Runner.RunAsync(
                fixture.BatchSourcePath,
                trainRows: 1,
                heldOutRows: 1,
                additionalTrainingRoot: fixture.CorpusRoot,
                verifiedContrasts: BuildManifestFor(ContrastId),
                postTrainingReads: BothPolarityReads(),
                postTrainingCheckpointPath: checkpointPath);

            Assert.True(reportResult.IsSuccess, reportResult.ErrorMessage);
            var report = reportResult.Value!;

            // The write receipt names a real file and not a version string.
            Assert.Equal(Path.GetFullPath(checkpointPath), report.PostTrainingCheckpointRef);
            Assert.True(File.Exists(checkpointPath));
            Assert.NotEqual(report.CheckpointRef, report.PostTrainingCheckpointRef);

            // The topic and the direction are saved in the record itself: the exact memory is addressed by the pair
            // "topic + source", and both lessons lie in the topic general of the RU_EN direction.
            var reopenedResult = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            Assert.True(reopenedResult.IsSuccess, reopenedResult.ErrorMessage);
            var reopened = reopenedResult.Value!.Machine;

            var savedState = reopened.ExportCheckpoint();
            Assert.True(savedState.IsSuccess, savedState.ErrorMessage);
            var savedExecutor = Assert.Single(
                savedState.Value!.Executors.Where(unit => unit.Direction == TranslationDirection.RU_EN));
            Assert.Equal(2, savedExecutor.ExactSourceKeyVersion);
            Assert.NotNull(savedExecutor.TopicSourceMap);
            Assert.All(savedExecutor.TopicSourceMap!, cell => Assert.Equal("general", cell.TopicDomain));

            // A cold reading from the machine opened anew: both meanings are in place.
            var orchestrator = await reopened.GetOrchestratorAsync();
            Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

            var affirmative = await ReadThroughTheOrdinaryPath(
                orchestrator.Value!, HistorySource, "ru", "en", "general");
            var negative = await ReadThroughTheOrdinaryPath(
                orchestrator.Value!, ContrastSource, "ru", "en", "general");

            Assert.Equal(HistoryTarget, affirmative.Actual);
            Assert.Equal(ContrastTarget, negative.Actual);
            Assert.Contains(AffirmativeMeaning, affirmative.Actual, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(NegativeMeaning, affirmative.Actual, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(NegativeMeaning, negative.Actual, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(AffirmativeMeaning, negative.Actual, StringComparison.OrdinalIgnoreCase);

            // A loss of the direction in the request after the load must refuse and not answer:
            // without a language pair the product does not know which translator is being asked.
            var withoutDirection = await ReadWithoutMetadata(orchestrator.Value!, HistorySource);
            Assert.False(withoutDirection.IsSuccess);
            Assert.Equal("UNSUPPORTED_DIRECTION", withoutDirection.ErrorCode);

            // A loss of the topic in the request leads the answer away from the exact memory: the same question in a foreign topic
            // is no longer answered by the level "topic + source".
            var foreignTopic = await ReadThroughTheOrdinaryPath(
                orchestrator.Value!, HistorySource, "ru", "en", "finance");
            Assert.NotEqual("executor-ru_en-exact-source", foreignTopic.AdapterId);
            Assert.EndsWith("-exact-source", affirmative.AdapterId, StringComparison.Ordinal);
        }
        finally
        {
            fixture.Delete();
        }
    }

    // ── Common builders and checks ──────────────────────────────────────────

    // OneRead is the actual answer of the product to one named source.
    private sealed record OneRead(string Source, string Actual, string AdapterId, bool BootstrapFallback);

    // CollectReadsExposedByTheReport collects ALL the readings that the launch report shows
    // outside at all. A separate method is needed because the composition of these readings is the very
    // subject of the remainder of R26: while the handler gives out only the held-out rows, both polarities
    // will not appear here with any assertion.
    private static IReadOnlyList<OneRead> CollectReadsExposedByTheReport(
        TranslationBatch029RunReport report)
    {
        var reads = new List<OneRead>();

        // The held-out exam rows: these are the only readings of the former report.
        foreach (var row in report.HeldOutResults)
            reads.Add(new OneRead(row.SourceText, row.ActualTranslation, string.Empty, row.BootstrapFallback));

        // The readings after the training: it is exactly they that were missing in order to ask for both polarities.
        foreach (var row in report.PostTrainingReads)
            reads.Add(new OneRead(row.SourceText, row.ActualTranslation, row.AdapterId, row.BootstrapFallback));

        return reads;
    }

    // AssertMeaningOfRead requires that the named source be read and that its answer
    // carry exactly one side of the meaning. The refusal message is a human-readable one: it lists
    // what the report showed at all.
    private static void AssertMeaningOfRead(
        IReadOnlyList<OneRead> reads,
        string source,
        string requiredMeaning,
        string forbiddenMeaning)
    {
        var read = reads.FirstOrDefault(row =>
            string.Equals(row.Source?.Trim(), source, StringComparison.OrdinalIgnoreCase));

        Assert.True(
            read is not null,
            $"отчёт запуска не вернул ни одного чтения источника «{source}»; " +
            $"фактически прочитано: {DescribeReads(reads)}");

        Assert.False(
            read!.BootstrapFallback,
            $"на источник «{source}» продукт отказался переводить: «{read.Actual}»");

        Assert.Contains(requiredMeaning, read.Actual ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(forbiddenMeaning, read.Actual ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    // DescribeObservedPolarity names in human words which polarity actually
    // turned out to be in the text given out. This is a description of an observation for the run log and not a condition
    // of passing the test: not one branch here requires anything of the product.
    private static string DescribeObservedPolarity(string actual)
    {
        // An empty answer is described honestly too, so the text is taken with a protection against null.
        var text = actual ?? string.Empty;

        // Whether the negative piece of meaning is present in the answer or not.
        var hasNegative = text.Contains(NegativeMeaning, StringComparison.OrdinalIgnoreCase);

        // Whether the affirmative piece of meaning is present in the answer or not.
        var hasAffirmative = text.Contains(AffirmativeMeaning, StringComparison.OrdinalIgnoreCase);

        // Only the negative piece: the answer is read as a negative one.
        if (hasNegative && !hasAffirmative)
            return "отрицательная";

        // Only the affirmative piece: the answer is read as an affirmative one.
        if (hasAffirmative && !hasNegative)
            return "утвердительная";

        // Both pieces at once: the answer is a mixed one, and this too is recorded as it is.
        if (hasAffirmative && hasNegative)
            return "в ответе есть оба смысла";

        // Not a single distinguishing piece: the polarity is not determined by these two marks.
        return "ни один из двух различающих кусков смысла не найден";
    }

    // DescribeReads prints the actual composition of the readings for a human-readable message.
    private static string DescribeReads(IReadOnlyList<OneRead> reads)
        => reads.Count == 0
            ? "ни одного чтения"
            : string.Join("; ", reads.Select(row => $"«{row.Source}» -> «{row.Actual}»"));

    // BuildManifestFor writes out a valid manual passport for exactly one named
    // pair. Moving this key to the neighbouring pair is the negative case of the experiment.
    private static Dictionary<string, VerifiedTranslationContrast> BuildManifestFor(string candidateId)
    {
        var candidate = candidateId == ContrastId ? Contrast() : Exam();
        var history = History();

        return new Dictionary<string, VerifiedTranslationContrast>
        {
            [candidateId] = new(
                CandidateId: candidate.Id,
                ReferenceId: history.Id,
                ChangedLaw: VerifiedTranslationContrast.PolarityLaw,
                CandidateContentSha256: VerifiedTranslationContrast.ComputeContentSha256(candidate),
                ReferenceContentSha256: VerifiedTranslationContrast.ComputeContentSha256(history),
                ReviewReceiptSha256: ReviewReceipt,
                Verified: true)
        };
    }

    // BothPolarityReads asks to read exactly two rows after the training: the old
    // affirmative one and the new negative one, each with its own expected translation.
    private static IReadOnlyList<TranslationPostTrainingReadRequest> BothPolarityReads()
        => new[]
        {
            new TranslationPostTrainingReadRequest(AffirmativeReadId, HistorySource, HistoryTarget),
            new TranslationPostTrainingReadRequest(NegativeReadId, ContrastSource, ContrastTarget)
        };

    // ReadThroughTheOrdinaryPath asks the product one question by the same orchestrator path by which
    // the batch handler asks it: three marks of the request, the source language, the target language, the topic.
    private static async Task<OneRead> ReadThroughTheOrdinaryPath(
        ILogicalOrchestrator orchestrator,
        string source,
        string sourceLanguage,
        string targetLanguage,
        string topicDomain)
    {
        var runtime = await orchestrator.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r26-cold-read-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = sourceLanguage,
                ["target_language"] = targetLanguage,
                ["topic_domain"] = topicDomain
            }));

        Assert.True(runtime.IsSuccess, runtime.ErrorMessage);
        var actual = runtime.Value!.FinalHumanResult ?? string.Empty;

        return new OneRead(
            source,
            actual,
            runtime.Value!.FlowResult.Metrics.TryGetValue("adapter_id", out var adapterId)
                ? adapterId
                : string.Empty,
            actual.Contains(":BOOTSTRAP]", StringComparison.OrdinalIgnoreCase));
    }

    // ReadWithoutMetadata asks the same question WITHOUT the marks of language and topic: this way it is checked
    // that a loss of the direction in the request after the load refuses and does not answer silently.
    private static Task<OperationResult<LogicalOrchestratorResult>> ReadWithoutMetadata(
        ILogicalOrchestrator orchestrator,
        string source)
        => orchestrator.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r26-cold-read-no-metadata-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>()));

    private static TranslationTrainReadyPair History()
        => Pair(HistoryId, HistorySource, HistoryTarget);

    private static TranslationTrainReadyPair Contrast()
        => Pair(ContrastId, ContrastSource, ContrastTarget);

    private static TranslationTrainReadyPair Exam()
        => Pair(ExamId, ExamSource, ExamTarget);

    // Pair assembles a training pair of the form the handler needs: the direction Russian->
    // English, the family general, the row is fit for training.
    private static TranslationTrainReadyPair Pair(string id, string aSide, string chosen)
        => new(
            Id: id,
            Source: "r26-fixture",
            Direction: "RU_EN",
            PairFamily: "general",
            Prompt: "Translate:",
            ASide: aSide,
            Chosen: chosen,
            Rejected: "[WRONG: polarity_opposite.]",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

    // The harness of the launch: the training history corpus as a separate file with the name the handler needs
    // and a separate batch file with the candidate and the exam row.
    private sealed record TranslationBatch029ReadoutFixture(
        string Root,
        string CorpusRoot,
        string BatchSourcePath)
    {
        // Create lays out the harness in the temporary directory of the test run.
        internal static TranslationBatch029ReadoutFixture Create()
        {
            var root = Path.Combine(Path.GetTempPath(), $"r26-both-polarities-{Guid.NewGuid():N}");
            var corpusRoot = Path.Combine(root, "corpus");
            var corpusLevel = Path.Combine(corpusRoot, "level-1");
            var batchDirectory = Path.Combine(root, "batch");

            Directory.CreateDirectory(corpusLevel);
            Directory.CreateDirectory(batchDirectory);

            // The name of the corpus file is set by the handler: it looks for exactly this one in all the subdirectories.
            var corpusPath = Path.Combine(corpusLevel, "training-pairs-train-ready.jsonl");
            File.WriteAllText(corpusPath, ToJsonl(History()), Encoding.UTF8);

            // The batch file: the first row goes into the training, the second one into the exam.
            var batchSourcePath = Path.Combine(batchDirectory, "r26-batch-source.jsonl");
            File.WriteAllText(batchSourcePath, ToJsonl(Contrast(), Exam()), Encoding.UTF8);

            return new TranslationBatch029ReadoutFixture(root, corpusRoot, batchSourcePath);
        }

        // Delete removes the temporary harness after the run.
        internal void Delete()
        {
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }

        // ToJsonl writes the pairs in the same format in which the regular parser reads them.
        private static string ToJsonl(params TranslationTrainReadyPair[] pairs)
            => string.Join(Environment.NewLine, pairs.Select(pair => JsonSerializer.Serialize(pair)));
    }
}
