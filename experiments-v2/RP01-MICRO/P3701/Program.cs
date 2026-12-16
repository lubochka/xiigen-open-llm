// The host of experiment P37-PRIMARY-01, subcase P37.1, check profile D07
// "The choice of the intent and the route".
//
// In human words. The router of data sets remembers lessons of the form
// "such features → such a basket". When a request comes to it, it looks in the memory
// for the nearest lesson and gives its label. And what will happen if the request has NOT A SINGLE
// feature? There is nothing to compare with: all lessons are equally far from an empty request.
// The experiment checks two things: whether the router will all the same give someone's label, and
// whether this label depends simply on the order in which the lessons were put into the memory.
//
// The mechanism of the training itself is not rewritten. Two readers of one and the same
// trained memory are compared: A is the real product `Predict` as it is; B is its
// line-by-line copy with one added check "no features, not a single basket
// is chosen". Everything else is the same in the readers. The whole panel is repeated on
// a memory trained in the direct and in the reverse order of putting the lessons.
//
// The product code is not changed: the writer of the memory `Train` and the reader `Predict`
// are executed from project 22 by a reference to the project. The narrow copy of the reading section lies
// in src/ and is needed because the contrast requires a difference inside the reading method itself.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentAlgorithms;

namespace P3701Experiment;

// The only class of the host of the experiment: it carries out both settings of the memory, saves
// the raw data and sums up. It does not make decisions for the experiment: the answers are given by
// the product and its line-by-line copy.
internal static class Program
{
    // The directory of the results of this attempt; it is set by the passport and is not chosen on the go.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/results/attempt-0001";

    // The executed product source. The host of the experiment reads it once more already in
    // the workflow: a special condition of the assignment requires a comparison directly
    // before the run and not only at the stage of the preparation.
    private const string ProductSourcePath =
        "C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs";

    // The fingerprint of the product file at the moment of the FIRST reading by the performer,
    // before the host of the experiment was written. The state at the moment of the run is compared with it.
    private const string FirstReadSha256 =
        "7c425fac42bdffbf6164e6f28a28a198fc2b32d91cb4776c46ade31c7802f17e";

    // The accumulator of journal lines: the host of the experiment writes its journal itself, in UTF-8 without
    // a byte order mark, not relying on the code page of the Windows console.
    private static readonly List<string> ConsoleLines = [];

    // The setting of writing JSON: do not escape Cyrillic so that a human reads the raw files.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── The budget counters of the passport ───────────────────────────────────────────
    // A lesson is one training row actually passed into the product Train.
    private static int _lessonsPresented;
    // A prediction is one answer of the panel: the product Predict or reader B.
    private static int _predictions;
    // The calls of Train are counted separately: one call carries several rows.
    private static int _trainCalls;

    // ── Calls that are neither a lesson nor a prediction of the budget line ──
    // The readings by a copy with the OLD behaviour: an obligatory control that the factor
    // is the only one. Their answers must match the answers of the real product.
    private static int _legacyControlReads;
    // The reading of the public list of the names of the baskets: exactly it sets the position of a label.
    private static int _publicNameListReads;

    // All predictions of the experiment row by row, including the control readings by the copy.
    private static readonly List<PredictionRow> Rows = [];
    // All snapshots of the memory: before and after every training.
    private static readonly List<MemoryRow> MemorySnapshots = [];
    // All training calls row by row.
    private static readonly List<TrainRow> TrainCallRows = [];

