// The resource measurement R28-S1, part three: how much time and memory
// the choice of the next token costs by the FORMER rule and by the PRESENT rule on one and the same
// numbers.
//
// WHAT IS COMPARED HERE.
//   Arm A is the former rule: with the number of candidates set, the cut-off by the probability
//             sum was silently not performed. It lives as a local copy in
//             src/LegacyPrecedenceSampler.cs; the product file is not touched.
//   Arm B is the present rule of the product: first the mask by the number of candidates,
//             then the cut-off by the probability sum over those selected. What is called is
//             the real product 09.Inference/Sampler.cs through the bridge.
//
// WHAT THIS DOES NOT PROVE. This is a measurement of time and memory. It says nothing
// about the quality of the output, the rightness of the answers and the usefulness of the transfer. No training
// is launched here, no model is loaded, there is not a single new pass of a model:
// the logits are taken from the already saved readings of experiment eight.
//
// The product code, the product tests, the historical files of experiment eight, its
// receipts, the experimental copy of the second arm and the card are not changed.

using System.Diagnostics; // The precise timer and the information about the process are taken from here.
using System.Globalization; // The invariant culture for the numbers in the text is taken from here.
using System.Runtime; // The latency mode of the garbage collector is taken from here.
using System.Runtime.InteropServices; // The description of the runtime environment is taken from here.
using System.Security.Cryptography; // The computation of the files' fingerprints is taken from here.
using System.Text; // The UTF-8 encoding without a byte order mark is taken from here.
using System.Text.Encodings.Web; // The relaxed escaping of Russian letters in JSON is taken from here.
using System.Text.Json; // Reading the saved readings and writing the receipt are taken from here.
using ContinuousLearning; // The product policy of measurement noise is taken from here.
using P0801SamplerResourceBridge; // The bridge to the product sampler is taken from here.
using TensorCore.Core; // The logits tensor and its shape are taken from here.

namespace P0801SamplerResource;

/// <summary>The measuring host: the run of both arms, the summary and the writing of all the files of the record.</summary>
internal static class Program
{
    // The dose of the measurement from plan 85, section "R28-S1", subsection "Resources":
    // (100 warm-up + 1000 measured) × 2 arms × 4 rows = 8800 calls.
    private const int WarmupCallsPerArmPerRow = 100; // The warm-up per arm and row.
    private const int MeasuredBlocksPerArmPerRow = 5; // The number of repeat blocks per arm and row.
    private const int PlannedCallsPerBlock = 200; // The measured calls in one block.
    private const double RunTimeLimitSeconds = 120d; // The time limit of the whole measuring stage.
    private const double TimeBudgetSafetyShare = 0.70d; // What share of the limit the measurement is allowed to take.

    // The sampling settings are exactly the same as in experiment eight.
    private const float Temperature = 1f; // The temperature.
    private const int TopK = 2; // The number of candidates.
    private const float TopP = 0.6f; // The probability sum.
    private const int Seed = 20261027; // The seed of the random value generator.

    // The root of the repository and the addresses of the sources: they are written into the measurement's record as they are.
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string AfterJsonPath = RepositoryRoot + "/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/after.json";
    private const string ArmsLogitsIndexPath = RepositoryRoot + "/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/arms-logits-index.json";
    private const string ProductSamplerPath = RepositoryRoot + "/09.Inference/Sampler.cs";
    private const string NoisePolicyPath = RepositoryRoot + "/14.ContinuousLearning/Core/MeasurementNoise.cs";
    private const string NoisePolicyTestsPath = RepositoryRoot + "/Tests/MeasurementNoisePolicyTests.cs";
    private const string LegacyCopyPath = RepositoryRoot + "/experiments-v2/RP01-MICRO/P0801/sampler-resource/src/LegacyPrecedenceSampler.cs";

    // The fingerprint of the product file of the token choice BEFORE the change "both limits together"
    // (commit 563e9b7f96d, its parent). It is needed so that the reader sees from which
    // exact state the local copy of the former rule was taken.
    private const string LegacySourceSha256 = "64f5968eb6d3ee2b225d1d4e19dbd967238d3d441b02033f271c28c1319b7c21";

    // The first random value of the same seed, already recorded in experiment eight.
    private const double RecordedFirstDraw = 0.12251277506468482d;

    private static readonly List<string> HostLog = new(); // The host's log; it is written by its own writer.

    /// <summary>The entry point: the only argument is the directory of the measurement's record.</summary>
    private static int Main(string[] args)
    {
        var totalWatch = Stopwatch.StartNew(); // The total working time of the host.
        var receiptRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        try
        {
            if (args.Length < 1)
            {
                Log("Ошибка: не передан каталог записи измерения.");
                FlushLog(receiptRoot);
                return 2;
            }

            Directory.CreateDirectory(receiptRoot); // The directory is created if the launcher did not create it.
            Log($"Каталог записи измерения: {receiptRoot}");

            var exitCode = Run(receiptRoot, totalWatch); // The measurement itself and the writing.
            FlushLog(receiptRoot); // The host's log is written by its own writer in UTF-8.
            return exitCode;
        }
        catch (Exception error)
        {
            Log($"Измерение прервано ошибкой: {error.GetType().Name}: {error.Message}");
            Log(error.StackTrace ?? "стек вызовов недоступен");
            FlushLog(receiptRoot);
            return 1;
        }
    }

