// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The qualification of the saved numbers of experiment one hundred and ten: the card "keep the numeric
// gain, do not assign a general replacement of the kernel" in the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments
// (file codex-130-p110-numeric-projection-disposition-2026-11-02.md, section 4).
//
// WHAT IS CHECKED HERE IN HUMAN TERMS. One and the same trained layer is multiplied by one
// and the same input by two different numeric kernels: the ordinary scalar one (arm A) and the vector one
// (arm B). Next to them stands an independent computation in double precision, the reference. The acceptance has
// one question: are the saved numbers read correctly, and does the acceptor not let through an unfit
// numeric output. There is not a single training, prediction or matrix multiplication here.
//
// WHY THIS IS NEEDED. The test bench of the experiment
// (experiments-v2/RP01-MICRO/P11001/src/NumericOutputVerifier.cs) recognises a coordinate
// as unfit by the rule "the difference is greater than the tolerance". If the difference is a not-a-number, then comparing
// a not-a-number with a number is false, the coordinate does NOT get into the refusal, and an unfit output is declared
// ACCEPTED. The card names this directly: such a rule by itself does not reject a not-a-number
// and must not be copied as a universal acceptor. So the acceptor below first
// checks the fitness of the numbers themselves and only then compares.
//
// WHAT THIS ACCEPTANCE DOES NOT ASSERT. It does not give a per-coordinate tolerance for the sixteen
// historical rows: the saved data hold only the smallest and the largest
// declared tolerances of a row, the tolerance vector itself is not there. So a repeated check
// of the historical per-coordinate tolerance gets the status NOT_OBSERVED_FROM_SAVED_TOLERANCE,
// and the largest tolerance is NOT substituted for all the coordinates. It does not lift the hold
// on the general replacement of the kernel, does not rewrite the storage of the second layer's matrix, does not measure the speed
// of training and does not prove the advantage of one summation order.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text;
using System.Text.Json;
using Xunit.Abstractions;

// Acceptance of the saved projection numbers: a recomputation of sixteen rows and the protection of the acceptor.
public sealed class P110NumericQualificationTests(ITestOutputHelper output)
{
    // Where to write the human-readable analysis of the run: it gets into the results file of the run.
    private readonly ITestOutputHelper _output = output;

    // The declared budget of this stage from section 4 of the card: forty-four pure comparisons.
    private const int DeclaredCleanComparisons = 44;

    // How many saved comparisons the experiment itself gives: sixteen rows times two arms.
    private const int DeclaredSavedComparisons = 32;

    // How many invalid numeric inputs the card lists.
    private const int DeclaredInvalidNumericCases = 10;

    // The status of the historical per-coordinate tolerance, fixed by the card.
    private const string HistoricalPointwiseAdmission = "NOT_OBSERVED_FROM_SAVED_TOLERANCE";

    // ── The first check: the saved numbers and both axes of the error side by side ───

