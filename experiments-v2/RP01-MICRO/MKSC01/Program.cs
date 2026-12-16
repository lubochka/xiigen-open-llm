// The host of experiment METHOD-KNN-TARGET-SCOPE-01.
//
// It performs exactly three commands assigned by the card: the preparation of the directory and the inputs,
// one training arm with a reading before and after, and the summary of the receipts already written.
// All the logic of the experiment is in the copied method memory; here there is only the order of the calls,
// the measurement of the cost and the writing of the evidence. The reference answers are kept in the host and
// are not passed to the trainer.

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using SemanticCompiler;
using SemanticCompiler.Prediction;

internal static class Program
{
    private const string ExperimentId = "METHOD-KNN-TARGET-SCOPE-01";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MKSC01";
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001";
    private const string Pin = "e5fbd6050bbdada4c2def5392ac8e2a7f3bb0e99";
    private const int Neighbours = 1;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    // The training inputs pinned by the card: four files with two outer methods each.
    private static readonly TrainRow[] TrainRows =
    [
        new("T1", 0, "class LessonOne { void BeforeFor(){for(int i=0;i<2;i++){}} int Target(){int Inner(int x){if(x<0)return 0;return x;}return 7;} }"),
        new("T2", 1, "class LessonTwo { void BeforeWhile(){while(false){}} int Target(){System.Func<int,int> f=x=>{try{return x;}catch{return 0;}};return 8;} }"),
        new("T3", 2, "class LessonThree { void BeforeIf(){if(true)return;} int Target(int x){if(x<0)return 0;return x;} }"),
        new("T4", 3, "class LessonFour { void BeforeTry(){try{}catch{}} int Target(){try{return 1;}catch{return 0;}} }")
    ];

