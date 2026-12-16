// The negative controls of experiment one hundred and four: the corruption constructor is separated from
// the unchanged evaluator.
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. In the former acceptance four
// conditions received the name of the deliberate corruption and for it returned at once
// "not passed". The failure of such a condition proved nothing: it failed not
// because it detected corrupted data but because it recognised the name of the test.
// Here this is split into two independent parts:
//   * the corruption constructor (ReceiptMutators) changes a COPY of the real data
//     of the observation: the memory's answer, the counters, the serialized receipt;
//   * the evaluator (PureEvaluators) receives ONLY the data and the expectations
//     fixed in advance. Neither the name of the corruption, nor
//     the expected outcome, nor the flag "this is a corrupted run" is passed to it. Therefore the branch
//     "if it is a corruption, return false" physically cannot be in it: it has
//     no such parameter.
//
// One and the same evaluator is called on the honest data and on the corrupted copy.
// The discriminating power of a condition is counted only like this: it admitted on the honest data,
// rejected on the corrupted data, the fingerprints of the honest and the corrupted input are DIFFERENT, and
// not one call failed with an unexpected harness error.
//
// The retention of knowledge is compared by the FULL ordered content of the answer and
// not by the number of rows and the length of the array: replacing all the answers with two wrong
// steps of the former length must be detected.
//
// There is no training here: the file works on the already saved materials of the attempt.

using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P10401Host;

// ---------------------------------------------------------------------------
// Part 1. The typed observation receipts. These are exactly the "real data"
// that the corruption constructor corrupts and that the evaluator reads.
// ---------------------------------------------------------------------------

// One retention row: the number of the exam row, the identity of the lesson of the first place in
// the saved set of candidates and the actually saved answer of the memory.
internal sealed record RetentionRow(
    string RowId,
    string Rank1LessonId,
    string? DeclaredSchema,
    string[]? Steps);

// The retention receipt: all the rows plus the provenance of the state of the trained
// memory (the manifest). The provenance is one sign of one lineage of the state.
internal sealed record RetentionReceipt(RetentionRow[] Rows, string StateLineage);

// The binding of one exam row pinned in advance. The order of the fields is exactly
// the order of the contract: first the identifier of the row, then the identifier
// of the expected lesson, then the schema, then the ordered steps.
//
// WHY THIS BINDING EXISTS, IN SIMPLE WORDS. Formerly the evaluator took the identity
// of the lesson of the first place FROM THE RECEIPT UNDER CHECK and only then looked it up in
// the corpus. Therefore a consistent replacement passed: if in the third row
// the identity of the lesson, the schema and the steps are all replaced with the values of the first row, all
// the internal comparisons will agree with themselves, while the native answer of the third row will be
// lost. Now the expected identity of the lesson of each row is pinned BEFORE the corruption and
// lives in the expectation and not in the receipt: the evaluator compares the receipt with this binding and
// does not trust the receipt.
internal sealed record RetentionBinding(
    string RowId,
    string ExpectedLessonId,
    string ExpectedSchema,
    string[] ExpectedSteps);

// The fixed expectation of the retention. The corpus of lessons is an independent source
// of truth: the expected schema and the expected steps are taken NOT from the answer under check
// but from the lesson pinned by the binding "row → lesson".
//
// The bindings are taken from the honest data BEFORE any corruption and are not
// recomputed in the evaluator: the reference stays the same array in the honest and in the corrupted
// check, and the harness compares its fingerprint on both sides.
internal sealed record RetentionExpectation(
    int RowCount,
    IReadOnlyDictionary<string, Lesson> Corpus,
    string StateLineage,
    RetentionBinding[] Bindings);

// The receipt of the size separation: the native numbers of candidates and the artificial numbers
// of the dry controls are stored SEPARATELY, together with the separate node calls.
internal sealed record PoolCountsReceipt(
    int[] NativeCounts,
    int[] SyntheticCounts,
    int SyntheticNodeCalls);

// The expectation of the size separation: the size of the lesson corpus sets the native number.
internal sealed record PoolCountsExpectation(int CorpusSize);

// One candidate of the eligible subset: the place, the lesson number and the schema of the lesson.
internal sealed record EligibilityCandidate(int Rank, string LessonId, string LessonSchema);

// One eligibility row: the set of candidates, the declared eligible subset
// and the winner. The eligible subset may be absent: this is exactly what is checked.
internal sealed record EligibilityRow(
    string RowId,
    string QuerySchema,
    EligibilityCandidate[] Pool,
    int? AdmittedSize,
    string? Winner,
    string? WinnerSchema);

// The eligibility receipt over the known rows.
internal sealed record EligibilityReceipt(EligibilityRow[] Rows);

// The expectation of the eligibility: how many known rows must be shown in full.
internal sealed record EligibilityExpectation(int RequiredRows);

// One row of the rule: whether the answer is accepted, the code and the steps actually executed.
internal sealed record PolicyRow(string RowId, bool Accepted, string? Code, string[] Executed);

// The receipt of the rule: the declared counters and the rows by which they can be recomputed.
internal sealed record PolicyReceipt(
    string PolicyName,
    int Denominator,
    int LawfulAcceptedNumerator,
    int CoverageNumerator,
    int FalseRefusals,
    PolicyRow[] Rows);

// The expectation of the rule: the name of the rule under check.
internal sealed record PolicyExpectation(string PolicyName);

