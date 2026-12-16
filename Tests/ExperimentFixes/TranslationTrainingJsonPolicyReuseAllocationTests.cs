// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
// The common evidence sink of the experiments lives in a neighbouring namespace of this same directory.
using LlmFromScratch.Tests.ExperimentFixes;

// A PERMANENT METER of the cost of recording a lesson by the translation executor unit.
// Row 41 of the transfer queue, the work identifier FIX-JO, the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/46-training-json-options-reuse.md.
//
// What is checked, in human terms. The executor unit reads each lesson from
// JSON text. Formerly it created the parsing settings anew FOR EACH lesson, and
// together with them the internal directory of parsing by types was built anew: it was precisely
// this repeated building that was the main cost. The transfer replaced the creation
// of the settings with one shared immutable instance. The meaning of the parsing has not
// changed by a single character: the values of the settings are the same, the converter is the same,
// the order and the arguments of the two parsing calls are the same.
//
// What this meter does NOT do. It does not assert a percentage of savings and does not
// pin the number taken: the garbage collector and the compiler on another machine will give
// another number, and a narrow threshold would turn red through no fault of the product. Therefore the number
// goes into the evidence, and the assertion holds only a knowingly wide
// bound, see the comment at the bound itself.
// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class TranslationTrainingJsonPolicyReuseAllocationTests
    : IClassFixture<TranslationTrainingJsonPolicyReuseAllocationTests.AttemptScopeFixture>
{
    // The number of lessons in the measured window: as in the original experiment JO1.
    private const int LessonCount = 16;

    // One lesson of this set has two DISTINCT addresses. This is a CONCLUSION from the structure
    // of the keys and not an observation of what the code gives out.
    //
    // Recording a lesson puts the pair once for each DISTINCT address
    // (27.TranslationDomain/TranslationTrainedUnits.cs, line 641). The addresses themselves are assembled by
    // one calculator (27.TranslationDomain/TranslationSemanticTokenizer.cs,
    // ComposeSignatures, lines 236-268):
    //   the full address        = the sentence pattern + ALL the known concepts + all the tags;
    //   the prefix address      = the sentence pattern + the FIRST TWO concepts + the first three tags;
    //   the phrase form address = the sentence pattern + the parts of speech of ALL the lexemes + the tags.
    // The source of this set is English, while the tags are collected only for a Russian
    // source: BuildRuleTags returns an empty list (in the same file, line 283). Therefore there are
    // no tags at all, and the full address differs from the prefix one ONLY when there are
    // more than two known concepts; otherwise the "first two" take them all, and the strings are equal.
    // In short sentences of the form "<label> sentence <number>" there are no more than two
    // known concepts, so the full and the prefix addresses match. The phrase form address appends
    // the parts of speech of all the lexemes and therefore always differs.
    // Hence: there are two distinct addresses and not three.
    private const int DistinctAddressesPerLesson = 2;

    // The FORMER number of records per lesson, left side by side as a named comparison.
    // Before the defect "matching lesson keys do not record the pair repeatedly"
    // was closed (number Q64 in the transfer registry), the write was called three times in a row, the addresses were
    // not compared with each other, and the matching pair landed in one cell twice: sixteen lessons
    // gave forty-eight records where there are thirty-two distinct addresses.
    private const int HistoricalAddressWritesPerLessonBeforeFix = 3;

    // The topic of a lesson: the same as in the existing tests of this domain.
    private const string Topic = "general";

    // The source language: English, as in the measured direction.
    private const string SourceLang = "en";

    // The identifier of the source of the lessons: its own, so as not to overlap with those of others.
    private const string SourceId = "fix-jo-allocation-v1";

    // The direction of the translation: from English to Russian, the one that the experiment measured.
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // A knowingly wide bound: twenty-five thousand bytes per lesson.
    //
    // Why it is wide and not exact. The observations taken of the candidate gave about
    // 3 244 and 3 485 bytes per lesson, that is, the margin to the bound is approximately sevenfold.
    // Such a margin deliberately covers the spread of the garbage collector, another version
    // of the compiler and another machine: an honest measurement must not turn red because of a change
    // of the environment.
    //
    // What exactly the bound catches. A return to creating the settings for each lesson gives
    // about 81 561 bytes per lesson: this is checked by a mutation that compiles
    // and reproduces the baseline number to the byte. Such a change will break through the bound more
    // than threefold, and the test will turn red. That is, the bound catches exactly the loss
    // of the reuse and not fluctuations of the environment.
    private const long MaxAllocatedBytesPerLesson = 25_000;

    // The serialization settings for preparing the texts of the lessons. This is NOT the object
    // of the measurement: the texts are prepared before the window and do not get into the window.
    private static readonly JsonSerializerOptions UnitJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The repository root is looked for by the project rules file, upwards from the build directory.
    private static string RepositoryRoot()
    {
        // The search starts from the directory from which the test assembly is launched.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // Climbing up to the directory where the agent rules file lies.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the repository root there is nowhere to write the evidence.
        Assert.NotNull(directory);

        // The full path of the root is returned to the calling side.
        return directory!.FullName;
    }

    // The evidence directory of this work is exactly the one that the card assigns.
    private static string AttemptDirectory() => Path.Combine(
        RepositoryRoot(), "artifacts", "fbe", "FIX-JO", "attempt-0001");

    // Where this run is permitted to write. The decision is taken by the common evidence
    // sink: while the attempt is not published, the run writes into the assigned
    // directory; as soon as it is published, the same run goes into the ignored
    // test results directory and does not touch the published observation.
    //
    // Why a lazy field is replaced with a class fixture. This test has real training lessons,
    // so a late claim meant paying for the training before the refusal becomes known. The class
    // fixture is created before the test constructor, so the claim of the address became the first action of
    // the attempt, and the completion of the attempt is set exactly once.
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt of this test and puts it into the class field.</summary>
        public AttemptScopeFixture()
            : base(
                RepositoryRoot(),
                AttemptDirectory(),
                nameof(TranslationTrainingJsonPolicyReuseAllocationTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(TranslationTrainingJsonPolicyReuseAllocationTests) + " не была создана.")).Evidence;

    // The evidence is written at once in a form fit for the repository: without a byte
    // order mark, with a line break of one character, without spaces at the ends of lines.
    private static void WriteEvidence(string relativePath, string text)
    {
        // The normalisation is left here deliberately: the sink writes the bytes as they are.
        var normalized = string.Join("\n",
            text.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd()));

        // The write is performed by the sink, which also chose the permitted directory.
        Evidence.WriteTextExactly(relativePath, normalized);
    }

    [Fact]
    public void LessonWriteAllocatesFarLessThanPerLessonPolicyConstruction()
    {
        // The neighbour store for the measured unit.
        var store = new TranslationKnnStore();

        // The measured executor unit.
        var unit = new ExecutorUnit(Direction, store);

        // The lessons are prepared COMPLETELY before the window: the JSON texts are already assembled.
        var lessons = BuildLessons(LessonCount, "probe");

        // The warm-up outside the window: a separate unit and a separate store, so that
        // the one-time preparation of reading the types does not get into the measured number.
        var warmUnit = new ExecutorUnit(Direction, new TranslationKnnStore());

        // Two warm-up lessons with other texts.
        foreach (var warm in BuildLessons(2, "warm"))
            warmUnit.TrainOnExample(warm);

        // The counter of the bytes allocated by THIS THREAD at the beginning of the window.
        //
        // Why the thread and not the whole process. The tests of the project run in parallel, and
        // the counter of the whole process catches the allocations of other tests: with a common
        // run of the families such a measurement would turn red through no fault of the product; this
        // was observed personally on 481 tests. The thread counter counts only our
        // calls, so the number does not depend on the neighbours in the run.
        //
        // There is deliberately no full garbage collection here: the thread counter does not
        // need it, and it would disturb the neighbouring parallel tests.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        // The measured window: sixteen calls of the product recording of a lesson.
        foreach (var lesson in lessons)
            unit.TrainOnExample(lesson);

        // The counter of the bytes allocated by the same thread at the end of the window.
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        // The difference is precisely the cost of the window in bytes.
        var allocatedInWindow = allocatedAfter - allocatedBefore;

        // The cost of one lesson is the quantity with which the bound is compared.
        var allocatedPerLesson = allocatedInWindow / LessonCount;

        // The fingerprint of the learned state: the number of pairs in the neighbour store.
        var storePairs = store.Count;

        // The identity of the domain library actually loaded.
        var loadedAssembly = typeof(ExecutorUnit).Assembly;

        // The evidence is written BEFORE the assertions, so that a red run also
        // leaves a measured trace and does not cut the measurement off.
        WriteEvidence("allocation-reuse-observation.md", string.Join("\n", new[]
        {
            "# Стоимость записи урока единицей-исполнителем перевода",
            "",
            "Строка очереди переносов 41, идентификатор работы FIX-JO.",
            "",
            $"- уроков в окне: {LessonCount}",
            $"- выделено за окно, байт: {allocatedInWindow}",
            $"- выделено на урок, байт: {allocatedPerLesson}",
            $"- пар в памяти соседей после обучения: {storePairs}",
            $"- широкая граница на урок, байт: {MaxAllocatedBytesPerLesson}",
            $"- загруженная библиотека: {loadedAssembly.Location}",
            $"- номер модуля библиотеки: {loadedAssembly.ManifestModule.ModuleVersionId}",
            "",
            "Число снято одним прогоном и устойчивым процентом не объявляется.",
            "Граница широкая намеренно: она ловит возврат к созданию настроек",
            "разбора на каждый урок, а не разброс окружения.",
            ""
        }));

        // A behavioural assertion that does not depend on the environment: the sixteen lessons
        // must land under TWO DISTINCT addresses each. The full address of a lesson and
        // the prefix one are one and the same string in these sentences, and only
        // the phrase form address differs, so there are exactly thirty-two pairs. The derivation of this number
        // is written at the constant DistinctAddressesPerLesson.
        //
        // A named comparison with the former behaviour: before the defect
        // "matching lesson keys do not record the pair repeatedly" was closed (number Q64 in the transfer
        // registry), LessonCount * HistoricalAddressWritesPerLessonBeforeFix
        // = forty-eight pairs were expected here, that is, one doubled record per lesson. This number
        // is left side by side on purpose: by it the next reader sees what has changed.
        Assert.Equal(LessonCount * DistinctAddressesPerLesson, storePairs);

        // The wide resource bound: see the long comment at the constant itself.
        Assert.True(
            allocatedPerLesson < MaxAllocatedBytesPerLesson,
            $"на урок выделено {allocatedPerLesson} байт при широкой границе {MaxAllocatedBytesPerLesson}; "
            + "столько тратит создание настроек разбора на каждый урок, то есть переиспользование потеряно");
    }

    // Building a set of legitimate training rows of the executor.
    private static List<TranslationLearningExample> BuildLessons(int count, string marker)
    {
        // The accumulator of the ready training rows.
        var lessons = new List<TranslationLearningExample>(count);

        // The tokenizer of signatures is created once per set.
        var tokenizer = new TranslationSemanticTokenizer();

        // Each lesson receives its own source text and its own translation.
        for (var index = 0; index < count; index++)
        {
            // The source text: distinguishable by the number, so that the addresses do not match.
            var source = $"{marker} sentence {index}";

            // The text of the translation: distinguishable by the same number.
            var target = $"перевод {marker} {index}";

            // The signature of the real tokenizer for the address of the neighbour memory.
            var signature = tokenizer.Tokenize(source, SourceLang).Signature;

            // The training row is assembled exactly in the form of the domain.
            lessons.Add(new TranslationLearningExample(
                ExampleId: $"fix-jo-{marker}-{index}",
                UnitId: TranslationUnitIds.ExecutorFor(Direction),
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(new ExecutorInput(source, SourceLang, Topic), UnitJson),
                ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(target, 0.95, null, null), UnitJson),
                RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
                RejectedType: "synthetic_missing_translation",
                SemanticSignature: signature,
                SourceId: SourceId,
                HeldOut: false));
        }

        // The ready set is returned whole.
        return lessons;
    }
}