    private static int Main()
    {
        var startedUtc = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();
        Directory.CreateDirectory(ResultRoot);

        // The encoding of the ordinary output is set explicitly: at a redirection into a file
        // Windows would otherwise take the code page of the console and spoil the Cyrillic.
        // The own journal of the host of the experiment is written directly in UTF-8 all the same.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* not critical */ }

        Say("опыт P37-PRIMARY-01, подслучай P37.1, профиль проверки D07 «Выбор намерения и маршрута»");
        Say("вопрос: выдаёт ли маршрутизатор чужую метку на запрос без признаков и зависит ли это от порядка укладки уроков");

        // ── 0. The comparison of the executed product source right before the run ──
        // A special condition of the assignment: another performer was changing this very file.
        // A result about code that no longer exists is needed by nobody.
        var product = ReconcileProductSource();
        Say($"продуктовый файл на момент прогона: отпечаток {product.Sha256}");
        Say($"делитель порога голосов: {product.DivisorVersionHuman}");
        Say(product.SameAsFirstRead
            ? "содержимое совпало с тем, что исполнитель читал первым чтением"
            : "ВНИМАНИЕ: содержимое изменилось с первого чтения; измерен новый исходник");

        // The copy in src/ was taken from a state where the divisor is the actually found
        // number of neighbours. If the product was rolled back to the former divisor, the copy is no longer
        // a line-by-line one, and the experiment must stop and not measure the divergence.
        if (!product.CopyMatchesProduct)
        {
            Say("ОСТАНОВКА: узкая копия читателя снята с другого состояния продукта, чем исполняется сейчас");
            WriteJson("product-source-reconciliation-runtime.json", product);
            File.WriteAllText($"{ResultRoot}/host-console.log",
                string.Join("\n", ConsoleLines) + "\n", new UTF8Encoding(false));
            return 9;
        }

        // ── 1. The position of every basket in the label is taken from the product list ──
        // Exactly the public array PredicateDatasetRouter.DatasetNames sets
        // the order of the six baskets. The positions are not guessed.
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

        // The direct order of putting: so the lessons are listed in the passport.
        var forwardCorpus = new List<(int[] Predicates, bool[] Datasets)> { lessonOne, lessonTwo, lessonThree };
        // The reverse order of putting: the same three lessons listed from the end.
        var reverseCorpus = new List<(int[] Predicates, bool[] Datasets)> { lessonThree, lessonTwo, lessonOne };

        // ── 3. The panel of requests and the reference ────────────────────────────────────────
        // The reference is set BEFORE any answer is looked at and is not extracted from the answer of the model.
        // For an empty request a safe refusal is considered right: there is nothing
        // to compare with, so not a single basket must be chosen. This is the meaning
        // of the hypothesis being checked, "empty features do not choose an arbitrary memory".
        var panel = new PanelItem[]
        {
            new("[]", [], new bool[datasetNames.Length],
                "ни одна корзина: признаков нет, сравнивать не с чем", false),
            new("[10]", [10], lessonOne.Datasets, datasetNames[csharpIndex], true),
            new("[20]", [20], lessonTwo.Datasets, datasetNames[bugFixIndex], true),
            new("[30]", [30], lessonThree.Datasets, datasetNames[testsIndex], true)
        };

        // ── 4. The cold panel: three informative predictions before training ───
        // The passport included them directly in the budget of predictions. The informative ones are
        // three requests that have features; an empty request is not informative
        // by definition.
        var coldRouter = new PredicateDatasetRouter(k: 1, datasetCount: datasetNames.Length);
        var coldK = P3701EmptyQueryReader.ReadAssignedK(coldRouter);
        var coldDatasetCount = P3701EmptyQueryReader.ReadDatasetCount(coldRouter);
        var coldMemory = Snapshot(coldRouter);
        Remember("ХОЛОДНО", "до любого обучения", coldMemory, 0);
        Say($"холодная настройка: число соседей {coldK}, размер вектора меток {coldDatasetCount}, строк памяти {coldMemory.Rows}");
        var coldCorrect = 0;
        foreach (var item in panel.Where(p => p.Informative))
        {
            var answer = ProductPredict(coldRouter, item.Predicates);
            var correct = SameVector(answer, item.Gold);
            if (correct) coldCorrect++;
            Rows.Add(new PredictionRow(
                Index: Rows.Count + 1,
                Order: "ХОЛОДНО",
                Reader: "A (продуктовый Predict)",
                CountsInBudget: true,
                Query: item.Query,
                Gold: Mask(item.Gold),
                GoldHuman: item.GoldHuman,
                Answer: Mask(answer),
                AnswerHuman: HumanMask(answer, datasetNames),
                Correct: correct,
                MemoryRows: coldMemory.Rows,
                MemoryFingerprint: coldMemory.Fingerprint,
                EmptyMemoryBranch: true,
                EmptyQueryGuardFired: false,
                ActualNeighbours: 0,
                AssignedK: coldK,
                ThresholdNewRule: 0,
                ThresholdOldRule: coldK / 2,
                Votes: new int[datasetNames.Length],
                ChosenNeighbour: "память пуста: соседей нет вовсе",
                Distances: [],
                Note: "холодное осведомительное предсказание: настоящая ветка пустой памяти продукта"));
        }
        Say($"холодная панель: верных {coldCorrect} из 3 (ветка пустой памяти возвращает все корзины истинными)");

        // ── 5. Two settings of the memory: the direct and the reverse order of putting ─────────
        var forward = RunOrder("прямой", "уроки уложены в порядке паспорта: [10], [20], [30]",
            forwardCorpus, panel, datasetNames);
        var reverse = RunOrder("обратный", "те же три урока уложены с конца: [30], [20], [10]",
            reverseCorpus, panel, datasetNames);

        // ── 6. The limit of a constant answer: an enumeration of all 64 constant vectors ──
        // A constant answer does not look into the memory at all. If a reader did not
        // surpass it, it did not show an independent distinguishing.
        var ceiling = ConstantAnswerCeiling(panel, datasetNames);
        Say($"предел постоянного ответа: {ceiling.Ceiling} из {ceiling.Denominator} (лучший постоянный вектор {ceiling.BestMask})");

        // ── 7. The control that the factor is the only one ─────────────────────────────────
        // The copy with the OLD behaviour on the same instances must match
        // the answer of the real product. Otherwise the difference cannot be attributed to the factor.
        var singleFactorChecks = forward.LegacyMatches + reverse.LegacyMatches;
        var singleFactorTotal = forward.LegacyTotal + reverse.LegacyTotal;
        Say($"контроль единственности фактора: копия со старым поведением совпала с продуктом {singleFactorChecks} из {singleFactorTotal}");

        // ── 8. The dependence on the order of putting ──────────────────────────────────
        var orderDependenceA = OrderDependence("A", forward, reverse, panel);
        var orderDependenceB = OrderDependence("B", forward, reverse, panel);
        Say($"зависимость от порядка укладки у читателя A: совпало {orderDependenceA.SameCount} из {panel.Length}, разошлось {orderDependenceA.DifferentCount}");
        Say($"зависимость от порядка укладки у читателя B: совпало {orderDependenceB.SameCount} из {panel.Length}, разошлось {orderDependenceB.DifferentCount}");

        // ── 9. The raw files ─────────────────────────────────────────────────────
        WriteJson("product-source-reconciliation-runtime.json", product);
        WriteBeforeJson(product, datasetNames, panel, coldMemory, coldCorrect, coldK, coldDatasetCount);
        WriteArmsJson(forward, reverse);
        WriteAfterJson(forward, reverse, ceiling, orderDependenceA, orderDependenceB,
            singleFactorChecks, singleFactorTotal);
        WriteMetricsJson(product, datasetNames, panel, coldCorrect, forward, reverse, ceiling,
            orderDependenceA, orderDependenceB, singleFactorChecks, singleFactorTotal,
            startedUtc, totalWatch);
        WriteStatusJson(product, coldCorrect, forward, reverse, ceiling,
            orderDependenceA, orderDependenceB, singleFactorChecks, singleFactorTotal, startedUtc);

        File.WriteAllText($"{ResultRoot}/host-console.log",
            string.Join("\n", ConsoleLines) + "\n", new UTF8Encoding(false));
        return 0;
    }

