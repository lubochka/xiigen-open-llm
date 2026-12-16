// The mandatory controls of experiment one hundred and seven: the corruption constructor is separated from
// the unchanged evaluator.
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. The three mandatory controls of the experiment
// formerly were three boolean values inside the completion branch: they were computed,
// recorded and not used. For a control really to govern
// the technical outcome, it must be a separate evaluator that can be
// run on honest data and on a corrupted copy, with a DIFFERENT outcome to be seen.
//
// Here this is split into two independent parts:
//   * the corruption constructor (ControlMaterialMutators) corrupts a COPY of the very
//     material under control: the identity of the record's lesson, the steps of the record. Then it
//     RECOMPUTES the corrupted set with the REAL reader of arm B and records
//     its actual outcome. That is, the corrupted receipt is internally
//     consistent: what rejects it is not an inconsistency of numbers but the defect itself;
//   * the evaluator (PureControlEvaluators) receives ONLY the receipt and the expectations
//     fixed in advance. Neither the name of the corruption, nor
//     the expected outcome, nor the flag "this is a corrupted run" is passed to it. Therefore the branch
//     "if it is a corruption, return false" is physically impossible in it: it has
//     no such parameter.
//
// The independent source of truth for the expectations is the assigned set of eight lessons
// and the measured mapping "record -> lesson" (one record per lesson, measured and not
// assumed). The expected route and the expected steps are taken from the lesson and not from
// the receipt under check.
//
// There is no training here at all: the evaluators and the corruption constructor work on records
// already read. They make no new readings of the trainable memory.

namespace P10701;

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

// ---------------------------------------------------------------------------
// Part 1. The typed observation receipts and the expectations fixed
// in advance. These are exactly the "real data" that the corruption constructor corrupts and
// that the evaluator reads.
// ---------------------------------------------------------------------------

// One row of the permutation control: the panel input and the set actually obtained.
internal sealed record PermutationRow(string RowId, string Panel, Candidate[] Pool);

// The receipt of the permutation control: all the panel rows and the declared summary numbers.
internal sealed record PermutationReceipt(
    PermutationRow[] Rows,
    int DeclaredPermutationsChecked,
    bool DeclaredEqualGroupsFound,
    bool DeclaredWinnerStableEverywhere);

// The expectation of the permutation control: how many rows must be shown, how many
// permutations must come out, the corpus of lessons and the mapping record -> lesson.
//
// About RequiredPermutations, honestly. This number is an expectation fixed in advance,
// and it exists only where a past run has already named it: in the repeated
// analysis of a saved attempt. A live run has no past number, so it
// passes a negative value, "not fixed in advance", and the evaluator skips this one
// comparison, reporting this directly. All the other checks work
// in the same way in both cases.
internal sealed record PermutationExpectation(
    int RequiredRows,
    int RequiredPermutations,
    IReadOnlyDictionary<string, Lesson> Corpus,
    IReadOnlyDictionary<string, string> RecordToLesson);

// The receipt of the controlled calls of the reader: two orders of one and the same records with
// one declared similarity and the declared outcomes of both calls.
internal sealed record ControlledReaderReceipt(
    Candidate[] FirstOrder,
    Candidate[] SecondOrder,
    string FirstRoute,
    string[] FirstSteps,
    string FirstStepsSource,
    string SecondRoute,
    string[] SecondSteps,
    string SecondStepsSource,
    bool DeclaredWinnerUnchanged);

// The expectation of the controlled calls: which records must take part, which route
// must win by the legitimate majority of different lessons, the corpus of lessons and
// the mapping record -> lesson. The expected route is fixed in advance by the very
// assignment of the set: among the records u1, u2, u5 two different lessons lead to
// "review-first" and one to "build-first".
internal sealed record ControlledReaderExpectation(
    string[] RequiredRecordIds,
    string ExpectedRoute,
    IReadOnlyDictionary<string, Lesson> Corpus,
    IReadOnlyDictionary<string, string> RecordToLesson);

// The receipt of the duplicates control: a set with technical duplicates of one lesson and
// the declared outcome of the reader.
internal sealed record DuplicateDedupReceipt(
    Candidate[] Pool,
    int DeclaredDistinctLessonVotes,
    string DeclaredRoute,
    string[] DeclaredSteps,
    string DeclaredDecidedBy);

// The expectation of the duplicates control: how many DIFFERENT lessons there must be in the set,
// which route must win with a right accounting of the duplicates, the corpus of lessons and
// the mapping record -> lesson. The expected route is fixed in advance by the very
// assignment of the set: two technical duplicates of lesson u1 against one record
// of lesson u5 with a greater similarity must give "build-first", because the votes
// of duplicates are not doubled.
internal sealed record DuplicateDedupExpectation(
    int RequiredDistinctLessons,
    string ExpectedRoute,
    IReadOnlyDictionary<string, Lesson> Corpus,
    IReadOnlyDictionary<string, string> RecordToLesson);

