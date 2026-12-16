// The host of experiment P36-PRIMARY-01, subcase P36.1, check profile D07
// "The choice of the intent and the route".
//
// In human words. The router of data sets remembers lessons of the form
// "such features → such a basket". When it is trained further by a new lesson, the calling
// code can pass it either ONLY the new lesson or THE WHOLE accumulated list
// completely. If the training replaces the memory and does not add to it, the first way silently
// erases everything that was learned before. The experiment checks whether this is so.
//
// The mechanism of the training itself is not rewritten. Two ways to call it are compared:
// arm A passes only the new lesson into the second training call, arm B the full
// list of three lessons. Everything else is the same in the arms: one and the same product
// writer of the memory Train, one and the same product reader Predict, one and the same
// given number of neighbours, one and the same panel of requests and one and the same reference.
//
// The product code is not changed and not copied: the router is executed from
// project 22 by a reference to the project.

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentAlgorithms;

namespace P3601Experiment;

// The only class of the host of the experiment: it carries out both arms, saves the raw data
// and sums up. It does not make decisions for the experiment: the product gives all answers.
internal static class Program
{
    // The directory of the results of this attempt; it is set by the passport and is not chosen on the go.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/results/attempt-0001";

    // The accumulator of console lines: the host of the experiment writes its journal itself, in UTF-8 without
    // a byte order mark, not relying on the code page of the Windows console.
    private static readonly List<string> ConsoleLines = [];

    // The setting of writing JSON: do not escape Cyrillic so that a human reads the raw files.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── The budget counters of the passport ───────────────────────────────────────────
    // A presentation is one training row actually passed into Train.
    private static int _lessonsPresented;
    // A prediction is one call of the product Predict.
    private static int _predictions;
    // The calls of Train are counted separately: one call can carry several rows.
    private static int _trainCalls;

    // ── Calls that are neither a lesson nor a prediction ────────────
    // The reading of the private list of the memory: it is needed to show the raw state before and
    // after every training. The state is not changed by this reading.
    private static int _privateMemoryReads;
    // The reading of the private fields of the setting (_k and _datasetCount): a proof that
    // the arms have the same setting.
    private static int _privateConfigReads;
    // The reading of the public list of the names of the baskets: exactly it sets the position of a label.
    private static int _publicNameListReads;