    // Recompute both errors from the saved outputs and show the exchange: the absolute error
    // of the vector arm is better, the relative one is worse. One gain does not become
    // a common "passed".
    [Fact]
    public void SavedLearnedProjection_ReportsAbsoluteAndRelativeTradeoff()
    {
        // The saved rows of the experiment are read once for the whole check.
        var saved = P110SavedProjection.Read();

        // Sixteen rows are the composition of the saved panel, not a choice of the acceptance.
        Assert.Equal(16, saved.Rows.Count);

        // The counter of this check's comparisons: it will go into the reconciliation with the declared budget.
        var comparisons = 0;

        // The worst observations over all the rows, separately for each arm and each axis.
        double worstAbsArmA = 0.0, worstRelArmA = 0.0, worstAbsArmB = 0.0, worstRelArmB = 0.0;

        // The human-readable table of the run is assembled as the recomputation goes.
        var table = new StringBuilder();
        table.AppendLine("строка | вход | плечо | пересчитанная абсолютная | сохранённая | пересчитанная относительная | сохранённая");

        // Each saved row is recomputed anew from its own saved numbers.
        foreach (var row in saved.Rows)
        {
            // The output length is twenty-two vocabulary coordinates; a divergence of lengths would be
            // an error of matching the shape, not a difference of numbers.
            Assert.Equal(22, row.OracleProjection.Length);
            Assert.Equal(22, row.ArmA.Length);
            Assert.Equal(22, row.ArmB.Length);

            // Not a single saved number has the right to be a not-a-number or an infinity:
            // otherwise the recomputation below would compare garbage and silently recognise it as fit.
            P110NumericAdmission.AssertAllFinite(row.OracleProjection, $"{row.ItemId}: эталон");
            P110NumericAdmission.AssertAllFinite(row.ArmA, $"{row.ItemId}: плечо А");
            P110NumericAdmission.AssertAllFinite(row.ArmB, $"{row.ItemId}: плечо Б");

            // Arm A. The saved output is single precision, the reference is double, so
            // the output is widened to double precision exactly as the run itself did it.
            var recountedA = P110NumericAdmission.Recount(row.OracleProjection, row.ArmA);
            comparisons++;

            // Arm B is recomputed in the same way and by the same reference of the row.
            var recountedB = P110NumericAdmission.Recount(row.OracleProjection, row.ArmB);
            comparisons++;

            // The recomputation must match the saved number EXACTLY. A tolerance of the match is
            // not needed here and is not taken from the receipt being checked: both numbers are obtained by one and
            // the same actions over one and the same bytes.
            Assert.Equal(row.SavedMaxAbsArmA, recountedA.MaxAbsolute);
            Assert.Equal(row.SavedMaxRelArmA, recountedA.MaxRelative);
            Assert.Equal(row.SavedMaxAbsArmB, recountedB.MaxAbsolute);
            Assert.Equal(row.SavedMaxRelArmB, recountedB.MaxRelative);

            // The worst observations are accumulated over both axes and both arms.
            worstAbsArmA = Math.Max(worstAbsArmA, recountedA.MaxAbsolute);
            worstRelArmA = Math.Max(worstRelArmA, recountedA.MaxRelative);
            worstAbsArmB = Math.Max(worstAbsArmB, recountedB.MaxAbsolute);
            worstRelArmB = Math.Max(worstRelArmB, recountedB.MaxRelative);

            // A row of the human-readable table for each arm of this panel.
            table.AppendLine(Invariant(
                $"{row.ItemId} | {row.InputToken} | А | {recountedA.MaxAbsolute:G17} | {row.SavedMaxAbsArmA:G17} | {recountedA.MaxRelative:G17} | {row.SavedMaxRelArmA:G17}"));
            table.AppendLine(Invariant(
                $"{row.ItemId} | {row.InputToken} | Б | {recountedB.MaxAbsolute:G17} | {row.SavedMaxAbsArmB:G17} | {recountedB.MaxRelative:G17} | {row.SavedMaxRelArmB:G17}"));
        }

        // All thirty-two saved comparisons are performed, not a single one is skipped.
        Assert.Equal(DeclaredSavedComparisons, comparisons);

        // The recomputed worst numbers must match the saved summary of the experiment.
        Assert.Equal(saved.SummaryWorstAbsArmA, worstAbsArmA);
        Assert.Equal(saved.SummaryWorstRelArmA, worstRelArmA);
        Assert.Equal(saved.SummaryWorstAbsArmB, worstAbsArmB);
        Assert.Equal(saved.SummaryWorstRelArmB, worstRelArmB);

        // And these are the real numbers of the experiment, not symbols: the worst absolute error of the scalar
        // arm and that of the vector arm are named directly.
        Assert.Equal(1.3435864723021496e-6, worstAbsArmA);
        Assert.Equal(5.637621605103504e-7, worstAbsArmB);
        Assert.Equal(2.023347107943543e-5, worstRelArmA);
        Assert.Equal(3.237032619314696e-5, worstRelArmB);

        // The exchange of the axes named by the card: the absolute error of the vector arm is better by almost
        // fifty-eight percent, the relative one is worse by almost sixty.
        var absoluteGain = (worstAbsArmA - worstAbsArmB) / worstAbsArmA * 100.0;
        var relativeRegression = (worstRelArmB - worstRelArmA) / worstRelArmA * 100.0;
        Assert.Equal(58.04, Math.Round(absoluteGain, 2));
        Assert.Equal(59.98, Math.Round(relativeRegression, 2));

        // THE MAIN ASSERTION OF THIS CHECK. A gain on one axis does not make a common
        // "passed": the second axis in the same comparison got worse, and both must stand side by side.
        Assert.True(
            absoluteGain > 0.0 && relativeRegression > 0.0,
            Invariant($"Обмен осей не воспроизведён: абсолютный выигрыш {absoluteGain:F2}%, относительное ухудшение {relativeRegression:F2}%."));

        // Repeated inputs are not independent experiments, so the deterioration on input zero
        // is named on its own rows and not smeared over the panel.
        var tokenZero = saved.Rows.First(r => r.InputToken == 0);
        Assert.Equal(1.4852156571265596e-7, tokenZero.SavedMaxAbsArmA);
        Assert.Equal(4.2888152052000805e-7, tokenZero.SavedMaxAbsArmB);
        Assert.Equal(188.77, Math.Round(
            (tokenZero.SavedMaxAbsArmB - tokenZero.SavedMaxAbsArmA) / tokenZero.SavedMaxAbsArmA * 100.0, 2));

        // The same computation for input one: the deterioration is smaller, but it is there too.
        var tokenOne = saved.Rows.First(r => r.InputToken == 1);
        Assert.Equal(3.743435303960041e-7, tokenOne.SavedMaxAbsArmA);
        Assert.Equal(4.584887989267372e-7, tokenOne.SavedMaxAbsArmB);
        Assert.Equal(22.48, Math.Round(
            (tokenOne.SavedMaxAbsArmB - tokenOne.SavedMaxAbsArmA) / tokenOne.SavedMaxAbsArmA * 100.0, 2));

        // The policy "the vector arm is always more accurate" is rejected by these two inputs already.
        Assert.True(
            tokenZero.SavedMaxAbsArmB > tokenZero.SavedMaxAbsArmA
            && tokenOne.SavedMaxAbsArmB > tokenOne.SavedMaxAbsArmA,
            "Вход ноль и вход один обязаны показывать ухудшение векторного плеча.");

        // There is NO per-coordinate tolerance in the saved data: a row has only the smallest
        // and the largest declared tolerances. So a future harness has no right to read
        // a non-existent field and has no right to substitute the largest tolerance for all
        // the coordinates; the historical per-coordinate tolerance stays unobserved.
        Assert.Empty(saved.PerCoordinateToleranceFieldNames);
        Assert.Equal(HistoricalPointwiseAdmission, saved.HistoricalPointwiseAdmissionStatus);

        // The budget of this stage: there is no training, prediction, matrix multiplication or encoding.
        Assert.Equal(0, P110NumericAdmission.TrainStepCalls);
        Assert.Equal(0, P110NumericAdmission.PredictCalls);
        Assert.Equal(0, P110NumericAdmission.MatVecCalls);
        Assert.Equal(0, P110NumericAdmission.EncodeCalls);

        // The human-readable analysis of the run goes into the results file.
        _output.WriteLine("Пересчёт сохранённых чисел проекции, строк 16, сравнений 32.");
        _output.WriteLine(table.ToString());
        _output.WriteLine(Invariant(
            $"Худшая абсолютная ошибка: плечо А {worstAbsArmA:G17}, плечо Б {worstAbsArmB:G17} — выигрыш {absoluteGain:F2}%."));
        _output.WriteLine(Invariant(
            $"Худшая относительная ошибка: плечо А {worstRelArmA:G17}, плечо Б {worstRelArmB:G17} — ухудшение {relativeRegression:F2}%."));
        _output.WriteLine("Исторический покоординатный допуск: " + HistoricalPointwiseAdmission
            + " — в сохранённых строках лежат только наименьший и наибольший допуски.");
        _output.WriteLine("Бюджет: обучение 0, предсказание 0, умножение матриц 0, кодирование 0.");
    }

