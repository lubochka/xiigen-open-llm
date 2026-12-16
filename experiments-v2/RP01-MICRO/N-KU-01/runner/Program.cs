// N-KU-01 runner: one-factor A/B on the teacher label of the E14 file-action memory.
// Usage:
//   NKu01Runner --arm A|B --repo <repo root> --out <results dir>   (one fresh process per arm)
//   NKu01Runner --compare --out <results dir>                      (scores both arms against gold.json)
// Experiment code: exceptions are allowed; product code is only read, never edited.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ExperimentsV2.Rp01Micro.NKu01;
using ProductStackLabel = global::SemanticCompiler.StackLabel;

var options = ParseArgs(args);
var json = new JsonSerializerOptions { WriteIndented = true };

if (options.ContainsKey("--compare"))
{
    Compare(options["--out"]);
    return;
}

RunArm(options["--arm"], options["--repo"], options["--out"]);
return;

void RunArm(string armName, string repo, string outDir)
{
    var variant = armName.ToUpperInvariant() switch
    {
        "A" => NKu01Variant.A,
        "B" => NKu01Variant.B,
        _ => throw new ArgumentException($"Unknown arm '{armName}'")
    };

    var inputs = JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, "inputs.json")))!;
    var train = inputs["train"]!.AsArray().Select(n => (Id: (string)n!["id"]!, Source: (string)n!["source"]!)).ToList();
    var exam = inputs["exam"]!.AsArray().Select(n => (Id: (string)n!["id"]!, Source: (string)n!["source"]!)).ToList();
    var labelNames = variant == NKu01Variant.A
        ? ExperimentsV2.Rp01Micro.NKu01.VariantA.ActionLabelGenerator.Labels
        : ExperimentsV2.Rp01Micro.NKu01.VariantB.ActionLabelGenerator.Labels;

    var process = Process.GetCurrentProcess();
    var startedUtc = DateTime.UtcNow;
    var wall = Stopwatch.StartNew();

    // Warm-up on a throwaway entry of the same arm: JIT and Roslyn first-parse cost, kept out of the measured phases.
    // One neutral non-lesson source is labelled and vectorized (fewer than 4 rows, so no Train), plus one guard query.
    var warmSw = Stopwatch.StartNew();
    var warmEntry = NKu01FileActionEntry.Create(variant).Value!;
    warmEntry.TrainFileActionKnn(["class W { }"]);
    warmEntry.PredictFileAction("class W { }", ProductStackLabel.CSharp);
    warmSw.Stop();

    // Measured entry: fresh, empty memory of the bound copy.
    var entry = NKu01FileActionEntry.Create(variant).Value!;

    // State 0: before any lesson. The ported facade guard must answer null without consulting the learner.
    var before = exam.Select(q =>
    {
        var sw = Stopwatch.StartNew();
        var answer = entry.PredictFileAction(q.Source, ProductStackLabel.CSharp);
        sw.Stop();
        return new { id = q.Id, answer, elapsedMs = sw.Elapsed.TotalMilliseconds };
    }).ToList();
    var predictCallsAfterBefore = entry.PredictCalls;
    var guardNullAfterBefore = entry.GuardNullReturns;

    // Training: real copy-bound Label + FeatureVector for each lesson, then the copy's Train (memory replacement).
    var cpuTrain0 = process.TotalProcessorTime;
    var allocTrain0 = GC.GetAllocatedBytesForCurrentThread();
    var trainSw = Stopwatch.StartNew();
    var rows = entry.TrainFileActionKnn(train.Select(t => t.Source).ToList());
    trainSw.Stop();
    process.Refresh();
    var cpuTrain1 = process.TotalProcessorTime;
    var allocTrain1 = GC.GetAllocatedBytesForCurrentThread();

    // State 1: after the lessons. Each query is vectorized by the copy and answered by the copy's k=3 vote.
    var cpuAfter0 = process.TotalProcessorTime;
    var allocAfter0 = GC.GetAllocatedBytesForCurrentThread();
    var after = exam.Select(q =>
    {
        var sw = Stopwatch.StartNew();
        var answer = entry.PredictFileAction(q.Source, ProductStackLabel.CSharp);
        sw.Stop();
        return new { id = q.Id, answer, elapsedMs = sw.Elapsed.TotalMilliseconds };
    }).ToList();
    process.Refresh();
    var cpuAfter1 = process.TotalProcessorTime;
    var allocAfter1 = GC.GetAllocatedBytesForCurrentThread();
    wall.Stop();

    // Everything below is evidence collected after the measured phases; it does not change the answers above.
    var trainRows = train.Zip(rows, (t, r) => new
    {
        id = t.Id,
        teacherLabel = labelNames[r.Label],
        features = r.Features
    }).ToList();

    // Runner-side diagnostic recomputation of cosine distances (same formula as the copy's private CosineDistance).
    // It shows which 3 lessons vote for each query; the measured answers come only from the copy's Predict.
    var neighbours = exam.Select(q =>
    {
        var qv = entry.FeatureVectorForEvidence(q.Source);
        var ranked = trainRows
            .Select(r => new { lesson = r.id, label = r.teacherLabel, distance = Cosine(qv, r.features) })
            .OrderBy(r => r.distance)
            .ToList();
        return new { id = q.Id, features = qv, rankedLessons = ranked, top3 = ranked.Take(3).Select(r => r.lesson).ToList() };
    }).ToList();

    // Copy identity: the copy must differ from the product file only on the expected lines.
    var productFile = Path.Combine(repo, "12.SemanticCompiler", "Prediction", "FileActionKnn.cs");
    var copyFile = Path.Combine(repo, "35.ExperimentsV2", "Experiments", "Rp01Micro", "NKu01",
        variant == NKu01Variant.A ? "VariantA" : "VariantB", "FileActionKnn.cs");
    var copyDiff = LineDiff(productFile, copyFile);

    // Equivalence control for arm A only: product types on the same 4 lessons (labels) and the same 4 queries (answers).
    // It is a control that copy A reproduces the current product, not a third arm.
    object? productEquivalence = null;
    if (variant == NKu01Variant.A)
    {
        var productLabels = train.Select(t => new
        {
            id = t.Id,
            productLabel = global::SemanticCompiler.Prediction.ActionLabelGenerator.Labels[
                global::SemanticCompiler.Prediction.ActionLabelGenerator.Label(t.Source)]
        }).ToList();
        var productPredictor = new global::SemanticCompiler.Prediction.FileActionKnnPredictor(k: 3);
        productPredictor.Train(train.Select(t => (
            global::SemanticCompiler.Prediction.ActionLabelGenerator.FeatureVector(t.Source),
            global::SemanticCompiler.Prediction.ActionLabelGenerator.Label(t.Source))).ToList());
        var productAnswers = exam.Select(q => new
        {
            id = q.Id,
            productAnswer = global::SemanticCompiler.Prediction.ActionLabelGenerator.Labels[
                productPredictor.Predict(global::SemanticCompiler.Prediction.ActionLabelGenerator.FeatureVector(q.Source))]
        }).ToList();
        productEquivalence = new
        {
            productLabelGeneratorType = typeof(global::SemanticCompiler.Prediction.ActionLabelGenerator).FullName,
            productAssembly = typeof(global::SemanticCompiler.Prediction.ActionLabelGenerator).Assembly.Location,
            labelsEqualCopyA = productLabels.Select(p => p.productLabel).SequenceEqual(trainRows.Select(r => r.teacherLabel)),
            answersEqualCopyA = productAnswers.Select(p => p.productAnswer).SequenceEqual(after.Select(a => a.answer)),
            productLabels,
            productAnswers
        };
    }

    process.Refresh();
    var experimentsAssembly = typeof(NKu01FileActionEntry).Assembly.Location;
    var result = new
    {
        experiment = "N-KU-01",
        arm = armName.ToUpperInvariant(),
        startedUtc,
        binding = new
        {
            entry.LabelGeneratorType,
            entry.PredictorType,
            labelGeneratorAssembly = experimentsAssembly,
            labelGeneratorAssemblySha256 = Sha256(experimentsAssembly),
            runnerAssembly = typeof(NKu01FileActionEntry).Assembly.FullName,
            boundToProductType = entry.LabelGeneratorType.StartsWith("SemanticCompiler.", StringComparison.Ordinal)
        },
        sourceHashes = new
        {
            productFileActionKnn = Sha256(productFile),
            productFacade = Sha256(Path.Combine(repo, "12.SemanticCompiler", "SemanticCompilerFacade.cs")),
            copy = Sha256(copyFile),
            entry = Sha256(Path.Combine(repo, "35.ExperimentsV2", "Experiments", "Rp01Micro", "NKu01", "NKu01FileActionEntry.cs")),
            runner = Sha256(Path.Combine(repo, "experiments-v2", "RP01-MICRO", "N-KU-01", "runner", "Program.cs")),
            inputs = Sha256(Path.Combine(outDir, "inputs.json")),
            gold = Sha256(Path.Combine(outDir, "gold.json"))
        },
        copyDiff,
        warmUp = new { elapsedMs = warmSw.Elapsed.TotalMilliseconds, note = "throwaway entry: 1 neutral source labelled+vectorized, no Train; 1 guard query" },
        state0 = before,
        training = new
        {
            lessons = trainRows,
            trainCalls = entry.TrainCalls,
            rowsInMemory = entry.TrainingSize,
            elapsedMs = trainSw.Elapsed.TotalMilliseconds,
            cpuMs = (cpuTrain1 - cpuTrain0).TotalMilliseconds,
            allocatedBytes = allocTrain1 - allocTrain0,
            note = "elapsed covers Label + FeatureVector for 4 lessons + one predictor.Train"
        },
        state1 = after,
        queriesAfterTraining = new
        {
            cpuMs = (cpuAfter1 - cpuAfter0).TotalMilliseconds,
            allocatedBytes = allocAfter1 - allocAfter0,
            elapsedMsTotal = after.Sum(a => a.elapsedMs)
        },
        counters = new
        {
            trainCalls = entry.TrainCalls,
            predictCalls = entry.PredictCalls,
            guardNullReturns = entry.GuardNullReturns,
            predictCallsBeforeTraining = predictCallsAfterBefore,
            guardNullBeforeTraining = guardNullAfterBefore,
            optimizerUpdates = 0,
            neuralLayers = "n/a: memory table, no neural model"
        },
        memoryState = new
        {
            rows = entry.TrainingSize,
            featureLength = rows.Count > 0 ? rows[0].Features.Length : 0,
            estimatedPayloadBytes = rows.Sum(r => r.Features.Length * sizeof(float) + sizeof(int)),
            note = "payload estimate: floats of all feature vectors plus one int label per row; object overhead excluded"
        },
        process = new
        {
            wallMsMeasuredPhases = wall.Elapsed.TotalMilliseconds,
            totalProcessCpuMs = process.TotalProcessorTime.TotalMilliseconds,
            peakWorkingSetBytes = process.PeakWorkingSet64,
            gcTotalAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true),
            runtime = Environment.Version.ToString(),
            os = Environment.OSVersion.ToString(),
            machine = Environment.MachineName
        },
        diagnosticNeighbours = neighbours,
        productEquivalence
    };

    var path = Path.Combine(outDir, $"arm-{armName.ToUpperInvariant()}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(result, json), new UTF8Encoding(false));
    Console.WriteLine($"ARM {armName.ToUpperInvariant()} written: {path}");
    Console.WriteLine($"  binding: {entry.LabelGeneratorType}");
    Console.WriteLine($"  lessons: {string.Join(", ", trainRows.Select(r => $"{r.id}={r.teacherLabel}"))}");
    Console.WriteLine($"  before:  {string.Join(", ", before.Select(b => $"{b.id}={b.answer ?? "null"}"))}");
    Console.WriteLine($"  after:   {string.Join(", ", after.Select(a => $"{a.id}={a.answer ?? "null"}"))}");
    Console.WriteLine($"  counters: train={entry.TrainCalls} predict={entry.PredictCalls} guardNull={entry.GuardNullReturns}");
}