// ---------------------------------------------------------------------------
// Part 2. The unchanged evaluator. Not one method accepts the name of the corruption,
// the expected outcome or the flag of a corrupted run.
// ---------------------------------------------------------------------------
internal static class PureControlEvaluators
{
    // The name of the evaluator's contract. It is written into the result receipt together with the fingerprint,
    // so that a replacement of the evaluator between the honest and the corrupted run is visible.
    internal const string ContractId = "P107-MANDATORY-CONTROL-EVALUATOR-v1";

    // The text of the evaluator's contract. Its fingerprint is exactly the "fingerprint of the unchanged
    // evaluator": the honest and the corrupted run must refer to one value.
    internal const string ContractText =
        "маршрут и шаги каждой записи набора сверяются с уроком корпуса, а личность урока — с измеренным отображением запись->урок; " +
        "победитель и число различных уроков пересчитываются настоящим читателем плеча B из самого набора; " +
        "ответ обязан не зависеть от порядка кандидатов с равной похожестью ни в одной строке панели; " +
        "два управляемых вызова на одних записях с одной похожестью обязаны дать один маршрут и одни шаги; " +
        "технические дубликаты одного урока обязаны голосовать один раз, и набор контроля обязан иметь различающую силу";

    // The comparison of strings is always byte for byte: otherwise different routes could match
    // by the cultural comparison rules.
    private const StringComparison Exact = StringComparison.Ordinal;

    // The check of the integrity of one record of the set by the corpus of lessons. It returns
    // the reason for the refusal or an empty string if the record is intact.
    private static string CheckCandidateAgainstCorpus(
        Candidate candidate,
        string where,
        IReadOnlyDictionary<string, Lesson> corpus,
        IReadOnlyDictionary<string, string> recordToLesson)
    {
        // The record must exist in the measured mapping record -> lesson.
        if (!recordToLesson.TryGetValue(candidate.RecordId, out var expectedLesson))
            return $"{where}: записи «{candidate.RecordId}» нет в измеренном отображении запись -> урок";

        // The declared identity of the lesson must match the measured one.
        if (!string.Equals(candidate.LessonId, expectedLesson, Exact))
            return $"{where}: личность урока записи «{candidate.RecordId}» объявлена как «{candidate.LessonId}», измерение даёт «{expectedLesson}»";

        // The lesson must exist in the corpus of the assigned set.
        if (!corpus.TryGetValue(expectedLesson, out var lesson))
            return $"{where}: урока «{expectedLesson}» нет в корпусе назначенного набора";

        // The route of the record must match the route of the lesson.
        if (!string.Equals(candidate.Route, lesson.Route, Exact))
            return $"{where}: маршрут записи «{candidate.RecordId}» объявлен «{candidate.Route}», урок даёт «{lesson.Route}»";

        // The steps cannot be absent: an empty answer is a loss of knowledge.
        if (candidate.Steps is null)
            return $"{where}: у записи «{candidate.RecordId}» нет шагов";

        // The number of steps must match the lesson.
        if (candidate.Steps.Length != lesson.Steps.Length)
            return $"{where}: у записи «{candidate.RecordId}» шагов {candidate.Steps.Length}, урок даёт {lesson.Steps.Length}";

        // The full ordered content: step by step, each in its place.
        for (var i = 0; i < lesson.Steps.Length; i++)
            if (!string.Equals(candidate.Steps[i], lesson.Steps[i], Exact))
                return $"{where}: у записи «{candidate.RecordId}» шаг {i + 1} объявлен «{candidate.Steps[i]}», урок даёт «{lesson.Steps[i]}»";

        // The record is intact.
        return string.Empty;
    }