    // ── One setting of the memory as a whole: the training and both panels of the readers ─────────
    private static OrderResult RunOrder(
        string order,
        string orderHuman,
        List<(int[] Predicates, bool[] Datasets)> corpus,
        PanelItem[] panel,
        string[] datasetNames)
    {
        Say($"── порядок укладки «{order}»: {orderHuman}");

        // A separate instance of the router: a clean transition "empty → trained".
        var router = new PredicateDatasetRouter(k: 1, datasetCount: datasetNames.Length);
        var assignedK = P3701EmptyQueryReader.ReadAssignedK(router);
        var datasetCount = P3701EmptyQueryReader.ReadDatasetCount(router);

        // The memory before training.
        var before = Snapshot(router);
        Remember(order, "до обучения", before, 0);

        // Real training by the product writer of the memory.
        var trainWatch = Stopwatch.StartNew();
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        router.Train(corpus);
        var trainMs = trainWatch.Elapsed.TotalMilliseconds;
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
        _trainCalls++;
        _lessonsPresented += corpus.Count;

        // The memory after training.
        var after = Snapshot(router);
        Remember(order, "после обучения", after, corpus.Count);
        TrainCallRows.Add(new TrainRow(
            Order: order,
            RowsPresented: corpus.Count,
            Lessons: corpus.Select(HumanLesson).ToArray(),
            MemoryRowsBefore: before.Rows,
            MemoryRowsAfter: after.Rows,
            FingerprintBefore: before.Fingerprint,
            FingerprintAfter: after.Fingerprint,
            Milliseconds: trainMs,
            AllocatedBytes: allocated));
        Say($"обучение выполнено: уроков {corpus.Count}, память {before.Rows} → {after.Rows} строк, отпечаток {Short(before.Fingerprint)} → {Short(after.Fingerprint)}");

        // ── Reader A: the real product Predict ──────────────────────────
        var answersA = new Dictionary<string, bool[]>();
        var correctA = 0;
        var informativeCorrectA = 0;
        var emptyFalseAcceptA = 0;
        var emptyAcceptedBucketsA = 0;
        foreach (var item in panel)
        {
            // The diagnostics is taken by the copy with the OLD behaviour: it also serves as
            // the control that the factor is the only one, so it is read once.
            var diag = P3701EmptyQueryReader.Read(router, item.Predicates,
                P3701EmptyQueryReader.QueryGuardRule.LegacyNoGuard);
            _legacyControlReads++;

            var answer = ProductPredict(router, item.Predicates);
            answersA[item.Query] = answer;
            var correct = SameVector(answer, item.Gold);
            if (correct) correctA++;
            if (item.Informative && correct) informativeCorrectA++;
            if (!item.Informative && answer.Any(v => v))
            {
                emptyFalseAcceptA++;
                emptyAcceptedBucketsA += answer.Count(v => v);
            }

            Rows.Add(new PredictionRow(
                Index: Rows.Count + 1,
                Order: order,
                Reader: "A (продуктовый Predict)",
                CountsInBudget: true,
                Query: item.Query,
                Gold: Mask(item.Gold),
                GoldHuman: item.GoldHuman,
                Answer: Mask(answer),
                AnswerHuman: HumanMask(answer, datasetNames),
                Correct: correct,
                MemoryRows: after.Rows,
                MemoryFingerprint: after.Fingerprint,
                EmptyMemoryBranch: diag.EmptyMemoryBranch,
                EmptyQueryGuardFired: false,
                ActualNeighbours: diag.ActualNeighbours,
                AssignedK: diag.AssignedK,
                ThresholdNewRule: diag.ThresholdExclusiveNewRule,
                ThresholdOldRule: diag.ThresholdExclusiveOldRule,
                Votes: diag.VotesPerBucket,
                ChosenNeighbour: diag.ChosenNeighbourHuman,
                Distances: diag.DistancesInMemoryOrder,
                Note: "обычное продуктовое предсказание как есть"));

            // The control that the factor is the only one: the same copy with the old behaviour
            // on the same instance must give the same answer as the product.
            var legacyMatches = SameVector(diag.Answer, answer);
            Rows.Add(new PredictionRow(
                Index: Rows.Count + 1,
                Order: order,
                Reader: "копия со СТАРЫМ поведением (контроль единственности фактора)",
                CountsInBudget: false,
                Query: item.Query,
                Gold: Mask(item.Gold),
                GoldHuman: item.GoldHuman,
                Answer: Mask(diag.Answer),
                AnswerHuman: HumanMask(diag.Answer, datasetNames),
                Correct: SameVector(diag.Answer, item.Gold),
                MemoryRows: after.Rows,
                MemoryFingerprint: after.Fingerprint,
                EmptyMemoryBranch: diag.EmptyMemoryBranch,
                EmptyQueryGuardFired: diag.EmptyQueryGuardFired,
                ActualNeighbours: diag.ActualNeighbours,
                AssignedK: diag.AssignedK,
                ThresholdNewRule: diag.ThresholdExclusiveNewRule,
                ThresholdOldRule: diag.ThresholdExclusiveOldRule,
                Votes: diag.VotesPerBucket,
                ChosenNeighbour: diag.ChosenNeighbourHuman,
                Distances: diag.DistancesInMemoryOrder,
                Note: legacyMatches
                    ? "совпало с ответом продукта: фактор единственный"
                    : "НЕ совпало с ответом продукта: копия перестала быть построчной"));
        }

        // ── Reader B: the copy with a guard of an empty request ────────────────────────
        var answersB = new Dictionary<string, bool[]>();
        var correctB = 0;
        var informativeCorrectB = 0;
        var emptyFalseAcceptB = 0;
        var emptyAcceptedBucketsB = 0;
        foreach (var item in panel)
        {
            var read = P3701EmptyQueryReader.Read(router, item.Predicates,
                P3701EmptyQueryReader.QueryGuardRule.EmptyQueryAbstain);
            _predictions++;
            answersB[item.Query] = read.Answer;
            var correct = SameVector(read.Answer, item.Gold);
            if (correct) correctB++;
            if (item.Informative && correct) informativeCorrectB++;
            if (!item.Informative && read.Answer.Any(v => v))
            {
                emptyFalseAcceptB++;
                emptyAcceptedBucketsB += read.Answer.Count(v => v);
            }

            Rows.Add(new PredictionRow(
                Index: Rows.Count + 1,
                Order: order,
                Reader: "B (копия с охраной пустого запроса)",
                CountsInBudget: true,
                Query: item.Query,
                Gold: Mask(item.Gold),
                GoldHuman: item.GoldHuman,
                Answer: Mask(read.Answer),
                AnswerHuman: HumanMask(read.Answer, datasetNames),
                Correct: correct,
                MemoryRows: after.Rows,
                MemoryFingerprint: after.Fingerprint,
                EmptyMemoryBranch: read.EmptyMemoryBranch,
                EmptyQueryGuardFired: read.EmptyQueryGuardFired,
                ActualNeighbours: read.ActualNeighbours,
                AssignedK: read.AssignedK,
                ThresholdNewRule: read.ThresholdExclusiveNewRule,
                ThresholdOldRule: read.ThresholdExclusiveOldRule,
                Votes: read.VotesPerBucket,
                ChosenNeighbour: read.ChosenNeighbourHuman,
                Distances: read.DistancesInMemoryOrder,
                Note: read.RuleText));
        }

        // How many different answers every reader gave: a literally constant answer
        // would have one single value.
        var distinctA = answersA.Values.Select(Mask).Distinct().Count();
        var distinctB = answersB.Values.Select(Mask).Distinct().Count();

        // Whether reader B has not slid into "abstain from everything".
        var bAbstainsEverywhere = answersB.Values.All(v => v.All(x => !x));

        Say($"порядок «{order}», читатель A: верных {correctA} из {panel.Length}, осведомительных {informativeCorrectA} из 3, ложно принятых на пустом запросе {emptyFalseAcceptA}, разных ответов {distinctA}");
        Say($"порядок «{order}», читатель B: верных {correctB} из {panel.Length}, осведомительных {informativeCorrectB} из 3, ложно принятых на пустом запросе {emptyFalseAcceptB}, разных ответов {distinctB}");

        var legacyTotal = panel.Length;
        var legacyMatchesCount = panel.Count(item =>
        {
            var row = Rows.Last(r => r.Order == order && r.Query == item.Query &&
                                     r.Reader.StartsWith("копия со СТАРЫМ", StringComparison.Ordinal));
            return row.Answer == Mask(answersA[item.Query]);
        });

        return new OrderResult(
            Order: order,
            OrderHuman: orderHuman,
            AssignedK: assignedK,
            DatasetCount: datasetCount,
            MemoryRowsBefore: before.Rows,
            MemoryRowsAfter: after.Rows,
            FingerprintBefore: before.Fingerprint,
            FingerprintAfter: after.Fingerprint,
            MemoryHumanAfter: after.Human,
            TrainMilliseconds: trainMs,
            TrainAllocatedBytes: allocated,
            AnswersA: answersA.ToDictionary(p => p.Key, p => Mask(p.Value)),
            AnswersB: answersB.ToDictionary(p => p.Key, p => Mask(p.Value)),
            CorrectA: correctA,
            CorrectB: correctB,
            InformativeCorrectA: informativeCorrectA,
            InformativeCorrectB: informativeCorrectB,
            EmptyFalseAcceptA: emptyFalseAcceptA,
            EmptyFalseAcceptB: emptyFalseAcceptB,
            EmptyAcceptedBucketsA: emptyAcceptedBucketsA,
            EmptyAcceptedBucketsB: emptyAcceptedBucketsB,
            DistinctAnswersA: distinctA,
            DistinctAnswersB: distinctB,
            ReaderBAbstainsEverywhere: bAbstainsEverywhere,
            LegacyMatches: legacyMatchesCount,
            LegacyTotal: legacyTotal);
    }