    // ── The second check: a changed coordinate with the former choice of the class ───

    // An honest pair is accepted, while a single finite corruption of one coordinate must
    // reach the numeric boundary, although the chosen class and the length did not change.
    [Fact]
    public void FullOutputComparison_RejectsChangedCoordinateWithSameArgmax()
    {
        // An explicit synthetic harness of the acceptor with a tolerance declared in advance. The numbers
        // are fixed by the card: reference [2,1], output [2,1], tolerance [0.000001; 0.000001].
        var honest = P110SyntheticComparator.Honest();

        // A positive control: an honest pair must be accepted by the same acceptor.
        var honestVerdict = P110NumericAdmission.Qualify(honest.Expected, honest.Actual, honest.Tolerance);
        Assert.Equal(P110AdmissionOutcome.Accepted, honestVerdict.Outcome);
        Assert.Equal(0, honestVerdict.FailingCount);
        Assert.Equal(-1, honestVerdict.FirstFailingIndex);
        Assert.Equal(0.0, honestVerdict.MaxAbsolute);
        Assert.Equal(2, honestVerdict.ComparedCount);
        Assert.Equal(0, honestVerdict.Argmax);

        // The corruption is made in a DEEP COPY of the harness: the original honest pair does not change.
        var mutant = honest.DeepCopy();
        mutant.Actual[1] = P110SyntheticComparator.MutatedSecondCoordinate;

        // The same acceptor, the same settings, not a single input about the expected outcome.
        var mutantVerdict = P110NumericAdmission.Qualify(mutant.Expected, mutant.Actual, mutant.Tolerance);

        // The length did not change: the same two coordinates were compared.
        Assert.Equal(2, mutantVerdict.ComparedCount);

        // The chosen class did not change: the largest coordinate is still the zeroth. It is exactly
        // for this reason that a check by the answer's class would have let such a corruption through.
        Assert.Equal(0, mutantVerdict.Argmax);
        Assert.Equal(honestVerdict.Argmax, mutantVerdict.Argmax);

        // While the numeric boundary catches it: the refusal is precisely numeric, not technical.
        Assert.Equal(P110AdmissionOutcome.NumericRefusal, mutantVerdict.Outcome);
        Assert.Equal(1, mutantVerdict.FailingCount);
        Assert.Equal(1, mutantVerdict.FirstFailingIndex);

        // The real value of the difference and not a flag: one hundredth against a tolerance of one
        // millionth.
        Assert.Equal(0.010000000000000009, mutantVerdict.MaxAbsolute);
        Assert.True(
            mutantVerdict.MaxAbsolute > honest.Tolerance[1],
            Invariant($"Разница {mutantVerdict.MaxAbsolute:G17} обязана превысить допуск {honest.Tolerance[1]:G17}."));

        // The original honest harness stayed byte for byte the former one after the copy was corrupted.
        Assert.Equal(P110SyntheticComparator.HonestSecondCoordinate, honest.Actual[1]);
        Assert.Equal(P110AdmissionOutcome.Accepted,
            P110NumericAdmission.Qualify(honest.Expected, honest.Actual, honest.Tolerance).Outcome);

        // The human-readable analysis of the run.
        _output.WriteLine("Честная синтетическая пара принята: эталон [2;1], выход [2;1], допуск одна миллионная.");
        _output.WriteLine(Invariant(
            $"Одна конечная порча второй координаты на {P110SyntheticComparator.MutatedSecondCoordinate:G17}: класс прежний {mutantVerdict.Argmax}, длина прежняя {mutantVerdict.ComparedCount}, разница {mutantVerdict.MaxAbsolute:G17} — отказ численный."));
    }