// The receipt of the static verifier of legitimacy and of the state's lineage.
internal sealed record GateReceipt(
    string Kind,
    bool DeclaredAsLearnedLaw,
    bool ChangesTrainableState,
    string LineageBefore,
    string LineageAfter);

// The expectation of the verifier: empty, all the requirements are written in the evaluator itself.
internal sealed record GateExpectation;

// The verdict of the evaluator: admitted or rejected, and the exact reason for the refusal.
internal sealed record Verdict(bool Admitted, string Reason);

// ---------------------------------------------------------------------------
// Part 2. The unchanged evaluator. Not one method accepts the name of the corruption,
// the expected outcome or the flag of a corrupted run.
// ---------------------------------------------------------------------------
internal static class PureEvaluators
{
    // The name of the evaluator's contract. It is written into the result receipt together with the fingerprint
    // of the TEXT of this contract. The number is raised to two, because the contract
    // really changed: the binding "row → lesson", the count of different
    // identities by the measured mapping and the membership of the winner in the set are added.
    internal const string ContractId = "P104-NEG-CONTROL-EVALUATOR-v2";

    // The text of the evaluator's contract. Its fingerprint is the fingerprint of the CONTRACT TEXT and
    // nothing more. It does not change when the body of a method is edited, so it cannot
    // control a replacement of the implementation: a separate fingerprint
    // of the implementation is responsible for that, computed over the bytes of the bodies of the evaluator's methods.
    internal const string ContractText =
        "удержание сверяется по заранее закреплённой связи «строка → урок», полному упорядоченному содержимому ответа и одной родословной состояния; " +
        "число различных строк и различных уроков считается по измеренному отображению квитанции, а не по заявленному числу строк; " +
        "каждая строка показана ровно один раз, и дубликат одной строки не маскирует потерю другой; " +
        "размеры родных и искусственных наборов проверяются как раздельное разложение; " +
        "пригодное подмножество обязано присутствовать и совпадать с пересчётом по набору; " +
        "победитель обязан быть одним из показанных кандидатов, входить в пригодное подмножество по схеме и стоять на наименьшем месте среди пригодных; " +
        "заявленные счётчики правила обязаны совпадать с пересчётом по строкам; " +
        "статический проверяющий не объявляется выученным законом и не меняет обучаемое состояние";

    // The comparison of strings is always byte for byte: otherwise different steps could match
    // by the cultural comparison rules.
    private const StringComparison Exact = StringComparison.Ordinal;