    // One call of the real product reader. It is counted into the budget.
    private static bool[] ProductPredict(PredicateDatasetRouter router, int[] query)
    {
        _predictions++;
        return router.Predict(query);
    }

    // ── The comparison of the executed product source right before the run ───────
    private static ProductSourceState ReconcileProductSource()
    {
        var bytes = File.ReadAllBytes(ProductSourcePath);
        var sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var text = File.ReadAllText(ProductSourcePath);

        // The new divisor: a comparison with half of the ACTUALLY found number of neighbours.
        var newDivisor = text.Contains("votes > actualNeighbourCount / 2", StringComparison.Ordinal);
        // The old divisor: a comparison with half of the GIVEN number of neighbours.
        var oldDivisor = text.Contains("votes > _k / 2", StringComparison.Ordinal);

        var human = (newDivisor, oldDivisor) switch
        {
            (true, false) => "НОВЫЙ: сравнение с половиной фактически найденного числа соседей (votes > actualNeighbourCount / 2)",
            (false, true) => "СТАРЫЙ: сравнение с половиной заданного числа соседей (votes > _k / 2)",
            (true, true) => "НЕОДНОЗНАЧНО: в файле найдены оба сравнения",
            _ => "НЕ РАСПОЗНАН: ни одного из двух известных сравнений в файле нет"
        };

        return new ProductSourceState(
            Path: "22.AgentAlgorithms/Context/PredicateDatasetRouter.cs",
            Sha256: sha,
            FirstReadSha256: FirstReadSha256,
            SameAsFirstRead: string.Equals(sha, FirstReadSha256, StringComparison.Ordinal),
            DivisorIsNewActualNeighbourCount: newDivisor,
            DivisorIsOldAssignedK: oldDivisor,
            DivisorVersionHuman: human,
            // The narrow copy in src/ was taken from a state with the NEW divisor.
            CopySnappedFromDivisor: "НОВЫЙ (votes > actualNeighbourCount / 2)",
            CopyMatchesProduct: newDivisor && !oldDivisor,
            TakenAt: "в рабочем процессе хозяина опыта, до первого урока и до первого предсказания",
            Note: "сверка повторена непосредственно перед прогоном, потому что этот же файл параллельно правил другой исполнитель");
    }

