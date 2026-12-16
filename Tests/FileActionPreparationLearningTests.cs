// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Diagnostics;
using SemanticCompiler;
using LlmFromScratch.Tests.ExperimentFixes;

// A PERMANENT TEST of preparing the lessons of the recogniser of the action on a file
// (row 40 of the transfer queue, the work identifier FIX-KHC, the card about a single
// parse for the feature and for the action on a file).
//
// WHAT EXACTLY IS PROVEN HERE, in human words. The transfer is going to
// parse the source text of a lesson ONCE instead of twice and to pass one and the same
// parsed tree both into the computation of the features and into the computation of the label. The claim
// of the transfer is not a growth of accuracy but the same work cheaper. Therefore there is exactly one
// distinguishing property: the single parse must give THE SAME feature and THE SAME label
// that the two parses gave, and the feature must stay paired with ITS OWN label.
// It is precisely this that is checked below, by the trained table and not by the answers
// of the exam.
//
// WHERE THE EXPECTED VALUES COME FROM. From the saved observation of the experiment: the file
// of the set `historical-prepared.json` contains six prepared rows with their
// labels and feature vectors written out of the field `prepared` of the original
// observation. Not one expected value here is computed by the product
// labeller: otherwise the test would ask the defendant for its own verdict.
// The fingerprints of the set's files are compared with the passport on each reading.
//
// WHY THERE IS NO ACCURACY EXAM THROUGH THE ORDINARY COMPILATION HERE, and this is
// deliberate. There are two reasons, and the second is stronger than the first.
// The first: two exam rows out of four do not reach the labeller at all:
// the ordinary compilation discards them before the prediction with the refusal
// "No predicates extracted" (the text of the refusal is captured from the product itself and lies in
// the evidence of the work). The second: the two reachable rows carry ONE AND THE SAME expected
// label `ADD_METHOD`, so an exam on them is empty: a labeller that always
// answers `ADD_METHOD` would pass it whole. An empty exam proves
// nothing, and accuracy must not be asserted by it. All four rows of the set
// still stay in place untouched: the unreachable ones are reported as
// unreachable and not deleted.
//
// WHY THIS IS NOT A BYPASS OF THE CONSUMER. The file label has no production consumer at all
// now: the only path to it is the facade of project 12, and nobody in
// the product calls it, neither by creating the object nor through an interface.
// The analysis with the addresses lies in the evidence of the work. Therefore the trained table is not
// a bypass instead of a real consumer but the only place where
// the distinguishing property of the transfer is observable.
//
// WHAT THIS TEST DOES NOT DO. It does not assert accuracy. It does not assert a percentage
// of savings: the expense is recorded into the evidence as an observation of one run. It
// is not a proof of the admission of the transfer into the product.
public sealed class FileActionPreparationLearningTests
{
    // The tolerance of comparing the features: the historical numbers went through a write into text
    // and back, so a bit-for-bit comparison here would be nitpicking at the format
    // of the record and not at the product. The tolerance is narrow: it catches any substitution of the source
    // of the features, because the features of different lessons differ noticeably.
    private const double FeatureTolerance = 1e-6;