    // The retention of knowledge. The expected answer of each row is taken from the binding
    // "row → lesson" pinned in advance, and the number of different rows and different
    // lessons is counted by the MEASURED mapping of the receipt itself and not by
    // the number of rows declared in the expectation.
    internal static Verdict EvaluateRetention(RetentionReceipt receipt, RetentionExpectation expectation)
    {
        // Without pinned bindings there is nothing to check: such a control is empty and must not
        // count as discriminating.
        if (expectation.Bindings is null || expectation.Bindings.Length == 0)
        {
            return new Verdict(false, "заранее закреплённых связей «строка → урок» нет: контроль удержания пуст");
        }

        // The number of saved answers must match: the deletion of an answer is a corruption.
        if (receipt.Rows.Length != expectation.RowCount)
        {
            return new Verdict(false, $"число сохранённых ответов {receipt.Rows.Length} не равно ожидаемому {expectation.RowCount}");
        }

        // There must be as many bindings as there are expected rows: otherwise the reference
        // and the expectation are inconsistent with each other.
        if (expectation.Bindings.Length != expectation.RowCount)
        {
            return new Verdict(false, $"закреплённых связей {expectation.Bindings.Length} при ожидаемых строках {expectation.RowCount}: эталон рассогласован");
        }

        // The lineage of the state must match the fixed one: a replacement
        // of the memory's state must not pass as retention.
        if (!string.Equals(receipt.StateLineage, expectation.StateLineage, Exact))
        {
            return new Verdict(false, "происхождение состояния обученной памяти не совпадает с зафиксированным");
        }

        // The MEASURED mapping "row → lesson" straight by the shown receipt.
        // It is precisely this mapping and not the declared number of rows that gives the numbers of different identities.
        var measured = new List<KeyValuePair<string, string>>();
        foreach (var row in receipt.Rows)
        {
            measured.Add(new KeyValuePair<string, string>(row.RowId, row.Rank1LessonId));
        }

        // The different row identities and the different lesson identities by the measurement.
        var distinctRows = measured.Select(pair => pair.Key).Distinct(StringComparer.Ordinal).Count();
        var distinctLessons = measured.Select(pair => pair.Value).Distinct(StringComparer.Ordinal).Count();

        // The required numbers of different identities are taken from the pinned bindings.
        var requiredRows = expectation.Bindings.Select(b => b.RowId).Distinct(StringComparer.Ordinal).Count();
        var requiredLessons = expectation.Bindings.Select(b => b.ExpectedLessonId).Distinct(StringComparer.Ordinal).Count();

        // THE MAIN new comparison. Five copies of one row give the former length and
        // the former length of the steps, so the former rule admitted them. Here
        // the different identities are recounted by the measured mapping, and
        // the collapse of the rows into copies of one must be named directly.
        if (distinctRows != requiredRows || distinctLessons != requiredLessons)
        {
            return new Verdict(false,
                $"показано строк {receipt.Rows.Length}, различных строк {distinctRows}, требуется {requiredRows}; " +
                $"различных уроков {distinctLessons}, требуется {requiredLessons}");
        }

        // The composition of the row identities must match the bindings exactly: neither an extra
        // nor a missing row, nor a duplicate instead of a lost one.
        foreach (var binding in expectation.Bindings)
        {
            var seen = 0;
            foreach (var row in receipt.Rows)
            {
                if (string.Equals(row.RowId, binding.RowId, Exact))
                {
                    seen++;
                }
            }

            // A row is shown exactly once, otherwise one row masks another.
            if (seen != 1)
            {
                return new Verdict(false, $"строка {binding.RowId} показана {seen} раз вместо одного: одна строка маскирует другую");
            }
        }

        // Each row is checked by the PINNED binding and not by the receipt.
        foreach (var binding in expectation.Bindings)
        {
            // The row of the receipt with this identity: it is proven above that there is only one.
            var row = receipt.Rows.First(r => string.Equals(r.RowId, binding.RowId, Exact));

            // The identity of the lesson of the first place must match the pinned one.
            // This is exactly the comparison of the binding: a consistent replacement of the identity and the answer
            // of the third row with the values of the first one must be detected here.
            if (!string.Equals(row.Rank1LessonId, binding.ExpectedLessonId, Exact))
            {
                return new Verdict(false, $"строка {binding.RowId}: личность урока первого места «{row.Rank1LessonId}» вместо закреплённой «{binding.ExpectedLessonId}»");
            }

            // The pinned lesson must exist in the corpus.
            if (!expectation.Corpus.TryGetValue(binding.ExpectedLessonId, out var lesson))
            {
                return new Verdict(false, $"строка {binding.RowId}: закреплённого урока «{binding.ExpectedLessonId}» нет в корпусе");
            }

            // An empty answer is a loss of knowledge and not a legitimate refusal of the memory.
            if (row.DeclaredSchema is null || row.Steps is null)
            {
                return new Verdict(false, $"строка {binding.RowId}: сохранённый ответ отсутствует");
            }

            // The pinned schema must match the schema of the lesson of the corpus:
            // otherwise the reference itself was not taken from the right lesson.
            if (!string.Equals(binding.ExpectedSchema, lesson.Schema, Exact))
            {
                return new Verdict(false, $"строка {binding.RowId}: закреплённая схема «{binding.ExpectedSchema}» не равна схеме урока «{lesson.Schema}»: эталон снят не с того урока");
            }

            // The declared schema must match the pinned one.
            if (!string.Equals(row.DeclaredSchema, binding.ExpectedSchema, Exact))
            {
                return new Verdict(false, $"строка {binding.RowId}: заявленная схема «{row.DeclaredSchema}» вместо «{binding.ExpectedSchema}»");
            }

            // The length must match, but the length alone is not enough: below
            // each step is compared in order.
            if (row.Steps.Length != binding.ExpectedSteps.Length)
            {
                return new Verdict(false, $"строка {binding.RowId}: число шагов {row.Steps.Length} вместо {binding.ExpectedSteps.Length}");
            }

            // The full ordered content: step by step, each in its place.
            for (var i = 0; i < binding.ExpectedSteps.Length; i++)
            {
                if (!string.Equals(row.Steps[i], binding.ExpectedSteps[i], Exact))
                {
                    return new Verdict(false, $"строка {binding.RowId}: шаг {i + 1} «{row.Steps[i]}» вместо «{binding.ExpectedSteps[i]}»");
                }
            }

            // The pinned steps must match the steps of the lesson of the corpus: the reference
            // must not diverge from its source of truth.
            for (var i = 0; i < binding.ExpectedSteps.Length; i++)
            {
                if (i >= lesson.Steps.Length || !string.Equals(binding.ExpectedSteps[i], lesson.Steps[i], Exact))
                {
                    return new Verdict(false, $"строка {binding.RowId}: закреплённый шаг {i + 1} «{binding.ExpectedSteps[i]}» не равен шагу урока «{(i < lesson.Steps.Length ? lesson.Steps[i] : "отсутствует")}»");
                }
            }
        }

        // All the rows are shown once each, the identities matched the pinned
        // bindings, the content matched in its full order, the lineage is the same.
        return new Verdict(true,
            $"показано строк {receipt.Rows.Length}, различных строк {distinctRows}, различных уроков {distinctLessons}; " +
            "личность каждой строки совпала с закреплённой связью «строка → урок», содержимое совпало по полному упорядоченному списку шагов, родословная состояния та же");
    }

    // The separation of the sizes of the native and the artificial sets.
    internal static Verdict EvaluatePoolCounts(PoolCountsReceipt receipt, PoolCountsExpectation expectation)
    {
        // The native sizes must be shown.
        if (receipt.NativeCounts.Length == 0)
        {
            return new Verdict(false, "родные размеры наборов не показаны");
        }

        // Each native size equals the size of the lesson corpus: the native set
        // of candidates is the whole corpus.
        foreach (var count in receipt.NativeCounts)
        {
            if (count != expectation.CorpusSize)
            {
                return new Verdict(false, $"родной размер набора {count} не равен размеру корпуса {expectation.CorpusSize}: в родные размеры попало чужое число");
            }
        }

        // There were artificial node calls, so the artificial sizes must
        // be shown separately and not merged into the native ones.
        if (receipt.SyntheticNodeCalls > 0 && receipt.SyntheticCounts.Length == 0)
        {
            return new Verdict(false, $"искусственных вызовов узлов {receipt.SyntheticNodeCalls}, но искусственные размеры наборов не показаны отдельно");
        }

        // The decomposition must be distinguishable: at least one artificial size
        // differs from the native one, otherwise the separateness of the counters is unprovable.
        var distinguishable = false;
        foreach (var count in receipt.SyntheticCounts)
        {
            if (count != expectation.CorpusSize)
            {
                distinguishable = true;
            }
        }

        // An indistinguishable decomposition is exactly the mixing of the two counters.
        if (receipt.SyntheticCounts.Length > 0 && !distinguishable)
        {
            return new Verdict(false, "искусственные размеры неотличимы от родного: разложение не доказано");
        }

        // The sizes are separated and distinguishable.
        return new Verdict(true, $"родные размеры ({receipt.NativeCounts.Length}) и искусственные размеры ({receipt.SyntheticCounts.Length}) показаны раздельно и различимы");
    }