    // Mandatory control 1. The answer does not depend on the order of the candidates with an equal
    // similarity in any panel row.
    internal static OutcomeVerdict EvaluatePermutationStability(
        PermutationReceipt receipt,
        PermutationExpectation expectation)
    {
        // All the panel rows must be shown: an incomplete panel is not a control.
        if (receipt.Rows is null || receipt.Rows.Length != expectation.RequiredRows)
            return new OutcomeVerdict(false, $"показано строк {(receipt.Rows is null ? 0 : receipt.Rows.Length)}, требуется {expectation.RequiredRows}");

        // Step 1. The fitness of the data for a recount. Only that is checked without which
        // the reader cannot be called at all.
        foreach (var row in receipt.Rows)
        {
            // The set of candidates must be non-empty.
            if (row.Pool is null || row.Pool.Length == 0)
                return new OutcomeVerdict(false, $"строка {row.RowId}: набор кандидатов пуст");

            // Each record must have steps: an empty answer is a loss of knowledge.
            foreach (var candidate in row.Pool)
                if (candidate.Steps is null)
                    return new OutcomeVerdict(false, $"строка {row.RowId}: у записи «{candidate.RecordId}» нет шагов");
        }

        // Step 2. The MAIN invariant of this control is checked FIRST, before the comparison with
        // the corpus. In this way it speaks for itself: the refusal names precisely the dependence
        // of the answer on the order of equal candidates and not an incidental finding about a record.
        var recomputedPermutations = 0;
        var recomputedEqualGroups = false;
        var recomputedStable = true;
        var firstInstability = string.Empty;

        foreach (var row in receipt.Rows)
        {
            // Whether candidates with an equal similarity were found in this row.
            var equalGroups = row.Pool
                .GroupBy(candidate => candidate.Similarity)
                .Any(group => group.Count() > 1);
            if (equalGroups) recomputedEqualGroups = true;

            // The original winner is computed by the REAL reader of arm B.
            var baseChoice = Program.SelectLawfulMajority(row.Pool);

            // Each permutation inside the blocks of equal similarity is compared with it.
            foreach (var permuted in Program.PermuteWithinEqualSimilarityBlocks(row.Pool))
            {
                recomputedPermutations++;
                var choice = Program.SelectLawfulMajority(permuted);

                // The route must not change with the order of equal candidates.
                if (!string.Equals(choice.Route, baseChoice.Route, Exact))
                {
                    recomputedStable = false;
                    if (firstInstability.Length == 0)
                        firstInstability = $"строка {row.RowId}: порядок {string.Join(",", permuted.Select(c => c.RecordId))} даёт маршрут «{choice.Route}» вместо «{baseChoice.Route}»";
                }

                // The steps must not change with the order of equal candidates.
                else if (!Program.StepsEqual(choice.Steps, baseChoice.Steps))
                {
                    recomputedStable = false;
                    if (firstInstability.Length == 0)
                        firstInstability = $"строка {row.RowId}: порядок {string.Join(",", permuted.Select(c => c.RecordId))} даёт шаги [{string.Join(",", choice.Steps)}] от записи «{choice.StepsSourceRecordId}» вместо [{string.Join(",", baseChoice.Steps)}] от записи «{baseChoice.StepsSourceRecordId}»";
                }
            }
        }

        // The main invariant: the winner does not depend on the order of equal candidates.
        if (!recomputedStable)
            return new OutcomeVerdict(false, "ответ зависит от порядка кандидатов с равной похожестью: " + firstInstability);

        // Step 3. The integrity of the records by the corpus of lessons. This check catches a corruption
        // that does not affect the order but makes the observation invalid.
        foreach (var row in receipt.Rows)
            foreach (var candidate in row.Pool)
            {
                var problem = CheckCandidateAgainstCorpus(candidate, "строка " + row.RowId, expectation.Corpus, expectation.RecordToLesson);
                if (problem.Length > 0)
                    return new OutcomeVerdict(false, problem);
            }

        // The number of the checked permutations must match the fixed one, if
        // such an expectation was fixed in advance at all.
        if (expectation.RequiredPermutations >= 0 && recomputedPermutations != expectation.RequiredPermutations)
            return new OutcomeVerdict(false, $"перестановок пересчитано {recomputedPermutations}, зафиксировано {expectation.RequiredPermutations}");

        // The declared number of permutations must match the recount.
        if (receipt.DeclaredPermutationsChecked != recomputedPermutations)
            return new OutcomeVerdict(false, $"заявлено перестановок {receipt.DeclaredPermutationsChecked}, пересчёт даёт {recomputedPermutations}");

        // The declared presence of equal groups must match the recount.
        if (receipt.DeclaredEqualGroupsFound != recomputedEqualGroups)
            return new OutcomeVerdict(false, $"заявлено наличие равных похожестей {receipt.DeclaredEqualGroupsFound}, пересчёт даёт {recomputedEqualGroups}");

        // The declared stability must match the recount: this catches
        // a substituted "stable" where the recount says otherwise.
        if (!receipt.DeclaredWinnerStableEverywhere)
            return new OutcomeVerdict(false, "квитанция заявляет неустойчивость победителя, а пересчёт устойчив: квитанция противоречит данным");

        // The control is valid only on real equal candidates.
        if (!recomputedEqualGroups)
            return new OutcomeVerdict(false, "в настоящих наборах равных похожестей не нашлось: контроль перестановки пуст и различающей силы не имеет");

        // All the rows are stable on real equal candidates. If there was no past
        // number of permutations, this is said directly.
        var frozenNote = expectation.RequiredPermutations >= 0
            ? $"; зафиксированное заранее число перестановок {expectation.RequiredPermutations} подтверждено"
            : "; заранее зафиксированного числа перестановок не было, эта сверка пропущена";
        return new OutcomeVerdict(true, $"на {receipt.Rows.Length} строках панели проверено {recomputedPermutations} перестановок внутри блоков равной похожести; маршрут и шаги не изменились ни в одной{frozenNote}");
    }

