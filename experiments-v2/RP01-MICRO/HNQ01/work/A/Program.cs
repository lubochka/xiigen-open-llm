// Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01), the program of one arm.
// The arm receives exactly four arguments, checks the live owner of the launch,
// trains a real KnnLogicalUnit unit first on four lessons, then
// anew on eight, and after each training reads twenty-four cases.
// The raw readings are saved before the comparison looks into the reference for the first time.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using VectorSearch;

internal static class Program
{
    // The unchangeable identifying values of the experiment.
    private const string ExperimentId = "HNSW-QUERY-NORM-REUSE-01";
    private const string ShortId = "HNQ01";
    private const string UnitId = "hnq01-enru";
    private const string UnitRole = "translation-executor";
    private const string DomainTag = "TranslationDomain";
    private const string EvidencePrefix = "P125-enru-memory-01:";
    private const int VectorDimensions = 64;
    private const int K = 3;
    private const double ConfidenceFloor = 0.70;
    private const int WarmRowCount = 4;
    private const int FullRowCount = 8;
    private const int EvalCaseCount = 24;

    // The literal pairs of the card's table: the data set must match them.
    private static readonly (string Id, string Source, string Target)[] ExpectedRows =
    [
        ("tr01", "validate the file", "проверь файл"),
        ("tr02", "delete the cache", "удали кэш"),
        ("tr03", "copy the report", "скопируй отчёт"),
        ("tr04", "move the config", "перемести конфигурацию"),
        ("tr05", "upload the image", "загрузи изображение"),
        ("tr06", "download the package", "скачай пакет"),
        ("tr07", "save the draft", "сохрани черновик"),
        ("tr08", "archive the log", "архивируй журнал")
    ];

    // The warm training already knows the old words; the new ones appear only after the extension.
    private static readonly string[] OldExactIds = ["x01", "x02", "x03", "x04"];
    private static readonly string[] NewExactIds = ["x05", "x06", "x07", "x08"];