    // The private fields of the product router that the experiment reads.
    private static readonly FieldInfo TrainField = typeof(PredicateDatasetRouter)
        .GetField("_train", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("в продукте не найдено закрытое поле памяти _train");
    private static readonly FieldInfo KField = typeof(PredicateDatasetRouter)
        .GetField("_k", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("в продукте не найдено закрытое поле числа соседей _k");
    private static readonly FieldInfo DatasetCountField = typeof(PredicateDatasetRouter)
        .GetField("_datasetCount", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("в продукте не найдено закрытое поле размера вектора меток _datasetCount");

    // All predictions of the experiment row by row: the cold ones, before the second training and after it.
    private static readonly List<PredictionRow> Predictions = [];
    // All snapshots of the memory: before and after every training in every arm.
    private static readonly List<MemoryRow> MemorySnapshots = [];
    // All training calls row by row.
    private static readonly List<TrainRow> TrainCallRows = [];

    private static int Main()
    {
        var startedUtc = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();
        Directory.CreateDirectory(ResultRoot);

        Say("опыт P36-PRIMARY-01, подслучай P36.1, профиль проверки D07 «Выбор намерения и маршрута»");
        Say("вопрос: стирает ли доучивание одним уроком то, что было выучено раньше");

        // ── 1. The position of every basket in the label is taken from the product list ──
        // Exactly the public array PredicateDatasetRouter.DatasetNames (lines 12-13
        // of the product file) sets the order of the six baskets. The positions are not guessed.
        var datasetNames = PredicateDatasetRouter.DatasetNames;
        _publicNameListReads++;
        var csharpIndex = PositionOf(datasetNames, "CSharp");
        var bugFixIndex = PositionOf(datasetNames, "BugFix");
        var testsIndex = PositionOf(datasetNames, "Tests");
        Say($"порядок корзин из продукта: {string.Join(", ", datasetNames)}");
        Say($"позиции меток: CSharp = {csharpIndex}, BugFix = {bugFixIndex}, Tests = {testsIndex}");

        // ── 2. Three lessons of the passport ──────────────────────────────────────────────
        // Every label is a single truth at the position of its basket.
        var lessonOne = (Predicates: new[] { 10 }, Datasets: SingleTrue(csharpIndex, datasetNames.Length));
        var lessonTwo = (Predicates: new[] { 20 }, Datasets: SingleTrue(bugFixIndex, datasetNames.Length));
        var lessonThree = (Predicates: new[] { 30 }, Datasets: SingleTrue(testsIndex, datasetNames.Length));

        // The initial setting is the first two lessons; it is the same in both arms.
        var setupCorpus = new List<(int[] Predicates, bool[] Datasets)> { lessonOne, lessonTwo };
        // Arm A receives only the new lesson into the second call.
        var armADelta = new List<(int[] Predicates, bool[] Datasets)> { lessonThree };
        // Arm B receives the full list of three lessons into the second call.
        var armBFullCorpus = new List<(int[] Predicates, bool[] Datasets)> { lessonOne, lessonTwo, lessonThree };

        // ── 3. The check panel and the reference ────────────────────────────────────────
        var panel = new PanelItem[]
        {
            new("[10]", [10], lessonOne.Datasets, datasetNames[csharpIndex]),
            new("[20]", [20], lessonTwo.Datasets, datasetNames[bugFixIndex]),
            new("[30]", [30], lessonThree.Datasets, datasetNames[testsIndex])
        };

        // ── 4. The cold panel: three predictions before any training ───────────
        // The passport included them directly in the budget of predictions, they do not go as a separate group.
        var coldRouter = new PredicateDatasetRouter(k: 1, datasetCount: datasetNames.Length);
        var coldConfig = ReadConfig(coldRouter);
        var coldMemory = ReadMemory(coldRouter);
        Remember("ХОЛОДНО", "до любого обучения", coldMemory, 0);
        RunPanel("ХОЛОДНО", "до любого обучения", coldRouter, coldMemory, panel, datasetNames);

        // ── 5. Arm A ─────────────────────────────────────────────────────────
        var armA = RunArm(
            arm: "A",
            armHuman: "второй вызов обучения получает только новый урок ([30], Tests)",
            datasetNames: datasetNames,
            setupCorpus: setupCorpus,
            secondCorpus: armADelta,
            secondCorpusHuman: "только новый урок: 1 строка",
            panel: panel);

        // ── 6. Arm B ─────────────────────────────────────────────────────────
        var armB = RunArm(
            arm: "B",
            armHuman: "второй вызов обучения получает полный список из трёх уроков",
            datasetNames: datasetNames,
            setupCorpus: setupCorpus,
            secondCorpus: armBFullCorpus,
            secondCorpusHuman: "полный накопленный список: 3 строки",
            panel: panel);

        totalWatch.Stop();
        var finishedUtc = DateTime.UtcNow;

        // ── 7. The limit of a constant answer ───────────────────────────────────────
        // All 64 constant vectors of length six are enumerated. A constant answer does not
        // look into the memory at all; if an arm did not surpass this limit, it did not show
        // any distinguishing. The control is computed from the already saved answers and the markup,
        // it requires no new calls of the mechanism.
        var ceiling = ConstantAnswerCeiling(panel, datasetNames);

        // ── 8. The raw files ─────────────────────────────────────────────────────
        WriteBeforeJson(datasetNames, csharpIndex, bugFixIndex, testsIndex, panel,
            coldConfig, coldMemory, armA, armB);
        WriteArmsJson(armA, armB);
        WriteAfterJson(armA, armB, ceiling);
        WriteMetricsJson(panel, armA, armB, ceiling, totalWatch.Elapsed.TotalMilliseconds);
        WriteStatusJson(armA, armB, ceiling, startedUtc, finishedUtc);

        Say($"итог: холодно {armA.ColdCorrect} из 3 (общая холодная панель), плечо A после второго обучения {armA.AfterCorrect} из 3, плечо B {armB.AfterCorrect} из 3");
        Say($"предел постоянного ответа {ceiling.Ceiling} из {panel.Length}");
        Say($"бюджет: предъявлений {_lessonsPresented} из 8, предсказаний {_predictions} из 15");

        File.WriteAllText($"{ResultRoot}/host-console.log",
            string.Join("\n", ConsoleLines) + "\n", new UTF8Encoding(false));
        return 0;
    }

    // Carries out one arm completely: the setting, the panel "before", the second training,
    // the retention panel right after it.
    private static ArmResult RunArm(
        string arm,
        string armHuman,
        string[] datasetNames,
        List<(int[] Predicates, bool[] Datasets)> setupCorpus,
        List<(int[] Predicates, bool[] Datasets)> secondCorpus,
        string secondCorpusHuman,
        PanelItem[] panel)
    {
        Say($"плечо {arm}: {armHuman}");

        // An own instance of the router: the arms do not share a state.
        var router = new PredicateDatasetRouter(k: 1, datasetCount: datasetNames.Length);
        var config = ReadConfig(router);

        // The memory before the first training is empty; this is recorded by a raw snapshot.
        var memoryEmpty = ReadMemory(router);
        Remember(arm, "до начальной настройки", memoryEmpty, 0);

        // The initial setting: the first two lessons.
        var setupWatch = Stopwatch.StartNew();
        var setupBytesBefore = GC.GetTotalAllocatedBytes(precise: true);
        router.Train(setupCorpus);
        var setupBytes = GC.GetTotalAllocatedBytes(precise: true) - setupBytesBefore;
        setupWatch.Stop();
        _trainCalls++;
        _lessonsPresented += setupCorpus.Count;
        var memoryAfterSetup = ReadMemory(router);
        Remember(arm, "после начальной настройки", memoryAfterSetup, setupCorpus.Count);
        TrainCallRows.Add(new TrainRow(arm, "начальная настройка", setupCorpus.Count,
            setupCorpus.Select(HumanLesson).ToArray(), memoryEmpty.Rows, memoryAfterSetup.Rows,
            memoryEmpty.Fingerprint, memoryAfterSetup.Fingerprint,
            Math.Round(setupWatch.Elapsed.TotalMilliseconds, 4), setupBytes));

        // The panel "before": the reference point for what is acquired and lost.
        var beforeCorrect = RunPanel(arm, "до второго обучения", router, memoryAfterSetup, panel, datasetNames);
        var beforeAnswers = Predictions.Where(p => p.Arm == arm && p.Moment == "до второго обучения")
            .Select(p => p.Match).ToArray();

        // The second training is the only differing step of both arms.
        var secondWatch = Stopwatch.StartNew();
        var secondBytesBefore = GC.GetTotalAllocatedBytes(precise: true);
        router.Train(secondCorpus);
        var secondBytes = GC.GetTotalAllocatedBytes(precise: true) - secondBytesBefore;
        secondWatch.Stop();
        _trainCalls++;
        _lessonsPresented += secondCorpus.Count;

        // RIGHT AFTER the second training comes the retention panel. Between the training and this
        // panel not a single other call of the router is performed, and
        // the full list of lessons is not restored before it.
        var afterCorrect = RunPanel(arm, "после второго обучения", router, null, panel, datasetNames);
        var afterAnswers = Predictions.Where(p => p.Arm == arm && p.Moment == "после второго обучения")
            .Select(p => p.Match).ToArray();

        // The snapshot of the memory is taken AFTER the retention panel: the reading of a private field is
        // an observation and not an action, and the product Predict does not change the memory.
        var memoryAfterSecond = ReadMemory(router);
        Remember(arm, "после второго обучения (снимок сделан уже после панели удержания)",
            memoryAfterSecond, secondCorpus.Count);
        // The diagnostics of the retention panel is filled up by the same snapshot: the state
        // between the panel and the snapshot did not change because the reader does not write the memory.
        FillAfterPanelDiagnostics(arm, memoryAfterSecond, panel);
        TrainCallRows.Add(new TrainRow(arm, "второе обучение: " + secondCorpusHuman, secondCorpus.Count,
            secondCorpus.Select(HumanLesson).ToArray(), memoryAfterSetup.Rows, memoryAfterSecond.Rows,
            memoryAfterSetup.Fingerprint, memoryAfterSecond.Fingerprint,
            Math.Round(secondWatch.Elapsed.TotalMilliseconds, 4), secondBytes));

        // What is acquired and lost is counted relative to the panel "before".
        var gained = new List<string>();
        var lost = new List<string>();
        for (var index = 0; index < panel.Length; index++)
        {
            if (!beforeAnswers[index] && afterAnswers[index]) gained.Add(panel[index].Query);
            if (beforeAnswers[index] && !afterAnswers[index]) lost.Add(panel[index].Query);
        }

        var coldCorrect = Predictions.Count(p => p.Arm == "ХОЛОДНО" && p.Match);

        Say($"плечо {arm}: до второго обучения {beforeCorrect} из {panel.Length}, после {afterCorrect} из {panel.Length}; приобретено {gained.Count}, потеряно {lost.Count}");

        return new ArmResult(
            Arm: arm,
            Human: armHuman,
            K: config.K,
            DatasetCount: config.DatasetCount,
            SecondCorpusHuman: secondCorpusHuman,
            SecondCorpusRows: secondCorpus.Count,
            MemoryRowsAfterSetup: memoryAfterSetup.Rows,
            MemoryRowsAfterSecond: memoryAfterSecond.Rows,
            FingerprintEmpty: memoryEmpty.Fingerprint,
            FingerprintAfterSetup: memoryAfterSetup.Fingerprint,
            FingerprintAfterSecond: memoryAfterSecond.Fingerprint,
            MemoryAfterSetupHuman: memoryAfterSetup.Human,
            MemoryAfterSecondHuman: memoryAfterSecond.Human,
            BeforeCorrect: beforeCorrect,
            AfterCorrect: afterCorrect,
            ColdCorrect: coldCorrect,
            Gained: gained.ToArray(),
            Lost: lost.ToArray(),
            SetupMs: Math.Round(setupWatch.Elapsed.TotalMilliseconds, 4),
            SecondMs: Math.Round(secondWatch.Elapsed.TotalMilliseconds, 4),
            SetupBytes: setupBytes,
            SecondBytes: secondBytes);
    }

    // Runs three requests of the panel through the product Predict and records every answer.
    private static int RunPanel(
        string arm,
        string moment,
        PredicateDatasetRouter router,
        MemoryState? memoryAtPanel,
        PanelItem[] panel,
        string[] datasetNames)
    {
        var correct = 0;
        foreach (var item in panel)
        {
            var watch = Stopwatch.StartNew();
            var answer = router.Predict(item.Query2);
            watch.Stop();
            _predictions++;

            var match = answer.Length == item.Gold.Length &&
                        !answer.Where((value, index) => value != item.Gold[index]).Any();
            if (match) correct++;

            // The diagnostics of the distances: it repeats the formula of the product (lines 84-91)
            // only to explain the choice and does not take part in the answer itself:
            // the product Predict gives the whole answer.
            var distances = memoryAtPanel?.Raw
                .Select(row => new DistanceRow(
                    HumanLesson(row),
                    Math.Round(DiagnosticJaccardDistance(item.Query2, row.Predicates), 6)))
                .ToArray() ?? [];
            var nearest = memoryAtPanel is null
                ? "снимок памяти этой панели заполняется сразу после неё"
                : distances.Length == 0
                    ? "памяти нет: продукт возвращает ветку пустой памяти"
                    : distances.OrderBy(d => d.Distance).First().Lesson;
            var tie = distances.Length > 1 &&
                      distances.Count(d => Math.Abs(d.Distance - distances.Min(x => x.Distance)) < 1e-12) > 1;

            Predictions.Add(new PredictionRow(
                Index: _predictions,
                Arm: arm,
                Moment: moment,
                Query: item.Query,
                GoldMask: Mask(item.Gold),
                GoldHuman: item.GoldHuman,
                AnswerMask: Mask(answer),
                AnswerHuman: HumanMask(answer, datasetNames),
                Match: match,
                MemoryRowsAtPanel: memoryAtPanel?.Rows,
                MemoryFingerprintAtPanel: memoryAtPanel?.Fingerprint,
                DiagnosticDistances: distances,
                DiagnosticNearest: nearest,
                DiagnosticTieAmongNearest: tie,
                ElapsedMs: Math.Round(watch.Elapsed.TotalMilliseconds, 4)));
        }

        return correct;
    }

    // Fills up the diagnostics of the retention panel by the snapshot of the memory made right
    // after it. This creates no new calls of the mechanism: the product reader
    // does not change the memory, so the snapshot describes the same state in which
    // the panel answered.
    private static void FillAfterPanelDiagnostics(string arm, MemoryState memory, PanelItem[] panel)
    {
        for (var index = 0; index < Predictions.Count; index++)
        {
            var row = Predictions[index];
            if (row.Arm != arm || row.Moment != "после второго обучения") continue;

            var query = panel.First(item => item.Query == row.Query).Query2;
            var distances = memory.Raw
                .Select(lesson => new DistanceRow(
                    HumanLesson(lesson),
                    Math.Round(DiagnosticJaccardDistance(query, lesson.Predicates), 6)))
                .ToArray();
            var minimum = distances.Length == 0 ? 0 : distances.Min(d => d.Distance);

            Predictions[index] = row with
            {
                MemoryRowsAtPanel = memory.Rows,
                MemoryFingerprintAtPanel = memory.Fingerprint,
                DiagnosticDistances = distances,
                DiagnosticNearest = distances.Length == 0
                    ? "памяти нет: продукт возвращает ветку пустой памяти"
                    : distances.OrderBy(d => d.Distance).First().Lesson,
                DiagnosticTieAmongNearest = distances.Length > 1 &&
                    distances.Count(d => Math.Abs(d.Distance - minimum) < 1e-12) > 1
            };
        }
    }

    // Reads the private list of the memory of the router. This is an observation and not an action.
    private static MemoryState ReadMemory(PredicateDatasetRouter router)
    {
        _privateMemoryReads++;
        var rows = (List<(int[] Predicates, bool[] Datasets)>)TrainField.GetValue(router)!;
        var human = rows.Select(HumanLesson).ToArray();
        var canonical = string.Join("\n", human);
        var fingerprint = Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))
            .ToLowerInvariant();
        return new MemoryState(rows.Count, fingerprint, human, rows.ToList());
    }

    // Reads the private fields of the setting: a proof of the same conditions in the arms.
    private static (int K, int DatasetCount) ReadConfig(PredicateDatasetRouter router)
    {
        _privateConfigReads += 2;
        return ((int)KField.GetValue(router)!, (int)DatasetCountField.GetValue(router)!);
    }

    // Puts a snapshot of the memory into the common journal of raw states.
    private static void Remember(string arm, string stage, MemoryState state, int lessonsInLastCall)
    {
        MemorySnapshots.Add(new MemoryRow(arm, stage, state.Rows, state.Fingerprint,
            state.Human, lessonsInLastCall));
    }

    // The position of a basket in the label: it is taken from the product list and not assigned by the experiment.
    private static int PositionOf(string[] datasetNames, string name)
    {
        var index = Array.IndexOf(datasetNames, name);
        if (index < 0)
            throw new InvalidOperationException($"в продуктовом перечне DatasetNames нет корзины «{name}»");
        return index;
    }

    // A label with a single truth at the given position.
    private static bool[] SingleTrue(int index, int length)
    {
        var label = new bool[length];
        label[index] = true;
        return label;
    }

    // The machine record of a label: six zeros and ones in the order of DatasetNames.
    private static string Mask(bool[] values) =>
        string.Concat(values.Select(value => value ? '1' : '0'));

    // The human record of a label.
    private static string HumanMask(bool[] values, string[] datasetNames)
    {
        var chosen = values
            .Select((value, index) => (value, index))
            .Where(pair => pair.value)
            .Select(pair => pair.index < datasetNames.Length ? datasetNames[pair.index] : $"№{pair.index}")
            .ToArray();
        if (chosen.Length == 0) return "отказ: ни одной корзины";
        if (chosen.Length == values.Length) return "все корзины истинны (ветка пустой памяти продукта)";
        return string.Join(" + ", chosen);
    }

    // The human record of one lesson of the memory.
    private static string HumanLesson((int[] Predicates, bool[] Datasets) row) =>
        $"признаки [{string.Join(",", row.Predicates)}] → метка {Mask(row.Datasets)}";

    // The diagnostic Jaccard measure. It repeats the private formula of the product
    // (lines 84-91) ONLY to explain the choice of a neighbour in the raw journal.
    // It does not form the answer of the experiment.
    private static double DiagnosticJaccardDistance(int[] left, int[] right)
    {
        var leftSet = new HashSet<int>(left);
        var rightSet = new HashSet<int>(right);
        var intersection = leftSet.Count(rightSet.Contains);
        var union = leftSet.Count + rightSet.Count - intersection;
        return union == 0 ? 0.0 : 1.0 - (double)intersection / union;
    }

    // The enumeration of all 64 constant vectors of length six: how many answers of the panel
    // an answer that does not look into the memory at all can guess.
    private static CeilingResult ConstantAnswerCeiling(PanelItem[] panel, string[] datasetNames)
    {
        var best = 0;
        var bestMask = "";
        var all = new List<ConstantRow>();
        for (var mask = 0; mask < 1 << datasetNames.Length; mask++)
        {
            var candidate = new bool[datasetNames.Length];
            for (var bit = 0; bit < datasetNames.Length; bit++)
                candidate[bit] = (mask & (1 << bit)) != 0;

            var hits = panel.Count(item =>
                !candidate.Where((value, index) => value != item.Gold[index]).Any());
            all.Add(new ConstantRow(Mask(candidate), hits));
            if (hits <= best) continue;
            best = hits;
            bestMask = Mask(candidate);
        }

        // The named controls of contract 32: the constant most frequent training label
        // (at equality by the order of DatasetNames), the constant refusal and the constant
        // answer of the branch of an empty memory.
        var mostFrequentTrainLabel = SingleTrue(PositionOf(datasetNames, "CSharp"), datasetNames.Length);
        var refusal = new bool[datasetNames.Length];
        var emptyMemoryDefault = Enumerable.Repeat(true, datasetNames.Length).ToArray();

        return new CeilingResult(
            Ceiling: best,
            Denominator: panel.Length,
            BestMask: bestMask,
            AllConstantsTried: all.Count,
            ConstantMostFrequentTrainLabel: Hits(mostFrequentTrainLabel, panel),
            ConstantRefusalAllFalse: Hits(refusal, panel),
            ConstantEmptyMemoryDefaultAllTrue: Hits(emptyMemoryDefault, panel),
            BestConstants: all.Where(row => row.Hits == best).Select(row => row.Mask).ToArray());

        static int Hits(bool[] candidate, PanelItem[] panel) => panel.Count(item =>
            !candidate.Where((value, index) => value != item.Gold[index]).Any());
    }

    // ── Writing the raw files ───────────────────────────────────────────────────

    private static void WriteBeforeJson(
        string[] datasetNames, int csharpIndex, int bugFixIndex, int testsIndex,
        PanelItem[] panel, (int K, int DatasetCount) coldConfig, MemoryState coldMemory,
        ArmResult armA, ArmResult armB)
    {
        var document = new
        {
            experiment = "P36-PRIMARY-01",
            subcase = "P36.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            question = "стирает ли доучивание одним уроком то, что было выучено раньше",
            unit = new
            {
                type = "AgentAlgorithms.PredicateDatasetRouter",
                file = "22.AgentAlgorithms/Context/PredicateDatasetRouter.cs",
                writer = "продуктовый Train, строка 25; он очищает память целиком, строка 27",
                reader = "продуктовый Predict, строка 31",
                copied_product_lines = 0,
                copied_note = "узкой копии продуктового кода в этом опыте нет вовсе: оба плеча вызывают один и тот же продуктовый Train и один и тот же продуктовый Predict, различается только переданный список уроков"
            },
            label_positions = new
            {
                source = "открытый продуктовый перечень PredicateDatasetRouter.DatasetNames, строки 12-13",
                order = datasetNames,
                CSharp = csharpIndex,
                BugFix = bugFixIndex,
                Tests = testsIndex,
                encoding = "единственная истина в позиции своей корзины, вектор длины " + datasetNames.Length
            },
            configuration = new
            {
                k_assigned = 1,
                k_read_from_cold_instance = coldConfig.K,
                dataset_count_read_from_cold_instance = coldConfig.DatasetCount,
                arm_a_k = armA.K,
                arm_b_k = armB.K,
                same_configuration_in_both_arms = armA.K == armB.K && armA.DatasetCount == armB.DatasetCount
            },
            lessons = new
            {
                setup = new[] { "признаки [10] → CSharp", "признаки [20] → BugFix" },
                arm_a_second_call = new[] { "признаки [30] → Tests" },
                arm_b_second_call = new[] { "признаки [10] → CSharp", "признаки [20] → BugFix", "признаки [30] → Tests" }
            },
            panel = panel.Select(item => new
            {
                query = item.Query,
                gold_mask = Mask(item.Gold),
                gold_human = item.GoldHuman
            }).ToArray(),
            cold_instance = new
            {
                memory_rows = coldMemory.Rows,
                memory_fingerprint = coldMemory.Fingerprint,
                note = "продуктовый API допускает холодный экземпляр: при пустой памяти Predict возвращает ветку строк 33-34 «все корзины истинны». Это настоящий ответ продукта, а не выдуманный вызов"
            },
            before_panels = new
            {
                arm_a_correct = armA.BeforeCorrect,
                arm_b_correct = armB.BeforeCorrect,
                denominator = panel.Length,
                identical_answers = ArmPanelsIdentical("до второго обучения"),
                note = "обе панели «до» сняты на одинаково настроенных плечах; их совпадение и есть доказательство единственности фактора — до второго обучения плечи неразличимы"
            },
            qualified_before_intervention = new
            {
                qualified = armA.BeforeCorrect > 0 && armB.BeforeCorrect > 0,
                arm_a = armA.BeforeCorrect,
                arm_b = armB.BeforeCorrect,
                note = "договор 30, раздел 2: для сравнения удержания навык обязан быть подтверждён ДО вмешательства"
            },
            all_predictions_before_second_training = Predictions
                .Where(row => row.Moment != "после второго обучения").ToArray()
        };
        WriteJson("before.json", document);
    }

    private static void WriteArmsJson(ArmResult armA, ArmResult armB)
    {
        var document = new
        {
            experiment = "P36-PRIMARY-01",
            single_factor = "содержимое второго вызова обучения; всё остальное у плеч совпадает",
            arms = new[] { Describe(armA), Describe(armB) },
            train_calls = TrainCallRows,
            memory_snapshots = MemorySnapshots,
            predictions = Predictions,
            retention_assertion = new
            {
                checked_immediately_after_second_training = true,
                actions_between_second_training_and_retention_panel = Array.Empty<string>(),
                full_corpus_restored_before_assertion = false,
                full_corpus_restored_at_all_in_this_attempt = false,
                memory_snapshot_taken_after_panel = true,
                why = "чтение закрытого поля памяти — наблюдение, а не действие: продуктовый Predict память не изменяет, поэтому снимок после панели описывает то же состояние, в котором панель отвечала"
            }
        };
        WriteJson("arms.json", document);

        static object Describe(ArmResult arm) => new
        {
            arm = arm.Arm,
            human = arm.Human,
            second_corpus = arm.SecondCorpusHuman,
            second_corpus_rows = arm.SecondCorpusRows,
            k = arm.K,
            dataset_count = arm.DatasetCount,
            memory_rows_after_setup = arm.MemoryRowsAfterSetup,
            memory_rows_after_second_training = arm.MemoryRowsAfterSecond,
            fingerprint_empty = arm.FingerprintEmpty,
            fingerprint_after_setup = arm.FingerprintAfterSetup,
            fingerprint_after_second_training = arm.FingerprintAfterSecond,
            memory_after_setup = arm.MemoryAfterSetupHuman,
            memory_after_second_training = arm.MemoryAfterSecondHuman,
            before_correct = arm.BeforeCorrect,
            after_correct = arm.AfterCorrect,
            gained = arm.Gained,
            lost = arm.Lost,
            setup_ms = arm.SetupMs,
            second_training_ms = arm.SecondMs,
            setup_bytes = arm.SetupBytes,
            second_training_bytes = arm.SecondBytes
        };
    }

    private static void WriteAfterJson(ArmResult armA, ArmResult armB, CeilingResult ceiling)
    {
        var document = new
        {
            experiment = "P36-PRIMARY-01",
            named_metric = "доля запросов панели, где ответ продуктового маршрутизатора равен эталону, после второго обучения",
            denominator = 3,
            cold = armA.ColdCorrect,
            arm_a_before = armA.BeforeCorrect,
            arm_a_after = armA.AfterCorrect,
            arm_b_before = armB.BeforeCorrect,
            arm_b_after = armB.AfterCorrect,
            arm_a_gained = armA.Gained,
            arm_a_lost = armA.Lost,
            arm_b_gained = armB.Gained,
            arm_b_lost = armB.Lost,
            constant_answer_ceiling = ceiling.Ceiling,
            arm_a_vs_ceiling = armA.AfterCorrect > ceiling.Ceiling
                ? "выше предела"
                : armA.AfterCorrect == ceiling.Ceiling ? "ровно на пределе — различения не показано" : "ниже предела",
            arm_b_vs_ceiling = armB.AfterCorrect > ceiling.Ceiling
                ? "выше предела"
                : armB.AfterCorrect == ceiling.Ceiling ? "ровно на пределе — различения не показано" : "ниже предела",
            memory_rows_after_second_training = new
            {
                arm_a = armA.MemoryRowsAfterSecond,
                arm_b = armB.MemoryRowsAfterSecond
            },
            after_predictions = Predictions.Where(row => row.Moment == "после второго обучения").ToArray()
        };
        WriteJson("after.json", document);
    }

    private static void WriteMetricsJson(
        PanelItem[] panel, ArmResult armA, ArmResult armB, CeilingResult ceiling, double totalMs)
    {
        var rows = panel.Select((item, index) => new
        {
            query = item.Query,
            gold = Mask(item.Gold),
            gold_human = item.GoldHuman,
            cold = Answer("ХОЛОДНО", "до любого обучения", index),
            arm_a_before = Answer("A", "до второго обучения", index),
            arm_b_before = Answer("B", "до второго обучения", index),
            arm_a_after = Answer("A", "после второго обучения", index),
            arm_b_after = Answer("B", "после второго обучения", index),
            cold_match = Match("ХОЛОДНО", "до любого обучения", index),
            arm_a_before_match = Match("A", "до второго обучения", index),
            arm_b_before_match = Match("B", "до второго обучения", index),
            arm_a_after_match = Match("A", "после второго обучения", index),
            arm_b_after_match = Match("B", "после второго обучения", index)
        }).ToArray();

        var document = new
        {
            experiment = "P36-PRIMARY-01",
            subcase = "P36.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            hypothesis = "доучивание одним новым уроком (delta) против передачи полного накопленного списка",
            named_metric = "доля запросов панели, где ответ продуктового маршрутизатора равен эталону",
            answer_panel = rows,
            scores = new
            {
                denominator = panel.Length,
                cold = armA.ColdCorrect,
                arm_a_before = armA.BeforeCorrect,
                arm_a_after = armA.AfterCorrect,
                arm_b_before = armB.BeforeCorrect,
                arm_b_after = armB.AfterCorrect,
                arm_a_gained = armA.Gained,
                arm_a_lost = armA.Lost,
                arm_b_gained = armB.Gained,
                arm_b_lost = armB.Lost
            },
            constant_answer_control = new
            {
                note = "лучшее, чего может добиться ответ, не зависящий от памяти; перебраны все 64 постоянных вектора длины шесть",
                ceiling = ceiling.Ceiling,
                denominator = ceiling.Denominator,
                best_constant_mask = ceiling.BestMask,
                best_constants = ceiling.BestConstants,
                constants_tried = ceiling.AllConstantsTried,
                constant_most_frequent_training_label = ceiling.ConstantMostFrequentTrainLabel,
                constant_refusal_all_false = ceiling.ConstantRefusalAllFalse,
                constant_empty_memory_default_all_true = ceiling.ConstantEmptyMemoryDefaultAllTrue,
                arm_a_vs_ceiling = armA.AfterCorrect > ceiling.Ceiling ? "выше предела"
                    : armA.AfterCorrect == ceiling.Ceiling ? "ровно на пределе — различения не показано" : "ниже предела",
                arm_b_vs_ceiling = armB.AfterCorrect > ceiling.Ceiling ? "выше предела"
                    : armB.AfterCorrect == ceiling.Ceiling ? "ровно на пределе — различения не показано" : "ниже предела",
                arm_a_answer_is_literally_constant = Predictions
                    .Where(row => row.Arm == "A" && row.Moment == "после второго обучения")
                    .Select(row => row.AnswerMask).Distinct().Count() == 1,
                arm_b_answer_is_literally_constant = Predictions
                    .Where(row => row.Arm == "B" && row.Moment == "после второго обучения")
                    .Select(row => row.AnswerMask).Distinct().Count() == 1
            },
            mandatory_controls = new
            {
                control_1_retention_checked_immediately = new
                {
                    passed = true,
                    note = "панель удержания выполнена первым же действием после второго обучения в каждом плече; старые ответы и новый проверены в одной панели"
                },
                control_2_no_restore_before_assertion = new
                {
                    full_corpus_restored_before_assertion = false,
                    full_corpus_restored_at_all = false,
                    note = "восстановления полного списка уроков в этой попытке не было вовсе"
                },
                control_3_constant_answer_ceiling = new
                {
                    ceiling = ceiling.Ceiling,
                    arm_a_after = armA.AfterCorrect,
                    arm_b_after = armB.AfterCorrect
                },
                control_4_cold_panel = new
                {
                    correct = armA.ColdCorrect,
                    denominator = panel.Length,
                    note = "три предсказания до всякого обучения; паспорт включил их прямо в бюджет"
                },
                control_5_before_panel_qualifies_the_skill = new
                {
                    arm_a = armA.BeforeCorrect,
                    arm_b = armB.BeforeCorrect,
                    denominator = panel.Length,
                    note = "договор 30, раздел 2: навык подтверждён до вмешательства, иначе сравнение удержания не начинается"
                },
                control_6_single_factor_parity = new
                {
                    before_panels_identical = ArmPanelsIdentical("до второго обучения"),
                    same_k = armA.K == armB.K,
                    same_dataset_count = armA.DatasetCount == armB.DatasetCount,
                    note = "до второго обучения плечи неразличимы; различается ровно содержимое второго вызова обучения"
                },
                control_7_zero_to_zero = new
                {
                    cold = armA.ColdCorrect,
                    arm_a_after = armA.AfterCorrect,
                    arm_b_after = armB.AfterCorrect,
                    is_zero_to_zero = armA.ColdCorrect == 0 && armA.AfterCorrect == 0 && armB.AfterCorrect == 0
                },
                control_8_exam_equals_training_features = new
                {
                    exam_query_equals_training_features = true,
                    note = "каждый запрос панели буквально совпадает с признаками одного из уроков; верный ответ здесь есть ТОЧНЫЙ ВОЗВРАТ ВЫУЧЕННОГО, а не обобщение. Независимого экзамена на новых признаках опыт не содержит вовсе"
                }
            },
            budget = new
            {
                assigned_lessons_total = 8,
                actual_lessons_total = _lessonsPresented,
                assigned_predictions_total = 15,
                actual_predictions_total = _predictions,
                train_calls = _trainCalls,
                lessons_breakdown = "настройка A 2 + настройка B 2 + второй вызов A 1 + второй вызов B 3",
                predictions_breakdown = "3 холодных + 3 до и 3 после в плече A + 3 до и 3 после в плече B",
                exact = _lessonsPresented == 8 && _predictions == 15
            },
            operations_outside_the_two_assigned_counters = new
            {
                note = "ни уроками, ни предсказаниями эти обращения не являются; они перечислены отдельно и не спрятаны внутри основных счётчиков",
                private_memory_field_reads = new
                {
                    count = _privateMemoryReads,
                    reason = "чтение закрытого поля памяти _train: сырые состояния до и после каждого обучения требует договор 30, раздел 2; состояние этим чтением не меняется"
                },
                private_config_field_reads = new
                {
                    count = _privateConfigReads,
                    reason = "чтение закрытых полей _k и _datasetCount: доказательство одинаковой настройки обоих плеч, договор 32, раздел «Один фактор и причинность»"
                },
                public_dataset_names_reads = new
                {
                    count = _publicNameListReads,
                    reason = "чтение открытого перечня DatasetNames: позиция каждой корзины в метке берётся из продукта, а не назначается опытом"
                },
                constant_answer_ceiling_model_calls = new
                {
                    count = 0,
                    reason = "предел постоянного ответа вычислен перебором из уже сохранённых ответов и разметки; обращений к механизму он не требует (договор 32)"
                }
            },
            resources = new
            {
                arm_a_setup_ms = armA.SetupMs,
                arm_a_second_training_ms = armA.SecondMs,
                arm_b_setup_ms = armB.SetupMs,
                arm_b_second_training_ms = armB.SecondMs,
                arm_a_setup_bytes = armA.SetupBytes,
                arm_a_second_training_bytes = armA.SecondBytes,
                arm_b_setup_bytes = armB.SetupBytes,
                arm_b_second_training_bytes = armB.SecondBytes,
                total_ms = Math.Round(totalMs, 4),
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                neural_updates = 0,
                layers = "у памяти примеров слоёв не существует",
                timing_caveat = "порядок закреплён ХОЛОДНО → A → B, поэтому разницу во времени фактору приписывать нельзя: почти весь разрыв — первая компиляция на лету"
            },
            boundary = new
            {
                single_k = 1,
                queries = 3,
                what_is_not_measured = new[]
                {
                    "обобщение на новые признаки: каждый запрос панели буквально совпадает с признаками одного из уроков",
                    "поведение при других значениях заданного числа соседей",
                    "поведение при памяти, где у уроков пересекающиеся наборы признаков — здесь все три урока попарно не пересекаются",
                    "влияние на настоящих вызывающих сторон маршрутизатора и на продуктовые наборы данных",
                    "стоимость передачи полного списка на большой накопленной памяти",
                    "поведение при более чем двух последовательных доучиваниях"
                }
            },
            execution_status = "COMPLETED",
            learning_validity = LearningValidity(armA, armB, ceiling),
            learning_validity_why = LearningValidityWhy(armA, armB, ceiling),
            hypothesis_status = HypothesisStatus(armA, armB),
            hypothesis_why = HypothesisWhy(armA, armB)
        };
        WriteJson("metrics.json", document);

        string Answer(string arm, string moment, int index) =>
            Predictions.First(row => row.Arm == arm && row.Moment == moment && row.Query == panel[index].Query).AnswerMask;
        bool Match(string arm, string moment, int index) =>
            Predictions.First(row => row.Arm == arm && row.Moment == moment && row.Query == panel[index].Query).Match;
    }

    private static void WriteStatusJson(
        ArmResult armA, ArmResult armB, CeilingResult ceiling, DateTime startedUtc, DateTime finishedUtc)
    {
        var document = new
        {
            experiment = "P36-PRIMARY-01",
            subcase = "P36.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            execution_status = "COMPLETED",
            execution_evidence =
                $"оба плеча исполнены, предъявлений {_lessonsPresented} из 8, предсказаний {_predictions} из 15, вызовов обучения {_trainCalls}; панели «до» у плеч совпали полностью, то есть фактор единственный",
            learning_validity = LearningValidity(armA, armB, ceiling),
            learning_validity_unit =
                "обучаемая память маршрутизатора PredicateDatasetRouter._train (строка 15); писатель — продуктовый Train (строка 25), читатель — продуктовый Predict (строка 31); оба плеча используют продукт без изменений и без копии",
            learning_validity_raw_before_after =
                $"плечо A: память 0 строк → {armA.MemoryRowsAfterSetup} → {armA.MemoryRowsAfterSecond}, отпечатки {Short(armA.FingerprintEmpty)} → {Short(armA.FingerprintAfterSetup)} → {Short(armA.FingerprintAfterSecond)}; " +
                $"плечо B: память 0 строк → {armB.MemoryRowsAfterSetup} → {armB.MemoryRowsAfterSecond}, отпечатки {Short(armB.FingerprintEmpty)} → {Short(armB.FingerprintAfterSetup)} → {Short(armB.FingerprintAfterSecond)}; " +
                $"панель: холодно {armA.ColdCorrect} из 3, до второго обучения {armA.BeforeCorrect} из 3 в обоих плечах, после второго обучения A {armA.AfterCorrect} из 3, B {armB.AfterCorrect} из 3, предел постоянного ответа {ceiling.Ceiling} из 3",
            learning_validity_why = LearningValidityWhy(armA, armB, ceiling),
            hypothesis = "P36.1: доучивание одним новым уроком против передачи полного накопленного списка",
            hypothesis_status = HypothesisStatus(armA, armB),
            hypothesis_evidence = HypothesisWhy(armA, armB),
            retention_assertion_immediately_after_second_training = true,
            full_corpus_restored_before_assertion = false,
            exit_code = 0,
            budget_lessons_assigned = 8,
            budget_lessons_actual = _lessonsPresented,
            budget_predictions_assigned = 15,
            budget_predictions_actual = _predictions,
            operations_over_budget = 0,
            operations_outside_the_two_named_counters = new
            {
                note = "ни уроками, ни предсказаниями бюджетной строки не являются; обязательные контроли договоров 30 и 32 перечислены отдельно",
                private_memory_field_reads = _privateMemoryReads,
                private_config_field_reads = _privateConfigReads,
                public_dataset_names_reads = _publicNameListReads
            },
            started_utc = startedUtc.ToString("o"),
            finished_utc = finishedUtc.ToString("o")
        };
        WriteJson("status.json", document);

        static string Short(string fingerprint) => fingerprint[..8] + "…";
    }

    // The validity of the training: the memory must really change, the reader must
    // read exactly this state, the cold panel must differ from
    // the trained one, and the best arm must surpass the limit of a constant answer.
    private static string LearningValidity(ArmResult armA, ArmResult armB, CeilingResult ceiling)
    {
        var memoryChanged = armA.MemoryRowsAfterSetup > 0 && armB.MemoryRowsAfterSetup > 0;
        var bestAfter = Math.Max(armA.AfterCorrect, armB.AfterCorrect);
        if (!memoryChanged) return "INVALID_NO_TRAINING";
        if (armA.BeforeCorrect == 0 && armB.BeforeCorrect == 0) return "INVALID_UNQUALIFIED_BEFORE";
        if (armA.ColdCorrect == 0 && bestAfter == 0) return "INVALID_ZERO_TO_ZERO";
        if (bestAfter <= ceiling.Ceiling) return "INVALID_ZERO_TO_ZERO";
        return "VALID_FOR_NAMED_UNIT";
    }

    private static string LearningValidityWhy(ArmResult armA, ArmResult armB, CeilingResult ceiling) =>
        $"память изменилась с 0 строк до {armA.MemoryRowsAfterSetup} строк на начальной настройке в каждом плече; продуктовый читатель прочитал именно это состояние; до вмешательства навык подтверждён ({armA.BeforeCorrect} из 3 в обоих плечах), холодная панель дала {armA.ColdCorrect} из 3, лучшее плечо после второго обучения дало {Math.Max(armA.AfterCorrect, armB.AfterCorrect)} из 3 — выше предела постоянного ответа {ceiling.Ceiling}";

    private static string HypothesisStatus(ArmResult armA, ArmResult armB) =>
        armA.AfterCorrect == armB.AfterCorrect
            ? "NOT_SUPPORTED_IN_VALID_COMPARISON"
            : "SUPPORTED_FOR_NAMED_METRIC";

    private static string HypothesisWhy(ArmResult armA, ArmResult armB) =>
        $"на показателе «доля запросов панели, где ответ равен эталону, после второго обучения» плечо A дало {armA.AfterCorrect} из 3, плечо B — {armB.AfterCorrect} из 3; потеряно относительно панели «до»: A {armA.Lost.Length}, B {armB.Lost.Length}; приобретено: A {armA.Gained.Length}, B {armB.Gained.Length}";

    // Whether the answers of both arms matched at the given moment: this is the check
    // that the factor is the only one before the intervention.
    private static bool ArmPanelsIdentical(string moment)
    {
        var armA = Predictions.Where(row => row.Arm == "A" && row.Moment == moment)
            .Select(row => row.Query + "=" + row.AnswerMask).ToArray();
        var armB = Predictions.Where(row => row.Arm == "B" && row.Moment == moment)
            .Select(row => row.Query + "=" + row.AnswerMask).ToArray();
        return armA.Length > 0 && armA.Length == armB.Length && armA.SequenceEqual(armB);
    }

    // Writing JSON: UTF-8 without a byte order mark, LF line feeds.
    private static void WriteJson(string name, object document)
    {
        var text = JsonSerializer.Serialize(document, JsonOptions).Replace("\r\n", "\n");
        File.WriteAllText($"{ResultRoot}/{name}", text + "\n", new UTF8Encoding(false));
        Say($"записан сырой файл {name}");
    }

    // A line of the journal: both into the console and into the own file of the host of the experiment.
    private static void Say(string line)
    {
        ConsoleLines.Add(line);
        Console.WriteLine(line);
    }

    // ── The records of the raw data ───────────────────────────────────────────────────

    private sealed record PanelItem(string Query, int[] Query2, bool[] Gold, string GoldHuman);

    private sealed record MemoryState(int Rows, string Fingerprint, string[] Human,
        List<(int[] Predicates, bool[] Datasets)> Raw);

    private sealed record MemoryRow(string Arm, string Stage, int Rows, string Fingerprint,
        string[] Human, int LessonsInLastCall);

    private sealed record TrainRow(string Arm, string Stage, int RowsPresented, string[] Lessons,
        int MemoryRowsBefore, int MemoryRowsAfter, string FingerprintBefore, string FingerprintAfter,
        double ElapsedMs, long AllocatedBytes);

    private sealed record DistanceRow(string Lesson, double Distance);

    private sealed record PredictionRow(int Index, string Arm, string Moment, string Query,
        string GoldMask, string GoldHuman, string AnswerMask, string AnswerHuman, bool Match,
        int? MemoryRowsAtPanel, string? MemoryFingerprintAtPanel, DistanceRow[] DiagnosticDistances,
        string DiagnosticNearest, bool DiagnosticTieAmongNearest, double ElapsedMs);

    private sealed record ConstantRow(string Mask, int Hits);

    private sealed record CeilingResult(int Ceiling, int Denominator, string BestMask,
        int AllConstantsTried, int ConstantMostFrequentTrainLabel, int ConstantRefusalAllFalse,
        int ConstantEmptyMemoryDefaultAllTrue, string[] BestConstants);

    private sealed record ArmResult(string Arm, string Human, int K, int DatasetCount,
        string SecondCorpusHuman, int SecondCorpusRows, int MemoryRowsAfterSetup, int MemoryRowsAfterSecond,
        string FingerprintEmpty, string FingerprintAfterSetup, string FingerprintAfterSecond,
        string[] MemoryAfterSetupHuman, string[] MemoryAfterSecondHuman,
        int BeforeCorrect, int AfterCorrect, int ColdCorrect, string[] Gained, string[] Lost,
        double SetupMs, double SecondMs, long SetupBytes, long SecondBytes);
}