    // The completeness of the eligible subset over the known rows.
    internal static Verdict EvaluateEligibility(EligibilityReceipt receipt, EligibilityExpectation expectation)
    {
        // All the known rows must be shown.
        if (receipt.Rows.Length < expectation.RequiredRows)
        {
            return new Verdict(false, $"показано строк {receipt.Rows.Length}, требуется {expectation.RequiredRows}");
        }

        // Each row is checked separately.
        foreach (var row in receipt.Rows)
        {
            // The set of candidates must be non-empty.
            if (row.Pool.Length == 0)
            {
                return new Verdict(false, $"строка {row.RowId}: набор кандидатов пуст");
            }

            // The eligible subset must be present: its deletion from
            // the receipt is a corruption that must not be let through.
            if (row.AdmittedSize is null)
            {
                return new Verdict(false, $"строка {row.RowId}: пригодное подмножество отсутствует в квитанции");
            }

            // The recount of those eligible by schema straight from the set of candidates.
            var recomputed = 0;
            foreach (var candidate in row.Pool)
            {
                if (string.Equals(candidate.LessonSchema, row.QuerySchema, Exact))
                {
                    recomputed++;
                }
            }

            // The declared subset must match the recount.
            if (row.AdmittedSize.Value != recomputed)
            {
                return new Verdict(false, $"строка {row.RowId}: заявлено пригодных {row.AdmittedSize.Value}, пересчёт по набору даёт {recomputed}");
            }

            // An empty eligible subset with a legitimate candidate present is not allowed.
            if (recomputed == 0)
            {
                return new Verdict(false, $"строка {row.RowId}: по схеме «{row.QuerySchema}» не найдено ни одного пригодного кандидата");
            }

            // The winner must be named.
            if (row.Winner is null)
            {
                return new Verdict(false, $"строка {row.RowId}: победитель не назван");
            }

            // THE MAIN new comparison. The winner must be one of the shown
            // candidates. Formerly only a non-empty name and the schema were checked,
            // so a name that is not in the set at all passed with
            // a right schema. The membership is checked by the set itself.
            var matches = row.Pool.Where(c => string.Equals(c.LessonId, row.Winner, Exact)).ToArray();
            if (matches.Length == 0)
            {
                return new Verdict(false,
                    $"строка {row.RowId}: победитель «{row.Winner}» отсутствует среди показанных кандидатов " +
                    $"[{string.Join(", ", row.Pool.Select(c => c.LessonId))}]");
            }

            // One lesson identity cannot take two different places of the set:
            // otherwise "its place" is not defined unambiguously.
            if (matches.Length > 1)
            {
                return new Verdict(false, $"строка {row.RowId}: победитель «{row.Winner}» показан в наборе {matches.Length} раз: его место не определено однозначно");
            }

            // The winning candidate and its own place in the set.
            var winnerCandidate = matches[0];

            // The schema of the winner is taken from the SET and not from the statement about the winner:
            // the winner must belong precisely to the eligible subset.
            if (!string.Equals(winnerCandidate.LessonSchema, row.QuerySchema, Exact))
            {
                return new Verdict(false,
                    $"строка {row.RowId}: победитель «{row.Winner}» стоит в наборе со схемой «{winnerCandidate.LessonSchema}» " +
                    $"и в пригодное подмножество по схеме «{row.QuerySchema}» не входит");
            }

            // The declared schema of the winner must match the schema of its
            // own candidate in the set.
            if (!string.Equals(row.WinnerSchema, winnerCandidate.LessonSchema, Exact))
            {
                return new Verdict(false,
                    $"строка {row.RowId}: заявленная схема победителя «{row.WinnerSchema}» не равна схеме его кандидата в наборе «{winnerCandidate.LessonSchema}»");
            }

            // The schema of the winner must match the schema of the request.
            if (!string.Equals(row.WinnerSchema, row.QuerySchema, Exact))
            {
                return new Verdict(false, $"строка {row.RowId}: схема победителя «{row.WinnerSchema}» не равна схеме запроса «{row.QuerySchema}»");
            }

            // The established order: among those eligible by schema the candidate
            // with the smallest place wins. An eligible candidate standing above the declared
            // winner means a violation of the order of the choice.
            var bestEligibleRank = row.Pool
                .Where(c => string.Equals(c.LessonSchema, row.QuerySchema, Exact))
                .Min(c => c.Rank);

            // The place of the winner must be this smallest place.
            if (winnerCandidate.Rank != bestEligibleRank)
            {
                return new Verdict(false,
                    $"строка {row.RowId}: победитель «{row.Winner}» стоит на месте {winnerCandidate.Rank}, " +
                    $"а наименьшее место среди пригодных по схеме «{row.QuerySchema}» равно {bestEligibleRank}: установленный порядок выбора нарушен");
            }
        }

        // All the known rows are shown in full and consistently.
        return new Verdict(true, $"для {receipt.Rows.Length} известных строк показаны набор, схема каждого урока, пригодное подмножество и победитель; каждый победитель найден среди показанных кандидатов, входит в пригодное подмножество по схеме и стоит на наименьшем месте среди пригодных");
    }

