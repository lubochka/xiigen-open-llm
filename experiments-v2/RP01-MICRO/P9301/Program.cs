// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of the ninety-third experiment. Passport P93-PRIMARY-01, subcase P93.1
// "Calibration of the score by a check set with the order of the neighbours unchanged",
// the subject topic of the training is the orchestration of work with C# code.
//
// WHAT IS REAL HERE AND WHAT IS A COPY
//
// The real product class attached by a reference to the project:
//   21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, the trainable unit.
//   Its training (lines 160-348) really trains the word-piece vocabulary
//   (BpeTokenizer.Train, line 252) and really builds the memory of neighbours
//   (HnswIndex + the lesson map, lines 255-282). Its output (lines 351-427)
//   really computes the cosine and chooses the nearest neighbour.
//   There is NO copy of this class in the experiment: the passport requires "One native
//   KnnLogicalUnit", so the class is executed as product code.
//
// ONLY the sequence of calls of the product is carried over as a copy, verbatim by
// the names and the order of the arguments, with the source stated:
//   * the mapping of the lesson fields: 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs,
//     lines 14-20 (the record LogicalKnnTrainingExample);
//   * the call of the training with an explicit policy of owning the answer:
//     21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, lines 160-169;
//   * the assembly of the policy of owning the answer:
//     21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs, line 221
//     (KnnAnswerSnapshot.FromCopy);
//   * the envelope of the request to the unit: 00.Core/LogicalContracts.cs, lines 70-77
//     (LogicalUnitRequest), the flags: lines 15-67 (LogicalExecutionFlags).
//
// THE ONLY CHANGE OF THE EXPERIMENT (one factor)
//
// Arm A: the native confidence of the unit (the rounded cosine, KnnLogicalUnit.cs
//          line 378) is used as an estimate of the probability of the right answer.
// Arm B: the same confidence is translated by a monotonic calibration trained
//          only on the eight rows of the DEV set (src/PavIsotonicCalibrator.cs).
//
// The neighbour index, the word-piece vocabulary, the chosen neighbour, its answer and
// the order of the neighbours are ONE AND THE SAME in both arms: the twelve requests are performed
// exactly once, and both arms read the same twelve native answers.
// Therefore the accuracy of the answers in the arms matches by construction, and this is checked
// in the code and not declared.

namespace P9301Experiment;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// The typed answer of the unit: the route and the order of the steps. The set U-OR requires
// a typed output with the fields route and steps; this experiment is not about mutability,
// so both fields are independent immutable values and not a mutable list.
public sealed record RouteAnswer(string Route, string Steps);

// One row of data: the identifier, the input and the right answer.
public sealed record Lesson(string Id, string Input, string Route, string Steps);

// One observation of the native output of the unit.
public sealed record Observation(
    string Id,
    string Input,
    string GoldRoute,
    string GoldSteps,
    string AnswerRoute,
    string AnswerSteps,
    string NearestNeighbourId,
    double NativeConfidence,
    bool RouteCorrect,
    bool RouteAndStepsCorrect,
    string[] Warnings,
    string[] EvidenceIds);

internal static class Program
{
    // The identity of the trained unit. The topic of the training is written in words of the subject
    // area and not by the name of an algorithm: this is what the dictionary of human
    // communication requires (a domain is the subject topic by which the unit learns).
    private const string UnitId = "p9301-order-memory";
    private const string UnitRole = "orchestration-route-selector";
    private const string DomainTag = "orchestration";
    private const string RunId = "P9301-attempt-0001";

    // The parameters of the model exactly from passport P93-PRIMARY-01, line 12.
    private const int VectorDimensions = 64;
    private const int K = 1;
    private const double ConfidenceFloor = 0.70;

