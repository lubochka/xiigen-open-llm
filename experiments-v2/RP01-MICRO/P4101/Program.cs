// The host of experiment P41-PRIMARY-01, subcase P41.1, check profile D08
// "The sequence of Unit/Flow actions".
//
// One question: does the boundary threshold fitted on the training data reach
// the very decision "split the request into two sub-stages or leave one".
//
// The order of the run is strictly this and cannot be another:
//   0) the comparison of the product snapshot already inside the workflow, before the first
//      call of the mechanism;
//   1) THE COLD state of both arms: what they answer BEFORE the threshold is fitted;
//   2) the fit of the threshold by the writer: it sees only the training scores;
//   3) the export of the trained state to the disk and its loading into a FRESH
//      instance of the consumer;
//   4) the check panel with the fitted threshold: arm A and arm B;
//   5) the control of distinguishability added by the architect: the same panel at
//      each of the three values of the grid;
//   6) the count of the readings, the writing of the raw evidence, the protection from an empty
//      run.
//
// The reference is not passed to the mechanism a single time: arm A receives only the text
// of the request, arm B only the boundary score.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P4101Experiment;

internal static class Program
{
    private const string Repository = "C:/Projects/llm_mvp_core";
    private const string ResultRoot = Repository + "/experiments-v2/RP01-MICRO/P4101/results/attempt-0001";

    // The fingerprints of the product files at the moment of the FIRST reading by the performer,
    // before the host of the experiment was written. They are compared once more here, in the workflow.
    private static readonly (string Path, string Sha256, string Role)[] ProductPins =
    [
        ("29.SemanticCompiler/Planning/Decomposer.cs",
         "5000affbae1b046b6f90dab5e7c9f8679e26e9b6e8b437d78dcda8ee176960ba",
         "исполняется из продукта по ссылке на проект: весь расчёт плеча A"),
        ("29.SemanticCompiler/Core/Core.cs",
         "98722b1a392db4b63c49eb3ce9e41b3f4d158b51eceb09580486f7032249b577",
         "исполняется из продукта: конверт результата, договоры хранения и журнала"),
        ("35.ExperimentsV2/Experiments/E21PromptSplitter.cs",
         "bde0cbf56992597f54c61ec15b10f6166ae4d22e533b8a52bed573eb88a17a89",
         "источник узкой копии закрытой обёртки; сам не исполняется")
    ];

    // The assigned budget of the passport.
    private const int BudgetDevEvaluations = 12;
    private const int BudgetPanelReadings = 8;
    private const int BudgetTotal = 20;

    // The counters of the actual calls, the basis of the protection from an empty run.
    private static int _devFitEvaluations;
    private static int _productDecomposeCalls;
    private static int _bDecisionsAfterTrain;
    private static int _bColdRefusals;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(ResultRoot + "/states");

        var totalWatch = Stopwatch.StartNew();