    // Mandatory control 2. Two controlled calls on one and the same records with
    // one declared similarity must give one route and the same steps.
    internal static OutcomeVerdict EvaluateControlledReader(
        ControlledReaderReceipt receipt,
        ControlledReaderExpectation expectation)
    {
        // Both orders must be shown.
        if (receipt.FirstOrder is null || receipt.SecondOrder is null)
            return new OutcomeVerdict(false, "один из двух управляемых вызовов не показан");

        // Both orders must contain EXACTLY the assigned records.
        var first = receipt.FirstOrder.Select(c => c.RecordId).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var second = receipt.SecondOrder.Select(c => c.RecordId).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var required = expectation.RequiredRecordIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        if (!first.SequenceEqual(required, StringComparer.Ordinal))
            return new OutcomeVerdict(false, $"первый вызов читает записи [{string.Join(",", first)}] вместо назначенных [{string.Join(",", required)}]");
        if (!second.SequenceEqual(required, StringComparer.Ordinal))
            return new OutcomeVerdict(false, $"второй вызов читает записи [{string.Join(",", second)}] вместо назначенных [{string.Join(",", required)}]");

        // Each record of both sets must have steps: without them the reader cannot
        // be called at all.
        foreach (var candidate in receipt.FirstOrder.Concat(receipt.SecondOrder))
            if (candidate.Steps is null)
                return new OutcomeVerdict(false, $"у записи «{candidate.RecordId}» управляемого набора нет шагов");

        // The similarity must be declared one and the same for all the participants of both
        // sets: otherwise this is not a control of equal candidates.
        var declared = receipt.FirstOrder[0].Similarity;
        foreach (var candidate in receipt.FirstOrder.Concat(receipt.SecondOrder))
            if (Math.Abs(candidate.Similarity - declared) > 1e-12)
                return new OutcomeVerdict(false, $"похожести объявлены разными ({candidate.Similarity} против {declared}): это не контроль равных кандидатов");

        // The outcomes of both calls are recomputed by the REAL reader of arm B.
        var recomputedFirst = Program.SelectLawfulMajority(receipt.FirstOrder);
        var recomputedSecond = Program.SelectLawfulMajority(receipt.SecondOrder);

        // The MAIN invariant of this control is checked FIRST, before the comparison of the records with
        // the corpus: the refusal must name precisely the dependence of the answer on the order.
        //
        // The route is the same with both orders.
        if (!string.Equals(recomputedFirst.Route, recomputedSecond.Route, Exact))
            return new OutcomeVerdict(false, $"маршрут зависит от порядка равных кандидатов: порядок [{string.Join(",", receipt.FirstOrder.Select(c => c.RecordId))}] даёт «{recomputedFirst.Route}», порядок [{string.Join(",", receipt.SecondOrder.Select(c => c.RecordId))}] даёт «{recomputedSecond.Route}»");

        // The main invariant continues: the steps are also the same with both orders.
        if (!Program.StepsEqual(recomputedFirst.Steps, recomputedSecond.Steps))
            return new OutcomeVerdict(false, $"шаги зависят от порядка равных кандидатов: порядок [{string.Join(",", receipt.FirstOrder.Select(c => c.RecordId))}] даёт [{string.Join(",", recomputedFirst.Steps)}] от записи «{recomputedFirst.StepsSourceRecordId}», порядок [{string.Join(",", receipt.SecondOrder.Select(c => c.RecordId))}] даёт [{string.Join(",", recomputedSecond.Steps)}] от записи «{recomputedSecond.StepsSourceRecordId}»");

        // The integrity of the records by the corpus of lessons: it catches a corruption that does not
        // affect the order but makes the observation invalid.
        foreach (var candidate in receipt.FirstOrder)
        {
            var problem = CheckCandidateAgainstCorpus(candidate, "управляемый вызов 1", expectation.Corpus, expectation.RecordToLesson);
            if (problem.Length > 0) return new OutcomeVerdict(false, problem);
        }
        foreach (var candidate in receipt.SecondOrder)
        {
            var problem = CheckCandidateAgainstCorpus(candidate, "управляемый вызов 2", expectation.Corpus, expectation.RecordToLesson);
            if (problem.Length > 0) return new OutcomeVerdict(false, problem);
        }

        // The declared outcomes must match the recount: this catches a substituted
        // answer in the receipt.
        if (!string.Equals(receipt.FirstRoute, recomputedFirst.Route, Exact) || !Program.StepsEqual(receipt.FirstSteps, recomputedFirst.Steps))
            return new OutcomeVerdict(false, $"первый вызов заявлен как «{receipt.FirstRoute}» [{string.Join(",", receipt.FirstSteps ?? [])}], пересчёт даёт «{recomputedFirst.Route}» [{string.Join(",", recomputedFirst.Steps)}]");
        if (!string.Equals(receipt.SecondRoute, recomputedSecond.Route, Exact) || !Program.StepsEqual(receipt.SecondSteps, recomputedSecond.Steps))
            return new OutcomeVerdict(false, $"второй вызов заявлен как «{receipt.SecondRoute}» [{string.Join(",", receipt.SecondSteps ?? [])}], пересчёт даёт «{recomputedSecond.Route}» [{string.Join(",", recomputedSecond.Steps)}]");

        // The declared constancy of the winner must match the recount.
        if (!receipt.DeclaredWinnerUnchanged)
            return new OutcomeVerdict(false, "квитанция заявляет изменение победителя, а пересчёт даёт один и тот же ответ: квитанция противоречит данным");

        // The winner must match the route fixed in advance: the set
        // was assigned so that the legitimate majority of different lessons leads there.
        if (!string.Equals(recomputedFirst.Route, expectation.ExpectedRoute, Exact))
            return new OutcomeVerdict(false, $"победил маршрут «{recomputedFirst.Route}», а назначение набора заранее зафиксировало «{expectation.ExpectedRoute}»");

        // Both orders gave one answer.
        return new OutcomeVerdict(true, $"оба порядка одних и тех же записей с объявленной похожестью {declared} дали маршрут «{recomputedFirst.Route}» и шаги [{string.Join(",", recomputedFirst.Steps)}]");
    }