    [Fact]
    public void SharedParse_PreservesPreparedPairsThroughFacade()
    {
        // The data set is read from disk and compared with the passport by fingerprints.
        var fixture = FileActionPreparationFixture.Load();

        // Six training rows: this is how many the card assigned.
        Assert.Equal(6, fixture.Train.Count);

        // Six historical prepared rows: one for each lesson.
        Assert.Equal(fixture.Train.Count, fixture.Historical.Count);

        // The settings of the facade are fixed: the recogniser of the action is switched on, and
        // the optional neighbours are switched off, so that they do not affect the measurement.
        var options = new SemanticCompilerOptions
        {
            UseFileActionKnn = true,
            UseRegexPreprocessor = false,
            UseMethodKnn = false,
            UseStructuralKnn = false
        };

        // The real product facade and not a copy of the algorithm.
        var facade = new SemanticCompilerFacade(options: options);

        // Before the training the table must be empty.
        Assert.Empty(FileActionPreparationFixture.TrainedRows(facade));

        // The source texts of the lessons in the order of the set: it is precisely these that the training will see.
        var trainingSources = fixture.Train.Select(row => row.Source).ToArray();

        // The counter of the bytes allocated by THIS thread at the beginning of the measured window.
        // The thread and not the process: the tests of the project run in parallel, and a counter
        // of the whole process would catch the allocations of the neighbours.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        // The processor time of this process at the beginning of the window.
        var cpuBefore = Process.GetCurrentProcess().TotalProcessorTime;

        // The timestamp of the beginning of the window.
        var startedAt = Stopwatch.GetTimestamp();

        // THE MEASURED WINDOW: exactly one call of the preparation and the training.
        facade.TrainFileActionKnn(trainingSources);

        // The timestamp of the end of the window.
        var finishedAt = Stopwatch.GetTimestamp();

        // The processor time at the end of the window.
        var cpuAfter = Process.GetCurrentProcess().TotalProcessorTime;

        // The counter of the bytes allocated by the same thread at the end of the window.
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        // The trained table is read whole: the pairs "the features and the label".
        var rows = FileActionPreparationFixture.TrainedRows(facade);

        // The expense of the window in bytes.
        var allocatedInWindow = allocatedAfter - allocatedBefore;

        // The duration of the window in milliseconds.
        var wallMs = (finishedAt - startedAt) * 1000.0 / Stopwatch.Frequency;

        // The processor time of the window in milliseconds.
        var cpuMs = (cpuAfter - cpuBefore).TotalMilliseconds;

        // The greatest divergence of a feature over the whole table, for the evidence.
        var worstFeatureGap = 0.0;

        // Failures on unfit coordinates: a not-a-number or an infinity on either
        // side of the comparison. They are accumulated separately from the other remarks, so as
        // to be presented EXPLICITLY and BEFORE the tolerance check and not to dissolve in it.
        var nonFiniteCoordinates = new List<string>();

        // The accumulator of the labels read in the order of the training.
        var readLabels = new List<int>();

        // The comparison goes over the rows in the order of the training while it matches.
        for (var index = 0; index < Math.Min(rows.Count, fixture.Historical.Count); index++)
        {
            // The label read from the trained table.
            readLabels.Add(rows[index].Label);

            // The features of the same row of the trained table.
            var actual = rows[index].Features;

            // The historical features of the same lesson.
            var expected = fixture.Historical[index].Features;

            // While the lengths do not match, an element-by-element comparison is senseless.
            if (actual.Length != expected.Length)
                continue;

            // AN UNFIT VALUE OF A COORDINATE IS REJECTED EXPLICITLY AND BEFORE THE TOLERANCE
            // CHECK, and this is not nitpicking at the format of the record.
            //
            // Why it is so. NaN (Not a Number, a non-numeric floating-point
            // value) propagates in .NET through `Math.Max`: if at least
            // one of its two arguments is NaN, the result will be NaN too. And
            // any comparison with NaN, including "the divergence is greater than the tolerance",
            // gives FALSE. Therefore one unfit coordinate on either side
            // made this test green SILENTLY: the greatest divergence
            // became NaN, the condition of exceeding the tolerance did not fire, and
            // no failure arose. This is a limitation of the test itself; there was no
            // such value in the saved rows.
            //
            // An infinity would be caught by the tolerance itself, but its message would say
            // "the tolerance is exceeded" and not "the coordinate is unfit". Therefore both
            // sides of the comparison are checked by one condition of finiteness, and both
            // receive their own failure with the address and the value.
            for (var position = 0; position < expected.Length; position++)
            {
                // The expected coordinate of the historical row at this place.
                var expectedValue = expected[position];

                // The actual coordinate of the trained table at the same place.
                var actualValue = actual[position];

                // An unfit EXPECTED coordinate: a failure with the lesson, the place and the value.
                if (!float.IsFinite(expectedValue))
                    nonFiniteCoordinates.Add(
                        $"урок {fixture.Historical[index].Id}, ожидаемая координата {position}: " +
                        $"негодное значение {expectedValue} (не конечное число)");

                // An unfit ACTUAL coordinate: the same failure for its own side.
                if (!float.IsFinite(actualValue))
                    nonFiniteCoordinates.Add(
                        $"урок {fixture.Historical[index].Id}, фактическая координата {position}: " +
                        $"негодное значение {actualValue} (не конечное число)");

                // An unfit value is not admitted into the accumulation of the divergence:
                // otherwise NaN would again overwrite both the greatest divergence and the record
                // of the observation, and the failure would again become indistinguishable.
                if (!float.IsFinite(expectedValue) || !float.IsFinite(actualValue))
                    continue;

                // The greatest divergence over the fit elements of this row.
                worstFeatureGap = Math.Max(worstFeatureGap, Math.Abs(actualValue - expectedValue));
            }
        }

        // The evidence is written BEFORE the assertions, so that a red run also
        // leaves a measured trace and does not cut the measurement off.
        // The failures on unfit coordinates are passed into the observation together with
        // the other numbers: otherwise a red run because of an unfit value
        // would leave no trace of the reason in the observation.
        WriteObservation(
            fixture, rows, readLabels, worstFeatureGap, nonFiniteCoordinates, allocatedInWindow, wallMs, cpuMs);

        // THE REMARKS ARE ACCUMULATED and do not break the test off at the very first one.
        //
        // Why it is so, and this is not a matter of style. If the test fails on the first condition that did not pass,
        // then all the conditions after it become UNobservable, and on
        // a mutation it is impossible to say whether they stood or not. It is precisely here that I once
        // made a mistake: I recorded the features as having stood, although the run did not reach them.
        // Now all the conditions are computed to the end, the remarks are collected and
        // presented by one failure with a listing: then on any future
        // mutation every condition is visible and not only the first one.
        var problems = new List<string>();

        // Exactly six trained rows must lie in the table.
        if (rows.Count != fixture.ExpectedTrainingSizeAfterFit)
            problems.Add(
                $"строк в обученной таблице {rows.Count}, ожидалось {fixture.ExpectedTrainingSizeAfterFit}");

        // Each row must carry a feature vector of the assigned length.
        for (var index = 0; index < rows.Count; index++)
            if (rows[index].Features.Length != fixture.FeatureVectorLength)
                problems.Add(
                    $"строка {index}: длина вектора признаков {rows[index].Features.Length}, " +
                    $"ожидалось {fixture.FeatureVectorLength}");

        // The labels must match the historical ones in order and one by one: this is precisely
        // the safety of the pair "the features and the label of one lesson" on the side of the label.
        for (var index = 0; index < Math.Min(rows.Count, fixture.Historical.Count); index++)
            if (rows[index].Label != fixture.Historical[index].Label)
                problems.Add(
                    $"урок {fixture.Historical[index].Id}: метка {rows[index].Label}, " +
                    $"ожидалась {fixture.Historical[index].Label}");

        // The unfit coordinates are presented BEFORE the tolerance check: it was precisely their
        // silence that made the test green with a not-a-number substituted.
        problems.AddRange(nonFiniteCoordinates);

        // The features must match the historical ones within the narrow tolerance:
        // this is the same safety of the pair on the side of the features. The condition is computed
        // EVEN if the labels diverged, otherwise its outcome would stay unknown.
        if (worstFeatureGap > FeatureTolerance)
            problems.Add(
                $"наибольшее расхождение признака {worstFeatureGap} превысило допуск {FeatureTolerance}");

        // One failure with a listing of all the remarks at once.
        Assert.True(
            problems.Count == 0,
            "нарушены условия сохранности пары «признаки и метка»: "
            + string.Join(" | ", problems));
    }