    /// <summary>The full course of the measurement: reading the source, the warm-up, the blocks, the summary, writing the files.</summary>
    private static int Run(string receiptRoot, Stopwatch totalWatch)
    {
        // --- 1. The source of the logits: the saved readings of experiment eight, without new passes of the model.
        var afterBytes = File.ReadAllBytes(AfterJsonPath); // The file is read as a whole for the sake of the fingerprint.
        using var afterDocument = JsonDocument.Parse(afterBytes);
        var afterRoot = afterDocument.RootElement;
        var stage = afterRoot.GetProperty("stage").GetString() ?? "неизвестно";
        var optimizerStep = afterRoot.GetProperty("optimizer_step").GetInt32();
        var weightsSha256 = afterRoot.GetProperty("weights_sha256").GetString() ?? "неизвестно";

        var rows = new List<LogitsRow>(); // The four rows of the experiment with their logits.
        foreach (var rowElement in afterRoot.GetProperty("rows").EnumerateArray())
        {
            var id = rowElement.GetProperty("id").GetString() ?? "неизвестно";
            var logitsElement = rowElement.GetProperty("logits");
            var values = new float[logitsElement.GetArrayLength()]; // The logits of the row as they are.
            var index = 0;
            foreach (var value in logitsElement.EnumerateArray())
                values[index++] = value.GetSingle(); // The number is read as float, the same type as in the tensor.

            rows.Add(new LogitsRow(
                id,
                rowElement.GetProperty("kind").GetString() ?? "неизвестно",
                values,
                Sha256OfFloats(values)));
        }

        Log($"Прочитано строк опыта: {rows.Count}; значений логитов в строке: {rows[0].Logits.Length}.");
        Log($"Состояние источника: {stage}, шаг оптимизатора {optimizerStep}.");

        // --- 2. One and the same set of random values for both arms.
        var drawCount = WarmupCallsPerArmPerRow + (MeasuredBlocksPerArmPerRow * PlannedCallsPerBlock);
        var draws = new double[drawCount]; // The random values prepared in advance.
        var seededRandom = new Random(Seed); // The ordinary product random generator with the experiment's seed.
        for (var i = 0; i < draws.Length; i++)
            draws[i] = seededRandom.NextDouble();

        var firstDrawMatches = Math.Abs(draws[0] - RecordedFirstDraw) < 1e-15d; // The comparison with the experiment's record.
        Log($"Первая случайная величина зерна {Seed}: {Invariant(draws[0], "R")}; " +
            $"совпадает с записанной в опыте: {(firstDrawMatches ? "да" : "НЕТ")}.");

        // --- 3. Two arms behind the same form of call, so that the way of calling does not give a skew.
        Func<Tensor, Random, float, int, float, int> armLegacy = LegacyPrecedenceSampler.Sample;
        Func<Tensor, Random, float, int, float, int> armProduct = SamplerResourceBridge.ProductSampler;

        var tensors = rows.ToDictionary(
            row => row.Id,
            row => new Tensor((float[])row.Logits.Clone(), new TensorShape(row.Logits.Length)));

        var random = new ReplayRandom(draws); // The player of the common random values.
        var nanosecondBuffer = new double[PlannedCallsPerBlock]; // The reusable time buffer.
        var byteBuffer = new double[PlannedCallsPerBlock]; // The reusable memory buffer.
        var nanosecondsPerTick = 1_000_000_000d / Stopwatch.Frequency; // The conversion of the timer ticks into nanoseconds.
        long tokenChecksum = 0; // The checksum of the chosen tokens: a protection against the calls being thrown away.

        // --- 4. The warm-up: the whole declared warm-up dose before any measurements.
        GC.Collect(); // One garbage collection BEFORE the measurement, so as to start from a clean state.
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var warmupWatch = Stopwatch.StartNew();
        var warmupCalls = 0;
        foreach (var row in rows)
        {
            foreach (var arm in BothArms)
            {
                var sampler = arm == ArmKey.Legacy ? armLegacy : armProduct;
                RunCalls(sampler, tensors[row.Id], random, 0, WarmupCallsPerArmPerRow,
                    nanosecondBuffer, byteBuffer, nanosecondsPerTick, null, ref tokenChecksum);
                warmupCalls += WarmupCallsPerArmPerRow;
            }
        }

        warmupWatch.Stop();
        var warmupSeconds = warmupWatch.Elapsed.TotalSeconds;
        Log($"Прогрев завершён: {warmupCalls} вызовов за {Invariant(warmupSeconds, "F3")} с.");

        // --- 5. The check of the time budget BEFORE the measurement: the dose is reduced only if it does not fit.
        var plannedMeasuredCalls = MeasuredBlocksPerArmPerRow * PlannedCallsPerBlock * 2 * rows.Count;
        var secondsPerCall = warmupCalls > 0 ? warmupSeconds / warmupCalls : 0d;
        var projectedSeconds = secondsPerCall * plannedMeasuredCalls;
        var allowedSeconds = RunTimeLimitSeconds * TimeBudgetSafetyShare;
        var callsPerBlock = PlannedCallsPerBlock;
        var doseDeviation = "нет: выполнена доза плана полностью";

        if (projectedSeconds > allowedSeconds && projectedSeconds > 0d)
        {
            var scale = allowedSeconds / projectedSeconds; // By what factor the dose has to be reduced.
            callsPerBlock = Math.Max(20, (int)Math.Floor(PlannedCallsPerBlock * scale));
            doseDeviation =
                $"да: по прогреву полная доза заняла бы около {Invariant(projectedSeconds, "F1")} с " +
                $"при разрешённых {Invariant(allowedSeconds, "F1")} с, поэтому измеряемых вызовов " +
                $"в блоке стало {callsPerBlock} вместо {PlannedCallsPerBlock}; число блоков и прогрев не менялись";
        }

        Log($"Ожидаемое время измерения по прогреву: {Invariant(projectedSeconds, "F3")} с; " +
            $"измеряемых вызовов в блоке: {callsPerBlock}.");
        Log($"Отклонение от дозы плана: {doseDeviation}");

        // --- 6. The measurement: the blocks alternate AB, BA, AB, BA, AB.
        var process = Process.GetCurrentProcess();
        var cpuBeforeMeasurement = process.TotalProcessorTime; // The processor time before the measurement.
        var measurementWatch = Stopwatch.StartNew();

        var blockResults = new List<BlockResult>(); // The outcome of each block of each arm of each row.
        var tokenCounters = new Dictionary<(string Row, ArmKey Arm), int[]>(); // Which tokens were chosen.
        var armCpu = new Dictionary<ArmKey, double> { [ArmKey.Legacy] = 0d, [ArmKey.Product] = 0d };
        var blockOrderNotes = new List<string>(); // The human record of the alternation of the arms by blocks.

        foreach (var row in rows)
        {
            foreach (var arm in BothArms)
                tokenCounters[(row.Id, arm)] = new int[row.Logits.Length];

            for (var block = 0; block < MeasuredBlocksPerArmPerRow; block++)
            {
                // The order of the arms alternates: the odd blocks go in the reverse order,
                // so that a slow drift in time is not attributed to one arm.
                var order = block % 2 == 0
                    ? new[] { ArmKey.Legacy, ArmKey.Product }
                    : new[] { ArmKey.Product, ArmKey.Legacy };

                if (row.Id == rows[0].Id)
                {
                    blockOrderNotes.Add(
                        $"повтор {block + 1}: сначала плечо {ShortArmName(order[0])}, затем плечо {ShortArmName(order[1])}");
                }

                foreach (var arm in order)
                {
                    var sampler = arm == ArmKey.Legacy ? armLegacy : armProduct;
                    // Both arms enter the block from one and the same place of the set of random values.
                    var drawStart = WarmupCallsPerArmPerRow + (block * PlannedCallsPerBlock);

                    var cpuBeforeArm = process.TotalProcessorTime;
                    RunCalls(sampler, tensors[row.Id], random, drawStart, callsPerBlock,
                        nanosecondBuffer, byteBuffer, nanosecondsPerTick,
                        tokenCounters[(row.Id, arm)], ref tokenChecksum);
                    var cpuAfterArm = process.TotalProcessorTime;
                    armCpu[arm] += (cpuAfterArm - cpuBeforeArm).TotalMilliseconds;

                    var nanoseconds = nanosecondBuffer.AsSpan(0, callsPerBlock).ToArray();
                    var bytes = byteBuffer.AsSpan(0, callsPerBlock).ToArray();
                    blockResults.Add(new BlockResult(
                        row.Id,
                        arm,
                        block,
                        order[0] == arm ? "первое в повторе" : "второе в повторе",
                        Statistics.Summarize(nanoseconds),
                        Statistics.Summarize(bytes)));
                }
            }

            Log($"Строка {row.Id}: измерено {MeasuredBlocksPerArmPerRow * callsPerBlock * 2} вызовов в двух плечах.");
        }

        measurementWatch.Stop();
        process.Refresh();
        var cpuAfterMeasurement = process.TotalProcessorTime; // The processor time after the measurement.
        var measurementSeconds = measurementWatch.Elapsed.TotalSeconds;
        var actualMeasuredCalls = MeasuredBlocksPerArmPerRow * callsPerBlock * 2 * rows.Count;

        Log($"Измерительная стадия: {Invariant(measurementSeconds, "F3")} с при пределе {Invariant(RunTimeLimitSeconds, "F0")} с.");
        Log($"Контрольная сумма выбранных знаков: {tokenChecksum} (ненулевая — значит вызовы не выброшены).");

        // --- 7. The summary by arms and the comparison with the noise floor.
        var policyConfig = MeasurementNoisePolicyConfig.Canonical; // The settings of the product noise policy.
        var armSummaries = new List<object>(); // The medians and the range for each arm and row.
        var rowComparisons = new List<object>(); // The machine representation of the comparison by rows.
        var comparisons = new List<RowComparison>(); // The same for the human report.

        foreach (var row in rows)
        {
            var legacyBlocks = blockResults.Where(r => r.RowId == row.Id && r.Arm == ArmKey.Legacy)
                .OrderBy(r => r.BlockIndex).ToArray();
            var productBlocks = blockResults.Where(r => r.RowId == row.Id && r.Arm == ArmKey.Product)
                .OrderBy(r => r.BlockIndex).ToArray();

            foreach (var arm in BothArms)
            {
                var armBlocks = arm == ArmKey.Legacy ? legacyBlocks : productBlocks;
                var counter = tokenCounters[(row.Id, arm)];
                var chosen = counter
                    .Select((count, id) => new { id, count })
                    .Where(x => x.count > 0)
                    .OrderByDescending(x => x.count)
                    .Select(x => new Dictionary<string, object> { ["знак"] = x.id, ["раз"] = x.count })
                    .ToArray();

                armSummaries.Add(new Dictionary<string, object>
                {
                    ["строка"] = row.Id,
                    ["вид_строки"] = row.Kind,
                    ["плечо"] = ArmName(arm),
                    ["измеренных_вызовов"] = armBlocks.Sum(b => b.Time.Count),
                    ["время_наносекунд"] = new Dictionary<string, object>
                    {
                        ["медиана"] = Round(MedianOf(armBlocks.Select(b => b.Time.Median).ToArray())),
                        ["межквартильный_размах_медианный_по_повторам"] =
                            Round(MedianOf(armBlocks.Select(b => b.Time.InterquartileRange).ToArray())),
                        ["медианы_повторов"] = armBlocks.Select(b => Round(b.Time.Median)).ToArray(),
                        ["межквартильные_размахи_повторов"] = armBlocks.Select(b => Round(b.Time.InterquartileRange)).ToArray(),
                        ["минимум"] = Round(armBlocks.Min(b => b.Time.Minimum)),
                        ["максимум"] = Round(armBlocks.Max(b => b.Time.Maximum))
                    },
                    ["выделенная_память_байт"] = new Dictionary<string, object>
                    {
                        ["медиана"] = Round(MedianOf(armBlocks.Select(b => b.Bytes.Median).ToArray())),
                        ["межквартильный_размах_медианный_по_повторам"] =
                            Round(MedianOf(armBlocks.Select(b => b.Bytes.InterquartileRange).ToArray())),
                        ["медианы_повторов"] = armBlocks.Select(b => Round(b.Bytes.Median)).ToArray(),
                        ["минимум"] = Round(armBlocks.Min(b => b.Bytes.Minimum)),
                        ["максимум"] = Round(armBlocks.Max(b => b.Bytes.Maximum))
                    },
                    ["выбранные_знаки"] = chosen,
                    ["граница"] =
                        "выбранные знаки показаны только как подтверждение, что оба плеча действительно отработали; это не оценка качества выдачи"
                });
            }

            var timeComparison = ComparePaired(
                legacyBlocks.Select(b => b.Time.Median).ToArray(),
                productBlocks.Select(b => b.Time.Median).ToArray(),
                policyConfig,
                $"p0801-resource-time-{row.Id.ToLowerInvariant()}",
                callsPerBlock);

            var bytesComparison = ComparePaired(
                legacyBlocks.Select(b => b.Bytes.Median).ToArray(),
                productBlocks.Select(b => b.Bytes.Median).ToArray(),
                policyConfig,
                $"p0801-resource-bytes-{row.Id.ToLowerInvariant()}",
                callsPerBlock);

            var legacyIqr = MedianOf(legacyBlocks.Select(b => b.Time.InterquartileRange).ToArray());
            var productIqr = MedianOf(productBlocks.Select(b => b.Time.InterquartileRange).ToArray());
            var legacyBytesIqr = MedianOf(legacyBlocks.Select(b => b.Bytes.InterquartileRange).ToArray());
            var productBytesIqr = MedianOf(productBlocks.Select(b => b.Bytes.InterquartileRange).ToArray());

            comparisons.Add(new RowComparison(
                row, timeComparison, bytesComparison,
                legacyIqr, productIqr, legacyBytesIqr, productBytesIqr));

            rowComparisons.Add(new Dictionary<string, object>
            {
                ["строка"] = row.Id,
                ["вид_строки"] = row.Kind,
                ["время"] = timeComparison.ToRecord("наносекунды"),
                ["память"] = bytesComparison.ToRecord("байты")
            });

            Log($"Строка {row.Id}: по времени — {timeComparison.Verdict}; по памяти — {bytesComparison.Verdict}.");
        }

        // --- 8. The total metrics of the run.
        process.Refresh();
        var peakWorkingSetBytes = process.PeakWorkingSet64; // The working set peak of the process.
        var measurementCpuMilliseconds = (cpuAfterMeasurement - cpuBeforeMeasurement).TotalMilliseconds;
        var wholeProcessCpuMilliseconds = process.TotalProcessorTime.TotalMilliseconds;

        var environment = new Dictionary<string, object>
        {
            ["конфигурация_сборки"] = BuildConfiguration(),
            ["среда_выполнения"] = RuntimeInformation.FrameworkDescription,
            ["описание_системы"] = RuntimeInformation.OSDescription,
            ["архитектура_процесса"] = RuntimeInformation.ProcessArchitecture.ToString(),
            ["логических_ядер"] = Environment.ProcessorCount,
            ["серверный_сборщик_мусора"] = GCSettings.IsServerGC,
            ["режим_задержки_сборщика"] = GCSettings.LatencyMode.ToString(),
            ["таймер_высокого_разрешения"] = Stopwatch.IsHighResolution,
            ["частота_таймера_в_секунду"] = Stopwatch.Frequency,
            ["шаг_таймера_наносекунд"] = Round(nanosecondsPerTick),
            ["приоритет_потока_и_привязка_к_ядрам"] = "не менялись: измерение шло с обычными настройками процесса",
            ["посторонняя_нагрузка_на_машине"] =
                "не проверялась и неизвестна: занятость машины другими задачами этим измерением не контролировалась"
        };

        // --- 9. Writing the machine receipt.
        var receipt = new Dictionary<string, object>
        {
            ["назначение"] =
                "ресурсное измерение выбора следующего знака: прежнее правило против нынешнего на одних и тех же сохранённых логитах; " +
                "третья часть пункта R28-S1 плана 85",
            ["дата_измерения_utc"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ["родительская_попытка"] = "experiments-v2/RP01-MICRO/P0801/results/attempt-0001",
            ["класс_результата"] =
                "только время и выделенная память; качество выдачи, правильность ответов и польза переноса этим НЕ доказываются",
            ["обучение"] = new Dictionary<string, object>
            {
                ["новых_обновлений"] = 0,
                ["новых_проходов_модели"] = 0,
                ["модель_загружалась"] = false,
                ["пояснение"] = "логиты взяты из сохранённого файла показаний; ни одного нового прохода модели не выполнялось"
            },
            ["среда_прогона"] = environment,
            ["доза"] = new Dictionary<string, object>
            {
                ["что_сказал_план_85"] =
                    "(100 прогрева + 1000 измеряемых) × 2 плеча × 4 строки = 8800 вызовов: 800 прогрева и 8000 измеряемых; " +
                    "блоки чередуются AB/BA; вся измерительная стадия не дольше 120 секунд; без повторов до красивого результата",
                ["прогрева_на_плечо_и_строку"] = WarmupCallsPerArmPerRow,
                ["повторов_на_плечо_и_строку"] = MeasuredBlocksPerArmPerRow,
                ["измеряемых_вызовов_в_повторе_план"] = PlannedCallsPerBlock,
                ["измеряемых_вызовов_в_повторе_факт"] = callsPerBlock,
                ["фактически_вызовов_прогрева"] = warmupCalls,
                ["фактически_измеренных_вызовов"] = actualMeasuredCalls,
                ["фактически_вызовов_всего"] = warmupCalls + actualMeasuredCalls,
                ["отклонение_от_дозы"] = doseDeviation,
                ["порядок_чередования"] = blockOrderNotes.ToArray(),
                ["секунд_прогрева"] = Round(warmupSeconds),
                ["секунд_измерительной_стадии"] = Round(measurementSeconds),
                ["предел_секунд"] = RunTimeLimitSeconds,
                ["уложились_в_предел"] = measurementSeconds <= RunTimeLimitSeconds
            },
            ["настройки_выборки"] = new Dictionary<string, object>
            {
                ["температура"] = Temperature,
                ["число_кандидатов"] = TopK,
                ["сумма_вероятностей"] = TopP,
                ["зерно"] = Seed,
                ["первая_случайная_величина"] = draws[0],
                ["совпала_с_записанной_в_опыте"] = firstDrawMatches,
                ["одинаковые_случайные_величины_в_обоих_плечах"] = true,
                ["пояснение_о_случайности"] =
                    "величины подготовлены один раз обычным System.Random с зерном опыта и проигрываются обоим плечам с одного и того же места"
            },
            ["источник_логитов"] = new Dictionary<string, object>
            {
                ["файл"] = AfterJsonPath,
                ["отпечаток_файла_sha256"] = Sha256OfBytes(afterBytes),
                ["состояние"] = stage,
                ["шаг_оптимизатора"] = optimizerStep,
                ["отпечаток_весов_из_файла"] = weightsSha256,
                ["указатель_строк"] = ArmsLogitsIndexPath,
                ["строки"] = rows.Select(r => new Dictionary<string, object>
                {
                    ["строка"] = r.Id,
                    ["вид"] = r.Kind,
                    ["значений_логитов"] = r.Logits.Length,
                    ["отпечаток_логитов_sha256"] = r.LogitsSha256
                }).ToArray(),
                ["граница"] = "числа взяты как есть; ни одно значение не придумано и не пересчитано"
            },
            ["плечи"] = new Dictionary<string, object>
            {
                ["A_прежнее_правило"] = new Dictionary<string, object>
                {
                    ["что_делает"] =
                        "выбирает одно правило: при заданном числе кандидатов отсечение по сумме вероятностей не выполняется",
                    ["где_живёт"] = LegacyCopyPath,
                    ["отпечаток_файла_копии_sha256"] = Sha256OfFile(LegacyCopyPath),
                    ["снято_с_состояния_продукта"] = "09.Inference/Sampler.cs до коммита 563e9b7f96d",
                    ["отпечаток_прежнего_продуктового_файла_sha256"] = LegacySourceSha256,
                    ["продукт_откатывался"] = false
                },
                ["B_нынешнее_правило"] = new Dictionary<string, object>
                {
                    ["что_делает"] =
                        "последовательные отсечения: маска по числу кандидатов, затем отсечение по сумме вероятностей по отобранным",
                    ["где_живёт"] = ProductSamplerPath,
                    ["отпечаток_файла_sha256"] = Sha256OfFile(ProductSamplerPath),
                    ["вызывается_настоящий_продуктовый_код"] = true,
                    ["через_что"] =
                        "мост сборки LlmFromScratch.Tests к закрытой перегрузке Sampler.Sample(Tensor, Random, float, int, float)"
                },
                ["одинаковая_граница_выбора"] =
                    "у обоих плеч строгая граница накопленной вероятности «r < acc»; сравнивается только порядок отсечений",
                ["одинаковый_способ_вызова"] =
                    "оба плеча вызываются через одинаковый делегат Func<Tensor, Random, float, int, float, int>, поэтому способ вызова перекоса не даёт"
            },
            ["политика_шума"] = new Dictionary<string, object>
            {
                ["где_лежит"] = NoisePolicyPath,
                ["отпечаток_файла_sha256"] = Sha256OfFile(NoisePolicyPath),
                ["проверки_политики"] = NoisePolicyTestsPath,
                ["схема_политики"] = MeasurementNoisePolicyConfig.IdentitySchema,
                ["отпечаток_настроек_политики_sha256"] = policyConfig.IdentitySha256,
                ["число_повторов"] = policyConfig.RepeatCount,
                ["множитель_отклонения"] = policyConfig.StandardDeviationMultiplier,
                ["как_применена"] =
                    "каждое плечо и строка измерены ровно пятью повторами, как требует политика; пол шума считается тем же способом — " +
                    "множитель, умноженный на выборочное стандартное отклонение по повторам; сравнение строгое, равенство полу шума различия не доказывает",
                ["почему_не_вызван_сам_класс_паспорта_для_времени_и_памяти"] =
                    "продуктовый паспорт принимает только значения от нуля до единицы (проверка IsProbability), а здесь измеряются наносекунды и байты; " +
                    "для них применена та же формула, а сам продуктовый класс вызван на безразмерной доле как второй прибор",
                ["двоичная_добавка_пола_шума"] =
                    "слагаемое политики для доли правильных ответов (2·sqrt(p(1-p)/n)) к наносекундам и байтам неприменимо: здесь нет двоичного исхода, " +
                    "поэтому в основном приборе оно равно нулю, и об этом сказано прямо"
            },
            ["результаты_по_плечам"] = armSummaries,
            ["сравнение_по_строкам"] = rowComparisons,
            ["суммарно"] = new Dictionary<string, object>
            {
                ["процессорное_время_измерительной_стадии_мс"] = Round(measurementCpuMilliseconds),
                ["процессорное_время_всего_процесса_мс"] = Round(wholeProcessCpuMilliseconds),
                ["процессорное_время_плеча_A_мс"] = Round(armCpu[ArmKey.Legacy]),
                ["процессорное_время_плеча_B_мс"] = Round(armCpu[ArmKey.Product]),
                ["граница_процессорного_времени_по_плечам"] =
                    "показания процессорного времени операционная система обновляет грубо (шаг около 15 мс), поэтому разбивка по плечам — ориентир, " +
                    "а не измерение; точное сравнение плеч сделано по времени одного вызова",
                ["пик_рабочего_набора_байт"] = peakWorkingSetBytes,
                ["пик_рабочего_набора_мегабайт"] = Round(peakWorkingSetBytes / 1024d / 1024d),
                ["граница_пика_рабочего_набора"] =
                    "пик относится ко всему процессу измерения вместе со средой выполнения и чтением файла, а не к одному вызову выбора знака",
                ["секунд_работы_хозяина_всего"] = Round(totalWatch.Elapsed.TotalSeconds)
            },
            ["целостность"] = new Dictionary<string, object>
            {
                ["контрольная_сумма_выбранных_знаков"] = tokenChecksum,
                ["зачем_контрольная_сумма"] =
                    "ненулевая сумма подтверждает, что среда выполнения не выбросила измеряемые вызовы как бесполезные",
                ["запись_результатов_вне_измерительного_окна"] =
                    "в обоих плечах время и память записываются в заранее выделенные массивы ПОСЛЕ закрытия окна измерения, поэтому запись в счётчики не входит",
                ["уборка_мусора_внутри_измерения"] = "принудительно не вызывалась; одна уборка сделана до прогрева",
                ["повторов_до_красивого_результата"] = "нет: прогон один, результат записан как получен"
            },
            ["границы_измерения"] = BoundaryLines()
        };

        WriteJsonFile(Path.Combine(receiptRoot, "receipt.json"), receipt);
        Log("Записан файл receipt.json.");

        // --- 10. The human report and a short conclusion for the resource axis.
        WriteTextFile(
            Path.Combine(receiptRoot, "report.md"),
            BuildReport(comparisons, rows, callsPerBlock, warmupCalls, actualMeasuredCalls, doseDeviation,
                warmupSeconds, measurementSeconds, measurementCpuMilliseconds, armCpu, peakWorkingSetBytes,
                policyConfig, environment, blockOrderNotes, firstDrawMatches, tokenChecksum));
        Log("Записан файл report.md.");

        WriteTextFile(
            Path.Combine(receiptRoot, "resource-axis-conclusion.md"),
            BuildResourceAxisConclusion(comparisons, callsPerBlock, actualMeasuredCalls));
        Log("Записан файл resource-axis-conclusion.md.");

        return 0;
    }

    /// <summary>One block of calls of one arm: the measurement itself of time and memory.</summary>
    private static void RunCalls(
        Func<Tensor, Random, float, int, float, int> sampler,
        Tensor logits,
        ReplayRandom random,
        int drawStart,
        int callCount,
        double[] nanoseconds,
        double[] bytes,
        double nanosecondsPerTick,
        int[]? tokenCounter,
        ref long tokenChecksum)
    {
        random.Seek(drawStart); // Both arms enter the repeat with one and the same random value.
        for (var i = 0; i < callCount; i++)
        {
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread(); // The bytes before the call.
            var startTicks = Stopwatch.GetTimestamp(); // The time stamp before the call.
            var tokenId = sampler(logits, random, Temperature, TopK, TopP); // The measured call itself.
            var endTicks = Stopwatch.GetTimestamp(); // The time stamp right after the call.
            var allocatedAfter = GC.GetAllocatedBytesForCurrentThread(); // The bytes after the call.

            // Then comes the recording of the result: it is already OUTSIDE the measuring window and is the same in both arms.
            nanoseconds[i] = (endTicks - startTicks) * nanosecondsPerTick; // The time of the call in nanoseconds.
            bytes[i] = allocatedAfter - allocatedBefore; // How much memory this call allocated.
            tokenChecksum += tokenId; // The sum of the chosen tokens: the call cannot be thrown away as useless.
            if (tokenCounter is not null && tokenId >= 0 && tokenId < tokenCounter.Length)
                tokenCounter[tokenId]++; // How many times this token was chosen; the array is allocated in advance.
        }
    }

    /// <summary>The comparison of two arms over five paired repeats with the noise floor from the product policy.</summary>
    private static PairedComparison ComparePaired(
        double[] legacyBlockMedians,
        double[] productBlockMedians,
        MeasurementNoisePolicyConfig policyConfig,
        string evaluationSetId,
        int scoredRowsPerBlock)
    {
        // The paired differences by repeats: in this way a slow drift in time leaves the comparison.
        var differences = new double[legacyBlockMedians.Length];
        for (var i = 0; i < differences.Length; i++)
            differences[i] = productBlockMedians[i] - legacyBlockMedians[i];

        var meanDifference = differences.Average(); // The mean excess of the present rule over the former one.
        var standardDeviation = Statistics.SampleStandardDeviation(differences); // The spread over the repeats.
        var noiseFloor = policyConfig.StandardDeviationMultiplier * standardDeviation; // The noise floor by the same formula.
        var proven = Math.Abs(meanDifference) > noiseFloor; // A strict comparison: equality to the noise floor is not a proof.

        var legacyMedian = MedianOf(legacyBlockMedians); // The final median of the former rule.
        var productMedian = MedianOf(productBlockMedians); // The final median of the present rule.
        var relativePercent = legacyMedian > 0d ? (meanDifference / legacyMedian) * 100d : 0d;

        var verdict = !proven
            ? "различия не доказано: разница лежит внутри шума измерения"
            : meanDifference > 0d
                ? "различие доказано: нынешнее правило дороже прежнего"
                : "различие доказано: нынешнее правило дешевле прежнего";

        // The second, deliberately coarser instrument: the same product policy, called
        // through its real class on a dimensionless share. The share lies between zero and one,
        // so the product check accepts it.
        var shares = new double[differences.Length];
        for (var i = 0; i < shares.Length; i++)
        {
            var sum = legacyBlockMedians[i] + productBlockMedians[i];
            shares[i] = sum > 0d ? productBlockMedians[i] / sum : 0.5d; // The share of the present rule in the sum of the pair.
        }

        string shareStatus;
        bool shareProven;
        double shareFloor;
        double shareDifference;
        try
        {
            var passport = MeasurementNoisePolicy.BuildPassport(
                ShareScorerIdentity,
                evaluationSetId,
                scoredRowsPerBlock,
                shares,
                policyConfig,
                DateTimeOffset.UtcNow);
            shareDifference = passport.MeanScore - 0.5d; // How far the share deviated from equality.
            var classified = MeasurementNoisePolicy.ClassifyDifference(shareDifference, passport);
            shareStatus = classified.Status;
            shareProven = classified.DifferenceProven;
            shareFloor = passport.NoiseFloor;
        }
        catch (ArgumentException error)
        {
            shareStatus = $"паспорт не построен: {error.Message}";
            shareProven = false;
            shareFloor = 0d;
            shareDifference = 0d;
        }

        return new PairedComparison(
            legacyBlockMedians, productBlockMedians, differences, meanDifference, standardDeviation,
            noiseFloor, proven, verdict, legacyMedian, productMedian, relativePercent,
            shares, shareDifference, shareFloor, shareStatus, shareProven, scoredRowsPerBlock);
    }

    /// <summary>The human report on the measurement: first the meaning, then the numbers, then the boundaries.</summary>
    private static string BuildReport(
        List<RowComparison> comparisons,
        List<LogitsRow> rows,
        int callsPerBlock,
        int warmupCalls,
        int measuredCalls,
        string doseDeviation,
        double warmupSeconds,
        double measurementSeconds,
        double measurementCpuMilliseconds,
        Dictionary<ArmKey, double> armCpu,
        long peakWorkingSetBytes,
        MeasurementNoisePolicyConfig policyConfig,
        Dictionary<string, object> environment,
        List<string> blockOrderNotes,
        bool firstDrawMatches,
        long tokenChecksum)
    {
        var text = new StringBuilder();
        text.AppendLine("# Ресурсное измерение выбора следующего знака: прежнее правило против нынешнего");
        text.AppendLine();
        text.AppendLine("## Что измерено и зачем");
        text.AppendLine();
        text.AppendLine("Выбиральщик знака — это кусок продукта, который по числовым предпочтениям модели выбирает,");
        text.AppendLine("какой именно знак будет следующим. Раньше он выполнял только одно ограничение: если было");
        text.AppendLine("задано число кандидатов, то ограничение по сумме вероятностей молча не выполнялось. Теперь");
        text.AppendLine("оба ограничения работают подряд: сначала остаются только лучшие кандидаты, затем по ним");
        text.AppendLine("считается сумма вероятностей. Новый порядок делает больше работы: добавились сортировка,");
        text.AppendLine("перенормировка и накопление суммы. Прежний отчёт восьмого опыта утверждал, что изменение");
        text.AppendLine("выбиральщика «не даёт и не может давать» влияния на скорость и память; аудит назвал это");
        text.AppendLine("необоснованным и поставил ресурсной оси пометку «не измерено». Здесь эта пометка снимается:");
        text.AppendLine("расход измерен прямо.");
        text.AppendLine();
        text.AppendLine("Сравнение честное по построению: оба правила работают на одних и тех же сохранённых числах");
        text.AppendLine("из восьмого опыта, получают одну и ту же последовательность случайных величин, имеют");
        text.AppendLine("одинаковую строгую границу накопленной вероятности и вызываются одинаковым способом.");
        text.AppendLine("Единственное различие между плечами — порядок отсечений.");
        text.AppendLine();
        text.AppendLine("## Главный вывод");
        text.AppendLine();
        foreach (var comparison in comparisons)
        {
            text.AppendLine($"- Строка {comparison.Row.Id} ({comparison.Row.Kind}):");
            text.AppendLine($"  время — {comparison.Time.Verdict}; " +
                            $"медиана прежнего правила {Invariant(comparison.Time.LegacyMedian, "F0")} нс, " +
                            $"нынешнего {Invariant(comparison.Time.ProductMedian, "F0")} нс, " +
                            $"разница {Invariant(comparison.Time.MeanDifference, "F0")} нс " +
                            $"({Invariant(comparison.Time.RelativePercent, "F1")} процента), " +
                            $"пол шума {Invariant(comparison.Time.NoiseFloor, "F0")} нс.");
            text.AppendLine($"  память — {comparison.Bytes.Verdict}; " +
                            $"медиана прежнего правила {Invariant(comparison.Bytes.LegacyMedian, "F0")} байт, " +
                            $"нынешнего {Invariant(comparison.Bytes.ProductMedian, "F0")} байт, " +
                            $"разница {Invariant(comparison.Bytes.MeanDifference, "F0")} байт " +
                            $"({Invariant(comparison.Bytes.RelativePercent, "F1")} процента), " +
                            $"пол шума {Invariant(comparison.Bytes.NoiseFloor, "F1")} байт.");
        }

        text.AppendLine();
        text.AppendLine("## Таблица: время одного вызова, наносекунды");
        text.AppendLine();
        text.AppendLine("| Строка | Плечо | Медиана | Межквартильный размах | Пол шума разницы | Вывод |");
        text.AppendLine("|---|---|---|---|---|---|");
        foreach (var comparison in comparisons)
        {
            text.AppendLine($"| {comparison.Row.Id} | прежнее правило | {Invariant(comparison.Time.LegacyMedian, "F0")} | " +
                            $"{Invariant(comparison.LegacyTimeIqr, "F0")} | {Invariant(comparison.Time.NoiseFloor, "F0")} | " +
                            $"{comparison.Time.Verdict} |");
            text.AppendLine($"| {comparison.Row.Id} | нынешнее правило | {Invariant(comparison.Time.ProductMedian, "F0")} | " +
                            $"{Invariant(comparison.ProductTimeIqr, "F0")} | {Invariant(comparison.Time.NoiseFloor, "F0")} | " +
                            $"{comparison.Time.Verdict} |");
        }

        text.AppendLine();
        text.AppendLine("## Таблица: выделенная память одного вызова, байты");
        text.AppendLine();
        text.AppendLine("| Строка | Плечо | Медиана | Межквартильный размах | Пол шума разницы | Вывод |");
        text.AppendLine("|---|---|---|---|---|---|");
        foreach (var comparison in comparisons)
        {
            text.AppendLine($"| {comparison.Row.Id} | прежнее правило | {Invariant(comparison.Bytes.LegacyMedian, "F0")} | " +
                            $"{Invariant(comparison.LegacyBytesIqr, "F0")} | {Invariant(comparison.Bytes.NoiseFloor, "F1")} | " +
                            $"{comparison.Bytes.Verdict} |");
            text.AppendLine($"| {comparison.Row.Id} | нынешнее правило | {Invariant(comparison.Bytes.ProductMedian, "F0")} | " +
                            $"{Invariant(comparison.ProductBytesIqr, "F0")} | {Invariant(comparison.Bytes.NoiseFloor, "F1")} | " +
                            $"{comparison.Bytes.Verdict} |");
        }

        text.AppendLine();
        text.AppendLine("## Доза измерения и дисциплина");
        text.AppendLine();
        text.AppendLine($"- План задал: сто вызовов прогрева и тысяча измеряемых на каждое плечо и каждую из четырёх");
        text.AppendLine($"  строк опыта, то есть восемьсот вызовов прогрева и восемь тысяч измеряемых, всего 8800.");
        text.AppendLine($"- Выполнено: вызовов прогрева {warmupCalls}, измеренных вызовов {measuredCalls}, " +
                        $"всего {warmupCalls + measuredCalls}.");
        text.AppendLine($"- Отклонение от дозы плана: {doseDeviation}.");
        text.AppendLine($"- Измеряемые вызовы разбиты на {policyConfig.RepeatCount} повторов по {callsPerBlock} вызовов:");
        text.AppendLine($"  столько повторов требует политика шума измерений проекта.");
        text.AppendLine("- Порядок плеч чередовался, чтобы медленный снос во времени не приписался одному плечу:");
        foreach (var note in blockOrderNotes)
            text.AppendLine($"  - {note};");
        text.AppendLine($"- Настройки как в опыте: температура 1, кандидатов 2, сумма вероятностей 0,6, зерно 20261027.");
        text.AppendLine($"- Первая случайная величина этого зерна совпала с записанной в восьмом опыте: " +
                        $"{(firstDrawMatches ? "да" : "нет")}.");
        text.AppendLine($"- Прогрев занял {Invariant(warmupSeconds, "F3")} секунды, измерение — " +
                        $"{Invariant(measurementSeconds, "F3")} секунды при пределе 120 секунд.");
        text.AppendLine($"- Контрольная сумма выбранных знаков {tokenChecksum}: ненулевая, значит среда выполнения не");
        text.AppendLine("  выбросила измеряемые вызовы как бесполезные.");
        text.AppendLine("- Прогон один; повторов «до красивого результата» не было.");
        text.AppendLine();
        text.AppendLine("## Как учтён шум измерения");
        text.AppendLine();
        text.AppendLine("Политика шума измерений проекта лежит в файле измерительного шума службы непрерывного");
        text.AppendLine("обучения, а её проверки — в наборе проверок политики шума. Политика говорит так: взять");
        text.AppendLine($"{policyConfig.RepeatCount} повторов, посчитать выборочное стандартное отклонение по ним, умножить его на");
        text.AppendLine($"{Invariant(policyConfig.StandardDeviationMultiplier, "F0")}, и считать различие доказанным только если разница строго больше полученного");
        text.AppendLine("пола шума. Равенство полу шума различия не доказывает.");
        text.AppendLine();
        text.AppendLine("Здесь применена ровно эта формула, но к парным разностям: в каждом повторе берётся медиана");
        text.AppendLine("нынешнего правила минус медиана прежнего, и пол шума считается по разбросу этих пяти");
        text.AppendLine("разностей. Парное сравнение убирает общий снос машины: если в каком-то повторе подтормозили");
        text.AppendLine("оба плеча сразу, их разность не меняется.");
        text.AppendLine();
        text.AppendLine("Честная оговорка о формуле. В политике пол шума — это наибольшее из двух чисел: множитель на");
        text.AppendLine("отклонение и отдельная добавка для доли правильных ответов. Вторая добавка описывает");
        text.AppendLine("неизбежный разброс двоичного исхода «угадал или нет» на выборке строк. У наносекунд и байтов");
        text.AppendLine("двоичного исхода нет, поэтому эта добавка к ним неприменима и в основном приборе равна нулю.");
        text.AppendLine("Это сказано прямо, а не спрятано.");
        text.AppendLine();
        text.AppendLine("Вторым, намеренно более грубым прибором вызван сам продуктовый класс политики: для каждого");
        text.AppendLine("повтора посчитана безразмерная доля нынешнего правила в сумме пары, по пяти долям построен");
        text.AppendLine("настоящий паспорт погрешности, и отклонение доли от половины классифицировано продуктовым");
        text.AppendLine("кодом. Этот прибор умышленно тупее: из-за двоичной добавки он подтверждает разницу примерно");
        text.AppendLine("от 1,3 раза и выше. Он служит только перепроверкой и не может поднять вывод основного");
        text.AppendLine("прибора. Его ответы по каждой строке лежат в машинной квитанции.");
        text.AppendLine();
        text.AppendLine("Слова продуктовой политики написаны для оценок качества, где больше значит лучше. Здесь");
        text.AppendLine("больше означает «дороже», а не «лучше»: направление переведено вручную и в квитанции");
        text.AppendLine("подписано.");
        text.AppendLine();
        text.AppendLine("## Суммарные показатели прогона");
        text.AppendLine();
        text.AppendLine($"- Процессорное время измерительной стадии: {Invariant(measurementCpuMilliseconds, "F0")} миллисекунд.");
        text.AppendLine($"- Из них ориентировочно на прежнее правило {Invariant(armCpu[ArmKey.Legacy], "F0")} миллисекунд, " +
                        $"на нынешнее {Invariant(armCpu[ArmKey.Product], "F0")} миллисекунд. Это ориентир, а не измерение:");
        text.AppendLine("  операционная система обновляет счётчик процессорного времени крупным шагом, поэтому точное");
        text.AppendLine("  сравнение плеч сделано по времени одного вызова.");
        text.AppendLine($"- Пик рабочего набора процесса: {peakWorkingSetBytes} байт " +
                        $"({Invariant(peakWorkingSetBytes / 1024d / 1024d, "F1")} мегабайта). Это весь процесс измерения вместе со");
        text.AppendLine("  средой выполнения и чтением файла, а не один вызов выбора знака.");
        text.AppendLine();
        text.AppendLine("## Среда прогона");
        text.AppendLine();
        text.AppendLine($"- Конфигурация сборки: {environment["конфигурация_сборки"]}.");
        text.AppendLine($"- Среда выполнения: {environment["среда_выполнения"]}.");
        text.AppendLine($"- Система: {environment["описание_системы"]}, архитектура {environment["архитектура_процесса"]}.");
        text.AppendLine($"- Логических ядер: {environment["логических_ядер"]}; серверный сборщик мусора: " +
                        $"{environment["серверный_сборщик_мусора"]}; режим задержки сборщика: {environment["режим_задержки_сборщика"]}.");
        text.AppendLine($"- Таймер высокого разрешения: {environment["таймер_высокого_разрешения"]}, " +
                        $"шаг таймера {environment["шаг_таймера_наносекунд"]} наносекунды.");
        text.AppendLine($"- Приоритет потока и привязка к ядрам: {environment["приоритет_потока_и_привязка_к_ядрам"]}.");
        text.AppendLine($"- Посторонняя нагрузка на машине: {environment["посторонняя_нагрузка_на_машине"]}.");
        text.AppendLine();
        text.AppendLine("## Что это измерение НЕ доказывает");
        text.AppendLine();
        foreach (var boundary in BoundaryLines())
            text.AppendLine($"- {boundary};");
        text.AppendLine();
        text.AppendLine("## Где лежат числа");
        text.AppendLine();
        text.AppendLine("- Полная машинная запись со всеми медианами, размахами, парными разностями и ответами");
        text.AppendLine("  продуктовой политики: файл записи измерения `receipt.json` в этом же каталоге.");
        text.AppendLine("- Короткий вывод, которым заменяется прежняя пометка «не измерено» на ресурсной оси:");
        text.AppendLine("  файл `resource-axis-conclusion.md` в этом же каталоге.");
        text.AppendLine("- Журнал самого измерительного хозяина: файл `host.log`; журнал сборки и прогона —");
        text.AppendLine("  файлы `build.log` и `run.log`, их пишет запускатель.");
        text.AppendLine($"- Источник чисел: сохранённые показания восьмого опыта, {rows.Count} строки по " +
                        $"{rows[0].Logits.Length} значений.");
        return text.ToString();
    }

    /// <summary>The short conclusion that replaces the former mark "not measured" on the resource axis.</summary>
    private static string BuildResourceAxisConclusion(
        List<RowComparison> comparisons,
        int callsPerBlock,
        int measuredCalls)
    {
        var anyTimeProven = comparisons.Any(c => c.Time.Proven); // Whether a difference in time is proven at least somewhere.
        var anyBytesProven = comparisons.Any(c => c.Bytes.Proven); // Whether a difference in memory is proven at least somewhere.
        var worstTimePercent = comparisons.Where(c => c.Time.Proven)
            .Select(c => c.Time.RelativePercent)
            .DefaultIfEmpty(0d)
            .Max();
        var worstBytes = comparisons.Where(c => c.Bytes.Proven)
            .Select(c => c.Bytes.MeanDifference)
            .DefaultIfEmpty(0d)
            .Max();
        var worstBytesPercent = comparisons.Where(c => c.Bytes.Proven)
            .Select(c => c.Bytes.RelativePercent)
            .DefaultIfEmpty(0d)
            .Max();

        var text = new StringBuilder();
        text.AppendLine("# Ресурсная ось переноса последовательных отсечений: пометка «не измерено» снята");
        text.AppendLine();
        text.AppendLine("Этим текстом заменяется прежняя строка «расход не измерен» на ресурсной оси третьей части");
        text.AppendLine("пункта о переносе последовательных отсечений. Исторические квитанции первых двух частей не");
        text.AppendLine("переписываются: это отдельная запись рядом с ними.");
        text.AppendLine();
        text.AppendLine("## Готовая формулировка для ресурсной оси");
        text.AppendLine();
        text.AppendLine("> Расход выбиральщика знака измерен. На одних и тех же сохранённых числах четырёх строк");
        text.AppendLine($"> восьмого опыта, при одинаковых случайных величинах и одинаковой границе выбора, выполнено");
        text.AppendLine($"> {measuredCalls} измеренных вызовов: по пять повторов на плечо и строку, по {callsPerBlock} вызовов в повторе,");
        text.AppendLine("> с чередованием порядка плеч. Показатели на один вызов — время и выделенная память,");
        text.AppendLine("> отчёт по медиане и межквартильному размаху, граница шума взята по политике шума измерений");
        text.AppendLine("> проекта: удвоенное выборочное отклонение по пяти парным повторам, сравнение строгое.");
        text.AppendLine(">");
        if (anyTimeProven)
        {
            text.AppendLine($"> По времени разница выше шума: нынешнее правило дороже прежнего, наибольшее измеренное");
            text.AppendLine($"> превышение по строкам — {Invariant(worstTimePercent, "F1")} процента на один вызов.");
        }
        else
        {
            text.AppendLine("> По времени различия не доказано: разница между правилами лежит внутри шума измерения.");
        }

        if (anyBytesProven)
        {
            text.AppendLine($"> По выделенной памяти разница выше шума: нынешнее правило выделяет больше, наибольшее");
            text.AppendLine($"> измеренное превышение по строкам — {Invariant(worstBytes, "F0")} байт на вызов " +
                            $"({Invariant(worstBytesPercent, "F1")} процента).");
        }
        else
        {
            text.AppendLine("> По выделенной памяти различия не доказано: разница лежит внутри шума измерения.");
        }

        text.AppendLine(">");
        text.AppendLine("> Прежнее утверждение отчёта восьмого опыта о том, что изменение выбиральщика «не даёт и не");
        text.AppendLine("> может давать» влияния на скорость и память, этим измерением не подтверждается как общее");
        text.AppendLine("> правило: новый порядок действительно добавляет работу. Измерение касается только времени и");
        text.AppendLine("> памяти и ничего не говорит о качестве выдачи.");
        text.AppendLine();
        text.AppendLine("## Что по-прежнему не измерено");
        text.AppendLine();
        text.AppendLine("- Расход всего пути выдачи знака вместе с проходом модели: измерен только сам выбор знака");
        text.AppendLine("  на готовых числах, поэтому доля этого расхода в полном ответе отсюда неизвестна.");
        text.AppendLine("- Поведение на другом размере словаря и других настройках отбора: измерение сделано на");
        text.AppendLine("  словаре из 256 кандидатов при двух кандидатах и сумме вероятностей 0,6.");
        text.AppendLine("- Качество выдачи, правильность ответов и польза переноса: это другая ось, и она здесь не");
        text.AppendLine("  трогалась.");
        return text.ToString();
    }

    /// <summary>The single list of the boundaries of the measurement: it is the same in the receipt and in the human report.</summary>
    private static string[] BoundaryLines() => new[]
    {
        "это измерение времени и памяти; оно НЕ доказывает качество выдачи, правильность ответов и пользу переноса",
        "измерен только сам выбор следующего знака на готовых числах; проход модели, построение чисел и работа генератора текста сюда не входят",
        "результат относится к словарю из 256 кандидатов, числу кандидатов 2 и сумме вероятностей 0,6; на другом размере словаря и других настройках числа будут другими",
        "результат относится к этой машине, этой среде выполнения и этой конфигурации сборки; занятость машины другими задачами не контролировалась",
        "пик рабочего набора и процессорное время относятся ко всему процессу измерения, а не к одному вызову",
        "совпадение или различие выбранных знаков здесь не оценивается как качество: это только признак, что оба плеча действительно отработали",
        "измерение не говорит, следует ли включать новый порядок отсечений: допуск переноса решается отдельно по правилам приоритета"
    };

    /// <summary>The passport identity for the dimensionless share: the product noise policy needs it.</summary>
    private static HeldOutScorerIdentity ShareScorerIdentity { get; } = new(
        DomainTag: "p0801-sampler-resource",
        ScorerId: "paired-block-median-share",
        ScorerVersion: "v1",
        NormalizationProfileId: "share-of-pair-sum",
        MetricProfileId: "cost-share-v1");

    /// <summary>Both arms in a constant order of listing.</summary>
    private static ArmKey[] BothArms { get; } = { ArmKey.Legacy, ArmKey.Product };

    /// <summary>The median of a set of values.</summary>
    private static double MedianOf(double[] values)
    {
        var sorted = values.ToArray(); // A copy, so as not to change the order of the original values.
        Array.Sort(sorted);
        return Statistics.Quantile(sorted, 0.5d);
    }

    /// <summary>A number in the text: always the invariant culture, so that the record reads the same everywhere.</summary>
    private static string Invariant(double value, string format)
        => value.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Rounding to a reasonable number of digits: long tails are not needed in the receipt.</summary>
    private static double Round(double value)
        => double.IsFinite(value) ? Math.Round(value, 4, MidpointRounding.ToEven) : 0d;

    /// <summary>The build configuration: Release or Debug.</summary>
    private static string BuildConfiguration()
    {
#if DEBUG
        return "Debug";
#else
        return "Release";
#endif
    }

    /// <summary>The fingerprint of a file by its bytes.</summary>
    private static string Sha256OfFile(string path)
        => File.Exists(path) ? Sha256OfBytes(File.ReadAllBytes(path)) : "файл не найден";

    /// <summary>The fingerprint of arbitrary bytes.</summary>
    private static string Sha256OfBytes(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The fingerprint of a set of numbers: the bytes of each value in a constant order.</summary>
    private static string Sha256OfFloats(float[] values)
    {
        var buffer = new byte[values.Length * sizeof(float)]; // The place for all the values.
        for (var i = 0; i < values.Length; i++)
            BitConverter.GetBytes(values[i]).CopyTo(buffer, i * sizeof(float));
        return Sha256OfBytes(buffer);
    }

    /// <summary>A line of the host's log; it gets outside only through its own writer.</summary>
    private static void Log(string line) => HostLog.Add(line);

    /// <summary>Writing the host's log by its own writer: UTF-8 without a byte order mark, LF line breaks.</summary>
    private static void FlushLog(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            WriteTextFile(Path.Combine(directory, "host.log"), string.Join("\n", HostLog));
        }
        catch (IOException)
        {
            // The log was not written: this is no reason to lose the exit code of the measurement itself.
        }
    }

    /// <summary>Writing the receipt object to JSON with Russian letters without escaping.</summary>
    private static void WriteJsonFile(string path, object value)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true, // A readable indent: the receipt is read by a human.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Russian letters stay letters.
        };
        WriteTextFile(path, JsonSerializer.Serialize(value, options));
    }

    /// <summary>The single text writer: UTF-8 without a byte order mark, LF, without trailing spaces.</summary>
    private static void WriteTextFile(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n"); // Only LF line breaks.
        var builder = new StringBuilder(normalized.Length + 1);
        foreach (var line in normalized.Split('\n'))
            builder.Append(line.TrimEnd()).Append('\n'); // Trailing spaces are removed line by line.

        var result = builder.ToString().TrimEnd('\n') + "\n"; // Exactly one concluding line break.
        File.WriteAllText(path, result, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>Which of the two arms is measured.</summary>
    private enum ArmKey
    {
        Legacy, // The former rule.
        Product // The present rule of the product.
    }

    /// <summary>The full name of the arm for the receipt.</summary>
    private static string ArmName(ArmKey arm)
        => arm == ArmKey.Legacy
            ? "A — прежнее правило (одно отсечение вместо другого)"
            : "B — нынешнее правило продукта (последовательные отсечения)";

    /// <summary>The short name of the arm for the human record of the alternation.</summary>
    private static string ShortArmName(ArmKey arm)
        => arm == ArmKey.Legacy ? "прежнего правила" : "нынешнего правила";

    /// <summary>One row of the experiment with its saved preference numbers.</summary>
    private sealed record LogitsRow(string Id, string Kind, float[] Logits, string LogitsSha256);

    /// <summary>The outcome of one repeat of one arm of one row.</summary>
    private sealed record BlockResult(
        string RowId,
        ArmKey Arm,
        int BlockIndex,
        string OrderInBlock,
        ValueSummary Time,
        ValueSummary Bytes);

    /// <summary>The comparison of both arms of one row in time and in memory.</summary>
    private sealed record RowComparison(
        LogitsRow Row,
        PairedComparison Time,
        PairedComparison Bytes,
        double LegacyTimeIqr,
        double ProductTimeIqr,
        double LegacyBytesIqr,
        double ProductBytesIqr);

    /// <summary>The comparison of two arms over paired repeats together with the noise floor.</summary>
    private sealed record PairedComparison(
        double[] LegacyBlockMedians,
        double[] ProductBlockMedians,
        double[] Differences,
        double MeanDifference,
        double StandardDeviation,
        double NoiseFloor,
        bool Proven,
        string Verdict,
        double LegacyMedian,
        double ProductMedian,
        double RelativePercent,
        double[] Shares,
        double ShareDifference,
        double ShareNoiseFloor,
        string ShareStatus,
        bool ShareProven,
        int ScoredRowsPerBlock)
    {
        /// <summary>The representation of the comparison for the machine receipt.</summary>
        internal Dictionary<string, object> ToRecord(string unit) => new()
        {
            ["единица"] = unit,
            ["медиана_плеча_A_прежнее"] = Round(LegacyMedian),
            ["медиана_плеча_B_нынешнее"] = Round(ProductMedian),
            ["медианы_повторов_A"] = LegacyBlockMedians.Select(Round).ToArray(),
            ["медианы_повторов_B"] = ProductBlockMedians.Select(Round).ToArray(),
            ["парные_разности_B_минус_A"] = Differences.Select(Round).ToArray(),
            ["средняя_парная_разность"] = Round(MeanDifference),
            ["выборочное_отклонение_по_повторам"] = Round(StandardDeviation),
            ["пол_шума"] = Round(NoiseFloor),
            ["как_посчитан_пол_шума"] =
                "множитель политики, умноженный на выборочное отклонение по пяти парным повторам; двоичное слагаемое политики к этой величине неприменимо и равно нулю",
            ["различие_доказано"] = Proven,
            ["относительная_разница_процентов"] = Round(RelativePercent),
            ["вывод_с_учётом_шума"] = Verdict,
            ["второй_более_грубый_прибор"] = new Dictionary<string, object>
            {
                ["что_это"] =
                    "та же продуктовая политика шума, вызванная своим настоящим классом на безразмерной доле нынешнего правила в сумме пары",
                ["доли_по_повторам"] = Shares.Select(Round).ToArray(),
                ["отклонение_доли_от_половины"] = Round(ShareDifference),
                ["пол_шума_доли"] = Round(ShareNoiseFloor),
                ["строк_в_повторе"] = ScoredRowsPerBlock,
                ["различие_доказано"] = ShareProven,
                ["ответ_продуктового_класса"] = ShareStatus,
                ["как_читать_ответ"] =
                    "слова продуктовой политики написаны для оценок качества, где больше значит лучше; здесь больше половины означает «нынешнее правило дороже», а не «лучше»",
                ["разрешающая_способность"] =
                    "двоичное слагаемое политики делает этот прибор намеренно грубым: он подтверждает разницу примерно от 1,3 раза и выше, поэтому он служит только перепроверкой и не может поднять вывод основного прибора"
            }
        };
    }
}