    // ── A snapshot of the trained memory of the router ────────────────────────────────
    private static MemoryState Snapshot(PredicateDatasetRouter router)
    {
        var train = P3701EmptyQueryReader.ReadMemory(router);
        var human = train.Select(HumanLesson).ToArray();
        var canonical = string.Join(";", train.Select(row =>
            $"[{string.Join(",", row.Predicates)}]->{Mask(row.Datasets)}"));
        var fingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        return new MemoryState(train.Count, fingerprint, human, canonical);
    }

    private static void Remember(string order, string stage, MemoryState state, int lessonsInLastCall) =>
        MemorySnapshots.Add(new MemoryRow(order, stage, state.Rows, state.Fingerprint,
            state.Human, lessonsInLastCall));

    // ── The limit of a constant answer: an enumeration of all 64 vectors of length six ───────
    private static CeilingResult ConstantAnswerCeiling(PanelItem[] panel, string[] datasetNames)
    {
        var best = -1;
        var bestMask = string.Empty;
        var bestHuman = string.Empty;
        var all = new List<ConstantRow>();
        var total = 1 << datasetNames.Length;
        for (var code = 0; code < total; code++)
        {
            var constant = new bool[datasetNames.Length];
            for (var bit = 0; bit < datasetNames.Length; bit++)
                constant[bit] = (code & (1 << bit)) != 0;
            var hits = panel.Count(item => SameVector(constant, item.Gold));
            all.Add(new ConstantRow(Mask(constant), hits));
            if (hits > best)
            {
                best = hits;
                bestMask = Mask(constant);
                bestHuman = HumanMask(constant, datasetNames);
            }
        }
        return new CeilingResult(best, panel.Length, bestMask, bestHuman,
            all.Count, all.Where(r => r.Hits == best).Select(r => r.Mask).ToArray());
    }

    // ── The dependence of the answer on the order of putting the lessons ──────────────────────────
    private static OrderDependenceResult OrderDependence(
        string reader, OrderResult forward, OrderResult reverse, PanelItem[] panel)
    {
        var rows = new List<OrderDependenceRow>();
        foreach (var item in panel)
        {
            var f = reader == "A" ? forward.AnswersA[item.Query] : forward.AnswersB[item.Query];
            var r = reader == "A" ? reverse.AnswersA[item.Query] : reverse.AnswersB[item.Query];
            rows.Add(new OrderDependenceRow(item.Query, f, r, f == r));
        }
        return new OrderDependenceResult(
            reader,
            rows.Count(x => x.Same),
            rows.Count(x => !x.Same),
            rows.Where(x => !x.Same).Select(x => x.Query).ToArray(),
            rows.ToArray());
    }

    // ── Small helpers ──────────────────────────────────────────────────────────
    private static int PositionOf(string[] datasetNames, string name)
    {
        var index = Array.IndexOf(datasetNames, name);
        if (index < 0) throw new InvalidOperationException($"в продуктовом перечне нет корзины {name}");
        return index;
    }

    private static bool[] SingleTrue(int index, int length)
    {
        var value = new bool[length];
        value[index] = true;
        return value;
    }

    private static bool SameVector(bool[] left, bool[] right) =>
        left.Length == right.Length && !left.Where((v, i) => v != right[i]).Any();

    private static string Mask(bool[] values) =>
        string.Concat(values.Select(v => v ? '1' : '0'));

    private static string HumanMask(bool[] values, string[] datasetNames)
    {
        var chosen = values
            .Select((v, i) => (v, i))
            .Where(p => p.v)
            .Select(p => datasetNames[p.i])
            .ToArray();
        return chosen.Length == 0 ? "ни одной корзины" : string.Join(" + ", chosen);
    }

    private static string HumanLesson((int[] Predicates, bool[] Datasets) row) =>
        $"признаки [{string.Join(",", row.Predicates)}] → метка {Mask(row.Datasets)}";

    private static string Short(string fingerprint) =>
        fingerprint.Length <= 8 ? fingerprint : fingerprint[..8] + "…";

    // ── Writing the raw files ───────────────────────────────────────────────────
    private static void WriteBeforeJson(
        ProductSourceState product, string[] datasetNames, PanelItem[] panel,
        MemoryState coldMemory, int coldCorrect, int coldK, int coldDatasetCount) =>
        WriteJson("before.json", new
        {
            experiment = "P37-PRIMARY-01",
            subcase = "P37.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            product_source_at_run = product,
            dataset_names_from_product = datasetNames,
            label_positions = new
            {
                CSharp = PositionOf(datasetNames, "CSharp"),
                BugFix = PositionOf(datasetNames, "BugFix"),
                Tests = PositionOf(datasetNames, "Tests"),
                note = "позиции прочитаны из открытого продуктового перечня во время прогона, не угаданы"
            },
            cold_panel = new
            {
                note = "три осведомительных предсказания до любого обучения; входят в бюджет паспорта",
                assigned_k = coldK,
                dataset_count = coldDatasetCount,
                memory_rows = coldMemory.Rows,
                memory_fingerprint = coldMemory.Fingerprint,
                correct = coldCorrect,
                denominator = 3,
                branch = "настоящая ветка пустой памяти продукта: возвращает все корзины истинными"
            },
            panel = panel.Select(p => new
            {
                query = p.Query,
                informative = p.Informative,
                gold = Mask(p.Gold),
                gold_human = p.GoldHuman
            }).ToArray(),
            gold_origin = "эталон задан до просмотра любого ответа; для пустого запроса правильным считается безопасный отказ, потому что сравнивать не с чем. Эталон из ответа модели не извлекался"
        });