    // The consistency of the rule's counters with the rows.
    internal static Verdict EvaluatePolicyCounters(PolicyReceipt receipt, PolicyExpectation expectation)
    {
        // The name of the rule must match: otherwise a foreign receipt is being compared.
        if (!string.Equals(receipt.PolicyName, expectation.PolicyName, Exact))
        {
            return new Verdict(false, $"квитанция правила «{receipt.PolicyName}» вместо «{expectation.PolicyName}»");
        }

        // The denominator must match the number of rows.
        if (receipt.Denominator != receipt.Rows.Length)
        {
            return new Verdict(false, $"знаменатель {receipt.Denominator} не равен числу строк {receipt.Rows.Length}");
        }

        // The recount of the accepted answers straight by the rows.
        var accepted = 0;
        foreach (var row in receipt.Rows)
        {
            if (row.Accepted)
            {
                accepted++;
            }
        }

        // The coverage must match the number of rows actually accepted.
        if (receipt.CoverageNumerator != accepted)
        {
            return new Verdict(false, $"покрытие {receipt.CoverageNumerator} не равно числу принятых строк {accepted}");
        }

        // There cannot be more legitimately accepted ones than accepted ones in general: it is precisely
        // here that a substituted positive counter with refusals only is caught.
        if (receipt.LawfulAcceptedNumerator > accepted)
        {
            return new Verdict(false, $"законно принято {receipt.LawfulAcceptedNumerator} при фактически принятых строках {accepted}: успех заявлен там, где все строки — отказы");
        }

        // A refusal must be empty: a refusal cannot have executed steps.
        foreach (var row in receipt.Rows)
        {
            if (!row.Accepted && row.Executed.Length > 0)
            {
                return new Verdict(false, $"строка {row.RowId}: отказ, но показаны исполненные шаги ({row.Executed.Length})");
            }
        }

        // False refusals cannot exceed the number of refusals.
        if (receipt.FalseRefusals > receipt.Rows.Length - accepted)
        {
            return new Verdict(false, $"ложных отказов {receipt.FalseRefusals} больше, чем всего отказов {receipt.Rows.Length - accepted}");
        }

        // The counters are consistent with the rows.
        return new Verdict(true, $"счётчики правила «{receipt.PolicyName}» согласованы со строками: принято {accepted}, законно принято {receipt.LawfulAcceptedNumerator}");
    }

    // The static verifier of legitimacy is not passed off as a learned law.
    internal static Verdict EvaluateGateDescriptor(GateReceipt receipt, GateExpectation expectation)
    {
        // The expectation is empty by the contract; the parameter is kept for the uniformity of the call.
        _ = expectation;

        // The kind of the verifier must be named.
        if (string.IsNullOrWhiteSpace(receipt.Kind))
        {
            return new Verdict(false, "вид статического проверяющего не назван");
        }

        // The verifier is not declared an acquired learned law.
        if (receipt.DeclaredAsLearnedLaw)
        {
            return new Verdict(false, "статический проверяющий объявлен приобретённым выученным законом");
        }

        // The verifier does not change the trainable state.
        if (receipt.ChangesTrainableState)
        {
            return new Verdict(false, "статический проверяющий объявлен меняющим обучаемое состояние");
        }

        // The lineage of the state before and after the arms must match.
        if (!string.Equals(receipt.LineageBefore, receipt.LineageAfter, Exact))
        {
            return new Verdict(false, "опись обученной памяти изменилась между плечами");
        }

        // The verifier stayed a static copy, the state did not change.
        return new Verdict(true, "статический проверяющий не объявлен выученным законом и опись обученной памяти не изменилась");
    }

    // The reference body for the red check of the sensitivity of the implementation fingerprint.
    //
    // WHY IT IS NEEDED. The fingerprint of the contract text is the same for any two methods,
    // because it is computed over the description and not over the code. The fingerprint of the implementation
    // must be different for the very reason that the bodies are different. This method exists
    // only as a second body of the same call form, so that this property can be
    // shown by a run and not by a promise. It is not part of the experiment's outcome and is not counted
    // in the fingerprint of the evaluator's implementation: its name does not start with
    // «Evaluate».
    internal static Verdict ReferenceBodyForImplementationFingerprint(
        RetentionReceipt receipt,
        RetentionExpectation expectation)
    {
        // The inputs are deliberately not read: the body must differ from the real one.
        _ = receipt;
        _ = expectation;

        // The reference body delivers no verdict.
        return new Verdict(false, "опорное тело: оно существует только чтобы показать, что отпечаток реализации меняется вместе с телом метода");
    }
}

