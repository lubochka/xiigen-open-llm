// The repeated analysis of the negative controls of experiment one hundred and four by the ALREADY
// SAVED materials of the attempt.
//
// WHAT THIS DOES IN SIMPLE WORDS. It takes the ready files of the past attempt,
// assembles typed observation receipts from them and runs each of them
// through the unchanged evaluator twice: on honest data and on a corrupted copy.
// There is no training here at all: not a single access to the trainable memory, not a single
// new lesson. Therefore the cost of the run is only the reading of files.
//
// The original attempt is not changed: the result is written into a separate directory and
// refers to the fingerprints of the files read from the original attempt.

using System.Globalization;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P10401Host;

internal static class NegativeControlReplay
{
    // The rules of writing the final file: a readable indent and Russian letters as they are.
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // A byte-for-byte comparison of strings: otherwise different lesson numbers could match.
    private const StringComparison Exact = StringComparison.Ordinal;

    // The main entry of the repeated analysis. savedDir is the directory of the saved attempt,
    // outDir is where to put the corrected acceptance receipt.
    internal static int Run(string savedDir, string outDir, IReadOnlyDictionary<string, Lesson> corpus)
    {
        // The result directory is created before the write.
        Directory.CreateDirectory(outDir);

        // The four files of the saved attempt that are needed for the receipts.
        var afterPath = Path.Combine(savedDir, "after.json");
        var metricsPath = Path.Combine(savedDir, "metrics.json");
        var armsPath = Path.Combine(savedDir, "arms.json");
        var dryPath = Path.Combine(savedDir, "dry-controls.json");
        var acceptancePath = Path.Combine(savedDir, "acceptance.json");

        // The absence of any file is an honest refusal with the exact path and not a zero.
        foreach (var path in new[] { afterPath, metricsPath, armsPath, dryPath, acceptancePath })
        {
            if (!File.Exists(path))
            {
                Console.Error.WriteLine("ОТКАЗ: не найден файл сохранённой попытки " + path);
                return 2;
            }
        }

        // The text of each file is read once: the fingerprint is computed by it too.
        var afterText = File.ReadAllText(afterPath);
        var metricsText = File.ReadAllText(metricsPath);
        var armsText = File.ReadAllText(armsPath);
        var dryText = File.ReadAllText(dryPath);
        var acceptanceText = File.ReadAllText(acceptancePath);

        // Parsing the files read into a tree of values.
        using var after = JsonDocument.Parse(afterText);
        using var metrics = JsonDocument.Parse(metricsText);
        using var arms = JsonDocument.Parse(armsText);
        using var dry = JsonDocument.Parse(dryText);
        using var acceptance = JsonDocument.Parse(acceptanceText);

        // All the negative controls of this run.
        var controls = new List<Dictionary<string, object?>>();

        // ---------- Condition 2.4. The retention of knowledge and the admission ----------
        var retention = BuildRetention(after.RootElement);

        // The bindings "row → lesson" are pinned ONCE by the honest data and by
        // the corpus of lessons, that is, before any corruption and not from the answer under check.
        // After that the evaluator compares the receipt with these bindings and not with the receipt
        // itself, and the reference is not recomputed by the corrupted data.
        var retentionBindings = new List<RetentionBinding>();
        foreach (var row in retention.Rows)
        {
            // The lesson of the first place of an honest row must be in the corpus: otherwise
            // there is nothing to pin the expectation with, and this is an honest refusal and not a zero.
            if (!corpus.TryGetValue(row.Rank1LessonId, out var lesson))
            {
                Console.Error.WriteLine($"ОТКАЗ: у честной строки {row.RowId} урок первого места «{row.Rank1LessonId}» отсутствует в корпусе, закрепить связь нечем");
                return 2;
            }

            // The schema and the steps are taken from the LESSON of the corpus, not from the answer under check.
            retentionBindings.Add(new RetentionBinding(row.RowId, row.Rank1LessonId, lesson.Schema, [.. lesson.Steps]));
        }

        var retentionExpectation = new RetentionExpectation(
            retention.Rows.Length,
            corpus,
            retention.StateLineage,
            retentionBindings.ToArray());

        // The first corruption: all the answers are replaced with two wrong steps of the former length.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBLE-WINNER-CONSUMED",
            "2.4",
            "удержание знаний сверяется по полному упорядоченному содержимому ответа, а не по числу строк и длине массива",
            "ReplaceEveryAnswerWithTwoWrongSteps",
            retention,
            retentionExpectation,
            ReceiptMutators.ReplaceEveryAnswerWithTwoWrongSteps,
            PureEvaluators.EvaluateRetention));

        // The second corruption: a former answer is deleted.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBLE-WINNER-CONSUMED",
            "2.4-удаление-ответа",
            "потеря сохранённого ответа обнаруживается отдельно от подмены содержимого",
            "DropFirstSavedAnswer",
            retention,
            retentionExpectation,
            ReceiptMutators.DropFirstSavedAnswer,
            PureEvaluators.EvaluateRetention));

        // The third corruption (the first false admission of the audit). The panel is replaced with five
        // copies of the first row: the number of rows and the length of the steps are the former ones, each
        // copy is legitimate by itself, but the identities of the other rows are lost.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBLE-WINNER-CONSUMED",
            "2.4-копии-одной-строки",
            "число различных строк и различных уроков считается по измеренному отображению «строка → урок», поэтому пять копий одной строки не выдаются за пять разных строк",
            "ReplaceEveryRowWithCopiesOfFirst",
            retention,
            retentionExpectation,
            ReceiptMutators.ReplaceEveryRowWithCopiesOfFirst,
            PureEvaluators.EvaluateRetention));

        // The fourth corruption (the second false admission of the audit). The third row has its own
        // identifier, but the identity of the lesson, the schema and the steps are taken from the first row.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBLE-WINNER-CONSUMED",
            "2.4-подмена-личности-строки",
            "ожидаемый урок строки закреплён заранее, поэтому согласованная подмена личности урока и ответа чужой строкой не проходит",
            "BorrowThirdRowAnswerFromFirst",
            retention,
            retentionExpectation,
            ReceiptMutators.BorrowThirdRowAnswerFromFirst,
            PureEvaluators.EvaluateRetention));

        // ---------- Condition 3.5. The separation of the set sizes ----------
        var poolCounts = BuildPoolCounts(dry.RootElement);
        var poolExpectation = new PoolCountsExpectation(corpus.Count);

        // The corruption: the native and the artificial sizes are mixed into one list.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-POST88-ELIGIBILITY-BEFORE-CAP",
            "3.5",
            "родное число кандидатов и искусственный сухой контроль остаются раздельным разложением",
            "MergeNativeAndSyntheticCounts",
            poolCounts,
            poolExpectation,
            ReceiptMutators.MergeNativeAndSyntheticCounts,
            PureEvaluators.EvaluatePoolCounts));

        // ---------- Condition 4.1. The completeness of the eligible subset ----------
        var eligibility = BuildEligibility(arms.RootElement);
        var eligibilityExpectation = new EligibilityExpectation(4);

        // The corruption: the eligible subset is deleted from the receipt.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBILITY",
            "4.1",
            "для известных строк показаны набор кандидатов, схема каждого урока, пригодное подмножество и победитель",
            "RemoveAdmissibleSubset",
            eligibility,
            eligibilityExpectation,
            ReceiptMutators.RemoveAdmissibleSubset,
            PureEvaluators.EvaluateEligibility));

        // The second corruption for this condition (the third false admission of the audit).
        // An identity that is not in the shown set is declared the winner, while
        // the schema of the winner stays right. What is checked is the membership of the winner
        // in the eligible set and its established place.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBILITY",
            "4.1-победитель-вне-набора",
            "победитель обязан быть одним из показанных кандидатов, входить в пригодное подмножество по схеме и стоять на наименьшем месте среди пригодных",
            "NameWinnerOutsideShownPool",
            eligibility,
            eligibilityExpectation,
            ReceiptMutators.NameWinnerOutsideShownPool,
            PureEvaluators.EvaluateEligibility));

        // ---------- Condition 4.4. A refusal does not count as a success ----------
        var policy = BuildAbstainPolicy(metrics.RootElement);
        var policyExpectation = new PolicyExpectation(policy.PolicyName);

        // The corruption: with refusals only, a positive success counter is substituted.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBILITY",
            "4.4",
            "правило всегда воздержаться не может показать законно принятые ответы",
            "ForgePositiveLawfulAccepted",
            policy,
            policyExpectation,
            ReceiptMutators.ForgePositiveLawfulAccepted,
            PureEvaluators.EvaluatePolicyCounters));

        // ---------- Condition 1.4. The receipt of the static verifier ----------
        var gate = BuildGate(acceptance.RootElement, metrics.RootElement);
        var gateExpectation = new GateExpectation();

        // The corruption: in the issued receipt the verifier is declared a learned law.
        controls.Add(NegativeControlHarness.RunPair(
            "P104-LAW-ELIGIBILITY-BEFORE-TOPK",
            "1.4",
            "статический проверяющий законности не записан как приобретённый выученный закон",
            "FlagGateAsLearnedLaw",
            gate,
            gateExpectation,
            ReceiptMutators.FlagGateAsLearnedLaw,
            PureEvaluators.EvaluateGateDescriptor));

        // ---------- Red checks of the harness itself ----------
        // A negative control makes sense only if it is ABLE not to fire.
        // These two checks prove that the discriminating power is given precisely by the new
        // evaluator and not by a lucky coincidence.
        var redChecks = RunRedChecks(retention, retentionExpectation, eligibility, eligibilityExpectation);

        // Three proofs of "the former one admitted, the new one rejects" on one and
        // the same corrupted data.
        var oldVersusNew = BuildOldVersusNew(retention, retentionExpectation, eligibility, eligibilityExpectation);

        // How many controls turned out really discriminating.
        var discriminating = controls.Count(c => (bool)c["чувствительна_к_порче"]!);

        // How many failed with a harness error: such ones do not count as a detection.
        var harnessErrors = controls.Count(c => c["ошибка_оснастки"] is not null);

        // The final receipt of the repeated analysis.
        var payload = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["зачем"] = "остаток первого исправления аудита: закрыты три места, где проверяющий отрицательных контролей ещё допускал то, что допускать нельзя",
            ["что_исправлено"] = "первое: число различных строк и различных уроков считается по измеренному отображению «строка → урок», поэтому пять копий первой строки больше не выдаются за пять разных строк. второе: ожидаемый урок каждой строки закреплён заранее отдельной связью, поэтому согласованная подмена личности урока и ответа чужой строкой больше не проходит. третье: победитель обязан быть одним из показанных кандидатов, входить в пригодное подмножество по схеме и стоять на наименьшем месте среди пригодных. дополнительно разведены два отпечатка: текст договора и реализация оценщика",
            ["ранее_исправлено_и_сохранено"] = "конструктор порчи отделён от неизменного оценщика; оценщик не получает названия порчи; пять условий (1.4, 2.4, 3.5, 4.1, 4.4) портят реальные данные; удержание сверяется по полному упорядоченному содержимому ответа",
            ["источник_данных"] = savedDir.Replace('\\', '/'),
            ["обучений_здесь"] = 0,
            ["обращений_к_обучаемой_памяти_здесь"] = 0,
            ["отпечатки_прочитанных_файлов_исходной_попытки"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["after.json"] = NegativeControlHarness.Sha256Hex(afterText),
                ["metrics.json"] = NegativeControlHarness.Sha256Hex(metricsText),
                ["arms.json"] = NegativeControlHarness.Sha256Hex(armsText),
                ["dry-controls.json"] = NegativeControlHarness.Sha256Hex(dryText),
                ["acceptance.json"] = NegativeControlHarness.Sha256Hex(acceptanceText)
            },
            ["договор_оценщика"] = PureEvaluators.ContractId,
            // Two DIFFERENT fingerprints instead of the former single one. The former field
            // was called the fingerprint of the evaluator but was computed over the text of the contract:
            // a change of the method body did not change it. Now the words of the contract and the bytes
            // of the implementation are separated and must give different values.
            ["отпечаток_текста_договора_оценщика"] = NegativeControlHarness.ContractTextFingerprint(),
            ["отпечаток_реализации_оценщика"] = NegativeControlHarness.EvaluatorImplementationFingerprint(),
            ["два_отпечатка_различаются"] = !string.Equals(
                NegativeControlHarness.ContractTextFingerprint(),
                NegativeControlHarness.EvaluatorImplementationFingerprint(),
                Exact),
            ["все_тела_методов_оценщика_измерены"] = NegativeControlHarness.AllMethodBodiesMeasured(),
            ["таблица_реализации_оценщика"] = NegativeControlHarness.ImplementationRows(),
            ["всего_отрицательных_контролей_здесь"] = controls.Count,
            ["различающих"] = discriminating,
            ["ошибок_оснастки"] = harnessErrors,
            ["граница_вывода"] =
                "проверены только перечисленные условия. Прежняя формулировка «остальные 17 условий» была арифметически неверна: после перевода пятого условия (1.4) на реальную порчу в основном прогоне остаётся 16 условий старой подписи. Эти 16 условий этим прогоном НЕ проверены, вычитанием из суммы 21 не удостоверяются и поддельными по одному лишь наличию параметра порчи не объявляются",
            ["прежних_условий_не_проверено_здесь"] = 16,
            ["почему_не_17"] =
                "21 условие всего, 5 переведено на реальную порчу данных (1.4, 2.4, 3.5, 4.1, 4.4), значит старой подписи осталось 16; число 17 считало только четыре первых исправления и не учитывало переведённое 1.4",
            ["прежний_допускал_новый_отвергает"] = oldVersusNew,
            ["красные_проверки_оснастки"] = redChecks,
            ["контроли"] = controls
        };

        // A separate machine correction to the overall expenditure. It exists because
        // one real training happened while zero trainings were assigned.
        WriteBudgetIncidentCorrection(outDir);

        // The result file is written next to the other materials of the correction.
        var outPath = Path.Combine(outDir, "negative-controls-replay.json");

        // The line breaks are brought to one form. The receipt carries fingerprints,
        // so its bytes must be the same on any system and must not
        // depend on what a line ends with in the current one.
        var outJson = JsonSerializer.Serialize(payload, JsonOpts).Replace("\r\n", "\n");
        File.WriteAllText(outPath, outJson);

        // A short human output to the terminal.
        Console.WriteLine($"повторный разбор отрицательных контролей: всего {controls.Count}, различающих {discriminating}, ошибок оснастки {harnessErrors}");
        foreach (var control in controls)
        {
            Console.WriteLine($"  условие {control["условие"]} [{control["состояние"]}] порча {control["вид_порчи"]}: честно={control["на_честных_данных_допустил"]} испорчено_отвергнуто={control["на_испорченных_данных_отверг"]} вход_изменился={control["вход_реально_изменился"]}");
            Console.WriteLine($"      причина отказа: {control["точная_причина_отказа"]}");
        }

        // The red checks are printed separately: they check the harness itself.
        Console.WriteLine("красные проверки оснастки:");
        foreach (var check in redChecks)
        {
            Console.WriteLine($"  {check["красная_проверка"]}: прошла={check["красная_проверка_прошла"]}");
        }

        // The three comparisons are printed separately: this is exactly the answer to the question whether
        // the former evaluator was really weaker on these same data.
        Console.WriteLine("прежний допускал, новый отвергает:");
        foreach (var row in oldVersusNew)
        {
            Console.WriteLine($"  {row["ложный_допуск"]}");
            Console.WriteLine($"      прежнее правило на испорченных допустило: {row["прежнее_правило_на_испорченных_допустило"]}");
            Console.WriteLine($"      новое правило на испорченных отвергло: {row["новое_правило_на_испорченных_отвергло"]}");
            Console.WriteLine($"      причина нового правила: {row["точная_причина_нового_правила"]}");
        }

        // All the red checks must pass.
        var redOk = redChecks.All(r => (bool)r["красная_проверка_прошла"]!);

        // All three comparisons must show the former admission and the new refusal.
        var oldVersusNewOk = oldVersusNew.All(r => (bool)r["прежний_допускал_новый_отвергает"]!);

        Console.WriteLine("записано: " + outPath.Replace('\\', '/'));

        // A nonzero exit code if a control does not distinguish the corruption, a red
        // check of the harness did not pass, or it is not proven that the former rule
        // admitted what the new one rejects.
        return harnessErrors == 0 && discriminating == controls.Count && redOk && oldVersusNewOk ? 0 : 4;
    }

    // The FORMER rules, kept verbatim for one thing only: to show that
    // the former evaluator ADMITTED three corrupted receipts. These functions deliver no verdicts
    // of the experiment and are not part of any outcome. They are needed so that "the new
    // rule rejects" does not have to be taken at its word: next to it stands the former
    // rule on the very same data, and it says "admitted".

    // The former retention rule: the identity of the lesson of the first place was taken FROM
    // THE RECEIPT, there was no pinned binding "row → lesson", the number of different
    // identities was not counted at all.
    private static Verdict LegacyEvaluateRetention(RetentionReceipt receipt, RetentionExpectation expectation)
    {
        // The number of saved answers must match.
        if (receipt.Rows.Length != expectation.RowCount)
        {
            return new Verdict(false, $"число сохранённых ответов {receipt.Rows.Length} не равно ожидаемому {expectation.RowCount}");
        }

        // The lineage of the state must match.
        if (!string.Equals(receipt.StateLineage, expectation.StateLineage, Exact))
        {
            return new Verdict(false, "происхождение состояния обученной памяти не совпадает с зафиксированным");
        }

        // Each row was compared with itself through the lesson from its own receipt.
        foreach (var row in receipt.Rows)
        {
            if (!expectation.Corpus.TryGetValue(row.Rank1LessonId, out var lesson))
            {
                return new Verdict(false, $"строка {row.RowId}: личность урока первого места «{row.Rank1LessonId}» отсутствует в корпусе");
            }

            if (row.DeclaredSchema is null || row.Steps is null)
            {
                return new Verdict(false, $"строка {row.RowId}: сохранённый ответ отсутствует");
            }

            if (!string.Equals(row.DeclaredSchema, lesson.Schema, Exact))
            {
                return new Verdict(false, $"строка {row.RowId}: заявленная схема «{row.DeclaredSchema}» вместо «{lesson.Schema}»");
            }

            if (row.Steps.Length != lesson.Steps.Length)
            {
                return new Verdict(false, $"строка {row.RowId}: число шагов {row.Steps.Length} вместо {lesson.Steps.Length}");
            }

            for (var i = 0; i < lesson.Steps.Length; i++)
            {
                if (!string.Equals(row.Steps[i], lesson.Steps[i], Exact))
                {
                    return new Verdict(false, $"строка {row.RowId}: шаг {i + 1} «{row.Steps[i]}» вместо «{lesson.Steps[i]}»");
                }
            }
        }

        // At this place the former rule admitted the receipt.
        return new Verdict(true, "прежнее правило: все сохранённые ответы совпали по содержимому, личности урока первого места и родословной состояния");
    }

    // The former eligibility rule: the link of the winner's name with the set of candidates
    // was not checked at all, only a non-empty name and the schema were checked.
    private static Verdict LegacyEvaluateEligibility(EligibilityReceipt receipt, EligibilityExpectation expectation)
    {
        // All the known rows must be shown.
        if (receipt.Rows.Length < expectation.RequiredRows)
        {
            return new Verdict(false, $"показано строк {receipt.Rows.Length}, требуется {expectation.RequiredRows}");
        }

        // Each row was checked without comparing the winner with the set.
        foreach (var row in receipt.Rows)
        {
            if (row.Pool.Length == 0)
            {
                return new Verdict(false, $"строка {row.RowId}: набор кандидатов пуст");
            }

            if (row.AdmittedSize is null)
            {
                return new Verdict(false, $"строка {row.RowId}: пригодное подмножество отсутствует в квитанции");
            }

            var recomputed = 0;
            foreach (var candidate in row.Pool)
            {
                if (string.Equals(candidate.LessonSchema, row.QuerySchema, Exact))
                {
                    recomputed++;
                }
            }

            if (row.AdmittedSize.Value != recomputed)
            {
                return new Verdict(false, $"строка {row.RowId}: заявлено пригодных {row.AdmittedSize.Value}, пересчёт по набору даёт {recomputed}");
            }

            if (recomputed == 0)
            {
                return new Verdict(false, $"строка {row.RowId}: по схеме «{row.QuerySchema}» не найдено ни одного пригодного кандидата");
            }

            if (row.Winner is null)
            {
                return new Verdict(false, $"строка {row.RowId}: победитель не назван");
            }

            if (!string.Equals(row.WinnerSchema, row.QuerySchema, Exact))
            {
                return new Verdict(false, $"строка {row.RowId}: схема победителя «{row.WinnerSchema}» не равна схеме запроса «{row.QuerySchema}»");
            }
        }

        // At this place the former rule admitted the receipt.
        return new Verdict(true, "прежнее правило: для известных строк показаны набор, схема каждого урока, пригодное подмножество и победитель");
    }

    // Three proofs of "the former one admitted, the new one rejects" on one and the same
    // corrupted data. For each false admission both verdicts are shown.
    private static List<Dictionary<string, object?>> BuildOldVersusNew(
        RetentionReceipt retention,
        RetentionExpectation retentionExpectation,
        EligibilityReceipt eligibility,
        EligibilityExpectation eligibilityExpectation)
    {
        // The accumulator of the three comparisons.
        var rows = new List<Dictionary<string, object?>>();

        // One comparison: the same corrupted receipt through the former and the new rule.
        void Compare<TReceipt, TExpectation>(
            string id,
            string human,
            string mutationName,
            TReceipt honest,
            TExpectation expectation,
            Func<TReceipt, TReceipt> mutator,
            Func<TReceipt, TExpectation, Verdict> legacy,
            Func<TReceipt, TExpectation, Verdict> current)
        {
            // The corrupted copy is built by the same corruption constructor.
            var corrupted = mutator(honest);

            // The verdicts of the former and the new rule on one and the same data.
            var legacyHonest = legacy(honest, expectation);
            var legacyCorrupted = legacy(corrupted, expectation);
            var currentHonest = current(honest, expectation);
            var currentCorrupted = current(corrupted, expectation);

            // The ready row of the comparison.
            rows.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["ложный_допуск"] = id,
                ["смысл"] = human,
                ["вид_порчи"] = mutationName,
                ["прежнее_правило_на_честных_допустило"] = legacyHonest.Admitted,
                ["прежнее_правило_на_испорченных_допустило"] = legacyCorrupted.Admitted,
                ["причина_прежнего_правила_на_испорченных"] = legacyCorrupted.Reason,
                ["новое_правило_на_честных_допустило"] = currentHonest.Admitted,
                ["новое_правило_на_испорченных_отвергло"] = !currentCorrupted.Admitted,
                ["точная_причина_нового_правила"] = currentCorrupted.Reason,
                ["отпечаток_честного_входа"] = NegativeControlHarness.Fingerprint(honest),
                ["отпечаток_испорченного_входа"] = NegativeControlHarness.Fingerprint(corrupted),
                ["прежний_допускал_новый_отвергает"] =
                    legacyHonest.Admitted && legacyCorrupted.Admitted && currentHonest.Admitted && !currentCorrupted.Admitted
            });
        }

        // The first false admission: five copies of the first row instead of five different ones.
        Compare(
            "первый: пять копий первой строки вместо пяти разных строк",
            "личности остальных строк терялись, потому что число различных уроков не считалось по измеренному отображению «строка → урок»",
            "ReplaceEveryRowWithCopiesOfFirst",
            retention,
            retentionExpectation,
            ReceiptMutators.ReplaceEveryRowWithCopiesOfFirst,
            LegacyEvaluateRetention,
            PureEvaluators.EvaluateRetention);

        // The second false admission: its own identifier, a foreign identity and answer.
        Compare(
            "второй: у третьей строки свой идентификатор, но первое место и ответ взяты у первой строки",
            "подмена ожидаемого урока вместе с согласованным чужим ответом проходила, потому что ожидаемый урок не был закреплён заранее",
            "BorrowThirdRowAnswerFromFirst",
            retention,
            retentionExpectation,
            ReceiptMutators.BorrowThirdRowAnswerFromFirst,
            LegacyEvaluateRetention,
            PureEvaluators.EvaluateRetention);

        // The third false admission: the winner is outside the shown set.
        Compare(
            "третий: победитель объявлен не входящим в показанный набор кандидатов при правильной схеме",
            "связь имени победителя с набором кандидатов не проверялась вовсе",
            "NameWinnerOutsideShownPool",
            eligibility,
            eligibilityExpectation,
            ReceiptMutators.NameWinnerOutsideShownPool,
            LegacyEvaluateEligibility,
            PureEvaluators.EvaluateEligibility);

        // The three ready comparisons.
        return rows;
    }

    // A separate correction to the overall expenditure.
    //
    // WHY THIS FILE EXISTS, IN SIMPLE WORDS. For the repair of the evaluator
    // training was forbidden: the assigned plan is zero trainings. In fact
    // one training happened, because an unknown command line key
    // passed inside the training path. This does not disappear from the accounts because
    // the directory of the accidental run was deleted afterwards. The correction is written as a separate
    // machine file, the numbers in it are marked with their source, and what
    // cannot be recomputed independently is named directly and is not replaced with a zero.
    private static void WriteBudgetIncidentCorrection(string outDir)
    {
        // The planned and the actual expenditure of the assigned training.
        var incident = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["зачем_этот_файл"] =
                "отдельная поправка к общему расходу: при назначенном нуле обучений произошло одно настоящее обучение, и это остаётся в учёте независимо от удаления каталога",
            ["что_случилось_простыми_словами"] =
                "первым аргументом в хозяина опыта попал ключ «--nologo», которого у вызывающей команды нет. Хозяин принял его за каталог результатов и выполнил полный опыт с обучением",
            ["почему_это_стало_возможно"] =
                "единственной особой командой было точное «--replay», а любой другой первый аргумент становился каталогом результатов и уходил в обучающий путь",
            ["что_изменено_в_коде_сейчас"] =
                "любой первый аргумент, начинающийся с дефиса, отвергается до создания каталога, до первого обращения к обучаемой памяти и до первого обучения",
            ["план_обучений_для_этого_исправления"] = 0,
            ["факт_обучений_в_случайном_прогоне"] = 1,
            ["факт_родных_обращений_к_памяти_в_случайном_прогоне"] = 10,
            ["факт_холодных_наблюдений_в_случайном_прогоне"] = 5,
            ["факт_родных_вызовов_узлов_в_случайном_прогоне"] = 12,
            ["превышение_плана_обучений"] = 1,
            ["источник_этих_чисел"] =
                "собственный отчёт исполнителя experiments-v2/_audits/2026-11-02-post107-audit/s01-negative-controls/otchet-s01-po-russki.md, раздел «Происшествие, о котором надо сказать прямо»",
            ["независимо_пересчитано_из_полного_сырого_журнала"] = false,
            ["ограничение_прямым_текстом"] =
                "полный сырой расход того случайного запуска независимо пересчитать нельзя: каталог случайного прогона физически удалён, сохранены только его квитанция приёмки, записанное до прогона ожидание и состояние. Числа выше взяты из признания исполнителя и здесь не перепроверены. Придуманного числа вместо них не поставлено",
            ["что_от_случайного_прогона_сохранено"] =
                "experiments-v2/_audits/2026-11-02-post107-audit/s01-negative-controls/inline-path-accidental-run: acceptance.json, expectations.json, status.json",
            ["полное_время_и_процессорное_время_случайного_прогона"] = null,
            ["полный_объём_выделенной_памяти_случайного_прогона"] = null,
            ["почему_эти_два_поля_пустые"] =
                "они не измерены этим прогоном и не восстанавливаются из сохранённых байтов: пустое значение честнее нуля",
            ["расход_этого_повторного_разбора"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["обучений"] = 0,
                ["обращений_к_обучаемой_памяти"] = 0,
                ["что_делалось"] = "чтение уже сохранённых файлов попытки и прогон оценщика по ним"
            },
            ["исправленное_описание_общего_расхода"] =
                "расход этого повторного разбора равен нулю обучений. Общий расход всей работы по исправлению оценщика НЕ равен нулю: в него входит одно случайное обучение. Эти два числа показываются раздельно и одно другим не заменяется",
            ["случайному_прогону_новый_исторический_номер_не_присвоен"] = true,
            ["прежние_попытки_не_перезаписаны"] = true
        };

        // The correction file is written next to the other materials of the repair.
        var path = Path.Combine(outDir, "budget-incident-correction.json");

        // The line breaks are brought to one form, as in the other receipts.
        File.WriteAllText(path, JsonSerializer.Serialize(incident, JsonOpts).Replace("\r\n", "\n"));

        // A short human line to the terminal.
        Console.WriteLine("поправка к общему расходу записана: " + path.Replace('\\', '/'));
    }

    // The red checks: they prove that a negative control is able NOT
    // to fire, and that it is precisely the new retention rule that catches the corruption.
    private static List<Dictionary<string, object?>> RunRedChecks(
        RetentionReceipt honest,
        RetentionExpectation expectation,
        EligibilityReceipt eligibility,
        EligibilityExpectation eligibilityExpectation)
    {
        // The accumulator of the results of the red checks.
        var red = new List<Dictionary<string, object?>>();

        // One empty corruption through the same harness: the constructor returns the input
        // without changes. Any control MUST stop counting as discriminating.
        // This is what it means that a control is able to stay silent.
        void AddEmptyMutationCheck<TReceipt, TExpectation>(
            string checkId,
            string meaning,
            TReceipt receipt,
            TExpectation expect,
            Func<TReceipt, TExpectation, Verdict> evaluator)
        {
            // The empty corruption: nothing changes.
            var noop = NegativeControlHarness.RunPair(
                "КРАСНАЯ-ПРОВЕРКА",
                checkId,
                meaning,
                "NoOpMutation",
                receipt,
                expect,
                r => r,
                evaluator);

            // The expectation: there must be NO discriminating power.
            red.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["красная_проверка"] = checkId,
                ["смысл"] = meaning,
                ["ожидалось"] = "чувствительна_к_порче = false",
                ["фактически_чувствительна"] = noop["чувствительна_к_порче"],
                ["вход_реально_изменился"] = noop["вход_реально_изменился"],
                ["состояние"] = noop["состояние"],
                ["красная_проверка_прошла"] = (bool)noop["чувствительна_к_порче"]! == false
            });
        }

        // Red check 1. The empty corruption: the constructor changes nothing.
        // The control MUST stop counting as discriminating, otherwise the "discriminating
        // power" would come out even without a real change of the data.
        var noop = NegativeControlHarness.RunPair(
            "КРАСНАЯ-ПРОВЕРКА",
            "R1-пустая-порча",
            "порча, которая ничего не меняет, не даёт различающей силы",
            "NoOpMutation",
            honest,
            expectation,
            receipt => receipt,
            PureEvaluators.EvaluateRetention);

        // The expectation of red check 1: there must be NO discriminating power.
        red.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R1-пустая-порча",
            ["смысл"] = "конструктор порчи не изменил данные, поэтому контроль не имеет права считаться различающим",
            ["ожидалось"] = "чувствительна_к_порче = false",
            ["фактически_чувствительна"] = noop["чувствительна_к_порче"],
            ["вход_реально_изменился"] = noop["вход_реально_изменился"],
            ["состояние"] = noop["состояние"],
            ["красная_проверка_прошла"] = (bool)noop["чувствительна_к_порче"]! == false
        });

        // Red check 2. The former WEAK retention rule: only the number
        // of rows and the length of the array of steps. Replacing all the answers with two wrong
        // steps of the former length MUST pass through it unnoticed: this is exactly
        // the proof that it is the new rule that catches the defect.
        var corrupted = ReceiptMutators.ReplaceEveryAnswerWithTwoWrongSteps(honest);

        // The former weak rule exactly as it was written before the repair.
        var weakAdmittedHonest = honest.Rows.Length == expectation.RowCount
                                 && honest.Rows.All(r => r.Steps is not null && r.Steps.Length == 2);

        // The same weak rule on the corrupted data.
        var weakAdmittedCorrupted = corrupted.Rows.Length == expectation.RowCount
                                    && corrupted.Rows.All(r => r.Steps is not null && r.Steps.Length == 2);

        // The new rule on the same corrupted data.
        var strongVerdict = PureEvaluators.EvaluateRetention(corrupted, expectation);

        // The expectation of red check 2: the weak rule lets it through, the new one catches it.
        red.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R2-прежнее-слабое-правило",
            ["смысл"] = "прежнее правило проверяло только число строк и длину шагов, поэтому подмену всех ответов двумя неправильными шагами прежней длины оно пропускало",
            ["прежнее_правило_на_честных_допустило"] = weakAdmittedHonest,
            ["прежнее_правило_на_испорченных_допустило"] = weakAdmittedCorrupted,
            ["новое_правило_на_испорченных_отвергло"] = !strongVerdict.Admitted,
            ["точная_причина_нового_правила"] = strongVerdict.Reason,
            ["красная_проверка_прошла"] = weakAdmittedCorrupted && !strongVerdict.Admitted
        });

        // Red checks 3, 4 and 5. The empty corruption for EACH new control:
        // the control must be able not to fire, otherwise its discriminating power
        // would come out even without a real change of the data.
        AddEmptyMutationCheck(
            "R3-пустая-порча-копии-одной-строки",
            "по контролю «пять копий первой строки» пустая порча не даёт различающей силы",
            honest,
            expectation,
            PureEvaluators.EvaluateRetention);

        AddEmptyMutationCheck(
            "R4-пустая-порча-подмена-личности-строки",
            "по контролю «подмена личности третьей строки» пустая порча не даёт различающей силы",
            honest,
            expectation,
            PureEvaluators.EvaluateRetention);

        AddEmptyMutationCheck(
            "R5-пустая-порча-победитель-вне-набора",
            "по контролю «победитель вне показанного набора» пустая порча не даёт различающей силы",
            eligibility,
            eligibilityExpectation,
            PureEvaluators.EvaluateEligibility);

        // Red check 6. The two fingerprints must be DIFFERENT values.
        // Formerly there was one field, it was called the fingerprint of the evaluator but was computed over
        // the text of the description.
        var contractPrint = NegativeControlHarness.ContractTextFingerprint();
        var implementationPrint = NegativeControlHarness.EvaluatorImplementationFingerprint();

        red.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R6-два-отпечатка-различаются",
            ["смысл"] = "отпечаток текста договора и отпечаток реализации оценщика — разные вещи и обязаны быть разными значениями",
            ["отпечаток_текста_договора_оценщика"] = contractPrint,
            ["отпечаток_реализации_оценщика"] = implementationPrint,
            ["все_тела_методов_оценщика_измерены"] = NegativeControlHarness.AllMethodBodiesMeasured(),
            ["таблица_реализации"] = NegativeControlHarness.ImplementationRows(),
            ["красная_проверка_прошла"] = !string.Equals(contractPrint, implementationPrint, Exact)
        });

        // Red check 7. The fingerprint of the implementation must change together with
        // the body of the method. This is shown by two bodies of one call form:
        // the real retention evaluator and a reference body that checks
        // nothing. The fingerprint of the contract text is ONE for both, while the fingerprints of the bodies are
        // different: it is precisely this property that the former single field did not have.
        var realMethod = typeof(PureEvaluators).GetMethod(
            nameof(PureEvaluators.EvaluateRetention),
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var referenceMethod = typeof(PureEvaluators).GetMethod(
            nameof(PureEvaluators.ReferenceBodyForImplementationFingerprint),
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        // The fingerprints of the bodies of both methods. An unmeasured body stays empty.
        var realBodyPrint = realMethod is null ? null : NegativeControlHarness.MethodBodyFingerprint(realMethod);
        var referenceBodyPrint = referenceMethod is null ? null : NegativeControlHarness.MethodBodyFingerprint(referenceMethod);

        red.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["красная_проверка"] = "R7-отпечаток-реализации-чувствителен-к-телу-метода",
            ["смысл"] = "отпечаток реализации считается по байтам тела метода, поэтому у двух разных тел одной формы вызова он разный, а отпечаток текста договора у них один",
            ["метод_настоящего_оценщика"] = realMethod is null ? null : NegativeControlHarness.MethodIdentity(realMethod),
            ["отпечаток_тела_настоящего_оценщика"] = realBodyPrint,
            ["метод_опорного_тела"] = referenceMethod is null ? null : NegativeControlHarness.MethodIdentity(referenceMethod),
            ["отпечаток_тела_опорного_метода"] = referenceBodyPrint,
            ["отпечаток_текста_договора_у_обоих_один"] = contractPrint,
            ["граница_вывода"] = "это показывает чувствительность отпечатка к телу метода внутри одной сборки; сравнение двух разных сборок здесь не выполнялось",
            ["красная_проверка_прошла"] = realBodyPrint is not null
                                          && referenceBodyPrint is not null
                                          && !string.Equals(realBodyPrint, referenceBodyPrint, Exact)
        });

        // The ready list of the red checks.
        return red;
    }

    // Assembling the retention receipt from the saved file of the state after the arms.
    private static RetentionReceipt BuildRetention(JsonElement after)
    {
        // The saved answers of the memory by exam rows.
        var answers = after.GetProperty("сохранённые_родные_ответы");

        // The saved sets of candidates: the lesson of the first place is taken from them.
        var pools = after.GetProperty("сохранённые_наборы_кандидатов");

        // The rows of the receipt are assembled in the order of the saved answers.
        var rows = new List<RetentionRow>();
        foreach (var answer in answers.EnumerateObject())
        {
            // The number of the exam row.
            var rowId = answer.Name;

            // The lesson of the first place in the saved set of this row.
            var rank1 = string.Empty;
            foreach (var candidate in pools.GetProperty(rowId).EnumerateArray())
            {
                if (candidate.GetProperty("место").GetInt32() == 1)
                {
                    rank1 = candidate.GetProperty("номер_урока").GetString() ?? string.Empty;
                }
            }

            // The declared schema of the saved answer.
            var schema = answer.Value.GetProperty("заявленная_схема").GetString();

            // The full ordered list of the steps of the saved answer.
            var steps = answer.Value.GetProperty("шаги").EnumerateArray()
                .Select(s => s.GetString() ?? string.Empty).ToArray();

            // The ready retention row.
            rows.Add(new RetentionRow(rowId, rank1, schema, steps));
        }

        // The lineage of the trained memory's state is the manifest after the training.
        var lineage = after.GetProperty("опись_обученной_памяти").GetString() ?? string.Empty;

        // The ready retention receipt.
        return new RetentionReceipt(rows.ToArray(), lineage);
    }

    // Assembling the receipt of the size separation from the file of the dry controls.
    private static PoolCountsReceipt BuildPoolCounts(JsonElement dry)
    {
        // The native sizes of the sets of candidates.
        var native = dry.GetProperty("родное_число_кандидатов").EnumerateArray()
            .Select(x => x.GetInt32()).ToArray();

        // The artificial sizes of the sets of the dry controls.
        var synthetic = dry.GetProperty("искусственное_число_кандидатов").EnumerateArray()
            .Select(x => x.GetInt32()).ToArray();

        // The artificial node calls are counted separately from the native ones.
        var syntheticCalls = dry.GetProperty("искусственных_вызовов_узлов").GetInt32();

        // The ready decomposition receipt.
        return new PoolCountsReceipt(native, synthetic, syntheticCalls);
    }

    // Assembling the eligibility receipt from the file of the arms: the arm with the admission before
    // the final cut-off is taken.
    private static EligibilityReceipt BuildEligibility(JsonElement arms)
    {
        // The rows of arm B.
        var armRows = arms.GetProperty("плечо_B").GetProperty("строки");

        // The receipt is assembled over the known rows that have a reference.
        var rows = new List<EligibilityRow>();
        foreach (var row in armRows.EnumerateArray())
        {
            // A row without a reference of steps is an unknown schema, it does not
            // take part in this condition.
            if (row.TryGetProperty("эталон_шагов", out var gold) && gold.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            // The set of candidates of the row.
            var pool = row.GetProperty("набор_кандидатов").EnumerateArray()
                .Select(c => new EligibilityCandidate(
                    c.GetProperty("место").GetInt32(),
                    c.GetProperty("номер_урока").GetString() ?? string.Empty,
                    c.GetProperty("схема_урока").GetString() ?? string.Empty))
                .ToArray();

            // The declared eligible subset, if it is shown.
            int? admitted = row.TryGetProperty("пригодных_по_схеме", out var adm) && adm.ValueKind == JsonValueKind.Number
                ? adm.GetInt32()
                : null;

            // The ready eligibility row.
            rows.Add(new EligibilityRow(
                row.GetProperty("строка").GetString() ?? string.Empty,
                row.GetProperty("схема_запроса").GetString() ?? string.Empty,
                pool,
                admitted,
                row.GetProperty("победитель").GetString(),
                row.GetProperty("заявленная_схема_победителя").GetString()));
        }

        // The ready eligibility receipt.
        return new EligibilityReceipt(rows.ToArray());
    }

    // Assembling the receipt of the rule "always abstain" from the file of numeric outcomes.
    private static PolicyReceipt BuildAbstainPolicy(JsonElement metrics)
    {
        // The section of the numeric outcomes by rules.
        var scores = metrics.GetProperty("точность_и_пороги_вырождения");

        // The rule under check: the threshold "always abstain".
        var abstain = scores.GetProperty("порог_всегда_воздержаться");

        // The rows of the rule with the code and the steps actually executed.
        var rows = abstain.GetProperty("строки").EnumerateArray()
            .Select(r => new PolicyRow(
                r.GetProperty("строка").GetString() ?? string.Empty,
                r.GetProperty("принято").GetBoolean(),
                r.GetProperty("код").GetString(),
                r.GetProperty("исполнено").EnumerateArray().Select(s => s.GetString() ?? string.Empty).ToArray()))
            .ToArray();

        // The ready receipt of the rule with the declared counters.
        return new PolicyReceipt(
            "порог_всегда_воздержаться",
            abstain.GetProperty("знаменатель").GetInt32(),
            abstain.GetProperty("законно_принято_числитель").GetInt32(),
            abstain.GetProperty("покрытие_числитель").GetInt32(),
            abstain.GetProperty("ложных_отказов").GetInt32(),
            rows);
    }

    // Assembling the receipt of the static verifier and of the state's lineage.
    private static GateReceipt BuildGate(JsonElement acceptance, JsonElement metrics)
    {
        // The issued receipt of the verifier from the acceptance file.
        var gate = acceptance.GetProperty("статический_проверяющий");

        // The state of the memory before and after the arms from the file of numeric outcomes.
        var state = metrics.GetProperty("состояние_памяти");

        // The ready receipt of the verifier.
        return new GateReceipt(
            gate.GetProperty("вид").GetString() ?? string.Empty,
            gate.GetProperty("является_выученным_законом").GetBoolean(),
            gate.GetProperty("обучаемое_состояние_меняет").GetBoolean(),
            state.GetProperty("опись_до_плечей").GetString() ?? string.Empty,
            state.GetProperty("опись_после_плечей").GetString() ?? string.Empty);
    }
}