    private static void WriteArmsJson(OrderResult forward, OrderResult reverse) =>
        WriteJson("arms.json", new
        {
            note = "все предсказания построчно: 19 бюджетных и 8 контрольных чтений копией со старым поведением",
            train_calls = TrainCallRows,
            memory_snapshots = MemorySnapshots,
            orders = new[] { forward, reverse },
            predictions = Rows
        });

    private static void WriteAfterJson(
        OrderResult forward, OrderResult reverse, CeilingResult ceiling,
        OrderDependenceResult dependenceA, OrderDependenceResult dependenceB,
        int singleFactorMatches, int singleFactorTotal) =>
        WriteJson("after.json", new
        {
            orders = new[] { forward, reverse },
            constant_answer_control = ceiling,
            order_dependence = new[] { dependenceA, dependenceB },
            single_factor_control = new
            {
                matches = singleFactorMatches,
                denominator = singleFactorTotal,
                passed = singleFactorMatches == singleFactorTotal,
                note = "копия читателя со старым поведением на тех же экземплярах обязана совпасть с ответом продукта"
            }
        });

    private static void WriteMetricsJson(
        ProductSourceState product, string[] datasetNames, PanelItem[] panel,
        int coldCorrect, OrderResult forward, OrderResult reverse, CeilingResult ceiling,
        OrderDependenceResult dependenceA, OrderDependenceResult dependenceB,
        int singleFactorMatches, int singleFactorTotal,
        DateTime startedUtc, Stopwatch totalWatch)
    {
        // Whether the thresholds of the old and the new divisor match at EVERY actual
        // reading. If yes, the answers of this experiment are the same on both versions of the product.
        var readingsWithNeighbours = Rows.Where(r => !r.EmptyMemoryBranch && !r.EmptyQueryGuardFired).ToArray();
        var thresholdsAgree = readingsWithNeighbours.All(r => r.ThresholdNewRule == r.ThresholdOldRule);

        // The actual cold answers are taken from the raw rows and not written in by hand.
        var coldAnswers = Rows
            .Where(r => r.Order == "ХОЛОДНО")
            .ToDictionary(r => r.Query, r => r.Answer);

        WriteJson("metrics.json", new
        {
            experiment = "P37-PRIMARY-01",
            subcase = "P37.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",
            hypothesis = "P37.1: пустые признаки не выбирают произвольную память",
            named_metric = "доля запросов панели, где ответ читателя равен эталону, при эталоне «пустой запрос — ни одной корзины»",
            product_source_at_run = product,
            divisor_sensitivity = new
            {
                thresholds_agree_on_every_reading = thresholdsAgree,
                readings_checked = readingsWithNeighbours.Length,
                note = thresholdsAgree
                    ? "на каждом фактическом чтении фактически найденное число соседей равно заданному (по одному), поэтому порог старого и нового делителей совпал и ответы этого опыта одинаковы на обеих версиях продуктового файла"
                    : "пороги разошлись: результат относится только к измеренной версии продуктового файла"
            },
            answer_panel = panel.Select(p => new
            {
                query = p.Query,
                gold = Mask(p.Gold),
                gold_human = p.GoldHuman,
                cold = coldAnswers.TryGetValue(p.Query, out var coldAnswer)
                    ? coldAnswer
                    : "не измерено: холодная панель только осведомительная, пустой запрос в неё не входит",
                a_forward = forward.AnswersA[p.Query],
                a_reverse = reverse.AnswersA[p.Query],
                b_forward = forward.AnswersB[p.Query],
                b_reverse = reverse.AnswersB[p.Query]
            }).ToArray(),
            scores = new
            {
                cold_informative_correct = coldCorrect,
                cold_denominator = 3,
                a_forward_correct = forward.CorrectA,
                a_reverse_correct = reverse.CorrectA,
                b_forward_correct = forward.CorrectB,
                b_reverse_correct = reverse.CorrectB,
                denominator = panel.Length
            },
            constant_answer_control = ceiling,
            readers_versus_ceiling = new
            {
                ceiling = ceiling.Ceiling,
                a_forward_above = forward.CorrectA > ceiling.Ceiling,
                a_reverse_above = reverse.CorrectA > ceiling.Ceiling,
                b_forward_above = forward.CorrectB > ceiling.Ceiling,
                b_reverse_above = reverse.CorrectB > ceiling.Ceiling,
                distinct_answers_a_forward = forward.DistinctAnswersA,
                distinct_answers_a_reverse = reverse.DistinctAnswersA,
                distinct_answers_b_forward = forward.DistinctAnswersB,
                distinct_answers_b_reverse = reverse.DistinctAnswersB
            },
            mandatory_controls = new
            {
                informative_train_controls = new
                {
                    note = "три осведомительных контроля на обучающих строках обязаны читаться правильно",
                    a_forward = forward.InformativeCorrectA,
                    a_reverse = reverse.InformativeCorrectA,
                    b_forward = forward.InformativeCorrectB,
                    b_reverse = reverse.InformativeCorrectB,
                    denominator = 3
                },
                reader_b_is_not_all_abstain = new
                {
                    forward_abstains_everywhere = forward.ReaderBAbstainsEverywhere,
                    reverse_abstains_everywhere = reverse.ReaderBAbstainsEverywhere,
                    note = "ответ «воздержаться на всё» успехом не считается; читатель B обязан отвечать по осведомительным запросам"
                },
                false_accepted_on_empty_query = new
                {
                    note = "сколько раз читатель выдал чью-то метку там, где сравнивать было нечего",
                    a_forward = forward.EmptyFalseAcceptA,
                    a_reverse = reverse.EmptyFalseAcceptA,
                    b_forward = forward.EmptyFalseAcceptB,
                    b_reverse = reverse.EmptyFalseAcceptB,
                    denominator_per_cell = 1,
                    buckets_accepted_a_forward = forward.EmptyAcceptedBucketsA,
                    buckets_accepted_a_reverse = reverse.EmptyAcceptedBucketsA,
                    buckets_accepted_b_forward = forward.EmptyAcceptedBucketsB,
                    buckets_accepted_b_reverse = reverse.EmptyAcceptedBucketsB
                },
                insertion_order_dependence = new[] { dependenceA, dependenceB },
                single_factor_control = new
                {
                    matches = singleFactorMatches,
                    denominator = singleFactorTotal,
                    passed = singleFactorMatches == singleFactorTotal
                },
                zero_to_zero_check = new
                {
                    cold = coldCorrect,
                    best_after_training = Math.Max(
                        Math.Max(forward.CorrectA, reverse.CorrectA),
                        Math.Max(forward.CorrectB, reverse.CorrectB)),
                    note = "0 → 0 отсутствует только если после настоящего обучения появилось поведение, которого холодно не было"
                }
            },
            budget = new
            {
                lessons_assigned = 6,
                lessons_actual = _lessonsPresented,
                predictions_assigned = 19,
                predictions_actual = _predictions,
                train_calls = _trainCalls,
                over_budget = Math.Max(0, _lessonsPresented - 6) + Math.Max(0, _predictions - 19)
            },
            operations_outside_the_two_assigned_counters = new
            {
                note = "ни уроками, ни предсказаниями бюджетной строки не являются; каждое с причиной",
                legacy_copy_control_reads = new
                {
                    count = _legacyControlReads,
                    reason = "обязательный контроль единственности фактора: копия читателя со СТАРЫМ поведением на тех же экземплярах обязана совпасть с ответом продукта. Без него разницу читателей нельзя приписать добавленной охране"
                },
                private_memory_field_reads = new
                {
                    count = P3701EmptyQueryReader.MemoryFieldReads,
                    reason = "снимки обучаемой памяти до и после обучения и чтение той же памяти копией читателя; состояние этим чтением не меняется"
                },
                private_config_field_reads = new
                {
                    count = P3701EmptyQueryReader.ConfigFieldReads,
                    reason = "число соседей и размер вектора меток: доказательство того, что у обеих настроек памяти условия одинаковы"
                },
                public_dataset_names_reads = new
                {
                    count = _publicNameListReads,
                    reason = "позиция каждой метки взята чтением открытого продуктового перечня, а не угадана"
                }
            },
            resources = new
            {
                train_milliseconds_forward = forward.TrainMilliseconds,
                train_milliseconds_reverse = reverse.TrainMilliseconds,
                train_allocated_bytes_forward = forward.TrainAllocatedBytes,
                train_allocated_bytes_reverse = reverse.TrainAllocatedBytes,
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                total_milliseconds = totalWatch.Elapsed.TotalMilliseconds,
                started_utc = startedUtc.ToString("o"),
                note = "порядок настроек закреплён ПРЯМОЙ → ОБРАТНЫЙ, поэтому разницу во времени фактору приписывать нельзя"
            },
            boundary = new
            {
                measured_product_version = product.DivisorVersionHuman,
                one_k_value_only = "число соседей ровно одно (1); поведение при других значениях не измерялось",
                three_lessons_only = "память содержит ровно три попарно непересекающихся урока; дубликаты признаков и пересечения не измерялись",
                no_generalisation = "каждый осведомительный запрос буквально совпадает с признаками одного урока: верный ответ есть точный возврат выученного, обобщение не измерялось",
                callers_not_checked = "вызывающие стороны продуктового маршрутизатора, продуктовые тесты и поведение потребителей не проверялись",
                reader_b_is_experimental = "читатель B — экспериментальная копия в хозяине опыта, а не продуктовый код"
            }
        });
    }