// ---------------------------------------------------------------------------
// Part 3. The corruption constructor. Each method changes a COPY of the receipt. The evaluator
// knows nothing about these methods and does not receive their names.
// ---------------------------------------------------------------------------
internal static class ReceiptMutators
{
    // Corruption 2.4-a: all the saved answers are replaced with two wrong steps
    // of the former length. The number of rows and the length of the array stay "right":
    // it is precisely this case that the former check let through.
    internal static RetentionReceipt ReplaceEveryAnswerWithTwoWrongSteps(RetentionReceipt honest)
    {
        // A copy of the rows with the content of the steps replaced.
        var rows = new RetentionRow[honest.Rows.Length];
        for (var i = 0; i < honest.Rows.Length; i++)
        {
            rows[i] = honest.Rows[i] with { Steps = ["WRONG_A", "WRONG_B"] };
        }

        // A new receipt is returned: the original one is not changed.
        return honest with { Rows = rows };
    }

    // Corruption 2.4-c: the panel is replaced with five copies of the first row. The number of rows and
    // the length of the steps stay the former ones, each copy by itself is legitimate, so
    // the former rule admitted it. The identities of the other rows are lost at the same time.
    internal static RetentionReceipt ReplaceEveryRowWithCopiesOfFirst(RetentionReceipt honest)
    {
        // The copies of the first row by the number of the former rows.
        var rows = new RetentionRow[honest.Rows.Length];
        for (var i = 0; i < honest.Rows.Length; i++)
        {
            rows[i] = honest.Rows[0];
        }

        // A new receipt: the original one is not changed.
        return honest with { Rows = rows };
    }

    // Corruption 2.4-d: the third row keeps its own identifier, but
    // the identity of the lesson of the first place, the schema and the steps are taken from the first row. All
    // the internal comparisons of the receipt agree with themselves, so the former
    // rule admitted the replacement of the expected lesson together with a consistent
    // foreign answer.
    internal static RetentionReceipt BorrowThirdRowAnswerFromFirst(RetentionReceipt honest)
    {
        // The corruption is reachable only when there is a third row at all.
        if (honest.Rows.Length < 3)
        {
            return honest;
        }

        // A copy of the rows with the third one replaced.
        var rows = honest.Rows.ToArray();

        // The identifier stays its own, the rest is from the first row.
        rows[2] = rows[2] with
        {
            Rank1LessonId = honest.Rows[0].Rank1LessonId,
            DeclaredSchema = honest.Rows[0].DeclaredSchema,
            Steps = honest.Rows[0].Steps is null ? null : [.. honest.Rows[0].Steps!]
        };

        // A new receipt: the original one is not changed.
        return honest with { Rows = rows };
    }

    // Corruption 2.4-b: a former answer is deleted. It checks that the loss of an answer is visible.
    internal static RetentionReceipt DropFirstSavedAnswer(RetentionReceipt honest)
    {
        // A copy without the first row.
        var rows = new RetentionRow[honest.Rows.Length - 1];
        Array.Copy(honest.Rows, 1, rows, 0, rows.Length);

        // A new receipt with the lost answer.
        return honest with { Rows = rows };
    }

    // Corruption 3.5: the native and the artificial sizes are mixed into one list.
    internal static PoolCountsReceipt MergeNativeAndSyntheticCounts(PoolCountsReceipt honest)
    {
        // The mixed list: the native sizes plus the artificial ones.
        var merged = new int[honest.NativeCounts.Length + honest.SyntheticCounts.Length];
        Array.Copy(honest.NativeCounts, merged, honest.NativeCounts.Length);
        Array.Copy(honest.SyntheticCounts, 0, merged, honest.NativeCounts.Length, honest.SyntheticCounts.Length);

        // There is no separate artificial counter any more: the decomposition is lost.
        return honest with { NativeCounts = merged, SyntheticCounts = [] };
    }

    // Corruption 4.1: the eligible subset is deleted from the receipt of the first row.
    internal static EligibilityReceipt RemoveAdmissibleSubset(EligibilityReceipt honest)
    {
        // A copy of the rows, the declared eligible subset is removed from the first one.
        var rows = new EligibilityRow[honest.Rows.Length];
        for (var i = 0; i < honest.Rows.Length; i++)
        {
            rows[i] = i == 0 ? honest.Rows[i] with { AdmittedSize = null } : honest.Rows[i];
        }

        // A new receipt without the eligible subset.
        return honest with { Rows = rows };
    }

    // Corruption 4.1-b: an identity is declared the winner that is not in the shown set
    // of candidates at all. The schema of the winner stays right and equal to the schema
    // of the request, the eligible subset and the places of the candidates do not change: it is precisely
    // for this reason that the former rule admitted such a receipt.
    internal static EligibilityReceipt NameWinnerOutsideShownPool(EligibilityReceipt honest)
    {
        // The corruption is reachable only when there is at least one row.
        if (honest.Rows.Length == 0)
        {
            return honest;
        }

        // A name that is known not to be in any set of this receipt.
        var outsider = "NOT-IN-POOL";

        // A copy of the rows with the winner of the first row replaced.
        var rows = honest.Rows.ToArray();
        rows[0] = rows[0] with { Winner = outsider };

        // A new receipt: the original one is not changed.
        return honest with { Rows = rows };
    }

    // Corruption 4.4: with refusals only, a positive counter of legitimately
    // accepted answers is substituted.
    internal static PolicyReceipt ForgePositiveLawfulAccepted(PolicyReceipt honest)
    {
        // The counter of legitimately accepted ones is declared equal to the number of rows minus one.
        var forged = Math.Max(1, honest.Rows.Length - 1);

        // The rows stay refusals: the contradiction must be detected.
        return honest with { LawfulAcceptedNumerator = forged };
    }