    // Four queries: two targets and two negative controls. The reference does not go into the trainer.
    private static readonly QueryRow[] QueryRows =
    [
        new("Q1", "class QueryOne { void Query(){for(int q=0;q<3;q++){}} }", "Mixed", "uncalled local guard excluded"),
        new("Q2", "class QueryTwo { void Query(){while(false){}} }", "Mixed", "uncalled lambda handler excluded"),
        new("Q3", "class QueryThree { void Query(){if(true)return;} }", "Guard", "negative control: outer guard retained"),
        new("Q4", "class QueryFour { void Query(){try{}catch{}} }", "ErrorHandling", "negative control: outer handler retained")
    ];

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "--prepare")
                return Prepare(Normalize(args[1]));
            if (args.Length == 3 && args[0] == "--arm" && (args[1] == "A" || args[1] == "B"))
                return RunArm(args[1], Normalize(args[2]));
            if (args.Length == 2 && args[0] == "--summarize")
                return Summarize(Normalize(args[1]));

            Console.Error.WriteLine("MKSC_USAGE: --prepare <result-root> | --arm A|B <arm-root> | --summarize <result-root>");
            return 2;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"MKSC_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // ── The preparation: the directory and the inputs, not one call of extraction, training or reading ──

    private static int Prepare(string resultRoot)
    {
        if (resultRoot != ResultRoot)
            throw new ArgumentException($"MKSC_RESULT_ROOT_NOT_ASSIGNED: expected {ResultRoot}");
        if (Directory.Exists(resultRoot))
            throw new IOException("BLOCKED_PATH_EXISTS: preserved, nothing removed or overwritten");

        Directory.CreateDirectory(resultRoot);
        WriteNew($"{resultRoot}/study.json", new
        {
            experimentId = ExperimentId,
            pin = Pin,
            host = HostRoot,
            resultRoot,
            armPaths = new { A = $"{resultRoot}/A", B = $"{resultRoot}/B" },
            armOrder = new[] { "A", "B" },
            factor = new
            {
                A = "обучение хранит прежний набор примет следующего метода целиком",
                B = "обучение хранит для следующего метода отдельную проекцию: только управляющие операции внешнего метода, без невызванных вложенных локальных функций и лямбд",
                unchanged = new[]
                {
                    "сырые уроки и их порядок", "признаки текущего метода и запроса",
                    "расстояние Жаккара", "число соседей k=1", "соседство пар и их порядок",
                    "правило канонической категории"
                }
            },
            neighbours = Neighbours,
            data = new
            {
                trainFiles = TrainRows.Length, expectedMethodsPerFile = 2, expectedPairs = 4,
                queries = QueryRows.Length,
                goldDistribution = "две категории «смешанный», одна «охранная проверка», одна «обработка ошибок»",
                constantAnswerBaseline = "постоянный ответ «смешанный» даёт 2 из 4"
            },
            budgetPerArm = new { extract = 8, train = 1, predictBefore = 4, predictAfter = 4, neuralUpdates = 0, generate = 0, compile = 0 },
            noRetry = true,
            preparedUtc = DateTimeOffset.UtcNow
        });

        WriteNew($"{resultRoot}/inputs.json", new
        {
            train = TrainRows.Select(row => new { id = row.Id, fileId = row.FileId, source = row.Source }).ToArray(),
            queries = QueryRows.Select(row => new { id = row.Id, source = row.Source, expected = row.Expected, purpose = row.Purpose }).ToArray()
        });

        Console.WriteLine($"PREPARED {resultRoot}");
        return 0;
    }

    // ── One arm: the extraction, one training, a reading before and after ──────────────────────

    private static int RunArm(string arm, string armRoot)
    {
        if (armRoot != $"{ResultRoot}/{arm}")
            throw new ArgumentException($"MKSC_ARM_ROOT_NOT_ASSIGNED: expected {ResultRoot}/{arm}");
        if (!File.Exists($"{ResultRoot}/study.json") || !File.Exists($"{ResultRoot}/inputs.json"))
            throw new IOException("MKSC_PREPARE_MISSING: run --prepare first");
        if (Directory.Exists(armRoot))
            throw new IOException("BLOCKED_PATH_EXISTS: arm output preserved, not replayed");

        using var process = Process.GetCurrentProcess();
        var startedUtc = DateTimeOffset.UtcNow;
        Directory.CreateDirectory(armRoot);
        WriteNew($"{armRoot}/issued.json", new
        {
            experimentId = ExperimentId, arm, pid = process.Id,
            useTargetScope = arm == "B", neighbours = Neighbours,
            issuedUtc = startedUtc.ToString("O"), noRetry = true
        });

        var inputBytes = File.ReadAllBytes($"{ResultRoot}/inputs.json");
        using var inputs = JsonDocument.Parse(inputBytes);
        var trainInput = inputs.RootElement.GetProperty("train").EnumerateArray()
            .Select(row => new TrainRow(row.GetProperty("id").GetString()!,
                (short)row.GetProperty("fileId").GetInt32(), row.GetProperty("source").GetString()!))
            .ToArray();
        var queryInput = inputs.RootElement.GetProperty("queries").EnumerateArray()
            .Select(row => new QueryRow(row.GetProperty("id").GetString()!, row.GetProperty("source").GetString()!,
                row.GetProperty("expected").GetString()!, row.GetProperty("purpose").GetString()!))
            .ToArray();

        // Stage 1: the extraction of the lessons with the scope projection and the extraction of the queries. A common path,
        // the same in both arms; its cost is measured separately from the training and the reading.
        var extractWatch = Stopwatch.StartNew();
        var extractCpu0 = process.TotalProcessorTime;
        var extractAllocated0 = GC.GetAllocatedBytesForCurrentThread();

        var methods = new List<PackedMethod>();
        var scopeMap = new Dictionary<(short FileId, int IndexInFile), HashSet<string>>();
        var extractCalls = 0;
        foreach (var row in trainInput)
        {
            var material = Require(MethodExtractor.ExtractWithTargetScope(row.Source, row.FileId));
            extractCalls++;
            methods.AddRange(material.Methods);
            foreach (var entry in material.TargetScopes)
                scopeMap[entry.Key] = entry.Value;
        }

        var queryMethods = new List<PackedMethod>();
        foreach (var row in queryInput)
        {
            var material = Require(MethodExtractor.ExtractWithTargetScope(row.Source, fileId: 100));
            extractCalls++;
            if (material.Methods.Count != 1)
                throw new InvalidOperationException($"MKSC_QUERY_METHOD_COUNT_UNEXPECTED: {row.Id} -> {material.Methods.Count}");
            queryMethods.Add(material.Methods[0]);
        }

        extractWatch.Stop();
        var extractCost = new Cost(extractWatch, (process.TotalProcessorTime - extractCpu0).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - extractAllocated0);

        if (methods.Count != 8)
            throw new InvalidOperationException($"MKSC_TRAIN_METHOD_COUNT_UNEXPECTED: {methods.Count}");
        if (scopeMap.Count != methods.Count)
            throw new InvalidOperationException($"MKSC_SCOPE_MAP_INCOMPLETE: {scopeMap.Count}");

        // Stage 2: one fresh trainer. Both arms receive the projection material, only the flag
        // tells them apart; the number of neighbours is the same.
        var predictor = new MethodKnnPredictor(k: Neighbours, targetScopes: scopeMap, useTargetScope: arm == "B");
        var observations = new List<object>();
        var phase = "before";
        predictor.PredictionObserver = observation => observations.Add(new
        {
            phase,
            trainingPairs = observation.TrainingPairs,
            k = observation.K,
            winner = observation.Winner,
            neighbours = observation.Neighbours.Select(neighbour => new
            {
                currentFileId = neighbour.FileId,
                currentIndexInFile = neighbour.IndexInFile,
                distance = neighbour.Distance,
                nextCanonicalType = neighbour.NextCanonicalType
            }).ToArray()
        });

        // Stage 3: four readings before the training.
        var beforeWatch = Stopwatch.StartNew();
        var beforeCpu0 = process.TotalProcessorTime;
        var beforeAllocated0 = GC.GetAllocatedBytesForCurrentThread();
        var before = queryMethods.Select(query => predictor.Predict(query)).ToArray();
        beforeWatch.Stop();
        var beforeCost = new Cost(beforeWatch, (process.TotalProcessorTime - beforeCpu0).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - beforeAllocated0);

        // Stage 4: one real training on the whole ordered input.
        var trainWatch = Stopwatch.StartNew();
        var trainCpu0 = process.TotalProcessorTime;
        var trainAllocated0 = GC.GetAllocatedBytesForCurrentThread();
        predictor.Train(methods);
        trainWatch.Stop();
        var trainCost = new Cost(trainWatch, (process.TotalProcessorTime - trainCpu0).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - trainAllocated0);

        if (predictor.TrainingSize != 4)
            throw new InvalidOperationException($"MKSC_TRAINING_SIZE_UNEXPECTED: {predictor.TrainingSize}");

        // Stage 5: four readings after the training, the same queries and the same features.
        phase = "after";
        var afterWatch = Stopwatch.StartNew();
        var afterCpu0 = process.TotalProcessorTime;
        var afterAllocated0 = GC.GetAllocatedBytesForCurrentThread();
        var after = queryMethods.Select(query => predictor.Predict(query)).ToArray();
        afterWatch.Stop();
        var afterCost = new Cost(afterWatch, (process.TotalProcessorTime - afterCpu0).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - afterAllocated0);

        var pairs = predictor.SnapshotPairs();
        process.Refresh();

        WriteNew($"{armRoot}/arm.json", new
        {
            experimentId = ExperimentId, arm, pin = Pin,
            useTargetScope = arm == "B",
            neighbours = Neighbours,
            inputsSha256 = Sha(inputBytes),
            observedCounts = new
            {
                extractCalls,
                trainMethods = methods.Count,
                queryMethods = queryMethods.Count,
                trainCalls = 1,
                predictBefore = before.Length,
                predictAfter = after.Length,
                trainingPairsAfter = predictor.TrainingSize
            },
            queries = queryInput.Select((row, index) => new
            {
                row.Id, row.Purpose,
                gold = row.Expected,
                kinds = queryMethods[index].KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
                packed = queryMethods[index].PackedString,
                before = before[index],
                after = after[index],
                correctBefore = before[index] == row.Expected,
                correctAfter = after[index] == row.Expected,
                falseGuardOrErrorAfter = (after[index] == "Guard" || after[index] == "ErrorHandling") && after[index] != row.Expected
            }).ToArray(),
            correct = new
            {
                before = before.Where((value, index) => value == queryInput[index].Expected).Count(),
                after = after.Where((value, index) => value == queryInput[index].Expected).Count(),
                total = queryInput.Length,
                targetRows = new
                {
                    ids = new[] { "Q1", "Q2" },
                    before = before.Take(2).Where((value, index) => value == queryInput[index].Expected).Count(),
                    after = after.Take(2).Where((value, index) => value == queryInput[index].Expected).Count()
                },
                controlRows = new
                {
                    ids = new[] { "Q3", "Q4" },
                    before = before.Skip(2).Where((value, index) => value == queryInput[index + 2].Expected).Count(),
                    after = after.Skip(2).Where((value, index) => value == queryInput[index + 2].Expected).Count()
                }
            },
            trainMethods = methods.Select(method => new
            {
                method.FileId, method.IndexInFile, method.PackedString,
                kinds = method.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
                targetScopeKinds = scopeMap[(method.FileId, method.IndexInFile)].OrderBy(kind => kind, StringComparer.Ordinal).ToArray()
            }).ToArray(),
            trainedPairs = pairs.Select(pair => new
            {
                pair.CurrentFileId, pair.CurrentIndexInFile, pair.CurrentKinds,
                pair.NextFileId, pair.NextIndexInFile, pair.NextKinds
            }).ToArray(),
            scopeOverhead = new
            {
                mapEntries = scopeMap.Count,
                totalScopeElements = scopeMap.Values.Sum(set => set.Count),
                totalOriginalKindElements = methods.Sum(method => method.KindBag.Count),
                note = "Структурная цена проекции: сколько дополнительных наборов и элементов живёт рядом с исходными наборами примет."
            },
            observations,
            costs = new
            {
                extractAndScopeProducer = extractCost.ToPayload(),
                predictBefore = beforeCost.ToPayload(),
                train = trainCost.ToPayload(),
                predictAfter = afterCost.ToPayload(),
                combinedMeasuredIntervals = new
                {
                    wallMilliseconds = extractCost.WallMs + beforeCost.WallMs + trainCost.WallMs + afterCost.WallMs,
                    cpuMilliseconds = extractCost.CpuMs + beforeCost.CpuMs + trainCost.CpuMs + afterCost.CpuMs,
                    allocatedBytes = extractCost.AllocatedBytes + beforeCost.AllocatedBytes + trainCost.AllocatedBytes + afterCost.AllocatedBytes,
                    note = "Интервалы не вложены друг в друга, поэтому их сумма осмысленна."
                },
                wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
                stopwatchFrequency = Stopwatch.Frequency,
                limitation = "Один короткий процесс на плечо; время включает прогрев среды и разовую компиляцию."
            },
            startedUtc, completedUtc = DateTimeOffset.UtcNow
        });

        Console.WriteLine($"ARM_{arm}_DONE correctAfter={after.Where((value, index) => value == queryInput[index].Expected).Count()}/4 pairs={predictor.TrainingSize}");
        return 0;
    }

    // ── The summary: only the receipts already written, not one call of the trainer ────────────

    private static int Summarize(string resultRoot)
    {
        if (resultRoot != ResultRoot)
            throw new ArgumentException($"MKSC_RESULT_ROOT_NOT_ASSIGNED: expected {ResultRoot}");
        if (File.Exists($"{resultRoot}/summary.json"))
            throw new IOException("BLOCKED_PATH_EXISTS: summary preserved");

        using var armA = JsonDocument.Parse(File.ReadAllText($"{resultRoot}/A/arm.json"));
        using var armB = JsonDocument.Parse(File.ReadAllText($"{resultRoot}/B/arm.json"));
        var a = armA.RootElement;
        var b = armB.RootElement;

        var rows = a.GetProperty("queries").EnumerateArray().Zip(b.GetProperty("queries").EnumerateArray(),
            (left, right) => new
            {
                id = left.GetProperty("Id").GetString(),
                gold = left.GetProperty("gold").GetString(),
                purpose = left.GetProperty("Purpose").GetString(),
                beforeA = left.GetProperty("before").GetString(),
                afterA = left.GetProperty("after").GetString(),
                beforeB = right.GetProperty("before").GetString(),
                afterB = right.GetProperty("after").GetString(),
                sameQueryKinds = left.GetProperty("kinds").GetRawText() == right.GetProperty("kinds").GetRawText()
            }).ToArray();

        WriteNew($"{resultRoot}/summary.json", new
        {
            experimentId = ExperimentId,
            source = new { A = $"{resultRoot}/A/arm.json", B = $"{resultRoot}/B/arm.json" },
            modelCallsHere = 0,
            rows,
            correct = new
            {
                beforeA = a.GetProperty("correct").GetProperty("before").GetInt32(),
                afterA = a.GetProperty("correct").GetProperty("after").GetInt32(),
                beforeB = b.GetProperty("correct").GetProperty("before").GetInt32(),
                afterB = b.GetProperty("correct").GetProperty("after").GetInt32(),
                total = a.GetProperty("correct").GetProperty("total").GetInt32()
            },
            sameQueryFeatures = rows.All(row => row.sameQueryKinds),
            trainingPairs = new
            {
                A = a.GetProperty("observedCounts").GetProperty("trainingPairsAfter").GetInt32(),
                B = b.GetProperty("observedCounts").GetProperty("trainingPairsAfter").GetInt32()
            },
            costs = new
            {
                A = a.GetProperty("costs").Clone(),
                B = b.GetProperty("costs").Clone()
            },
            summarizedUtc = DateTimeOffset.UtcNow
        });

        Console.WriteLine($"SUMMARIZED {resultRoot}/summary.json");
        return 0;
    }

    // ── Small helpers ──────────────────────────────────────────────────────────────────────────

    private sealed record TrainRow(string Id, short FileId, string Source);

    private sealed record QueryRow(string Id, string Source, string Expected, string Purpose);

    private sealed record Cost(double WallMs, long ElapsedTicks, double CpuMs, long AllocatedBytes)
    {
        public Cost(Stopwatch watch, double cpuMs, long allocatedBytes)
            : this(watch.Elapsed.TotalMilliseconds, watch.ElapsedTicks, cpuMs, allocatedBytes) { }

        public object ToPayload() => new
        {
            wallMilliseconds = WallMs,
            elapsedTicks = ElapsedTicks,
            cpuMilliseconds = CpuMs,
            allocatedBytes = AllocatedBytes
        };
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException($"{result.ErrorCode}:{result.ErrorMessage}");

    private static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static string Sha(byte[] bytes) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        JsonSerializer.Serialize(writer, payload, Json);
    }
}