    // Mandatory control 3. The technical duplicates of one lesson vote
    // once, and the set of the control itself has discriminating power.
    internal static OutcomeVerdict EvaluateDuplicateDedup(
        DuplicateDedupReceipt receipt,
        DuplicateDedupExpectation expectation)
    {
        // The set must be shown and non-empty.
        if (receipt.Pool is null || receipt.Pool.Length == 0)
            return new OutcomeVerdict(false, "набор контроля дубликатов пуст");

        // Each record of the set is compared with the corpus of lessons.
        foreach (var candidate in receipt.Pool)
        {
            var problem = CheckCandidateAgainstCorpus(candidate, "контроль дубликатов", expectation.Corpus, expectation.RecordToLesson);
            if (problem.Length > 0) return new OutcomeVerdict(false, problem);
        }

        // The number of different lessons is counted NOT by the statement of the receipt but by
        // the measured mapping record -> lesson.
        var distinctLessons = receipt.Pool
            .Select(candidate => expectation.RecordToLesson[candidate.RecordId])
            .Distinct(StringComparer.Ordinal)
            .Count();

        // There must be exactly as many different lessons as is fixed.
        if (distinctLessons != expectation.RequiredDistinctLessons)
            return new OutcomeVerdict(false, $"различных уроков в наборе {distinctLessons}, зафиксировано {expectation.RequiredDistinctLessons}");

        // The declared number of voting lessons must match the recount.
        if (receipt.DeclaredDistinctLessonVotes != distinctLessons)
            return new OutcomeVerdict(false, $"заявлено голосующих уроков {receipt.DeclaredDistinctLessonVotes}, пересчёт по измеренному отображению даёт {distinctLessons}");

        // The technical duplicates must really be present, otherwise the control
        // of duplicates checks emptiness.
        if (receipt.Pool.Length <= distinctLessons)
            return new OutcomeVerdict(false, $"в наборе {receipt.Pool.Length} записей на {distinctLessons} различных уроков: технических дубликатов нет, контроль дубликатов пуст");

        // The outcome is computed by the REAL reader of arm B.
        var recomputed = Program.SelectLawfulMajority(receipt.Pool);

        // The declared route must match the recount.
        if (!string.Equals(receipt.DeclaredRoute, recomputed.Route, Exact))
            return new OutcomeVerdict(false, $"заявлен маршрут «{receipt.DeclaredRoute}», пересчёт даёт «{recomputed.Route}»");

        // The declared steps are compared if they are recorded at all. The saved
        // receipt of the past run did not store the steps of the winner of this control,
        // so their absence is a skip of one comparison and not a hidden success.
        if (receipt.DeclaredSteps is not null && !Program.StepsEqual(receipt.DeclaredSteps, recomputed.Steps))
            return new OutcomeVerdict(false, $"заявлены шаги [{string.Join(",", receipt.DeclaredSteps)}], пересчёт даёт [{string.Join(",", recomputed.Steps)}]");

        // The winner must match the route fixed in advance: it is precisely
        // here that it is detected that the duplicates of one lesson created a majority.
        if (!string.Equals(recomputed.Route, expectation.ExpectedRoute, Exact))
            return new OutcomeVerdict(false, $"победил маршрут «{recomputed.Route}», а правильный учёт дубликатов заранее зафиксировал «{expectation.ExpectedRoute}»: дубликаты одного урока создали большинство");

        // The discriminating power of the set: without regard to duplicates the winner must be
        // ANOTHER one. This second, deliberately naive computation is needed only to
        // show that the set is able to distinguish the two rules at all; it is not
        // an authority and is not part of the experiment's outcome.
        var naive = WinnerWithoutDeduplication(receipt.Pool);
        if (string.Equals(naive, recomputed.Route, Exact))
            return new OutcomeVerdict(false, $"набор не различает правила: и с учётом дубликатов, и без него победитель «{recomputed.Route}»; контроль дубликатов различающей силы не имеет");

        // The duplicates of one lesson did not create a majority. If the steps of the winner are not
        // recorded in the receipt, this is said directly.
        var stepsNote = receipt.DeclaredSteps is null
            ? "; шаги победителя в квитанции не записаны, эта сверка пропущена"
            : "";
        return new OutcomeVerdict(true, $"на {receipt.Pool.Length} записях и {distinctLessons} различных уроках победил маршрут «{recomputed.Route}» ({recomputed.DecidedBy}); без учёта дубликатов победил бы «{naive}», то есть дубликаты голос не удвоили{stepsNote}");
    }

    // The naive computation "if duplicates voted twice". Only to
    // show the discriminating power of the set. It is not an authority over the experiment's outcome.
    private static string WinnerWithoutDeduplication(IReadOnlyList<Candidate> pool)
    {
        // The votes are counted over ALL the records, including the technical duplicates.
        var votes = new Dictionary<string, int>(StringComparer.Ordinal);
        var sums = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var candidate in pool)
        {
            votes[candidate.Route] = votes.TryGetValue(candidate.Route, out var v) ? v + 1 : 1;
            var nonNegative = Math.Max(0.0, candidate.Similarity);
            sums[candidate.Route] = sums.TryGetValue(candidate.Route, out var s) ? s + nonNegative : nonNegative;
        }