    // Writes the observation next to the attempt of this work.
    private static void WriteObservation(
        FileActionPreparationFixture.Loaded fixture,
        IReadOnlyList<(float[] Features, int Label)> rows,
        IReadOnlyList<int> readLabels,
        double worstFeatureGap,
        IReadOnlyList<string> nonFiniteCoordinates,
        long allocatedInWindow,
        double wallMs,
        double cpuMs)
    {
        // The directory of the attempt of this work; the test does not invent it.
        var attempt = Path.Combine(
            FileActionPreparationFixture.RepositoryRoot(),
            "artifacts", "fbe", "FIX-KHC", "attempt-0001");

        // Without a directory there is nowhere to write, and this is not a reason to fail.
        if (!Directory.Exists(attempt))
            return;

        // Human-readable evidence: what came out and with what it was compared.
        var lines = new List<string>
        {
            "# Подготовка уроков распознавателя действия над файлом: пары и расход",
            "",
            "Строка очереди переносов 40, идентификатор работы FIX-KHC.",
            "Ожидаемые значения взяты из сохранённого наблюдения опыта, а не",
            "вычислены продуктовым разметчиком.",
            "",
            $"- строк в обученной таблице: {rows.Count}",
            $"- ожидалось строк: {fixture.ExpectedTrainingSizeAfterFit}",
            $"- длина вектора признаков, ожидаемая: {fixture.FeatureVectorLength}",
            $"- прочитанные метки по порядку обучения: {string.Join(", ", readLabels)}",
            $"- исторические метки по порядку: {string.Join(", ", fixture.Historical.Select(row => row.Label))}",
            $"- наибольшее расхождение признака: {worstFeatureGap}",
            $"- допуск сравнения признаков: {FeatureTolerance}",
            $"- отклонено негодных координат (не конечное число): {nonFiniteCoordinates.Count}",
            "- какие именно координаты отклонены: "
                + (nonFiniteCoordinates.Count == 0 ? "нет" : string.Join("; ", nonFiniteCoordinates)),
            $"- выделено за окно подготовки и обучения, байт: {allocatedInWindow}",
            $"- длительность окна, мс: {wallMs:F4}",
            $"- время процессора окна, мс: {cpuMs:F4}",
            $"- отпечаток паспорта набора данных: {fixture.ManifestSha256}",
            $"- разборов исходного текста по чтению кода до переноса: {fixture.ParseSitesBeforeTransfer}",
            "",
            "Числа расхода сняты одним прогоном и устойчивым процентом не",
            "объявляются. Исторические 0,765 процента экономии этой проверкой",
            "заново не подтверждаются.",
            "",
            "Экзамен точности здесь не проводится и не утверждается: две строки",
            "до разметчика не доходят, а две достижимые несут одну и ту же",
            "ожидаемую метку, поэтому экзамен по ним пустой.",
            ""
        };

        // The write is performed by one call.
        File.WriteAllText(Path.Combine(attempt, "prepared-pairs-observation.md"), string.Join("\n", lines));
    }
}