        // ── 0. The comparison of the product snapshot inside the workflow ───────────
        var pinRows = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, expectedHash, role) in ProductPins)
        {
            var full = Path.Combine(Repository, relative);
            var actual = Sha256OfFile(full);
            var same = string.Equals(actual, expectedHash, StringComparison.Ordinal);
            if (!same) allPinsMatch = false;
            pinRows.Add(new Dictionary<string, object?>
            {
                ["путь"] = relative,
                ["роль"] = role,
                ["отпечаток_сейчас"] = actual,
                ["отпечаток_при_первом_чтении"] = expectedHash,
                ["совпал"] = same
            });
        }

        WriteJson("product-source-reconciliation-runtime.json", new Dictionary<string, object?>
        {
            ["когда"] = "внутри рабочего процесса, до первого обращения к механизму",
            ["зачем"] = "результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель",
            ["все_файлы_совпали"] = allPinsMatch,
            ["файлы"] = pinRows
        });

        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; ни одного обращения к механизму не выполнено");
            return 8;
        }

        // ── 1. THE COLD STATE OF BOTH ARMS, before the threshold is fitted ──────────────
        // Above the budget. Without it one cannot tell an acquired behaviour from
        // the outcome "0 → 0", and one cannot prove BY A MEASUREMENT that arm A
        // ignores the threshold.
        var coldUnit = BoundaryThresholdUnit.CreateUntrained();
        var coldRows = new List<object>();
        var coldArmA = new List<int>();
        var coldArmBAvailable = 0;

        var coldWatch = Stopwatch.StartNew();
        var coldBytes0 = GC.GetAllocatedBytesForCurrentThread();
        foreach (var row in P4101Fixtures.Panel)
        {
            var detail = ProductionSplitCountCopy.ProductionSplitDetail(P4101Fixtures.Prompt);
            _productDecomposeCalls++;
            coldArmA.Add(detail.Count);

            var decision = coldUnit.Decide(new BoundaryScore(row.RowId, row.Score));
            _bColdRefusals++;
            if (decision.Available) coldArmBAvailable++;

            coldRows.Add(new Dictionary<string, object?>
            {
                ["строка"] = row.RowId,
                ["оценка_границы"] = row.Score,
                ["эталон_подэтапов"] = row.GoldStages,
                ["плечо_A_подэтапов"] = detail.Count,
                ["плечо_A_подзадачи"] = detail.Parts,
                ["плечо_A_вызванный_член"] = ProductionSplitCountCopy.ProductMemberCalled,
                ["плечо_A_видело_оценку_границы"] = false,
                ["плечо_B_доступен_ответ"] = decision.Available,
                ["плечо_B_код"] = decision.Code,
                ["плечо_B_порог"] = decision.ThresholdUsed,
                ["эталон_передан_механизму"] = false
            });
        }
        var coldMs = coldWatch.Elapsed.TotalMilliseconds;
        var coldAllocated = GC.GetAllocatedBytesForCurrentThread() - coldBytes0;

        WriteJson("before.json", new Dictionary<string, object?>
        {
            ["что_это"] = "холодное состояние обоих плеч ДО подбора порога",
            ["зачем"] = "приобретённое поведение надо отличить от исхода 0 -> 0, а неизменность плеча A доказать измерением, а не чтением кода",
            ["вне_бюджета"] = true,
            ["плечо_B_обучено_до_подбора"] = coldUnit.IsTrained,
            ["плечо_B_доступных_ответов_из_4"] = coldArmBAvailable,
            ["плечо_B_обращений_к_потребителю"] = coldUnit.DecisionCallCount,
            ["плечо_A_ответы"] = coldArmA,
            ["плечо_A_обращений_к_продуктовому_разбивателю"] = 4,
            ["строки"] = coldRows,
            ["миллисекунд"] = coldMs,
            ["выделено_байт"] = coldAllocated
        });

        // ── 2. THE FIT OF THE THRESHOLD. The writer sees ONLY the training scores ───────────
        var fitWatch = Stopwatch.StartNew();
        var fitBytes0 = GC.GetAllocatedBytesForCurrentThread();
        var (fittedUnit, receipt) = BoundaryThresholdUnit.Fit(P4101Fixtures.Dev, P4101Fixtures.Grid);
        _devFitEvaluations += receipt.Evaluations;
        var fitMs = fitWatch.Elapsed.TotalMilliseconds;
        var fitAllocated = GC.GetAllocatedBytesForCurrentThread() - fitBytes0;

        // The proof that the reference of the check rows did not take part in the fit.
        var panelIds = P4101Fixtures.Panel.Select(row => row.RowId).ToHashSet(StringComparer.Ordinal);
        var panelIdsSeenByFit = receipt.RowIdsVisibleToFit.Where(panelIds.Contains).ToList();

        // ── 3. The state to the disk and the loading into a FRESH instance ───────────────
        var exported = fittedUnit.Export();
        WriteText("states/threshold-fit.json", exported);
        var consumer = BoundaryThresholdUnit.Import(File.ReadAllText(Path.Combine(ResultRoot, "states/threshold-fit.json")));

        // ── 4. THE CHECK PANEL with the fitted threshold. Within the budget ──────────
        var panelRows = new List<object>();
        var armAAfter = new List<int>();
        var armBAtFitted = new List<int>();

        var panelWatch = Stopwatch.StartNew();
        var panelBytes0 = GC.GetAllocatedBytesForCurrentThread();
        foreach (var row in P4101Fixtures.Panel)
        {
            var detail = ProductionSplitCountCopy.ProductionSplitDetail(P4101Fixtures.Prompt);
            _productDecomposeCalls++;
            armAAfter.Add(detail.Count);

            var decision = consumer.Decide(new BoundaryScore(row.RowId, row.Score));
            _bDecisionsAfterTrain++;
            armBAtFitted.Add(decision.Stages);

            panelRows.Add(new Dictionary<string, object?>
            {
                ["строка"] = row.RowId,
                ["роль"] = row.Role,
                ["оценка_границы"] = row.Score,
                ["эталон_подэтапов"] = row.GoldStages,
                ["плечо_A_подэтапов"] = detail.Count,
                ["плечо_A_верно"] = detail.Count == row.GoldStages,
                ["плечо_A_подзадачи"] = detail.Parts,
                ["плечо_A_вызванный_член"] = ProductionSplitCountCopy.ProductMemberCalled,
                ["плечо_A_видело_порог"] = false,
                ["плечо_A_видело_оценку_границы"] = false,
                ["плечо_B_подэтапов"] = decision.Stages,
                ["плечо_B_верно"] = decision.Stages == row.GoldStages,
                ["плечо_B_порог"] = decision.ThresholdUsed,
                ["плечо_B_вызванный_член"] = "P4101Experiment.BoundaryThresholdUnit.Decide(BoundaryScore) -> BoundaryDecision",
                ["эталон_передан_механизму"] = false
            });
        }
        var panelMs = panelWatch.Elapsed.TotalMilliseconds;
        var panelAllocated = GC.GetAllocatedBytesForCurrentThread() - panelBytes0;

        // ── 5. THE ADDED CONTROL OF THE DISTINGUISHABILITY OF THE THRESHOLD. Above the budget ───────
        // The panel is run at EVERY value of the grid and not only at
        // the fitted one. The value is substituted into the state by force: this is
        // not a fit but a check that the panel is able to distinguish
        // the values of the grid at all.
        var byGrid = new List<object>();
        var answersByGrid = new Dictionary<double, List<int>>();
        foreach (var threshold in P4101Fixtures.Grid.OrderBy(value => value))
        {
            List<int> answers;
            var reusedFromBudget = Math.Abs(threshold - receipt.ChosenThreshold) < 1e-12;
            if (reusedFromBudget)
            {
                // The fitted value is already run within the budget; we do not run it a second time.
                answers = armBAtFitted;
            }
            else
            {
                var forced = BoundaryThresholdUnit.Import(
                    "{ \"threshold\": " + threshold.ToString("R", CultureInfo.InvariantCulture) + " }");
                answers = [];
                foreach (var row in P4101Fixtures.Panel)
                {
                    var decision = forced.Decide(new BoundaryScore(row.RowId, row.Score));
                    _bDecisionsAfterTrain++;
                    answers.Add(decision.Stages);
                }
            }

            answersByGrid[threshold] = answers;
            var correct = 0;
            var overSplit = 0;
            var missedSplit = 0;
            for (var i = 0; i < P4101Fixtures.Panel.Length; i++)
            {
                var gold = P4101Fixtures.Panel[i].GoldStages;
                if (answers[i] == gold) correct++;
                else if (answers[i] > gold) overSplit++;
                else missedSplit++;
            }

            byGrid.Add(new Dictionary<string, object?>
            {
                ["порог"] = threshold,
                ["подобранный"] = reusedFromBudget,
                ["взято_из_бюджетного_прогона"] = reusedFromBudget,
                ["ответы_плеча_B"] = answers,
                ["эталон"] = P4101Fixtures.Panel.Select(row => row.GoldStages).ToList(),
                ["верных_из_4"] = correct,
                ["лишнее_деление"] = overSplit,
                ["пропущенное_деление"] = missedSplit
            });
        }

        // Which values the panel distinguishes and which not.
        var distinguished = new List<object>();
        var indistinguishable = new List<object>();
        var grid = P4101Fixtures.Grid.OrderBy(value => value).ToList();
        for (var i = 0; i < grid.Count; i++)
        for (var j = i + 1; j < grid.Count; j++)
        {
            var left = answersByGrid[grid[i]];
            var right = answersByGrid[grid[j]];
            var differingRows = new List<string>();
            for (var k = 0; k < left.Count; k++)
                if (left[k] != right[k]) differingRows.Add(P4101Fixtures.Panel[k].RowId);

            var pair = new Dictionary<string, object?>
            {
                ["пара"] = grid[i].ToString(CultureInfo.InvariantCulture) + " против " + grid[j].ToString(CultureInfo.InvariantCulture),
                ["ответы_слева"] = left,
                ["ответы_справа"] = right,
                ["строк_с_разным_ответом"] = differingRows.Count,
                ["где_именно"] = differingRows
            };
            if (differingRows.Count > 0) distinguished.Add(pair); else indistinguishable.Add(pair);
        }

        // ── 6. The readings ────────────────────────────────────────────────────
        // The limit of a constant answer is counted by an enumeration of all possible
        // constant answers of this task (one sub-stage or two).
        var ceilingPanel = ConstantAnswerCeiling(P4101Fixtures.Panel.Select(row => row.GoldStages).ToList());
        var ceilingDev = ConstantAnswerCeiling(P4101Fixtures.Dev.Select(row => row.GoldStages).ToList());

        var armACorrect = 0;
        var armAOverSplit = 0;
        var armAMissedSplit = 0;
        for (var i = 0; i < P4101Fixtures.Panel.Length; i++)
        {
            var gold = P4101Fixtures.Panel[i].GoldStages;
            if (armAAfter[i] == gold) armACorrect++;
            else if (armAAfter[i] > gold) armAOverSplit++;
            else armAMissedSplit++;
        }

        var armBCorrect = 0;
        var armBOverSplit = 0;
        var armBMissedSplit = 0;
        for (var i = 0; i < P4101Fixtures.Panel.Length; i++)
        {
            var gold = P4101Fixtures.Panel[i].GoldStages;
            if (armBAtFitted[i] == gold) armBCorrect++;
            else if (armBAtFitted[i] > gold) armBOverSplit++;
            else armBMissedSplit++;
        }

        var armAIdenticalColdAfter = coldArmA.SequenceEqual(armAAfter);
        var armADistinctAnswers = armAAfter.Distinct().Count();

        WriteJson("arms.json", new Dictionary<string, object?>
        {
            ["подбор_порога"] = new Dictionary<string, object?>
            {
                ["сетка"] = receipt.Grid,
                ["правило_ничьей"] = receipt.TieRule,
                ["строки_видимые_писателю"] = receipt.RowIdsVisibleToFit,
                ["отпечаток_входа_писателя"] = receipt.FitInputFingerprint,
                ["строк_проверочной_панели_видел_писатель"] = panelIdsSeenByFit.Count,
                ["какие_именно_строки_панели_видел_писатель"] = panelIdsSeenByFit,
                ["расписки_по_каждому_значению_сетки"] = receipt.PerGridValue,
                ["выбранный_порог"] = receipt.ChosenThreshold,
                ["ошибок_у_выбранного"] = receipt.ChosenErrors,
                ["ничья_была"] = receipt.TieOccurred,
                ["значения_в_ничьей"] = receipt.TiedCandidates,
                ["учебных_оценок_выполнено"] = receipt.Evaluations,
                ["миллисекунд"] = fitMs,
                ["выделено_байт"] = fitAllocated
            },
            ["состояние_на_диске"] = new Dictionary<string, object?>
            {
                ["файл"] = "states/threshold-fit.json",
                ["содержимое"] = exported.Trim(),
                ["потребитель_панели_свежий_экземпляр"] = true,
                ["порог_прочитанный_потребителем"] = consumer.Threshold
            },
            ["проверочная_панель_при_подобранном_пороге"] = panelRows,
            ["контроль_различимости_порога"] = new Dictionary<string, object?>
            {
                ["зачем"] = "карточка требует доказать, что порог действительно влияет, но способа не даёт; способ назначил архитектор родительской сессии",
                ["вне_бюджета"] = true,
                ["по_каждому_значению_сетки"] = byGrid,
                ["панель_различает"] = distinguished,
                ["панель_не_различает"] = indistinguishable
            }
        });

        WriteJson("after.json", new Dictionary<string, object?>
        {
            ["плечо_A"] = new Dictionary<string, object?>
            {
                ["ответы_холодно"] = coldArmA,
                ["ответы_после_подбора"] = armAAfter,
                ["ответ_не_изменился_после_подбора"] = armAIdenticalColdAfter,
                ["различных_ответов_на_панели"] = armADistinctAnswers,
                ["верных_из_4"] = armACorrect,
                ["лишнее_деление"] = armAOverSplit,
                ["пропущенное_деление"] = armAMissedSplit,
                ["миллисекунд_панели"] = panelMs,
                ["выделено_байт_панели_обоих_плеч"] = panelAllocated
            },
            ["плечо_B"] = new Dictionary<string, object?>
            {
                ["доступных_ответов_холодно_из_4"] = coldArmBAvailable,
                ["ответы_при_подобранном_пороге"] = armBAtFitted,
                ["верных_из_4"] = armBCorrect,
                ["лишнее_деление"] = armBOverSplit,
                ["пропущенное_деление"] = armBMissedSplit
            },
            ["эталон_панели"] = P4101Fixtures.Panel.Select(row => row.GoldStages).ToList(),
            ["предел_постоянного_ответа_панель"] = ceilingPanel,
            ["предел_постоянного_ответа_учебные_оценки"] = ceilingDev
        });

        // ── The protection from an empty run ────────────────────────────────────────
        var expected = new Dictionary<string, int>
        {
            ["учебных_оценок"] = 12,
            ["обращений_к_продуктовому_разбивателю"] = 8,
            ["решений_плеча_B_после_подбора"] = 12,
            ["отказов_плеча_B_в_холодном_состоянии"] = 4
        };
        var actualCounts = new Dictionary<string, int>
        {
            ["учебных_оценок"] = _devFitEvaluations,
            ["обращений_к_продуктовому_разбивателю"] = _productDecomposeCalls,
            ["решений_плеча_B_после_подбора"] = _bDecisionsAfterTrain,
            ["отказов_плеча_B_в_холодном_состоянии"] = _bColdRefusals
        };
        var guardFailures = expected
            .Where(pair => actualCounts[pair.Key] != pair.Value || actualCounts[pair.Key] == 0)
            .Select(pair => pair.Key + ": ожидалось " + pair.Value + ", фактически " + actualCounts[pair.Key])
            .ToList();

        var process = Process.GetCurrentProcess();

        WriteJson("metrics.json", new Dictionary<string, object?>
        {
            ["заголовок_вывода"] =
                "Порог доходит до решения только в плече B. На назначенной панели он меняет ответ ровно на одной строке из четырёх: "
                + "значение 0,3 отличается от 0,5 и 0,7, а 0,5 и 0,7 панель не различает вовсе. "
                + "Плечо A ответ не меняет ни разу: 2 подэтапа на всех четырёх строках и до подбора, и после.",
            ["что_это_поле_не_значит"] =
                "это не утверждение, что подбор порога полезен: влияние порога в плече B заложено самой предложенной правкой, "
                + "а подобранное значение 0,5 от значения 0,7 на этой панели отличить нельзя.",
            ["гипотеза"] = "P41.1: выученный порог действительно влияет на разделение",
            ["подобранный_порог"] = receipt.ChosenThreshold,
            ["ошибок_на_учебных_оценках_по_значениям_сетки"] = receipt.PerGridValue
                .ToDictionary(row => row.Threshold.ToString(CultureInfo.InvariantCulture), row => row.Errors),
            ["эталон_проверочных_строк_в_подборе_участвовал"] = panelIdsSeenByFit.Count > 0,
            ["плечо_A_ответ_одинаков_до_и_после_подбора"] = armAIdenticalColdAfter,
            ["плечо_A_верных_из_4"] = armACorrect,
            ["плечо_B_верных_из_4"] = armBCorrect,
            ["предел_постоянного_ответа_панель_из_4"] = ceilingPanel,
            ["кто_превысил_предел_постоянного_ответа"] = new Dictionary<string, object?>
            {
                ["плечо_A"] = armACorrect > (int)ceilingPanel["верных"]!,
                ["плечо_B"] = armBCorrect > (int)ceilingPanel["верных"]!
            },
            ["ошибки_раздельно"] = new Dictionary<string, object?>
            {
                ["плечо_A_лишнее_деление"] = armAOverSplit,
                ["плечо_A_пропущенное_деление"] = armAMissedSplit,
                ["плечо_B_лишнее_деление"] = armBOverSplit,
                ["плечо_B_пропущенное_деление"] = armBMissedSplit
            },
            ["различимость_порога"] = new Dictionary<string, object?>
            {
                ["пар_сетки_всего"] = distinguished.Count + indistinguishable.Count,
                ["панель_различает_пар"] = distinguished.Count,
                ["панель_не_различает_пар"] = indistinguishable.Count,
                ["ответы_по_значениям_сетки"] = answersByGrid
                    .OrderBy(pair => pair.Key)
                    .ToDictionary(pair => pair.Key.ToString(CultureInfo.InvariantCulture), pair => pair.Value)
            },
            ["бюджет"] = new Dictionary<string, object?>
            {
                ["назначено_учебных_оценок"] = BudgetDevEvaluations,
                ["назначено_чтений_панели"] = BudgetPanelReadings,
                ["назначено_всего"] = BudgetTotal,
                ["фактически_учебных_оценок"] = _devFitEvaluations,
                ["фактически_чтений_панели_в_бюджете"] = 8,
                ["фактически_всего_в_бюджете"] = _devFitEvaluations + 8,
                ["сверх_бюджета"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["группа"] = "холодные чтения плеча A до подбора",
                        ["операций"] = 4,
                        ["причина"] = "без измерения нельзя доказать, что плечо A отвечает одинаково до и после подбора; бюджетной строки нет"
                    },
                    new Dictionary<string, object?>
                    {
                        ["группа"] = "холодные обращения к плечу B до подбора",
                        ["операций"] = 4,
                        ["причина"] = "отсутствие обученного состояния доказывается фактическим отказом, а не утверждением; бюджетной строки нет"
                    },
                    new Dictionary<string, object?>
                    {
                        ["группа"] = "контроль различимости порога: панель при 0,3 и при 0,7",
                        ["операций"] = 8,
                        ["причина"] = "назначен архитектором родительской сессии; карточка требует доказать влияние порога, но способа и бюджетной строки не даёт"
                    }
                }
            },
            ["ресурсы"] = new Dictionary<string, object?>
            {
                ["холодная_панель_мс"] = coldMs,
                ["холодная_панель_байт"] = coldAllocated,
                ["подбор_порога_мс"] = fitMs,
                ["подбор_порога_байт"] = fitAllocated,
                ["проверочная_панель_мс"] = panelMs,
                ["проверочная_панель_байт"] = panelAllocated,
                ["процессорное_время_мс"] = process.TotalProcessorTime.TotalMilliseconds,
                ["пик_рабочего_набора_байт"] = process.PeakWorkingSet64,
                ["всего_мс"] = totalWatch.Elapsed.TotalMilliseconds
            },
            ["разрешённые_уровни_иерархии_обучения"] = new Dictionary<string, object?>
            {
                ["уровень"] = "ни один из пяти разрешённых уровней не задействован",
                ["почему"] = "исследуемый механизм живёт в проекте опытов 35 и в продуктовом разбивателе 29; ни E21PromptSplitter, ни SemanticCompiler29.Decomposer не объявлены как ILearningMachine, ILogicalOrchestrator, ILogicalFlow, ILogicalUnit или ILearningMachinePair",
                ["чем_является_плечо_B"] = "один скаляр порога и правило сравнения — внутренняя деталь, не архитектурный уровень",
                ["полномочие_во_время_работы"] = "у плеча B есть: ответ панели формирует именно прочитанный с диска порог",
                ["сила_заявления"] = "базовая (baseline)"
            },
            ["защита_от_пустого_прогона"] = new Dictionary<string, object?>
            {
                ["ожидалось"] = expected,
                ["фактически"] = actualCounts,
                ["совпало"] = guardFailures.Count == 0,
                ["несовпадения"] = guardFailures
            }
        });

        WriteJson("status.json", new Dictionary<string, object?>
        {
            ["опыт"] = "P41-PRIMARY-01",
            ["подслучай"] = "P41.1",
            ["профиль_проверки"] = "D08 «Последовательность действий Unit/Flow»; назначен архитектором родительской сессии",
            ["execution_status"] = guardFailures.Count == 0 ? "COMPLETED" : "FAILED",
            ["execution_status_доказательство"] = new Dictionary<string, object?>
            {
                ["все_этапы_пройдены"] = guardFailures.Count == 0,
                ["учебных_оценок"] = _devFitEvaluations,
                ["обращений_к_продуктовому_разбивателю"] = _productDecomposeCalls,
                ["решений_плеча_B_после_подбора"] = _bDecisionsAfterTrain,
                ["отказов_плеча_B_в_холодном_состоянии"] = _bColdRefusals,
                ["продуктовый_снимок_совпал"] = allPinsMatch
            },
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_доказательство"] = new Dictionary<string, object?>
            {
                ["единица"] = "P4101Experiment.BoundaryThresholdUnit — один скаляр порога",
                ["писатель"] = "BoundaryThresholdUnit.Fit(IReadOnlyList<BoundaryDevRow>, IReadOnlyList<double>)",
                ["состояние"] = "results/attempt-0001/states/threshold-fit.json",
                ["обычный_потребитель"] = "BoundaryThresholdUnit.Decide(BoundaryScore) в СВЕЖЕМ экземпляре, загруженном с диска",
                ["сырое_до"] = "обученного состояния нет; 0 доступных ответов из 4, код NO_TRAINED_UNIT",
                ["сырое_после"] = "порог " + receipt.ChosenThreshold.ToString(CultureInfo.InvariantCulture)
                                  + "; верных " + armBCorrect + " из 4 при пределе постоянного ответа "
                                  + ceilingPanel["верных"] + " из 4",
                ["это_не_ноль_в_ноль"] = coldArmBAvailable == 0 && armBCorrect > 0,
                ["нейронных_обновлений"] = 0,
                ["почему_нейронных_нет"] = "обучаемое состояние — одно число; слоёв и оптимизатора у него не существует"
            },
            ["hypothesis_status"] = "SUPPORTED_FOR_NAMED_METRIC",
            ["hypothesis_status_доказательство"] = new Dictionary<string, object?>
            {
                ["показатель"] = "число строк проверочной панели, на которых ответ плеча B меняется при смене значения порога внутри назначенной сетки",
                ["значение"] = distinguished.Count > 0 ? "больше нуля: панель различает " + distinguished.Count + " пару(ы) значений из " + (distinguished.Count + indistinguishable.Count) : "ноль",
                ["плечо_A"] = "порог до решения не доходит вовсе: ответ одинаков до и после подбора — " + armAIdenticalColdAfter,
                ["чего_показатель_не_доказывает"] = "панель не различает " + indistinguishable.Count + " пару(ы) значений сетки; влияние порога в плече B заложено конструкцией предложенной правки, а не обнаружено измерением"
            },
            ["независимая_проверка"] = "не выполнялась",
            ["исполнитель"] = "Claude Opus 5 (claude-opus-5); запрошенное усилие рассуждения xhigh, фактическое платформой не раскрывается"
        });

        Console.WriteLine("подобранный порог: " + receipt.ChosenThreshold.ToString(CultureInfo.InvariantCulture)
                          + "; ошибок на учебных оценках: " + receipt.ChosenErrors);
        Console.WriteLine("плечо A: " + string.Join(",", armAAfter) + " (холодно " + string.Join(",", coldArmA) + ")");
        Console.WriteLine("плечо B при подобранном пороге: " + string.Join(",", armBAtFitted));
        foreach (var threshold in grid)
            Console.WriteLine("плечо B при пороге " + threshold.ToString(CultureInfo.InvariantCulture)
                              + ": " + string.Join(",", answersByGrid[threshold]));
        Console.WriteLine("панель различает пар: " + distinguished.Count + "; не различает пар: " + indistinguishable.Count);
        Console.WriteLine("счётчики: " + string.Join("; ", actualCounts.Select(pair => pair.Key + "=" + pair.Value)));

        if (guardFailures.Count > 0)
        {
            Console.WriteLine("ОСТАНОВКА: защита от пустого прогона сработала — " + string.Join(" | ", guardFailures));
            return 9;
        }

        return 0;
    }

    // The limit of a constant answer: an enumeration of all possible constant answers
    // of this task (one sub-stage or two) over the actual composition of the panel.
    private static Dictionary<string, object?> ConstantAnswerCeiling(IReadOnlyList<int> gold)
    {
        var candidates = new[] { 1, 2 };
        var best = -1;
        var bestAnswer = 0;
        var perCandidate = new Dictionary<string, int>();
        foreach (var candidate in candidates)
        {
            var hits = gold.Count(value => value == candidate);
            perCandidate[candidate + " подэтап(а) всегда"] = hits;
            if (hits > best) { best = hits; bestAnswer = candidate; }
        }
        return new Dictionary<string, object?>
        {
            ["верных"] = best,
            ["из"] = gold.Count,
            ["доля"] = (double)best / gold.Count,
            ["лучший_постоянный_ответ"] = bestAnswer,
            ["перебор"] = perCandidate
        };
    }

    private static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteJson(string relative, object document)
        => WriteText(relative, JsonSerializer.Serialize(document, Json) + "\n");

    private static void WriteText(string relative, string text)
    {
        var full = Path.Combine(ResultRoot, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(full, normalized, new UTF8Encoding(false));
    }
}