void Compare(string outDir)
{
    var gold = JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, "gold.json")))!["exam"]!.AsArray()
        .ToDictionary(n => (string)n!["id"]!, n => (string)n!["expected"]!);
    var arms = new[] { "A", "B" }.ToDictionary(a => a,
        a => JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, $"arm-{a}.json")))!);

    bool Correct(string? answer, string expected) =>
        answer is not null && (expected == "ADD_LOOP" ? answer == "ADD_LOOP" : answer != "ADD_LOOP");

    var states = new List<object>();
    var table = new Dictionary<string, Dictionary<string, string?>>();
    foreach (var arm in new[] { "A", "B" })
    {
        foreach (var (stateKey, stateName) in new[] { ("state0", $"{arm}0"), ("state1", $"{arm}1") })
        {
            var answers = arms[arm][stateKey]!.AsArray()
                .Select(n => (Id: (string)n!["id"]!, Answer: (string?)n!["answer"]))
                .ToList();
            foreach (var (id, answer) in answers)
            {
                table.TryAdd(id, new Dictionary<string, string?>());
                table[id][stateName] = answer;
            }

            states.Add(new
            {
                state = stateName,
                correct = answers.Count(a => Correct(a.Answer, gold[a.Id])),
                total = answers.Count,
                nullAnswers = answers.Count(a => a.Answer is null),
                falseAddLoopOnExistingLoop = answers.Count(a => gold[a.Id] == "NOT_ADD_LOOP" && a.Answer == "ADD_LOOP"),
                existingLoopItems = answers.Count(a => gold[a.Id] == "NOT_ADD_LOOP"),
                addLoopRecall = answers.Count(a => gold[a.Id] == "ADD_LOOP" && a.Answer == "ADD_LOOP"),
                missingLoopItems = answers.Count(a => gold[a.Id] == "ADD_LOOP"),
                answers = answers.Select(a => new { id = a.Id, a.Answer, expected = gold[a.Id], correct = Correct(a.Answer, gold[a.Id]) })
            });
        }
    }

    var comparison = new
    {
        experiment = "N-KU-01",
        scoringRule = "NOT_ADD_LOOP correct when an advice exists and is not ADD_LOOP; ADD_LOOP correct only for ADD_LOOP; null never correct",
        states,
        lessonsTaught = new[] { "A", "B" }.ToDictionary(a => a, a => arms[a]["training"]!["lessons"]!.AsArray()
            .Select(n => $"{(string)n!["id"]!}={(string)n!["teacherLabel"]!}").ToList()),
        counters = new[] { "A", "B" }.ToDictionary(a => a, a => arms[a]["counters"]),
        cost = new[] { "A", "B" }.ToDictionary(a => a, a => new
        {
            trainingElapsedMs = (double)arms[a]["training"]!["elapsedMs"]!,
            trainingCpuMs = (double)arms[a]["training"]!["cpuMs"]!,
            trainingAllocatedBytes = (long)arms[a]["training"]!["allocatedBytes"]!,
            queriesElapsedMs = (double)arms[a]["queriesAfterTraining"]!["elapsedMsTotal"]!,
            queriesCpuMs = (double)arms[a]["queriesAfterTraining"]!["cpuMs"]!,
            queriesAllocatedBytes = (long)arms[a]["queriesAfterTraining"]!["allocatedBytes"]!,
            peakWorkingSetBytes = (long)arms[a]["process"]!["peakWorkingSetBytes"]!,
            memoryRows = (int)arms[a]["memoryState"]!["rows"]!,
            memoryPayloadBytes = (int)arms[a]["memoryState"]!["estimatedPayloadBytes"]!
        }),
        binding = new[] { "A", "B" }.ToDictionary(a => a, a => arms[a]["binding"]),
        copyDiff = new[] { "A", "B" }.ToDictionary(a => a, a => arms[a]["copyDiff"]),
        productEquivalence = arms["A"]["productEquivalence"]
    };
    File.WriteAllText(Path.Combine(outDir, "comparison.json"), JsonSerializer.Serialize(comparison, json), new UTF8Encoding(false));

    var md = new StringBuilder();
    md.AppendLine("| Задача | Верный ответ | A до | A после | B до | B после |");
    md.AppendLine("|---|---|---|---|---|---|");
    foreach (var id in table.Keys.OrderBy(k => k, StringComparer.Ordinal))
    {
        var row = table[id];
        md.AppendLine($"| {id} | {(gold[id] == "ADD_LOOP" ? "ADD_LOOP (цикла нет)" : "не ADD_LOOP (цикл уже есть)")} | " +
                      $"{row.GetValueOrDefault("A0") ?? "null"} | {row.GetValueOrDefault("A1") ?? "null"} | " +
                      $"{row.GetValueOrDefault("B0") ?? "null"} | {row.GetValueOrDefault("B1") ?? "null"} |");
    }
    File.WriteAllText(Path.Combine(outDir, "answers.md"), md.ToString(), new UTF8Encoding(false));

    Console.WriteLine(JsonSerializer.Serialize(states, json));
}