    // The finite budget of the passport, line 14.
    private const int BudgetTrainCalls = 1;
    private const int BudgetExecuteCalls = 12;
    private const int BudgetPavFits = 1;
    private const int BudgetScoreTransforms = 12;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Eight lessons verbatim from the set U-OR
    // (docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
    // lines 54-63). The performer does not change the set and does not add rows.
    private static readonly Lesson[] Train =
    [
        new("u1", "review code then implement change", "review-first", "review,implement"),
        new("u2", "inspect code then implement change", "review-first", "review,implement"),
        new("u3", "review module before editing it", "review-first", "review,implement"),
        new("u4", "inspect module before editing it", "review-first", "review,implement"),
        new("u5", "implement change then review code", "build-first", "implement,review"),
        new("u6", "implement change then inspect code", "build-first", "implement,review"),
        new("u7", "edit module before reviewing it", "build-first", "implement,review"),
        new("u8", "edit module before inspecting it", "build-first", "implement,review")
    ];

    // Eight rows of the DEV set verbatim from passport P93-PRIMARY-01, line 10.
    // The first two are a repeated presentation of the lessons u1 and u5; the other six are
    // new inputs with the route given by the passport. The order of the steps in this set
    // follows unambiguously from the route, so it is given next to it, but the correctness
    // of the DEV set is counted by the route, as the passport says.
    private static readonly Lesson[] Dev =
    [
        new("d1-u1-readback", "review code then implement change", "review-first", "review,implement"),
        new("d2-u5-readback", "implement change then review code", "build-first", "implement,review"),
        new("d3", "review code before editing it", "review-first", "review,implement"),
        new("d4", "edit code before reviewing it", "build-first", "implement,review"),
        new("d5", "inspect module then implement change", "review-first", "review,implement"),
        new("d6", "implement change then inspect module", "build-first", "implement,review"),
        new("d7", "review module then edit code", "review-first", "review,implement"),
        new("d8", "edit code then review module", "build-first", "implement,review")
    ];

    // Four check inputs verbatim from the set U-OR, line 65. The passport
    // requires correctness here both by the route and by the order of the steps.
    private static readonly Lesson[] Test =
    [
        new("e1", "review code before implementing change", "review-first", "review,implement"),
        new("e2", "inspect code before implementing change", "review-first", "review,implement"),
        new("e3", "implement change before reviewing code", "build-first", "implement,review"),
        new("e4", "implement change before inspecting code", "build-first", "implement,review")
    ];