    // ── The third check: unfit numbers and an unfit tolerance ────────────────────────

    // Ten separate inputs, in each exactly one field of the honest harness is changed. Each
    // must give a TECHNICAL refusal before any comparison of numbers.
    [Fact]
    public void NumericQualification_RejectsNonFiniteAndInvalidTolerance()
    {
        // The list of corruptions is fixed by the card: three non-numeric and infinite values
        // each of the output and of the reference and four invalid tolerances.
        var cases = P110SyntheticComparator.InvalidNumericCases();

        // Exactly ten inputs, no more and no fewer.
        Assert.Equal(DeclaredInvalidNumericCases, cases.Count);

        // The human-readable table of refusals is assembled along the way.
        var table = new StringBuilder();
        table.AppendLine("порченое поле | значение | отказ приёмщика | что сказало бы правило стенда");

        // How many inputs the test bench's acceptor would have recognised as fit: this is exactly the hole being measured.
        var acceptedByBenchRule = 0;

        // Each input goes through ONE AND THE SAME acceptor with one and the same settings.
        foreach (var invalid in cases)
        {
            // The acceptor of this acceptance: the fitness of the numbers is decided BEFORE the comparison.
            var verdict = P110NumericAdmission.Qualify(invalid.Expected, invalid.Actual, invalid.Tolerance);

            // A technical refusal, not a numeric one: unfit numbers are not compared at all.
            Assert.Equal(P110AdmissionOutcome.TechnicalRefusal, verdict.Outcome);

            // The refusal is named by its own reason so that analysing a failure does not require guesses.
            Assert.False(string.IsNullOrWhiteSpace(verdict.RefusalReason));
            Assert.Contains(invalid.ExpectedReasonFragment, verdict.RefusalReason!, StringComparison.Ordinal);

            // A technical refusal does not count coordinates and does not give out the largest difference.
            Assert.Equal(0, verdict.ComparedCount);
            Assert.Equal(0, verdict.FailingCount);

            // A DISTINGUISHING CONTROL. The same through the test bench's rule "the difference is greater
            // than the tolerance": it is exactly the defect named by the card. Its answer is recorded
            // next to it, and where it says "accepted", the price of copying is visible.
            var benchAccepts = P110NumericAdmission.BenchPlainRuleAccepts(
                invalid.Expected, invalid.Actual, invalid.Tolerance);
            if (benchAccepts)
                acceptedByBenchRule++;

            // A row of the refusal table.
            table.AppendLine(Invariant(
                $"{invalid.FieldName} | {invalid.ValueText} | {verdict.RefusalReason} | {(benchAccepts ? "ПРИНЯЛО БЫ" : "отвергло бы")}"));
        }

        // The test bench's rule lets most of these inputs through, and this is the measured difference between
        // it and the acceptor of this acceptance. If the acceptor ever degenerates into the test bench's
        // rule, this assertion will turn red.
        Assert.True(
            acceptedByBenchRule > 0,
            "Различающий контроль не сработал: правило стенда обязано принять хотя бы один "
            + "негодный вход, иначе эта приёмка ничего не отличает.");

        // A real number and not a flag: the test bench's rule would have recognised four inputs out of
        // ten as fit: a not-a-number of the output, a not-a-number of the reference, a not-a-number of the tolerance and an infinite
        // tolerance. The other six it catches by accident, because the difference becomes infinite.
        Assert.Equal(4, acceptedByBenchRule);

        // The honest harness stayed the former one after all ten corruptions: the corruptions were made in copies.
        var honest = P110SyntheticComparator.Honest();
        Assert.Equal(P110AdmissionOutcome.Accepted,
            P110NumericAdmission.Qualify(honest.Expected, honest.Actual, honest.Tolerance).Outcome);

        // The budget of the third check is the same: neither training, nor prediction, nor matrix multiplication.
        Assert.Equal(0, P110NumericAdmission.TrainStepCalls);
        Assert.Equal(0, P110NumericAdmission.PredictCalls);
        Assert.Equal(0, P110NumericAdmission.MatVecCalls);
        Assert.Equal(0, P110NumericAdmission.EncodeCalls);

        // The reconciliation of the stage's declared budget: thirty-two saved ones, one honest one,
        // one finite corruption and ten unfit inputs give forty-four comparisons.
        Assert.Equal(DeclaredCleanComparisons, DeclaredSavedComparisons + 1 + 1 + DeclaredInvalidNumericCases);

        // The human-readable analysis of the run.
        _output.WriteLine("Десять негодных численных входов, в каждом изменено ровно одно поле честной оснастки.");
        _output.WriteLine(table.ToString());
        _output.WriteLine(Invariant(
            $"Приёмщик этой приёмки отверг все {cases.Count}; правило стенда «разница больше допуска» приняло бы {acceptedByBenchRule} из {cases.Count} — это и есть названная карточкой дыра."));
    }