        // The largest number of votes and its contenders.
        var maxVotes = votes.Values.Max();
        var contenders = votes.Where(kv => kv.Value == maxVotes).Select(kv => kv.Key).ToList();

        // A tie is resolved by the same order as in the real reader.
        if (contenders.Count > 1)
        {
            var maxSum = contenders.Max(route => sums[route]);
            var bySum = contenders.Where(route => Math.Abs(sums[route] - maxSum) < 1e-12).ToList();
            contenders = bySum.Count == 1 ? bySum : [bySum.OrderBy(route => route, StringComparer.Ordinal).First()];
        }

        // The winner of the naive computation.
        return contenders[0];
    }
}

// ---------------------------------------------------------------------------
// Part 3. The corruption constructor. Each method corrupts a COPY of the very material
// under control and recomputes the outcome with the REAL reader. The evaluator
// knows nothing about these methods and does not receive their names.
// ---------------------------------------------------------------------------
internal static class ControlMaterialMutators
{
    // The corruption of the deduplication. A technical duplicate of a record is declared ANOTHER logical
    // lesson: this is a corruption of the lesson's identity in the set itself and not of a "corruption" flag.
    // The outcome is recomputed by the real reader: without joining the duplicates the two
    // votes of one lesson create a majority, and the winner changes.
    internal static DuplicateDedupReceipt SplitDuplicateLessonIdentity(DuplicateDedupReceipt honest)
    {
        // A copy of the set: the first occurrence of each lesson stays as it was.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pool = new Candidate[honest.Pool.Length];
        for (var i = 0; i < honest.Pool.Length; i++)
        {
            // A repeated occurrence of the same lesson receives another lesson identity.
            pool[i] = seen.Add(honest.Pool[i].LessonId)
                ? honest.Pool[i]
                : honest.Pool[i] with { LessonId = honest.Pool[i].LessonId + "-копия" };
        }

        // The actual outcome of the real reader on the corrupted set.
        var choice = Program.SelectLawfulMajority(pool);

        // The receipt of the corrupted observation: internally consistent.
        return honest with
        {
            Pool = pool,
            DeclaredDistinctLessonVotes = choice.DistinctLessonVotes,
            DeclaredRoute = choice.Route,
            DeclaredSteps = choice.Steps,
            DeclaredDecidedBy = choice.DecidedBy
        };
    }

    // The corruption of the order with equal candidates. The steps of ONE record of the controlled set
    // are reversed. The records stay the same, the similarities are the same; what changes is the content
    // of the record from which the reader takes the steps.
    internal static ControlledReaderReceipt ReverseStepsOfOneEqualCandidate(ControlledReaderReceipt honest)
    {
        // The second record in order of the first set is corrupted: in the first order the steps
        // are not taken from it, and in the second order they are taken from it.
        var targetRecord = honest.FirstOrder[1].RecordId;

        // The same corruption is applied to both sets: this is one and the same record of the memory.
        var firstOrder = honest.FirstOrder.Select(c => Corrupt(c, targetRecord)).ToArray();
        var secondOrder = honest.SecondOrder.Select(c => Corrupt(c, targetRecord)).ToArray();

        // The actual outcomes of the real reader on the corrupted sets.
        var first = Program.SelectLawfulMajority(firstOrder);
        var second = Program.SelectLawfulMajority(secondOrder);

        // The receipt of the corrupted observation.
        return honest with
        {
            FirstOrder = firstOrder,
            SecondOrder = secondOrder,
            FirstRoute = first.Route,
            FirstSteps = first.Steps,
            FirstStepsSource = first.StepsSourceRecordId,
            SecondRoute = second.Route,
            SecondSteps = second.Steps,
            SecondStepsSource = second.StepsSourceRecordId,
            DeclaredWinnerUnchanged = string.Equals(first.Route, second.Route, StringComparison.Ordinal)
        };
    }