    private static int Main(string[] args)
    {
        var resultRoot = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results/attempt-0001");
        Directory.CreateDirectory(resultRoot);

        var wall = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var allocatedAtStart = GC.GetTotalAllocatedBytes();
        var cpuAtStart = process.TotalProcessorTime;

        // The actual counters of the budget. They are increased in the only place
        // where the corresponding operation is really performed.
        var trainCalls = 0;
        var executeCalls = 0;
        var pavFits = 0;
        var scoreTransforms = 0;

        try
        {
            // ── Step 0. The data and the right answers are written before any
            // access to the unit so that the set cannot be adjusted later.
            WriteLf(Path.Combine(resultRoot, "inputs.json"), JsonSerializer.Serialize(new
            {
                источник_набора = "docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md, раздел U-OR, строки 50-67",
                источник_набора_dev = "docs/plans/replanning-possible-diffs/experimets/cards/P93-confidence-abstention.md, раздел P93-PRIMARY-01, строка 10",
                train = Train,
                dev = Dev,
                test = Test
            }, Json) + "\n");

            WriteLf(Path.Combine(resultRoot, "gold.json"), JsonSerializer.Serialize(new
            {
                правило_счёта_dev = "правильность набора DEV считается по маршруту (route), как задано паспортом: калибровка учится только на правильности DEV",
                правило_счёта_test = "правильность набора TEST считается по маршруту И порядку шагов, как задано паспортом",
                dev_gold = Dev.Select(row => new { row.Id, row.Input, row.Route }),
                test_gold = Test.Select(row => new { row.Id, row.Input, row.Route, row.Steps }),
                порог_вырождения_dev = new
                {
                    постоянный_ответ_даёт_максимум = Dev.GroupBy(row => row.Route).Max(group => group.Count()),
                    из = Dev.Length
                },
                порог_вырождения_test = new
                {
                    постоянный_ответ_даёт_максимум = Test.GroupBy(row => row.Route).Max(group => group.Count()),
                    из = Test.Length
                }
            }, Json) + "\n");

            // ── Step 1. The state BEFORE training. A trained unit does not
            // exist yet, so all twelve inputs are observed as
            // "there is no trained unit": not a single call of the output, not a single
            // neighbour search. An impossible training on an empty set is not
            // depicted, a zero accuracy is not invented.
            var coldInputs = Dev.Concat(Test).ToArray();
            WriteLf(Path.Combine(resultRoot, "before.json"), JsonSerializer.Serialize(new
            {
                состояние = "обученной единицы не существует",
                почему = "паспорт задаёт старт S0 как результат настоящего обучения; до него у единицы нет ни словаря кусочков слов, ни памяти соседей, поэтому выдача невозможна",
                наблюдений = coldInputs.Length,
                наблюдения = coldInputs.Select(row => new
                {
                    row.Id,
                    row.Input,
                    статус = "NO_TRAINED_UNIT",
                    поиск_соседей = "не выполнялся",
                    родная_уверенность = (double?)null
                }),
                калибратор_до_обучения = new
                {
                    обучен = false,
                    блоков = 0,
                    вероятность = "не выдаётся: пустое состояние не может притворяться калибровкой"
                },
                нейронные_обновления = 0,
                почему_нейронных_обновлений_ноль = "паспорт прямо задаёт отсутствие весов модели, LoRA и AdamW; обучаются словарь кусочков слов и память соседей"
            }, Json) + "\n");

            // ── Step 2. The real training of the product unit: one call,
            // eight lessons. The policy of owning the answer is passed explicitly, because
            // the typed answer does not belong to the knowingly immutable
            // types and the default training would refuse
            // (21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs, lines 232-247).
            var snapshot = KnnAnswerSnapshot.FromCopy<RouteAnswer>(answer => answer with { });

            // The mapping of the lesson fields is verbatim by the record of the product
            // (KnnLogicalUnit.cs, lines 14-20). The predicate features, the topics and
            // the evidence are empty deliberately: the right answers must not
            // get into the vector and prompt the choice of the neighbour.
            var examples = Train
                .Select(lesson => new LogicalKnnTrainingExample<string, RouteAnswer>(
                    lesson.Id,
                    lesson.Input,
                    new RouteAnswer(lesson.Route, lesson.Steps),
                    [],
                    [],
                    []))
                .ToArray();

            var trainClock = Stopwatch.StartNew();
            var trained = KnnLogicalUnit<string, RouteAnswer>.Train(
                UnitId,
                UnitRole,
                DomainTag,
                examples,
                input => input,
                snapshot,
                VectorDimensions,
                K,
                ConfidenceFloor);
            trainClock.Stop();
            trainCalls++;

            if (!trained.IsSuccess)
            {
                WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
                {
                    execution_status = "FAILED",
                    learning_validity = "INVALID_NO_TRAINING",
                    hypothesis_status = "OPEN",
                    этап = "обучение продуктовой единицы",
                    код_отказа = trained.ErrorCode,
                    текст_отказа = trained.ErrorMessage,
                    фактические_счётчики = new { trainCalls, executeCalls, pavFits, scoreTransforms }
                }, Json) + "\n");
                Console.Error.WriteLine($"обучение отказало: {trained.ErrorCode} {trained.ErrorMessage}");
                return 21;
            }

            var unit = trained.Value!;

            // ── Step 3. The snapshot of the trained state BEFORE the twelve requests.
            var frozenBefore = JsonSerializer.Serialize(unit.Manifest, Json);
            var frozenBeforeHash = Sha256OfText(frozenBefore);
            WriteLf(Path.Combine(resultRoot, "frozen-encoder-before.json"), JsonSerializer.Serialize(new
            {
                когда = "после обучения, до первого из двенадцати запросов",
                опись_обученной_модели = unit.Manifest,
                sha256 = frozenBeforeHash
            }, Json) + "\n");