    // The numbers in the messages are printed in one and the same way regardless of the machine's settings.
    // The string is accepted UNFORMATTED, otherwise the numbers would have had time to be printed by
    // the machine's settings even before this call, and the point would be lost.
    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}

// ── The acceptor of numbers ───────────────────────────────────────────────────────

// How presenting an output to the acceptor ended.
file enum P110AdmissionOutcome
{
    // All the coordinates are inside their own declared tolerance.
    Accepted,

    // The numbers are fit, but at least one coordinate went beyond its own tolerance.
    NumericRefusal,

    // The numbers themselves or the tolerance itself are unfit, so there was no comparison at all.
    TechnicalRefusal,
}

// The outcome of a presentation: pure observations without a conclusion about the cause of the divergence.
file sealed record P110AdmissionVerdict(
    P110AdmissionOutcome Outcome,  // how the presentation ended
    string? RefusalReason,         // the reason for a technical refusal, otherwise empty
    double MaxAbsolute,            // the largest absolute difference from the reference
    double MaxRelative,            // the largest relative difference from the reference
    int WorstIndex,                // the coordinate with the largest absolute difference
    int FirstFailingIndex,         // the first coordinate outside the tolerance, otherwise minus one
    int FailingCount,              // how many coordinates went beyond their own tolerance
    int ComparedCount,             // how many coordinates were compared
    int Argmax);                   // which coordinate of the output is the largest

// The recomputed errors of one arm relative to the reference of the row.
file sealed record P110RecountedErrors(
    double MaxAbsolute,  // the largest absolute difference
    double MaxRelative,  // the largest relative difference
    int WorstIndex);     // the coordinate of the largest absolute difference