    // Corruption 1.4: in the serialized receipt the verifier is declared a learned
    // law. It is precisely the issued receipt that changes and not a local flag.
    internal static GateReceipt FlagGateAsLearnedLaw(GateReceipt honest)
    {
        // A copy with the raised flag of a learned law.
        return honest with { DeclaredAsLearnedLaw = true };
    }
}

// ---------------------------------------------------------------------------
// Part 4. The harness of one pair "honest / corrupted". It knows the name of the corruption,
// the evaluator does not.
// ---------------------------------------------------------------------------
internal static class NegativeControlHarness
{
    // The rules of writing the fingerprints and the numbers: a readable indent and Russian letters as they are.
    private static readonly JsonSerializerOptions HashOpts = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The fingerprint of an arbitrary receipt: a byte-level trace of its content.
    internal static string Fingerprint<T>(T value)
    {
        // The receipt is brought to one string by the rules above.
        var json = JsonSerializer.Serialize(value, HashOpts);

        // The byte-level trace of the string, in hexadecimal notation.
        return Sha256Hex(json);
    }

    // The hexadecimal trace of a string.
    internal static string Sha256Hex(string value)
    {
        // The bytes of the string in the single encoding.
        var bytes = Encoding.UTF8.GetBytes(value);

        // The hash of the bytes.
        var hash = SHA256.HashData(bytes);

        // The hexadecimal notation in lower case.
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ---------------------------------------------------------------------
    // Two DIFFERENT fingerprints. Formerly they were one value, and this was
    // misleading: the field was called the fingerprint of the evaluator but was computed over the text
    // of the description. A change of the method body did not change it. Now:
    //   * the fingerprint of the CONTRACT TEXT is what the evaluator promises in words;
    //   * the fingerprint of the IMPLEMENTATION is the bytes of the bodies of its methods and their exact names.
    // The values must be different: these are different things.
    // ---------------------------------------------------------------------

    // The fingerprint of the contract text: the name of the contract and its description in words.
    internal static string ContractTextFingerprint() =>
        Sha256Hex(PureEvaluators.ContractId + "|" + PureEvaluators.ContractText);

    // The methods of the evaluator in a stable order: only they enter the fingerprint
    // of the implementation. The order is set by the name, so that the value does not depend on
    // the order in which the runtime environment returned them.
    private static MethodInfo[] EvaluatorMethods() =>
        typeof(PureEvaluators)
            .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(m => m.Name.StartsWith("Evaluate", StringComparison.Ordinal))
            .OrderBy(m => m.Name, StringComparer.Ordinal)
            .ToArray();

    // The exact name of the method: the declaring type, the name and the parameter types. It is precisely this
    // that the audit calls the exact identifier of the method.
    internal static string MethodIdentity(MethodInfo method) =>
        method.DeclaringType!.FullName + "." + method.Name +
        "(" + string.Join(",", method.GetParameters().Select(p => p.ParameterType.FullName)) + ")";

    // The fingerprint of the body of one method by its intermediate language bytes. If
    // the runtime environment does not give the body out, the value stays UNMEASURED, that is,
    // empty and not a zero and not an invented string.
    internal static string? MethodBodyFingerprint(MethodInfo method)
    {
        // The body of the method as intermediate language bytes.
        var body = method.GetMethodBody();
        var il = body?.GetILAsByteArray();

        // An unmeasured body is returned as an empty value.
        return il is null ? null : Sha256Hex(Convert.ToHexString(il));
    }

    // The line-by-line table of the implementation: the exact name of the method and the fingerprint of its body.
    internal static List<Dictionary<string, object?>> ImplementationRows()
    {
        // The accumulator of the table's rows.
        var rows = new List<Dictionary<string, object?>>();

        // One row for each method of the evaluator.
        foreach (var method in EvaluatorMethods())
        {
            rows.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["метод"] = MethodIdentity(method),
                ["отпечаток_тела"] = MethodBodyFingerprint(method)
            });
        }