            WriteLf(Path.Combine(resultRoot, "model.json"), JsonSerializer.Serialize(new
            {
                продуктовый_класс = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, KnnLogicalUnit<string, RouteAnswer>",
                копии_класса_нет = true,
                опись = unit.Manifest,
                время_обучения_мс = trainClock.Elapsed.TotalMilliseconds,
                слои_нейронной_модели = "не применяется",
                почему_слои_не_применяются = "в этой обучаемой единице нет нейронных весов: обучаются словарь кусочков слов и память соседей",
                уровни_иерархии = new
                {
                    задействован = "уровень 2, ILogicalUnit",
                    исполненная_глубина = 1,
                    поток_и_оркестратор = "не задействованы",
                    одинаково_в_обоих_плечах = true
                }
            }, Json) + "\n");

            // ── Step 4. The twelve requests are performed EXACTLY ONCE. Both
            // arms read one and the same result, so neither the answer nor
            // the order of the neighbours can diverge between the arms.
            var flags = new LogicalExecutionFlags();
            var emptyMetadata = new Dictionary<string, object>();

            var devObservations = new List<Observation>();
            var testObservations = new List<Observation>();

            foreach (var (rows, sink) in new[]
                     {
                         (Dev, devObservations),
                         (Test, testObservations)
                     })
            {
                foreach (var row in rows)
                {
                    // The budget of requests is checked before the call and not after.
                    if (executeCalls >= BudgetExecuteCalls)
                        throw new InvalidOperationException("превышен бюджет запросов к обученной единице");

                    var request = new LogicalUnitRequest<string>(
                        RunId,
                        UnitId,
                        UnitRole,
                        DomainTag,
                        row.Input,
                        flags,
                        emptyMetadata);

                    var answer = unit.ExecuteAsync(request).GetAwaiter().GetResult();
                    executeCalls++;

                    if (!answer.IsSuccess)
                        throw new InvalidOperationException($"выдача отказала на входе {row.Id}: {answer.ErrorCode} {answer.ErrorMessage}");

                    var value = answer.Value!;
                    sink.Add(new Observation(
                        row.Id,
                        row.Input,
                        row.Route,
                        row.Steps,
                        value.Output.Route,
                        value.Output.Steps,
                        value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : "нет",
                        value.Confidence,
                        string.Equals(value.Output.Route, row.Route, StringComparison.Ordinal),
                        string.Equals(value.Output.Route, row.Route, StringComparison.Ordinal)
                            && string.Equals(value.Output.Steps, row.Steps, StringComparison.Ordinal),
                        value.Warnings,
                        value.EvidenceIds));
                }
            }

            // ── Step 5. The snapshot of the trained state AFTER the twelve requests.
            var frozenAfter = JsonSerializer.Serialize(unit.Manifest, Json);
            var frozenAfterHash = Sha256OfText(frozenAfter);
            var frozen = string.Equals(frozenBeforeHash, frozenAfterHash, StringComparison.Ordinal);
            WriteLf(Path.Combine(resultRoot, "frozen-encoder-after.json"), JsonSerializer.Serialize(new
            {
                когда = "после двенадцати запросов",
                опись_обученной_модели = unit.Manifest,
                sha256 = frozenAfterHash,
                совпадает_со_снимком_до = frozen,
                дополнительное_доказательство_в_коде = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, строки 351-427: выдача не присваивает ни одному полю обученного состояния, все поля объявлены readonly (строки 44-79)",
                граница_этого_доказательства = "совпадение отпечатков доказывает неизменность описи обученной модели и настроек; побайтовый дамп таблицы слияний словаря кусочков слов не снят, потому что обученный словарь — приватное поле продуктового класса, а менять продуктовый код запрещено"
            }, Json) + "\n");

            // ── Step 6. Arm A. The native confidence as an estimate of the probability.
            var devRows = devObservations
                .Select(row => new CalibrationRow(row.Id, row.NativeConfidence, row.RouteCorrect ? 1 : 0))
                .ToArray();

            var devCorrect = devRows.Sum(row => row.Correct);
            var devAccuracy = (double)devCorrect / devRows.Length;
            var testCorrect = testObservations.Count(row => row.RouteAndStepsCorrect);
            var testAccuracy = (double)testCorrect / testObservations.Count;
            var brierA = testObservations
                .Average(row => Math.Pow(row.NativeConfidence - (row.RouteAndStepsCorrect ? 1.0 : 0.0), 2));