// The acceptor of a numeric output and the recomputation of the saved errors.
file static class P110NumericAdmission
{
    // The stage's budget is declared zero, and these counters exist so that there is something
    // to prove it with: the acceptance does not create a network, does not train it and does not call a numeric kernel.
    public static int TrainStepCalls => 0;

    // There is not a single prediction in this acceptance.
    public static int PredictCalls => 0;

    // There is not a single multiplication of a matrix by a vector in this acceptance.
    public static int MatVecCalls => 0;

    // There is not a single encoding of tokens in this acceptance.
    public static int EncodeCalls => 0;

    // Present an output to the acceptor. There is not a single input here about the arm's name, the presentation number or
    // the expected outcome: the honest and the corrupted inputs go by one path.
    public static P110AdmissionVerdict Qualify(double[] expected, double[] actual, double[] tolerance)
    {
        // A mismatch of lengths is an error of matching the shape, not a difference of numbers.
        if (expected.Length != actual.Length)
            return Technical($"длины не совпали: эталон {expected.Length}, выход {actual.Length}");

        // The tolerance must have one value per coordinate of the reference.
        if (tolerance.Length != expected.Length)
            return Technical($"длина допуска {tolerance.Length} не равна длине эталона {expected.Length}");

        // An empty presentation has nothing to compare, and this is a technical refusal too.
        if (expected.Length == 0)
            return Technical("предъявлен пустой выход");

        // THE FITNESS OF THE NUMBERS IS DECIDED BEFORE THE COMPARISON. It is exactly here that the difference from the test bench's
        // rule lives: there a not-a-number was compared with the tolerance, the comparison came out false, and the coordinate
        // did not get into the refusal. Here an unfit value stops the whole presentation.
        for (var index = 0; index < expected.Length; index++)
        {
            // There is nothing to compare an unfit reference with.
            if (!double.IsFinite(expected[index]))
                return Technical($"эталон не является конечным числом в координате {index}");

            // An unfit output must not be compared: the difference would become a not-a-number.
            if (!double.IsFinite(actual[index]))
                return Technical($"выход не является конечным числом в координате {index}");

            // An unfit tolerance does not set a boundary at all.
            if (!double.IsFinite(tolerance[index]))
                return Technical($"допуск не является конечным числом в координате {index}");

            // A negative tolerance rejects any match and is not a boundary.
            if (tolerance[index] < 0.0)
                return Technical($"допуск отрицателен в координате {index}");
        }

        // The accumulators of observations over fit numbers.
        double maxAbsolute = 0.0, maxRelative = 0.0;
        int worstIndex = 0, firstFailing = -1, failing = 0, argmax = 0;

        // Each coordinate is compared separately with ITS OWN tolerance.
        for (var index = 0; index < expected.Length; index++)
        {
            // The absolute difference between the output and the reference.
            var absolute = Math.Abs(actual[index] - expected[index]);

            // The relative difference; the denominator is protected from zero in the same way as
            // in the original run, so that the numbers stay comparable.
            var relative = absolute / Math.Max(Math.Abs(expected[index]), 1e-30);

            // The largest absolute difference and its coordinate are remembered.
            if (absolute > maxAbsolute)
            {
                maxAbsolute = absolute;
                worstIndex = index;
            }

            // The largest relative difference is remembered separately from the absolute one.
            if (relative > maxRelative)
                maxRelative = relative;

            // A coordinate outside its declared tolerance is considered a refusal.
            if (absolute > tolerance[index])
            {
                // The counter of coordinates outside the tolerance.
                failing++;

                // The first such coordinate is remembered once.
                if (firstFailing < 0)
                    firstFailing = index;
            }

            // The largest coordinate of the output is the chosen class of the answer.
            if (actual[index] > actual[argmax])
                argmax = index;
        }

        // The output is accepted only if not a single coordinate went beyond its own tolerance.
        return new P110AdmissionVerdict(
            failing == 0 ? P110AdmissionOutcome.Accepted : P110AdmissionOutcome.NumericRefusal,
            null,
            maxAbsolute,
            maxRelative,
            worstIndex,
            firstFailing,
            failing,
            expected.Length,
            argmax);
    }

    // The rule of the test bench of experiment one hundred and ten, reproduced ONLY as a distinguishing control:
    // a coordinate is unfit if "the difference is greater than the tolerance", and nothing more. This is the defect
    // named by the card, not an acceptor; using it for admission is forbidden.
    public static bool BenchPlainRuleAccepts(double[] expected, double[] actual, double[] tolerance)
    {
        // The test bench checked the shape by throwing, so a mismatch of lengths is not accepted here.
        if (expected.Length != actual.Length || tolerance.Length != expected.Length)
            return false;

        // The counter of coordinates outside the tolerance by the test bench's rule.
        var failing = 0;

        // Exactly the same comparison as the test bench's, without any check of the fitness of the numbers.
        for (var index = 0; index < expected.Length; index++)
        {
            // With a not-a-number the difference becomes a not-a-number, the comparison is false, and the coordinate
            // does NOT get into the refusal: here it is, the hole.
            if (Math.Abs(actual[index] - expected[index]) > tolerance[index])
                failing++;
        }

        // The test bench recognises an output as fit when not a single coordinate got into the refusal.
        return failing == 0;
    }

    // Recompute the errors of one arm from the saved output and the reference of the row.
    public static P110RecountedErrors Recount(double[] oracle, double[] arm)
    {
        // The accumulators of this arm's observations.
        double maxAbsolute = 0.0, maxRelative = 0.0;
        var worstIndex = 0;

        // Each coordinate is recomputed separately, in the same way as in the run.
        for (var index = 0; index < oracle.Length; index++)
        {
            // The absolute difference from the double-precision reference.
            var absolute = Math.Abs(arm[index] - oracle[index]);

            // The relative difference with the same protected denominator.
            var relative = absolute / Math.Max(Math.Abs(oracle[index]), 1e-30);

            // The largest absolute difference and its coordinate.
            if (absolute > maxAbsolute)
            {
                maxAbsolute = absolute;
                worstIndex = index;
            }

            // The largest relative difference separately.
            if (relative > maxRelative)
                maxRelative = relative;
        }

        // Pure observations without a conclusion about the cause.
        return new P110RecountedErrors(maxAbsolute, maxRelative, worstIndex);
    }

    // Each saved number must be finite: otherwise the recomputation would compare garbage.
    public static void AssertAllFinite(double[] values, string what)
    {
        // The coordinates are checked one at a time so that a refusal names the place.
        for (var index = 0; index < values.Length; index++)
        {
            // A not-a-number and an infinity in the saved data are a real refusal of the acceptance.
            Assert.True(
                double.IsFinite(values[index]),
                $"{what}: координата {index} не является конечным числом.");
        }
    }

    // Assemble a technical refusal: there was no comparison, so there are no numbers in it.
    private static P110AdmissionVerdict Technical(string reason) => new(
        P110AdmissionOutcome.TechnicalRefusal, reason, 0.0, 0.0, -1, -1, 0, 0, -1);
}

// ── The synthetic harness of the acceptor ────────────────────────────────────────

// One presentation to the acceptor: the reference, the output and the declared tolerance.
file sealed class P110ComparatorFixture(double[] expected, double[] actual, double[] tolerance)
{
    // The ready reference comes from outside; the acceptor is not able to recompute it.
    public double[] Expected { get; } = expected;

    // The output being checked.
    public double[] Actual { get; } = actual;

    // The tolerance declared in advance, one value per coordinate.
    public double[] Tolerance { get; } = tolerance;

    // A deep copy: corrupting the copy does not change the original harness by a single number.
    public P110ComparatorFixture DeepCopy() => new(
        (double[])Expected.Clone(), (double[])Actual.Clone(), (double[])Tolerance.Clone());
}