static Dictionary<string, string> ParseArgs(string[] values)
{
    var map = new Dictionary<string, string>(StringComparer.Ordinal);
    for (var i = 0; i < values.Length; i++)
    {
        if (!values[i].StartsWith("--", StringComparison.Ordinal)) continue;
        var hasValue = i + 1 < values.Length && !values[i + 1].StartsWith("--", StringComparison.Ordinal);
        map[values[i]] = hasValue ? values[++i] : "true";
    }
    return map;
}

static double Cosine(float[] a, float[] b)
{
    double dot = 0, left = 0, right = 0;
    var length = Math.Min(a.Length, b.Length);
    for (var i = 0; i < length; i++)
    {
        dot += a[i] * b[i];
        left += a[i] * a[i];
        right += b[i] * b[i];
    }
    var denominator = Math.Sqrt(left) * Math.Sqrt(right);
    return denominator < 1e-9 ? 1.0 : 1.0 - dot / denominator;
}

static string Sha256(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

static object LineDiff(string productPath, string copyPath)
{
    var product = File.ReadAllLines(productPath);
    var copy = File.ReadAllLines(copyPath);
    var differing = new List<object>();
    for (var i = 0; i < Math.Max(product.Length, copy.Length); i++)
    {
        var p = i < product.Length ? product[i] : null;
        var c = i < copy.Length ? copy[i] : null;
        if (p != c) differing.Add(new { line = i + 1, product = p, copy = c });
    }
    return new { productLines = product.Length, copyLines = copy.Length, differingLineCount = differing.Count, differing };
}