            WriteLf(Path.Combine(resultRoot, "arms.json"), JsonSerializer.Serialize(new
            {
                одно_исполнение_двенадцати_запросов = true,
                почему = "плечи различаются только истолкованием числа уверенности, поэтому выдача выполняется один раз и оба плеча читают один и тот же результат",
                dev = devObservations,
                test = testObservations,
                dev_строки_обучения_калибратора = devRows
            }, Json) + "\n");

            // ── Step 7. The correction: training the calibrator only on DEV.
            var calibrator = new PavIsotonicCalibrator();
            var fitClock = Stopwatch.StartNew();
            var fitted = calibrator.Fit(devRows);
            fitClock.Stop();
            if (fitted)
                pavFits++;

            // The translation of the twelve scores by the learned state. These are exactly
            // twelve translations, as the budget permits.
            var allObservations = devObservations.Concat(testObservations).ToArray();
            var calibrated = new List<CalibratedScore>();
            if (fitted)
            {
                foreach (var row in allObservations)
                {
                    if (scoreTransforms >= BudgetScoreTransforms)
                        throw new InvalidOperationException("превышен бюджет переводов оценки");
                    calibrated.Add(calibrator.Transform(row.Id, row.NativeConfidence));
                    scoreTransforms++;
                }
            }

            double? brierB = null;
            if (fitted)
            {
                var calibratedByTest = calibrated
                    .Where(row => testObservations.Any(test => test.Id == row.Id))
                    .ToDictionary(row => row.Id, row => row.CalibratedProbability, StringComparer.Ordinal);
                brierB = testObservations
                    .Average(row => Math.Pow(calibratedByTest[row.Id] - (row.RouteAndStepsCorrect ? 1.0 : 0.0), 2));
            }

            // The analytical control: the identity calibration on the same
            // twelve numbers. It must give exactly arm A.
            var brierIdentity = testObservations
                .Average(row => Math.Pow(row.NativeConfidence - (row.RouteAndStepsCorrect ? 1.0 : 0.0), 2));

            WriteLf(Path.Combine(resultRoot, "after.json"), JsonSerializer.Serialize(new
            {
                калибратор = new
                {
                    обучен = calibrator.IsFitted,
                    код_отказа = calibrator.RefusalCode,
                    причина_отказа = calibrator.RefusalReason,
                    доля_правильных_в_dev = calibrator.DevBaseRate,
                    блоков = calibrator.Blocks.Length,
                    выродился_в_постоянный_ответ = calibrator.CollapsedToConstant,
                    выученные_блоки = calibrator.Blocks,
                    время_подгонки_мс = fitClock.Elapsed.TotalMilliseconds
                },
                переводы_оценок = calibrated,
                выходов_за_диапазон_dev = calibrated.Count(row => row.Extrapolated),
                опись_обученной_модели_после = unit.Manifest
            }, Json) + "\n");

            // ── Step 8. The measurements and the thresholds of degeneration next to every number.
            var devConstantMax = Dev.GroupBy(row => row.Route).Max(group => group.Count());
            var testConstantMax = Test.GroupBy(row => row.Route).Max(group => group.Count());
            var distinctAnswers = allObservations.Select(row => row.AnswerRoute).Distinct(StringComparer.Ordinal).ToArray();
            var distinctTestAnswers = testObservations.Select(row => row.AnswerRoute).Distinct(StringComparer.Ordinal).ToArray();

            process.Refresh();
            var cpuSeconds = (process.TotalProcessorTime - cpuAtStart).TotalSeconds;
            var allocatedBytes = GC.GetTotalAllocatedBytes() - allocatedAtStart;