    // A single form of writing the results: readable indents and live letters instead of escape codes.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    // The actual spending of the budget: these counters are written into the total as they are.
    private static int _trainCalls;
    private static int _executeCalls;
    private static int _saveCalls;
    private static int _addCalls;

    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("HNQ01_UNHANDLED " + ex.GetType().Name + ": " + ex.Message);
            return 20;
        }
    }

    private static int Run(string[] args)
    {
        // Exactly four arguments: the arm, the input directory, the directory of the arm's results, the run number.
        if (args.Length != 4)
        {
            Console.Error.WriteLine("HNQ01_ARGS: ожидаются ровно 4 аргумента: A|B inputDir armResultsDir runId");
            return 20;
        }

        var arm = args[0];
        var inputDir = Path.GetFullPath(args[1]);
        var armDir = Path.GetFullPath(args[2]);
        var runId = args[3];

        if (arm != "A" && arm != "B")
        {
            Console.Error.WriteLine("HNQ01_ARGS: первая позиция обязана быть A или B.");
            return 20;
        }

        if (runId != "run01")
        {
            Console.Error.WriteLine("HNQ01_ARGS: номер прогона обязан быть run01.");
            return 20;
        }

        if (!Directory.Exists(inputDir))
        {
            Console.Error.WriteLine("HNQ01_INPUT: каталог входа отсутствует: " + inputDir);
            return 20;
        }

        // The owner of the launch: the same live process that holds the claim of the shell.
        var hostDir = Path.GetFullPath(Path.Combine(armDir, "..", ".."));
        var ownerProblem = VerifyOwner(hostDir, armDir, runId);
        if (ownerProblem is not null)
        {
            Console.Error.WriteLine(ownerProblem);
            return 20;
        }

        // Any existing file of the arm means a refusal, not an overwrite.
        if (Directory.Exists(armDir) && Directory.EnumerateFileSystemEntries(armDir).Any())
        {
            Console.Error.WriteLine("HNQ01_EXISTS_OR_UNKNOWN: каталог руки уже содержит файлы: " + armDir);
            return 20;
        }

        Directory.CreateDirectory(armDir);

        // The issue mark is created before any access to the real training code.
        var issuedPath = Path.Combine(armDir, "issued.marker");
        try
        {
            WriteJson(issuedPath, new
            {
                experimentId = ExperimentId,
                arm,
                runId,
                issuedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                processId = Environment.ProcessId
            });
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine("HNQ01_EXISTS_OR_UNKNOWN: отметка руки уже существует: " + ex.Message);
            return 20;
        }

        // The data set: eight lessons, twenty-four check cases, the reference.
        var fixtures = LoadFixtures(inputDir, out var fixtureError);
        if (fixtures is null)
        {
            WriteStatus(armDir, arm, runId, "FIXTURE_REJECTED", "NOT_MEASURED", "OPEN", fixtureError, null, null);
            Console.Error.WriteLine("HNQ01_FIXTURE: " + fixtureError);
            return 20;
        }

        var rows = fixtures.Rows;
        var warmRows = rows.Take(WarmRowCount).ToList();

        // The warm panel: a real training on the first four lessons.
        var before = RunPanel(arm, "before", warmRows, fixtures, armDir, "index-before.json", "before-predictions.json");
        WriteJson(Path.Combine(armDir, arm + "0.json"), Describe(before));

        if (!before.TrainSucceeded)
        {
            WriteStatus(armDir, arm, runId, "TRAIN_FAILED_BEFORE", "NOT_MEASURED", "OPEN",
                before.TrainErrorCode + ": " + before.TrainErrorMessage, before, null);
            Console.Error.WriteLine("HNQ01_TRAIN_BEFORE_FAILED " + before.TrainErrorCode);
            return 20;
        }

        // The qualification assigned by the author: no fewer than two different right full answers.
        var distinctWarmLabels = before.Scoring
            .Where(s => OldExactIds.Contains(s.CaseId) && s.Correct)
            .Select(s => s.NormalizedOutput)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (distinctWarmLabels.Count < 2)
        {
            WriteStatus(armDir, arm, runId, "BEFORE_UNQUALIFIED", "NOT_QUALIFIED", "OPEN",
                "Тёплая тренировка дала " + distinctWarmLabels.Count +
                " разных правильных полных ответа из x01..x04; требуется не менее двух. Основная тренировка этой руки не выдаётся.",
                before, null);
            Console.Error.WriteLine("HNQ01_BEFORE_UNQUALIFIED");
            return 10;
        }

        // The main panel: a new training on all eight lessons, a rebuild and not a continuation.
        var after = RunPanel(arm, "after", rows, fixtures, armDir, "index-after.json", "after-predictions.json");
        WriteJson(Path.Combine(armDir, arm + ".json"), Describe(after));

        if (!after.TrainSucceeded)
        {
            WriteStatus(armDir, arm, runId, "TRAIN_FAILED_AFTER", "PARTIAL", "OPEN",
                after.TrainErrorCode + ": " + after.TrainErrorMessage, before, after);
            Console.Error.WriteLine("HNQ01_TRAIN_AFTER_FAILED " + after.TrainErrorCode);
            return 20;
        }

        // The qualification after the extension: at least one new right exact answer.
        var newCorrect = after.Scoring
            .Where(s => NewExactIds.Contains(s.CaseId) && s.Correct)
            .Select(s => s.CaseId)
            .ToList();

        var learningValidity = newCorrect.Count >= 1 ? "QUALIFIED" : "AFTER_UNQUALIFIED";
        var note = newCorrect.Count >= 1
            ? "Тёплая панель дала " + distinctWarmLabels.Count + " разных правильных полных ответа; после расширения прочитано " +
              newCorrect.Count + " новых правильных точных ответа (" + string.Join(", ", newCorrect) + ")."
            : "Тёплая панель дала " + distinctWarmLabels.Count +
              " разных правильных полных ответа, но ни один новый точный случай x05..x08 не прочитан правильно.";

        WriteStatus(armDir, arm, runId, "COMPLETED", learningValidity, "OPEN", note, before, after);
        Console.Out.WriteLine("HNQ01_ARM_" + arm + "_DONE learning=" + learningValidity +
            " trains=" + _trainCalls + " adds=" + _addCalls + " executes=" + _executeCalls + " saves=" + _saveCalls);
        return 0;
    }

    // ── The owner of the launch ───────────────────────────────────────────────

    private static string? VerifyOwner(string hostDir, string armDir, string runId)
    {
        var nonce = Environment.GetEnvironmentVariable("HNQ_OWNER_NONCE");
        if (string.IsNullOrWhiteSpace(nonce))
            return "HNQ01_OWNER: переменная HNQ_OWNER_NONCE не передана; прямой запуск в обход оболочки запрещён.";

        var claimPath = Path.Combine(hostDir, "execution.claim");
        if (!File.Exists(claimPath))
            return "HNQ01_OWNER: заявка оболочки отсутствует: " + claimPath;

        string text;
        try
        {
            using var stream = new FileStream(claimPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            text = reader.ReadToEnd();
        }
        catch (Exception ex)
        {
            return "HNQ01_OWNER: заявку оболочки не удалось прочитать: " + ex.Message;
        }

        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        var claimNonce = root.GetProperty("ownerNonce").GetString();
        var claimPid = root.GetProperty("ownerProcessId").GetInt32();
        var claimStart = root.GetProperty("ownerStartUtc").GetString();
        var claimRun = root.GetProperty("runId").GetString();
        var claimResults = root.GetProperty("results").GetString();

        if (!string.Equals(claimNonce, nonce, StringComparison.Ordinal))
            return "HNQ01_OWNER: значение HNQ_OWNER_NONCE не совпадает с заявкой оболочки.";

        if (!string.Equals(claimRun, runId, StringComparison.Ordinal))
            return "HNQ01_OWNER: номер прогона не совпадает с заявкой оболочки.";

        var expectedResults = Path.GetFullPath(Path.Combine(armDir, ".."));
        if (!string.Equals(Path.GetFullPath(claimResults ?? string.Empty), expectedResults, StringComparison.OrdinalIgnoreCase))
            return "HNQ01_OWNER: каталог результатов не совпадает с заявкой оболочки.";

        try
        {
            var owner = Process.GetProcessById(claimPid);
            var actualStart = owner.StartTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
            if (!string.Equals(actualStart, claimStart, StringComparison.Ordinal))
                return "HNQ01_OWNER: время старта владельца не совпадает; это другой процесс с тем же номером.";
        }
        catch (Exception ex)
        {
            return "HNQ01_OWNER: владелец запуска не жив: " + ex.Message;
        }

        return null;
    }

    // ── The data set ──────────────────────────────────────────────────────────

    private sealed class Fixtures
    {
        public required List<LogicalKnnTrainingExample<string, string>> Rows { get; init; }
        public required List<CaseRow> Cases { get; init; }
        public required Dictionary<string, string[]> Gold { get; init; }
        public required List<RowHash> RowHashes { get; init; }
        public required string NormalizationNote { get; init; }
    }

    private sealed record CaseRow(string Id, string Source, string Bucket);

    private sealed record RowHash(string Id, string Source, string Target, string Sha256);

    private static Fixtures? LoadFixtures(string inputDir, out string error)
    {
        error = string.Empty;
        var trainingPath = Path.Combine(inputDir, "training-batch-B.json");
        var evalPath = Path.Combine(inputDir, "eval-inputs.json");
        var goldPath = Path.Combine(inputDir, "panel-gold.json");

        foreach (var candidate in new[] { trainingPath, evalPath, goldPath })
        {
            if (!File.Exists(candidate))
            {
                error = "отсутствует файл набора данных: " + candidate;
                return null;
            }
        }

        var rows = new List<LogicalKnnTrainingExample<string, string>>();
        var rowHashes = new List<RowHash>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        using (var trainingDocument = JsonDocument.Parse(File.ReadAllText(trainingPath, Encoding.UTF8)))
        {
            var examples = trainingDocument.RootElement.GetProperty("examples");
            if (examples.GetArrayLength() != FullRowCount)
            {
                error = "в учебном наборе " + examples.GetArrayLength() + " примеров вместо " + FullRowCount;
                return null;
            }

            var index = 0;
            foreach (var example in examples.EnumerateArray())
            {
                var id = example.GetProperty("exampleId").GetString() ?? string.Empty;
                if (!seenIds.Add(id))
                {
                    error = "повторяющийся идентификатор урока: " + id;
                    return null;
                }

                var sourceId = example.GetProperty("sourceId").GetString() ?? string.Empty;
                var heldOut = example.GetProperty("heldOut").GetBoolean();
                if (sourceId != "simulation" || heldOut)
                {
                    error = "урок " + id + ": ожидались sourceId=simulation и heldOut=false, получено " + sourceId + "/" + heldOut;
                    return null;
                }

                // The nested JSON is parsed by ordinary parsing and not by text substitution.
                using var inputDocument = JsonDocument.Parse(example.GetProperty("inputJson").GetString() ?? string.Empty);
                using var chosenDocument = JsonDocument.Parse(example.GetProperty("chosenOutputJson").GetString() ?? string.Empty);
                var source = inputDocument.RootElement.GetProperty("SourceText").GetString() ?? string.Empty;
                var target = chosenDocument.RootElement.GetProperty("Text").GetString() ?? string.Empty;

                var expected = ExpectedRows[index];
                if (id != expected.Id || source != expected.Source || target != expected.Target)
                {
                    error = "урок " + (index + 1) + " не совпал с таблицей карточки: получено (" + id + ", " + source + ", " + target + ")";
                    return null;
                }

                rows.Add(new LogicalKnnTrainingExample<string, string>(
                    id, source, target, [], ["translation"], [EvidencePrefix + id]));

                rowHashes.Add(new RowHash(id, source, target, Sha256Hex(id + "|" + source + "|" + target)));
                index++;
            }
        }

        var cases = new List<CaseRow>();
        using (var evalDocument = JsonDocument.Parse(File.ReadAllText(evalPath, Encoding.UTF8)))
        {
            foreach (var entry in evalDocument.RootElement.GetProperty("cases").EnumerateArray())
            {
                cases.Add(new CaseRow(
                    entry.GetProperty("id").GetString() ?? string.Empty,
                    entry.GetProperty("source").GetString() ?? string.Empty,
                    entry.GetProperty("bucket").GetString() ?? string.Empty));
            }
        }

        if (cases.Count != EvalCaseCount)
        {
            error = "в наборе проверки " + cases.Count + " случаев вместо " + EvalCaseCount;
            return null;
        }

        var gold = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string normalizationNote;
        using (var goldDocument = JsonDocument.Parse(File.ReadAllText(goldPath, Encoding.UTF8)))
        {
            normalizationNote = goldDocument.RootElement.GetProperty("normalization").GetString() ?? string.Empty;
            foreach (var entry in goldDocument.RootElement.GetProperty("cases").EnumerateArray())
            {
                var id = entry.GetProperty("id").GetString() ?? string.Empty;
                gold[id] = entry.GetProperty("accepted").EnumerateArray().Select(a => a.GetString() ?? string.Empty).ToArray();
            }
        }

        return new Fixtures
        {
            Rows = rows,
            Cases = cases,
            Gold = gold,
            RowHashes = rowHashes,
            NormalizationNote = normalizationNote
        };
    }

    // ── The panel: the training, the snapshot of the index, twenty-four readings, the comparison ──

    private sealed class RawRecord
    {
        public required string CaseId { get; init; }
        public required string Bucket { get; init; }
        public required string Source { get; init; }
        public required bool Ok { get; init; }
        public string? Output { get; init; }
        public double Confidence { get; init; }
        public long ConfidenceBits { get; init; }
        public string[] EvidenceIds { get; init; } = [];
        public string[] PredicateIds { get; init; } = [];
        public string[] DomainTags { get; init; } = [];
        public string[] Warnings { get; init; } = [];
        public string ErrorCode { get; init; } = string.Empty;
        public string ErrorMessage { get; init; } = string.Empty;
    }

    private sealed class ScoreRow
    {
        public required string CaseId { get; init; }
        public required string Bucket { get; init; }
        public required string NormalizedOutput { get; init; }
        public required bool Correct { get; init; }
        public required int AcceptedVariantIndex { get; init; }
    }

    private sealed class ProbeSummary
    {
        public int AddCalls { get; init; }
        public long CosineCalls { get; init; }
        public long QueryMethodCalls { get; init; }
        public long QueryMethodLengthSum { get; init; }
        public long DerivedNormBuilds { get; init; }
        public long DerivedNormElements { get; init; }
        public bool DerivedIsArithmeticProxyNotCpuTime { get; init; } = true;
    }

    private sealed class Panel
    {
        public required string Arm { get; init; }
        public required string Stage { get; init; }
        public required int LessonCount { get; init; }
        public bool TrainSucceeded { get; set; }
        public string TrainErrorCode { get; set; } = string.Empty;
        public string TrainErrorMessage { get; set; } = string.Empty;
        public object? TrainMeasurement { get; set; }
        public object? Manifest { get; set; }
        public ProbeSummary? Probe { get; set; }
        public List<object> PerAdd { get; set; } = [];
        public List<RawRecord> Raw { get; set; } = [];
        public List<ScoreRow> Scoring { get; set; } = [];
        public object? BucketSummary { get; set; }
        public object? IndexSnapshot { get; set; }
        public List<RowHash> RowHashes { get; set; } = [];
    }

    private static object Describe(Panel panel) => new
    {
        experimentId = ExperimentId,
        arm = panel.Arm,
        stage = panel.Stage,
        lessonCount = panel.LessonCount,
        trainSucceeded = panel.TrainSucceeded,
        trainErrorCode = panel.TrainErrorCode,
        trainErrorMessage = panel.TrainErrorMessage,
        trainMeasurement = panel.TrainMeasurement,
        manifest = panel.Manifest,
        probe = panel.Probe,
        perAdd = panel.PerAdd,
        scoring = panel.Scoring,
        bucketSummary = panel.BucketSummary,
        indexSnapshot = panel.IndexSnapshot,
        inputRowHashes = panel.RowHashes
    };

    private static Panel RunPanel(
        string arm,
        string stage,
        List<LogicalKnnTrainingExample<string, string>> rows,
        Fixtures fixtures,
        string armDir,
        string indexFileName,
        string rawFileName)
    {
        var panel = new Panel
        {
            Arm = arm,
            Stage = stage,
            LessonCount = rows.Count,
            RowHashes = fixtures.RowHashes.Take(rows.Count).ToList()
        };

        // The probe is zeroed before each training.
        LabProbe.Reset();

        // The processor readings are taken separately from the agreed area of time and allocations.
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuBefore = process.TotalProcessorTime;

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var ticksBefore = Stopwatch.GetTimestamp();

        var trained = KnnLogicalUnit<string, string>.Train(
            UnitId, UnitRole, DomainTag, rows, s => s, VectorDimensions, K, ConfidenceFloor);

        var ticksAfter = Stopwatch.GetTimestamp();
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;
        _trainCalls++;
        _addCalls += LabProbe.AddCalls;

        panel.TrainMeasurement = new
        {
            ticksBefore,
            ticksAfter,
            stopwatchFrequency = Stopwatch.Frequency,
            wallMs = Stopwatch.GetElapsedTime(ticksBefore, ticksAfter).TotalMilliseconds,
            allocatedBefore,
            allocatedAfter,
            allocatedBytes = allocatedAfter - allocatedBefore,
            cpuBeforeMs = cpuBefore.TotalMilliseconds,
            cpuAfterMs = cpuAfter.TotalMilliseconds,
            cpuMs = (cpuAfter - cpuBefore).TotalMilliseconds,
            cpuSampledOutsideAllocationAndTimeRegion = true,
            forcedGarbageCollection = false
        };

        panel.Probe = new ProbeSummary
        {
            AddCalls = LabProbe.AddCalls,
            CosineCalls = LabProbe.CosineCalls,
            QueryMethodCalls = LabProbe.QueryMethodCalls,
            QueryMethodLengthSum = LabProbe.QueryMethodLengthSum,
            DerivedNormBuilds = arm == "A" ? LabProbe.CosineCalls : LabProbe.QueryMethodCalls,
            DerivedNormElements = arm == "A" ? LabProbe.CosineCalls * VectorDimensions : LabProbe.QueryMethodLengthSum
        };

        panel.PerAdd = LabProbe.Records.Select(record => (object)new
        {
            ordinal = record.Ordinal,
            elapsedTicks = record.ElapsedTicks,
            elapsedMs = record.ElapsedMs,
            allocatedBytes = record.AllocatedBytes,
            cosineCalls = record.CosineCalls,
            queryMethodCalls = record.QueryMethodCalls,
            queryMethodLengthSum = record.QueryMethodLengthSum
        }).ToList();

        if (!trained.IsSuccess || trained.Value is null)
        {
            panel.TrainErrorCode = trained.ErrorCode;
            panel.TrainErrorMessage = trained.ErrorMessage;
            WriteJson(Path.Combine(armDir, rawFileName), new
            {
                arm,
                stage,
                trainFailed = true,
                errorCode = trained.ErrorCode,
                errorMessage = trained.ErrorMessage
            });
            return panel;
        }

        panel.TrainSucceeded = true;
        var unit = trained.Value;
        var manifest = unit.Manifest;
        panel.Manifest = new
        {
            manifest.UnitId,
            manifest.UnitRole,
            manifest.DomainTag,
            manifest.TrainingExampleCount,
            manifest.VectorDimensions,
            manifest.K,
            manifest.ConfidenceFloor,
            manifest.TrainingTimeMs,
            manifest.ManagedAllocationBytes,
            manifest.TokenizerKind,
            manifest.VectorIndexKind,
            manifest.IngredientIds
        };

        // The snapshot of the index is taken outside the measured interval of the training.
        var indexPath = Path.Combine(armDir, indexFileName);
        var indexField = typeof(KnnLogicalUnit<string, string>)
            .GetField("_index", BindingFlags.NonPublic | BindingFlags.Instance);
        var index = (HnswIndex?)indexField?.GetValue(unit);
        if (index is null)
            throw new InvalidOperationException("Поле указателя _index не прочиталось отражением.");

        index.Save(indexPath);
        _saveCalls++;
        panel.IndexSnapshot = new
        {
            file = indexFileName,
            count = index.Count,
            sha256 = Sha256File(indexPath),
            savedOutsideTrainInterval = true,
            fullUnitRestoreNotPromised = true
        };

        // Twenty-four readings: first we save the raw data, and only then take the reference.
        foreach (var caseRow in fixtures.Cases)
        {
            var request = new LogicalUnitRequest<string>(
                "run01", UnitId, UnitRole, DomainTag, caseRow.Source,
                new LogicalExecutionFlags(), new Dictionary<string, object>());

            var outcome = unit.ExecuteAsync(request).GetAwaiter().GetResult();
            _executeCalls++;

            if (outcome.IsSuccess && outcome.Value is not null)
            {
                var value = outcome.Value;
                panel.Raw.Add(new RawRecord
                {
                    CaseId = caseRow.Id,
                    Bucket = caseRow.Bucket,
                    Source = caseRow.Source,
                    Ok = true,
                    Output = value.Output,
                    Confidence = value.Confidence,
                    ConfidenceBits = BitConverter.DoubleToInt64Bits(value.Confidence),
                    EvidenceIds = value.EvidenceIds,
                    PredicateIds = value.PredicateIds,
                    DomainTags = value.DomainTags,
                    Warnings = value.Warnings
                });
            }
            else
            {
                panel.Raw.Add(new RawRecord
                {
                    CaseId = caseRow.Id,
                    Bucket = caseRow.Bucket,
                    Source = caseRow.Source,
                    Ok = false,
                    Output = null,
                    Confidence = 0.0,
                    ConfidenceBits = BitConverter.DoubleToInt64Bits(0.0),
                    ErrorCode = outcome.ErrorCode,
                    ErrorMessage = outcome.ErrorMessage
                });
            }
        }

        // The raw data is saved to disk before the first access to the reference.
        WriteJson(Path.Combine(armDir, rawFileName), new
        {
            arm,
            stage,
            lessonCount = rows.Count,
            goldReadOnlyAfterThisFileWasWritten = true,
            records = panel.Raw
        });

        // Only now does the comparison read the reference.
        panel.Scoring = Score(panel.Raw, fixtures);
        panel.BucketSummary = Summarize(panel.Scoring);
        return panel;
    }

    // ── The comparison ────────────────────────────────────────────────────────

    private static List<ScoreRow> Score(List<RawRecord> raw, Fixtures fixtures)
    {
        var byCase = raw.ToDictionary(record => record.CaseId, StringComparer.Ordinal);
        var result = new List<ScoreRow>();

        foreach (var caseRow in fixtures.Cases)
        {
            var actual = byCase.TryGetValue(caseRow.Id, out var record) ? record.Output : null;
            var normalized = Normalize(actual ?? string.Empty);
            var acceptedIndex = -1;

            if (fixtures.Gold.TryGetValue(caseRow.Id, out var accepted))
            {
                for (var i = 0; i < accepted.Length; i++)
                {
                    if (string.Equals(Normalize(accepted[i]), normalized, StringComparison.Ordinal))
                    {
                        acceptedIndex = i;
                        break;
                    }
                }
            }

            result.Add(new ScoreRow
            {
                CaseId = caseRow.Id,
                Bucket = caseRow.Bucket,
                NormalizedOutput = normalized,
                Correct = acceptedIndex >= 0 && normalized.Length > 0,
                AcceptedVariantIndex = acceptedIndex
            });
        }

        return result;
    }

    // Normalisation: lower case, the letter `ё` to `е`, trimming of marks and spaces at the edges, collapsing of spaces.
    private static string Normalize(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var lowered = value.ToLowerInvariant().Replace('ё', 'е');

        var start = 0;
        var end = lowered.Length - 1;
        while (start <= end && IsBoundaryTrimmable(lowered[start])) start++;
        while (end >= start && IsBoundaryTrimmable(lowered[end])) end--;
        if (start > end) return string.Empty;

        var builder = new StringBuilder(end - start + 1);
        var pendingSpace = false;
        for (var i = start; i <= end; i++)
        {
            var ch = lowered[i];
            if (char.IsWhiteSpace(ch)) { pendingSpace = true; continue; }
            if (pendingSpace && builder.Length > 0) builder.Append(' ');
            pendingSpace = false;
            builder.Append(ch);
        }

        return builder.ToString();
    }

    private static bool IsBoundaryTrimmable(char value)
        => char.IsWhiteSpace(value) || char.IsPunctuation(value) || char.IsSymbol(value);

    private static object Summarize(List<ScoreRow> scoring)
    {
        var oldExact = scoring.Where(s => OldExactIds.Contains(s.CaseId)).ToList();
        var newExact = scoring.Where(s => NewExactIds.Contains(s.CaseId)).ToList();
        var near = scoring.Where(s => s.Bucket == "near").ToList();
        var composition = scoring.Where(s => s.Bucket == "composition").ToList();
        var edge = scoring.Where(s => s.Bucket == "edge").ToList();

        return new
        {
            oldExact = new { correct = oldExact.Count(s => s.Correct), total = oldExact.Count },
            newExact = new { correct = newExact.Count(s => s.Correct), total = newExact.Count },
            near = new { correct = near.Count(s => s.Correct), total = near.Count },
            composition = new { correct = composition.Count(s => s.Correct), total = composition.Count },
            edge = new { correct = edge.Count(s => s.Correct), total = edge.Count },
            exactIsTrainMemoryNotHeldOutGeneralization = true
        };
    }

    // ── The writing ───────────────────────────────────────────────────────────

    private static void WriteStatus(
        string armDir, string arm, string runId,
        string executionStatus, string learningValidity, string hypothesisStatus,
        string note, Panel? before, Panel? after)
    {
        WriteJson(Path.Combine(armDir, "status.json"), new
        {
            experimentId = ExperimentId,
            shortId = ShortId,
            arm,
            runId,
            execution_status = executionStatus,
            learning_validity = learningValidity,
            hypothesis_status = hypothesisStatus,
            note,
            actualBudget = new
            {
                trainCalls = _trainCalls,
                addCalls = _addCalls,
                executeCalls = _executeCalls,
                saveCalls = _saveCalls
            },
            beforeStage = before is null ? null : new
            {
                stage = before.Stage,
                lessonCount = before.LessonCount,
                trainSucceeded = before.TrainSucceeded,
                bucketSummary = before.BucketSummary
            },
            afterStage = after is null ? null : new
            {
                stage = after.Stage,
                lessonCount = after.LessonCount,
                trainSucceeded = after.TrainSucceeded,
                bucketSummary = after.BucketSummary
            },
            writtenUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        });
    }

    private static void WriteJson(string path, object payload)
    {
        // The raw readings are not overwritten: the file is created exactly once.
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(JsonSerializer.Serialize(payload, Json));
    }

    private static string Sha256Hex(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