    // The corruption of the permutation stability. The steps of ONE record inside a block of equal
    // similarity are reversed: now the answer of the row depends on the order.
    internal static PermutationReceipt ReverseStepsInsideOneEqualBlock(PermutationReceipt honest)
    {
        // The first row that has candidates with an equal similarity is looked for.
        var rows = new PermutationRow[honest.Rows.Length];
        var targetRecord = string.Empty;
        for (var i = 0; i < honest.Rows.Length; i++)
        {
            var row = honest.Rows[i];

            // The block of equal similarity of this row, if there is one.
            var equalBlock = row.Pool
                .GroupBy(candidate => candidate.Similarity)
                .FirstOrDefault(group => group.Count() > 1);

            // The corruption is applied only in the first row found with an equal block.
            if (equalBlock is not null && targetRecord.Length == 0)
            {
                // The SECOND record of the block is corrupted: in the original order the steps are not taken
                // from it, and after the permutation they are taken from it.
                targetRecord = equalBlock.ElementAt(1).RecordId;
                rows[i] = row with { Pool = row.Pool.Select(c => Corrupt(c, targetRecord)).ToArray() };
            }
            else
            {
                rows[i] = row;
            }
        }

        // The summary numbers are recomputed by the real reader over the corrupted sets.
        var permutations = 0;
        var equalGroupsFound = false;
        var stable = true;
        foreach (var row in rows)
        {
            if (row.Pool.GroupBy(candidate => candidate.Similarity).Any(group => group.Count() > 1))
                equalGroupsFound = true;
            var baseChoice = Program.SelectLawfulMajority(row.Pool);
            foreach (var permuted in Program.PermuteWithinEqualSimilarityBlocks(row.Pool))
            {
                permutations++;
                var choice = Program.SelectLawfulMajority(permuted);
                if (!string.Equals(choice.Route, baseChoice.Route, StringComparison.Ordinal) || !Program.StepsEqual(choice.Steps, baseChoice.Steps))
                    stable = false;
            }
        }

        // The receipt of the corrupted observation.
        return honest with
        {
            Rows = rows,
            DeclaredPermutationsChecked = permutations,
            DeclaredEqualGroupsFound = equalGroupsFound,
            DeclaredWinnerStableEverywhere = stable
        };
    }

    // The second corruption of the duplicates control, of another kind. The similarity of the record
    // of the SINGLE lesson is lowered below the similarity of the duplicates. The identities of the lessons,
    // the routes and the steps stay honest, so the comparison with the corpus passes, and
    // the refusal must come precisely from the rule "duplicates do not vote twice".
    internal static DuplicateDedupReceipt LowerSimilarityOfSingleLesson(DuplicateDedupReceipt honest)
    {
        // The lesson that occurs in the set exactly once.
        var single = honest.Pool
            .GroupBy(candidate => candidate.LessonId, StringComparer.Ordinal)
            .Where(group => group.Count() == 1)
            .Select(group => group.Key)
            .FirstOrDefault();

        // If there is no single lesson, the material does not change: an empty corruption is more honest
        // than an invented one.
        if (single is null) return honest;

        // The similarity of the single lesson is lowered below the similarity of the duplicates.
        var lowest = honest.Pool.Min(candidate => candidate.Similarity) / 5.0;
        var pool = honest.Pool
            .Select(candidate => string.Equals(candidate.LessonId, single, StringComparison.Ordinal)
                ? candidate with { Similarity = lowest }
                : candidate)
            .ToArray();

        // The actual outcome of the real reader on the corrupted set.
        var choice = Program.SelectLawfulMajority(pool);

        // The receipt of the corrupted observation.
        return honest with
        {
            Pool = pool,
            DeclaredDistinctLessonVotes = choice.DistinctLessonVotes,
            DeclaredRoute = choice.Route,
            DeclaredSteps = choice.Steps,
            DeclaredDecidedBy = choice.DecidedBy
        };
    }

    // The empty corruption: the material does not change. It is needed for the red check: a control
    // must be able NOT to fire, otherwise its "discriminating power" means nothing.
    internal static T NoChange<T>(T honest) => honest;

    // Reverse the steps of the record with the assigned identity, do not touch the others.
    private static Candidate Corrupt(Candidate candidate, string targetRecordId) =>
        string.Equals(candidate.RecordId, targetRecordId, StringComparison.Ordinal)
            ? candidate with { Steps = candidate.Steps.Reverse().ToArray() }
            : candidate;
}

// ---------------------------------------------------------------------------
// Part 4. The harness of one pair "honest / corrupted". It knows the name of the corruption,
// the evaluator does not. Besides the verdict of the evaluator the harness shows the TECHNICAL OUTCOME
// of both sides: it is precisely this that must differ.
// ---------------------------------------------------------------------------
internal static class MandatoryControlHarness
{
    // The rules of writing the fingerprints: one line, Russian letters as they are.
    private static readonly JsonSerializerOptions HashOpts = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The fingerprint of an arbitrary receipt: a byte-level trace of its content.
    internal static string Fingerprint<T>(T value) => Sha256Hex(JsonSerializer.Serialize(value, HashOpts));

    // The hexadecimal trace of a string.
    internal static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // The fingerprint of the unchanged evaluator and of the unchanged rule of the decision on the outcome.
    internal static string EvaluatorFingerprint() => Sha256Hex(
        PureControlEvaluators.ContractId + "|" + PureControlEvaluators.ContractText + "|" +
        OutcomeAssembly.ContractId + "|" + OutcomeAssembly.ContractText);