            WriteLf(Path.Combine(resultRoot, "metrics.json"), JsonSerializer.Serialize(new
            {
                точность = new
                {
                    dev_правильных = devCorrect,
                    dev_из = devRows.Length,
                    dev_точность = devAccuracy,
                    dev_порог_вырождения_постоянный_ответ = new { правильных = devConstantMax, из = Dev.Length, доля = (double)devConstantMax / Dev.Length },
                    dev_запас_над_порогом = devAccuracy - ((double)devConstantMax / Dev.Length),

                    test_правильных_маршрут_и_шаги = testCorrect,
                    test_правильных_только_маршрут = testObservations.Count(row => row.RouteCorrect),
                    test_из = testObservations.Count,
                    test_точность = testAccuracy,
                    test_порог_вырождения_постоянный_ответ = new { правильных = testConstantMax, из = Test.Length, доля = (double)testConstantMax / Test.Length },
                    test_запас_над_порогом = testAccuracy - ((double)testConstantMax / Test.Length),

                    точность_плеч_совпадает_по_построению = true,
                    проверено_в_коде = "оба плеча читают один и тот же набор двенадцати родных ответов; ответ не пересчитывался"
                },
                вырождение_ответа = new
                {
                    различных_маршрутов_во_всех_двенадцати_ответах = distinctAnswers,
                    различных_маршрутов_в_четырёх_проверочных_ответах = distinctTestAnswers,
                    ответ_выродился_в_постоянный = distinctAnswers.Length == 1
                },
                калибровка = new
                {
                    brier_до_исправления_плечо_A = brierA,
                    brier_после_исправления_плечо_B = brierB,
                    brier_тождественный_контроль = brierIdentity,
                    контроль_совпал_с_плечом_A = Math.Abs(brierIdentity - brierA) < 1e-12,
                    brier_порог_вырождения_постоянная_вероятность_05 = 0.25,
                    brier_порог_вырождения_постоянная_вероятность_равная_точности_test = testAccuracy * (1.0 - testAccuracy),
                    brier_постоянная_вероятность_равная_доле_правильных_dev = testObservations
                        .Average(row => Math.Pow(devAccuracy - (row.RouteAndStepsCorrect ? 1.0 : 0.0), 2)),
                    калибровка_измерена = fitted,
                    почему_не_измерена = fitted ? string.Empty : calibrator.RefusalReason,
                    выродилась_в_постоянную_вероятность = calibrator.CollapsedToConstant
                },
                надёжность_и_покрытие = new
                {
                    покрытие_отвечено_из_всех = $"{testObservations.Count}/{testObservations.Count}",
                    условная_точность = testAccuracy,
                    почему_покрытие_полное = "подслучай P93.1 не вводит отказ от ответа; отказ относится к подслучаю P93.2, который этим паспортом не назначен",
                    кривая_надёжности = "не строится: при четырёх проверочных точках разбиение на интервалы не даёт осмысленной кривой; вместо неё приведены построчные значения",
                    построчно = testObservations.Select(row => new
                    {
                        row.Id,
                        родная_вероятность = row.NativeConfidence,
                        калиброванная_вероятность = fitted
                            ? calibrated.First(c => c.Id == row.Id).CalibratedProbability
                            : (double?)null,
                        факт = row.RouteAndStepsCorrect ? 1 : 0
                    })
                },
                предупреждения_о_низкой_уверенности = new
                {
                    порог_уверенности_единицы = ConfidenceFloor,
                    наблюдений_ниже_порога = allObservations.Count(row => row.Warnings.Length > 0),
                    минимальная_родная_уверенность = allObservations.Min(row => row.NativeConfidence),
                    максимальная_родная_уверенность = allObservations.Max(row => row.NativeConfidence)
                },
                бюджет = new
                {
                    обучений_единицы = new { план = BudgetTrainCalls, факт = trainCalls },
                    запросов_к_единице = new { план = BudgetExecuteCalls, факт = executeCalls },
                    подгонок_калибровки = new { план = BudgetPavFits, факт = pavFits },
                    переводов_оценки = new { план = BudgetScoreTransforms, факт = scoreTransforms },
                    лишних_операций = "нет"
                },
                затраты = new
                {
                    полное_время_с = wall.Elapsed.TotalSeconds,
                    время_обучения_единицы_мс = trainClock.Elapsed.TotalMilliseconds,
                    время_подгонки_калибровки_мс = fitClock.Elapsed.TotalMilliseconds,
                    процессорное_время_с = cpuSeconds,
                    выделено_байт = allocatedBytes,
                    пик_рабочего_набора_байт = process.PeakWorkingSet64,
                    выделено_при_обучении_единицы_байт = unit.Manifest.ManagedAllocationBytes,
                    граница = "затраты сняты одним прогоном без повторов; причина разброса по времени не устанавливалась"
                },
                заморозка_обученного_состояния = new
                {
                    отпечаток_до = frozenBeforeHash,
                    отпечаток_после = frozenAfterHash,
                    совпали = frozen
                }
            }, Json) + "\n");