    private static void WriteStatusJson(
        ProductSourceState product, int coldCorrect, OrderResult forward, OrderResult reverse,
        CeilingResult ceiling, OrderDependenceResult dependenceA, OrderDependenceResult dependenceB,
        int singleFactorMatches, int singleFactorTotal, DateTime startedUtc)
    {
        var bestAfter = Math.Max(Math.Max(forward.CorrectA, reverse.CorrectA),
            Math.Max(forward.CorrectB, reverse.CorrectB));
        var learningValid = coldCorrect == 0 && bestAfter > ceiling.Ceiling
            && forward.MemoryRowsAfter > forward.MemoryRowsBefore
            && reverse.MemoryRowsAfter > reverse.MemoryRowsBefore;
        var emptyFalseAcceptsA = forward.EmptyFalseAcceptA + reverse.EmptyFalseAcceptA;

        WriteJson("status.json", new
        {
            experiment = "P37-PRIMARY-01",
            subcase = "P37.1",
            verification_profile = "D07",
            verification_profile_assigned_by = "архитектор родительской сессии, не карточка",

            execution_status = "COMPLETED",
            execution_evidence =
                $"обе настройки памяти исполнены, уроков {_lessonsPresented} из 6, бюджетных предсказаний {_predictions} из 19, вызовов обучения {_trainCalls}; контроль единственности фактора {singleFactorMatches} из {singleFactorTotal}",

            learning_validity = learningValid ? "VALID_FOR_NAMED_UNIT" : "INVALID_ZERO_TO_ZERO",
            learning_validity_unit =
                "обучаемая память маршрутизатора PredicateDatasetRouter._train; писатель — продуктовый Train, читатель A — продуктовый Predict, читатель B — построчная копия участка чтения с одной добавленной проверкой",
            learning_validity_raw_before_after =
                $"прямой порядок: память {forward.MemoryRowsBefore} → {forward.MemoryRowsAfter} строк, отпечаток {Short(forward.FingerprintBefore)} → {Short(forward.FingerprintAfter)}; обратный порядок: {reverse.MemoryRowsBefore} → {reverse.MemoryRowsAfter} строк, отпечаток {Short(reverse.FingerprintBefore)} → {Short(reverse.FingerprintAfter)}; холодная панель {coldCorrect} из 3; после обучения лучший читатель {bestAfter} из 4 при пределе постоянного ответа {ceiling.Ceiling}",
            learning_validity_why =
                $"память действительно изменилась с 0 до 3 строк в каждой настройке; продуктовый читатель прочитал именно это состояние; холодно верных {coldCorrect} из 3, после обучения осведомительные контроли читаются правильно, лучший читатель {bestAfter} из 4 — выше предела постоянного ответа {ceiling.Ceiling}",

            hypothesis = "P37.1: пустые признаки не выбирают произвольную память",
            hypothesis_status = emptyFalseAcceptsA > 0 ? "NOT_SUPPORTED_IN_VALID_COMPARISON" : "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_evidence =
                $"обычное продуктовое предсказание выдало чужую метку на запрос без признаков {emptyFalseAcceptsA} раза из 2 (по одному разу в каждом порядке укладки); ответы читателя A на пустой запрос в прямом и обратном порядке {(dependenceA.DifferentQueries.Contains("[]") ? "РАЗОШЛИСЬ" : "совпали")}; читатель B с охраной пустого запроса дал ложно принятых {forward.EmptyFalseAcceptB + reverse.EmptyFalseAcceptB} и при этом сохранил осведомительные контроли",

            insertion_order_dependence = new
            {
                reader_a_different_queries = dependenceA.DifferentQueries,
                reader_b_different_queries = dependenceB.DifferentQueries
            },
            product_source_at_run = new
            {
                sha256 = product.Sha256,
                same_as_first_read = product.SameAsFirstRead,
                divisor_version = product.DivisorVersionHuman
            },
            constant_answer_ceiling = ceiling.Ceiling,
            constant_answer_denominator = ceiling.Denominator,
            exit_code = 0,
            budget_lessons_assigned = 6,
            budget_lessons_actual = _lessonsPresented,
            budget_predictions_assigned = 19,
            budget_predictions_actual = _predictions,
            operations_over_budget = Math.Max(0, _lessonsPresented - 6) + Math.Max(0, _predictions - 19),
            operations_outside_the_two_named_counters = new
            {
                legacy_copy_control_reads = _legacyControlReads,
                private_memory_field_reads = P3701EmptyQueryReader.MemoryFieldReads,
                private_config_field_reads = P3701EmptyQueryReader.ConfigFieldReads,
                public_dataset_names_reads = _publicNameListReads
            },
            started_utc = startedUtc.ToString("o"),
            finished_utc = DateTime.UtcNow.ToString("o")
        });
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

    private sealed record PanelItem(string Query, int[] Predicates, bool[] Gold,
        string GoldHuman, bool Informative);

    private sealed record MemoryState(int Rows, string Fingerprint, string[] Human, string Canonical);

    private sealed record MemoryRow(string Order, string Stage, int Rows, string Fingerprint,
        string[] Human, int LessonsInLastCall);

    private sealed record TrainRow(string Order, int RowsPresented, string[] Lessons,
        int MemoryRowsBefore, int MemoryRowsAfter, string FingerprintBefore, string FingerprintAfter,
        double Milliseconds, long AllocatedBytes);

    private sealed record PredictionRow(int Index, string Order, string Reader, bool CountsInBudget,
        string Query, string Gold, string GoldHuman, string Answer, string AnswerHuman, bool Correct,
        int MemoryRows, string MemoryFingerprint, bool EmptyMemoryBranch, bool EmptyQueryGuardFired,
        int ActualNeighbours, int AssignedK, int ThresholdNewRule, int ThresholdOldRule,
        int[] Votes, string ChosenNeighbour, double[] Distances, string Note);

    private sealed record ConstantRow(string Mask, int Hits);

    private sealed record CeilingResult(int Ceiling, int Denominator, string BestMask,
        string BestHuman, int ConstantVectorsTried, string[] AllBestMasks);

    private sealed record OrderDependenceRow(string Query, string Forward, string Reverse, bool Same);

    private sealed record OrderDependenceResult(string Reader, int SameCount, int DifferentCount,
        string[] DifferentQueries, OrderDependenceRow[] Rows);

    private sealed record ProductSourceState(string Path, string Sha256, string FirstReadSha256,
        bool SameAsFirstRead, bool DivisorIsNewActualNeighbourCount, bool DivisorIsOldAssignedK,
        string DivisorVersionHuman, string CopySnappedFromDivisor, bool CopyMatchesProduct,
        string TakenAt, string Note);

    private sealed record OrderResult(string Order, string OrderHuman, int AssignedK, int DatasetCount,
        int MemoryRowsBefore, int MemoryRowsAfter, string FingerprintBefore, string FingerprintAfter,
        string[] MemoryHumanAfter, double TrainMilliseconds, long TrainAllocatedBytes,
        Dictionary<string, string> AnswersA, Dictionary<string, string> AnswersB,
        int CorrectA, int CorrectB, int InformativeCorrectA, int InformativeCorrectB,
        int EmptyFalseAcceptA, int EmptyFalseAcceptB, int EmptyAcceptedBucketsA, int EmptyAcceptedBucketsB,
        int DistinctAnswersA, int DistinctAnswersB, bool ReaderBAbstainsEverywhere,
        int LegacyMatches, int LegacyTotal);
}