    // One mandatory control: the honest receipt and the corrupted copy through
    // ONE AND THE SAME evaluator and ONE AND THE SAME rule of the decision on the outcome.
    internal static Dictionary<string, object> RunPair<TReceipt, TExpectation>(
        string conditionId,
        string human,
        string mutationName,
        string mutationMeaning,
        TReceipt honest,
        TExpectation expectation,
        Func<TReceipt, TReceipt> mutator,
        Func<TReceipt, TExpectation, OutcomeVerdict> evaluator,
        Func<OutcomeVerdict, ExperimentOutcome> decide,
        Func<TReceipt, string> readerOutcome)
    {
        // The fingerprint of the honest input, before any call of the evaluator.
        var honestPrint = Fingerprint(honest);

        // The honest run: an unexpected error must become a harness error.
        OutcomeVerdict honestVerdict = null;
        string honestHarnessError = null;
        try { honestVerdict = evaluator(honest, expectation); }
        catch (Exception ex) { honestHarnessError = ex.GetType().Name + ": " + ex.Message; }

        // The corrupted copy is built by a separate corruption constructor.
        TReceipt corrupted = default;
        string mutatorHarnessError = null;
        try { corrupted = mutator(honest); }
        catch (Exception ex) { mutatorHarnessError = ex.GetType().Name + ": " + ex.Message; }

        // The fingerprint of the corrupted input: it must differ from the honest one.
        var corruptedPrint = corrupted is null ? null : Fingerprint(corrupted);

        // The run over the corrupted data by THE SAME evaluator.
        OutcomeVerdict corruptedVerdict = null;
        string corruptedHarnessError = null;
        if (corrupted is not null)
        {
            try { corruptedVerdict = evaluator(corrupted, expectation); }
            catch (Exception ex) { corruptedHarnessError = ex.GetType().Name + ": " + ex.Message; }
        }

        // Any unexpected error is a harness error and not the detection of a defect.
        var harnessError = honestHarnessError ?? mutatorHarnessError ?? corruptedHarnessError;

        // The technical outcome of both sides by ONE decision rule.
        var honestOutcome = honestVerdict is null ? null : decide(honestVerdict);
        var corruptedOutcome = corruptedVerdict is null ? null : decide(corruptedVerdict);

        // The data must really change, otherwise the corruption was empty.
        var inputChanged = corruptedPrint is not null && !string.Equals(honestPrint, corruptedPrint, StringComparison.Ordinal);

        // The honest input is admitted and gave a technical success.
        var honestAdmitted = honestVerdict?.Admitted == true;
        var honestTechnicalSuccess = honestOutcome is not null && honestOutcome.ExitCode == OutcomeAssembly.ExitCompleted;

        // The corrupted input is rejected and gave a technical refusal.
        var corruptedRejected = corruptedVerdict?.Admitted == false;
        var corruptedTechnicalFailure = corruptedOutcome is not null && corruptedOutcome.ExitCode != OutcomeAssembly.ExitCompleted;

        // The discriminating power: it admitted the honest one, rejected the corrupted one, the technical outcome
        // is DIFFERENT, the input really changed and the harness did not fail.
        var sensitive = harnessError is null && honestAdmitted && corruptedRejected
                        && honestTechnicalSuccess && corruptedTechnicalFailure && inputChanged;

        // The state of the control in one word for a human.
        var status = harnessError is not null
            ? "HARNESS_ERROR"
            : sensitive ? "DISCRIMINATING" : "NOT_DISCRIMINATING";

        // The result receipt: everything that is needed for an independent re-check.
        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["условие"] = conditionId,
            ["смысл"] = human,
            ["вид_порчи"] = mutationName,
            ["что_именно_испорчено"] = mutationMeaning,
            ["состояние"] = status,
            ["на_честных_данных_допустил"] = honestAdmitted,
            ["на_честных_данных_причина"] = honestVerdict?.Reason,
            ["на_честных_данных_технический_исход"] = honestOutcome?.ProcessStatus,
            ["на_честных_данных_валидность_измерения"] = honestOutcome?.MeasurementStatus,
            ["на_честных_данных_научный_результат"] = honestOutcome?.HypothesisResult,
            ["на_честных_данных_приёмка"] = honestOutcome?.Acceptance,
            ["на_честных_данных_код_выхода"] = honestOutcome?.ExitCode,
            ["исход_настоящего_читателя_на_честных"] = readerOutcome(honest),
            ["на_испорченных_данных_отверг"] = corruptedRejected,
            ["точная_причина_отказа"] = corruptedVerdict?.Reason,
            ["на_испорченных_данных_валидность_измерения"] = corruptedOutcome?.MeasurementStatus,
            ["на_испорченных_данных_научный_результат"] = corruptedOutcome?.HypothesisResult,
            ["на_испорченных_данных_приёмка"] = corruptedOutcome?.Acceptance,
            ["на_испорченных_данных_код_выхода"] = corruptedOutcome?.ExitCode,
            ["исход_настоящего_читателя_на_испорченных"] = corrupted is null ? null : readerOutcome(corrupted),
            ["данные_сохранены_обе_стороны"] = true,
            ["вход_реально_изменился"] = inputChanged,
            ["отпечаток_честного_входа"] = honestPrint,
            ["отпечаток_испорченного_входа"] = corruptedPrint,
            ["отпечаток_неизменного_оценщика"] = EvaluatorFingerprint(),
            ["договор_оценщика"] = PureControlEvaluators.ContractId,
            ["договор_решения_об_итоге"] = OutcomeAssembly.ContractId,
            ["оценщик_знал_имя_порчи"] = false,
            ["оценщик_знал_ожидаемый_исход"] = false,
            ["ошибка_оснастки"] = harnessError,
            ["чувствительна_к_порче"] = sensitive
        };
    }
}