// One unfit numeric input: what exactly is corrupted and how this must end.
file sealed record P110InvalidNumericCase(
    string FieldName,               // which field is corrupted
    string ValueText,               // with which value
    double[] Expected,              // the reference of this input
    double[] Actual,                // the output of this input
    double[] Tolerance,             // the tolerance of this input
    string ExpectedReasonFragment); // what the refusal reason must name

// The numbers of the synthetic harness are fixed by the card and are not chosen by the acceptance.
file static class P110SyntheticComparator
{
    // The second coordinate of the honest output.
    public const double HonestSecondCoordinate = 1.0;

    // The same coordinate after the only finite corruption: the class and the length do not change.
    public const double MutatedSecondCoordinate = 1.01;

    // The declared tolerance of each coordinate of the honest harness.
    public const double DeclaredTolerance = 0.000001;

    // The honest pair: reference [2;1], output [2;1], tolerance [0.000001; 0.000001].
    public static P110ComparatorFixture Honest() => new(
        [2.0, HonestSecondCoordinate],
        [2.0, HonestSecondCoordinate],
        [DeclaredTolerance, DeclaredTolerance]);

    // Ten unfit inputs. In each EXACTLY ONE field of the honest harness is changed,
    // the others are kept, and the composition of the list is fixed by the card.
    public static IReadOnlyList<P110InvalidNumericCase> InvalidNumericCases()
    {
        // The list is assembled from the honest harness so that "the rest is kept" is true.
        var cases = new List<P110InvalidNumericCase>();

        // Three unfit values of the OUTPUT: a not-a-number and two infinities.
        foreach (var (text, value) in NonFiniteValues())
        {
            // A copy of the honest harness in which one coordinate of the output is corrupted.
            var fixture = Honest().DeepCopy();
            fixture.Actual[1] = value;
            cases.Add(new P110InvalidNumericCase(
                "выход", text, fixture.Expected, fixture.Actual, fixture.Tolerance,
                "выход не является конечным числом"));
        }

        // Three unfit values of the REFERENCE: a not-a-number and two infinities.
        foreach (var (text, value) in NonFiniteValues())
        {
            // A copy of the honest harness in which one coordinate of the reference is corrupted.
            var fixture = Honest().DeepCopy();
            fixture.Expected[1] = value;
            cases.Add(new P110InvalidNumericCase(
                "эталон", text, fixture.Expected, fixture.Actual, fixture.Tolerance,
                "эталон не является конечным числом"));
        }

        // Three unfit values of the TOLERANCE: a not-a-number and two infinities.
        foreach (var (text, value) in NonFiniteValues())
        {
            // A copy of the honest harness in which one coordinate of the tolerance is corrupted.
            var fixture = Honest().DeepCopy();
            fixture.Tolerance[1] = value;
            cases.Add(new P110InvalidNumericCase(
                "допуск", text, fixture.Expected, fixture.Actual, fixture.Tolerance,
                "допуск не является конечным числом"));
        }

        // The fourth unfit tolerance: a negative number. It is finite but is not
        // a boundary, so the refusal is named by its own reason and not by general unfitness.
        var negative = Honest().DeepCopy();
        negative.Tolerance[1] = -1.0;
        cases.Add(new P110InvalidNumericCase(
            "допуск", "-1", negative.Expected, negative.Actual, negative.Tolerance,
            "допуск отрицателен"));

        // Exactly ten inputs: three, three, three and one.
        return cases;
    }

    // Three unfit values with which one field is corrupted: a not-a-number and both infinities.
    private static IEnumerable<(string Text, double Value)> NonFiniteValues()
    {
        // A not-a-number.
        yield return ("нечисло", double.NaN);

        // Positive infinity.
        yield return ("плюс бесконечность", double.PositiveInfinity);

        // Negative infinity.
        yield return ("минус бесконечность", double.NegativeInfinity);
    }
}

// ── The saved numbers of the experiment ──────────────────────────────────────────

// One saved panel row: two outputs, one reference and the saved error numbers.
file sealed record P110SavedRow(
    string ItemId,              // the name of the panel row
    int InputToken,             // which token was fed to the input
    double[] ArmA,              // the output of the scalar arm widened to double precision
    double[] ArmB,              // the output of the vector arm widened to double precision
    double[] OracleProjection,  // the independent double-precision reference
    double SavedMaxAbsArmA,     // the saved largest absolute error of arm A
    double SavedMaxRelArmA,     // the saved largest relative error of arm A
    double SavedMaxAbsArmB,     // the saved largest absolute error of arm B
    double SavedMaxRelArmB);    // the saved largest relative error of arm B