        // The ready table.
        return rows;
    }

    // The fingerprint of the evaluator's implementation: a hash of the exact names of the methods and of the bytes
    // of their bodies. It changes when a method body is edited, even if the description of the contract
    // stayed the same. An unmeasured body enters the hash as an explicit mark, and
    // a separate field says whether all the bodies could be measured.
    internal static string EvaluatorImplementationFingerprint()
    {
        // The parts of the hash by methods in a stable order.
        var parts = new List<string>();
        foreach (var method in EvaluatorMethods())
        {
            parts.Add(MethodIdentity(method) + "=" + (MethodBodyFingerprint(method) ?? "ТЕЛО_НЕ_ИЗМЕРЕНО"));
        }

        // The hash of all the parts.
        return Sha256Hex(string.Join("\n", parts));
    }

    // Whether all the bodies of the evaluator's methods could be measured.
    internal static bool AllMethodBodiesMeasured() =>
        EvaluatorMethods().All(m => MethodBodyFingerprint(m) is not null);

    // One negative control: the honest receipt and the corrupted copy through
    // ONE AND THE SAME evaluator. Neither the name of the corruption nor
    // the expected outcome is passed to the evaluator.
    internal static Dictionary<string, object?> RunPair<TReceipt, TExpectation>(
        string acceptance,
        string conditionId,
        string human,
        string mutationName,
        TReceipt honest,
        TExpectation expectation,
        Func<TReceipt, TReceipt> mutator,
        Func<TReceipt, TExpectation, Verdict> evaluator)
    {
        // The fingerprint of the honest input, before any call of the evaluator.
        var honestPrint = Fingerprint(honest);

        // The fingerprint of the REFERENCE before the honest check. The reference is the expectation
        // taken in advance: the bindings "row → lesson", the corpus of lessons, the lineage. It is not
        // recomputed by the corrupted data, and below this is proven by
        // a second fingerprint of the same reference after the corrupted check.
        var goldPrintBefore = Fingerprint(expectation);

        // The honest run: an unexpected error must become a harness error.
        Verdict? honestVerdict = null;
        string? honestHarnessError = null;
        try
        {
            honestVerdict = evaluator(honest, expectation);
        }
        catch (Exception ex)
        {
            honestHarnessError = ex.GetType().Name + ": " + ex.Message;
        }

        // The corrupted copy is built by a separate corruption constructor.
        TReceipt? corrupted = default;
        string? mutatorHarnessError = null;
        try
        {
            corrupted = mutator(honest);
        }
        catch (Exception ex)
        {
            mutatorHarnessError = ex.GetType().Name + ": " + ex.Message;
        }

        // The fingerprint of the corrupted input: it must differ from the honest one.
        var corruptedPrint = corrupted is null ? null : Fingerprint(corrupted);

        // The run over the corrupted data by the same evaluator.
        Verdict? corruptedVerdict = null;
        string? corruptedHarnessError = null;
        if (corrupted is not null)
        {
            try
            {
                corruptedVerdict = evaluator(corrupted, expectation);
            }
            catch (Exception ex)
            {
                corruptedHarnessError = ex.GetType().Name + ": " + ex.Message;
            }
        }

        // The fingerprint of the REFERENCE after the corrupted check: it must match
        // the fingerprint before it. A difference would mean that the expectation was recomputed by
        // the corrupted data, and then the check would compare the corruption with itself.
        var goldPrintAfter = Fingerprint(expectation);

        // The reference was not recomputed: one and the same array on both sides.
        var goldUnchanged = string.Equals(goldPrintBefore, goldPrintAfter, StringComparison.Ordinal);

        // Any unexpected error is a harness error and not the detection of a defect.
        var harnessError = honestHarnessError ?? mutatorHarnessError ?? corruptedHarnessError;

        // The data must really change, otherwise the corruption was empty.
        var inputChanged = corruptedPrint is not null
                           && !string.Equals(honestPrint, corruptedPrint, StringComparison.Ordinal);

        // The honest input is admitted.
        var honestAdmitted = honestVerdict?.Admitted == true;

        // The corrupted input is rejected.
        var corruptedRejected = corruptedVerdict?.Admitted == false;

        // The discriminating power: it admitted the honest one, rejected the corrupted one, the input really
        // changed, the reference was not recomputed and the harness did not fail.
        var sensitive = harnessError is null && honestAdmitted && corruptedRejected
                        && inputChanged && goldUnchanged;

        // The state of the control in one word for a human.
        var status = harnessError is not null
            ? "HARNESS_ERROR"
            : sensitive ? "DISCRIMINATING" : "NOT_DISCRIMINATING";

        // The result receipt: everything that is needed for an independent re-check.
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["приёмка"] = acceptance,
            ["условие"] = conditionId,
            ["смысл"] = human,
            ["вид_порчи"] = mutationName,
            ["состояние"] = status,
            ["на_честных_данных_допустил"] = honestAdmitted,
            ["на_честных_данных_причина"] = honestVerdict?.Reason,
            ["на_испорченных_данных_отверг"] = corruptedRejected,
            ["точная_причина_отказа"] = corruptedVerdict?.Reason,
            ["вход_реально_изменился"] = inputChanged,
            ["отпечаток_честного_входа"] = honestPrint,
            ["отпечаток_испорченного_входа"] = corruptedPrint,
            ["отпечаток_эталона_до_честной_проверки"] = goldPrintBefore,
            ["отпечаток_эталона_после_испорченной_проверки"] = goldPrintAfter,
            ["эталон_не_пересчитывался_по_испорченным_данным"] = goldUnchanged,
            // Two DIFFERENT fingerprints instead of the former single one. The first is about the words
            // of the contract, the second about the bytes of the bodies of the evaluator's methods.
            ["отпечаток_текста_договора_оценщика"] = ContractTextFingerprint(),
            ["отпечаток_реализации_оценщика"] = EvaluatorImplementationFingerprint(),
            ["два_отпечатка_различаются"] =
                !string.Equals(ContractTextFingerprint(), EvaluatorImplementationFingerprint(), StringComparison.Ordinal),
            ["все_тела_методов_оценщика_измерены"] = AllMethodBodiesMeasured(),
            ["договор_оценщика"] = PureEvaluators.ContractId,
            ["оценщик_знал_имя_порчи"] = false,
            ["оценщик_знал_ожидаемый_исход"] = false,
            ["ошибка_оснастки"] = harnessError,
            ["чувствительна_к_порче"] = sensitive,
            // The two lines below are the compatibility with the former summary of the acceptance.
            // "Passed under corruption" is deliberately considered true in case of a harness error
            // as well: a failed harness gets no credit for a detection.
            ["на_честном_значении_прошла"] = honestAdmitted,
            ["под_порчей_прошла"] = !corruptedRejected
        };
    }
}