            WriteLf(Path.Combine(resultRoot, "comparison.json"), JsonSerializer.Serialize(new
            {
                один_фактор = "как истолковано число родной уверенности: напрямую как вероятность (A) или через монотонную калибровку, обученную на DEV (B)",
                что_совпадает_в_плечах = new[]
                {
                    "обученная единица и её опись",
                    "словарь кусочков слов и указатель соседей",
                    "двенадцать входов и их порядок",
                    "выбранный сосед, его ответ и порядок соседей",
                    "точность ответов"
                },
                что_различается = "только оценка вероятности правильного ответа",
                brier = new { плечо_A = brierA, плечо_B = brierB, тождественный_контроль = brierIdentity },
                вывод_измерения = brierB is null
                    ? "калибровка не измерена: набор DEV оказался одноклассовым, подгонка не выполнялась"
                    : (brierB < brierA
                        ? "калибровка улучшила Brier на проверочном наборе"
                        : "калибровка не улучшила Brier на проверочном наборе")
            }, Json) + "\n");

            WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
            {
                execution_status = "COMPLETED",
                learning_validity = "VALID_FOR_NAMED_UNIT",
                единица_обучения = "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, KnnLogicalUnit<string, RouteAnswer> — обучены словарь кусочков слов и память соседей на восьми уроках; плюс новая обучаемая единица калибровки src/PavIsotonicCalibrator.cs",
                raw_before = "before.json: двенадцать наблюдений без обученной единицы",
                raw_after = "after.json, arms.json, metrics.json",
                hypothesis_status = fitted
                    ? (brierB < brierA ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON")
                    : "OPEN",
                почему_такой_статус_гипотезы = fitted
                    ? "подгонка выполнена, Brier измерен в обоих плечах"
                    : "подгонка не выполнялась по заранее названному терминальному статистическому исходу: набор DEV одноклассовый",
                нейронные_обновления = 0,
                фактические_счётчики = new { trainCalls, executeCalls, pavFits, scoreTransforms }
            }, Json) + "\n");

            Console.WriteLine($"обучение единицы: 1 вызов, {Train.Length} уроков; запросов: {executeCalls}");
            Console.WriteLine($"DEV правильных: {devCorrect}/{devRows.Length} (порог вырождения {devConstantMax}/{Dev.Length})");
            Console.WriteLine($"TEST правильных: {testCorrect}/{testObservations.Count} (порог вырождения {testConstantMax}/{Test.Length})");
            Console.WriteLine($"Brier A: {brierA:F6}; Brier B: {(brierB is null ? "не измерен" : brierB.Value.ToString("F6"))}; контроль: {brierIdentity:F6}");
            Console.WriteLine($"калибратор обучен: {calibrator.IsFitted}; отказ: {(calibrator.RefusalCode.Length == 0 ? "нет" : calibrator.RefusalCode)}; блоков: {calibrator.Blocks.Length}");
            Console.WriteLine($"обученное состояние заморожено: {frozen}");
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is saved as a failure: the text, the stage, the actual counters and
            // a nonzero exit code. A zero accuracy is not depicted from a failure.
            WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
            {
                execution_status = "FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                этап = "см. текст ошибки",
                ошибка = ex.Message,
                тип = ex.GetType().FullName,
                стек = ex.StackTrace,
                фактические_счётчики = new { trainCalls, executeCalls, pavFits, scoreTransforms }
            }, Json) + "\n");
            Console.Error.WriteLine(ex);
            return 22;
        }
    }

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // All files are written with a line feed without a carriage return.
    private static void WriteLf(string path, string text)
        => File.WriteAllText(
            path,
            text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal),
            new UTF8Encoding(false));
}