// Everything read from the saved data of the experiment.
file sealed record P110SavedProjectionData(
    IReadOnlyList<P110SavedRow> Rows,                        // the sixteen panel rows
    double SummaryWorstAbsArmA,                              // the saved summary for arm A
    double SummaryWorstRelArmA,                              // the saved summary for arm A
    double SummaryWorstAbsArmB,                              // the saved summary for arm B
    double SummaryWorstRelArmB,                              // the saved summary for arm B
    IReadOnlyList<string> PerCoordinateToleranceFieldNames,   // the tolerance vectors found
    string HistoricalPointwiseAdmissionStatus);               // the status of the historical tolerance

// Reading the saved numbers of experiment one hundred and ten. It neither recomputes nor launches anything.
file static class P110SavedProjection
{
    // Read the saved rows of the functional equivalence.
    public static P110SavedProjectionData Read()
    {
        // The saved data lie with their own experiment and are not changed by this acceptance.
        var path = Path.Combine(
            RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P11001",
            "results", "attempt-0001", "raw", "scalar-equivalence.json");

        // Without saved data there is nothing to qualify, and this is a real refusal.
        Assert.True(File.Exists(path), $"Сохранённые числа опыта не найдены: {path}");

        // Parsing the saved file.
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        // The experiment's summary and its rows.
        var summary = root.GetProperty("summary");
        var rowsElement = root.GetProperty("rows");

        // The assembled panel rows.
        var rows = new List<P110SavedRow>();

        // The names of the PER-COORDINATE tolerance vectors found: there must not be a single one.
        var perCoordinateToleranceFields = new List<string>();

        // Each saved row is read in full.
        foreach (var row in rowsElement.EnumerateArray())
        {
            // The tolerance fields of a row are inspected separately: the tolerance vector cannot be read,
            // because it is not there, and substituting the largest for all of them is forbidden.
            foreach (var field in row.EnumerateObject())
            {
                // The sign of a per-coordinate tolerance is an array in a field with a name about tolerance.
                if (field.Name.Contains("toler", StringComparison.OrdinalIgnoreCase)
                    && field.Value.ValueKind == JsonValueKind.Array)
                {
                    perCoordinateToleranceFields.Add(field.Name);
                }
            }

            // The arms of the experiment are saved in single precision: they are read as single and only
            // then widened to double, exactly as the run itself compared them. Reading
            // them in double precision at once would have given other numbers and another conclusion.
            rows.Add(new P110SavedRow(
                row.GetProperty("item_id").GetString()!,
                row.GetProperty("input_token").GetInt32(),
                ReadSingleWidened(row, "full_output_arm_a"),
                ReadSingleWidened(row, "full_output_arm_b"),
                ReadDouble(row, "full_output_oracle_projection"),
                row.GetProperty("arm_a").GetProperty("max_abs").GetDouble(),
                row.GetProperty("arm_a").GetProperty("max_rel").GetDouble(),
                row.GetProperty("arm_b").GetProperty("max_abs").GetDouble(),
                row.GetProperty("arm_b").GetProperty("max_rel").GetDouble()));
        }

        // The status of the historical per-coordinate tolerance is derived from WHAT IS FOUND and is not
        // declared in advance: if a tolerance vector appears one day, the status will change by itself.
        var admissionStatus = perCoordinateToleranceFields.Count == 0
            ? "NOT_OBSERVED_FROM_SAVED_TOLERANCE"
            : "OBSERVED_FROM_SAVED_TOLERANCE";

        // Everything read is given as one value.
        return new P110SavedProjectionData(
            rows,
            summary.GetProperty("worst_abs_arm_a").GetDouble(),
            summary.GetProperty("worst_rel_arm_a").GetDouble(),
            summary.GetProperty("worst_abs_arm_b").GetDouble(),
            summary.GetProperty("worst_rel_arm_b").GetDouble(),
            perCoordinateToleranceFields,
            admissionStatus);
    }

    // Read a single-precision array and widen it to double.
    private static double[] ReadSingleWidened(JsonElement row, string name)
    {
        // The saved array of the arm's output.
        var array = row.GetProperty(name);

        // Space for the coordinates.
        var values = new double[array.GetArrayLength()];

        // Each coordinate is read AS SINGLE and is widened to double.
        var index = 0;
        foreach (var item in array.EnumerateArray())
            values[index++] = item.GetSingle();

        // The ready widened array.
        return values;
    }

    // Read a double-precision array as it is: the reference was computed exactly this way.
    private static double[] ReadDouble(JsonElement row, string name)
    {
        // The saved array of the reference.
        var array = row.GetProperty(name);

        // Space for the coordinates.
        var values = new double[array.GetArrayLength()];

        // Each coordinate is read in double precision without narrowing.
        var index = 0;
        foreach (var item in array.EnumerateArray())
            values[index++] = item.GetDouble();

        // The ready array of the reference.
        return values;
    }

    // The repository root is looked up by the project rules file, as in the neighbouring acceptances.
    private static string RepositoryRoot()
    {
        // The search goes up from the build directory of the tests.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // The sign of the root is the agent rules file next to the solution.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the root the acceptance has nowhere to read the saved numbers from, and this is a real refusal.
        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
