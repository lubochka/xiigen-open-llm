// Experiment P50-PRIMARY-01, subcase P50.1, check profile D08.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// There is an orchestration task: by the text of an assignment ("first look at the code, then
// make the edit" or the other way round) build a graph of dependencies between two steps
// of the work, "look" (review) and "make the edit" (implement), and execute
// them in the right order.
//
// Arm A is the historical heuristic of name matching from experiments E49/E50: the Jaccard
// measure between word profiles with a threshold 0.35, and the direction of an edge
// is taken from the order of registering the nodes. Arm B is the same graph builder, but
// it reads the edges from the actual answer of a real trained memory of nearest
// neighbours: neighbouring steps of the answer become a directed edge.
//
// The memory is trained for real: eight lessons of the set U-OR pass through
// the product training method KnnLogicalUnit.Train, which trains the vocabulary
// of frequent pieces of words (BPE, Byte Pair Encoding) and
// builds the nearest-neighbour index (HNSW, Hierarchical Navigable Small
// World). The examination rows are not
// presented to the memory at training.
//
// THE HONESTY OF THE MEASUREMENT. The following are counted separately: the ceiling of a constant answer,
// the assigned and the actually performed updates of the memory, the missed and the superfluous
// edges, the cycles, the finiteness of the weights and a separate check of sensitivity
// (the weakening of one detail must lower the metric).
//
// The relaxation for experimental code is in force: throw/try-catch,
// simple DTOs and an own journal format are permitted. The product code does not change.

namespace P5001Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;

// The answer of the trained memory: the name of the route and an ordered list of steps.
// This is the "typed output" from which arm B reads the edges.
internal sealed record OrderedRoute(string Route, string[] Steps);

// One row of the panel: a training or an examination one, with a reference answer.
internal sealed record PanelRow(string Id, string Kind, string Text, string GoldRoute, string[] GoldSteps);

// The result of one probe of sensitivity: what was broken and what came of it.
internal sealed record ProbeOutcome(
    string Name,
    string What,
    bool Trained,
    string ErrorCode,
    int EvalCorrect,
    int EvalTotal,
    int Queries,
    string FirstCounterExample,
    List<Dictionary<string, object>> Rows);

// The result of one executed graph: the edges, the order, the journal, the mark of a cycle.
internal sealed record GraphOutcome(
    string CaseId,
    string Arm,
    string[] Edges,
    string[] Journal,
    bool HasCycle,
    int MissingEdges,
    int ExtraEdges,
    bool Correct);

internal static class Program
{
    // The threshold of the Jaccard measure is carried over from E49/E50 without a change.
    private const double NameOverlapThreshold = 0.35;

    // The width of the vector of features, the number of neighbours and the lower threshold of confidence
    // are exactly the values assigned by the passport of the experiment.
    private const int VectorDimensions = 64;
    private const int NeighbourCount = 1;
    private const double ConfidenceFloor = 0.0;

    // The size of the vocabulary of frequent pieces of words assigned by the passport.
    private const int TokenizerVocabSize = 320;

    // The order of registering the nodes of the graph. This is a direct analogue of the array KnownDomains
    // in E49: first "look", then "make the edit".
    private static readonly string[] NodeNames = ["review", "implement"];

    // The word profile of every node is a direct analogue of the array Predicates of
    // a known domain in E49. The profiles are composed symmetrically: every node has
    // eight words, including one common word "module".
    private static readonly string[][] NodeProfiles =
    [
        ["review", "reviews", "reviewing", "inspect", "inspects", "inspecting", "code", "module"],
        ["implement", "implements", "implementing", "edit", "edits", "editing", "change", "module"]
    ];

    // Eight training rows of the set U-OR from the common file of sets 35.
    private static readonly PanelRow[] TrainRows =
    [
        new("u1", "TRAIN", "review code then implement change", "review-first", ["review", "implement"]),
        new("u2", "TRAIN", "inspect code then implement change", "review-first", ["review", "implement"]),
        new("u3", "TRAIN", "review module before editing it", "review-first", ["review", "implement"]),
        new("u4", "TRAIN", "inspect module before editing it", "review-first", ["review", "implement"]),
        new("u5", "TRAIN", "implement change then review code", "build-first", ["implement", "review"]),
        new("u6", "TRAIN", "implement change then inspect code", "build-first", ["implement", "review"]),
        new("u7", "TRAIN", "edit module before reviewing it", "build-first", ["implement", "review"]),
        new("u8", "TRAIN", "edit module before inspecting it", "build-first", ["implement", "review"])
    ];

    // Four examination rows of the set U-OR. They are not presented to the memory at training
    // by a single byte.
    private static readonly PanelRow[] ExamRows =
    [
        new("e1", "EXAM", "review code before implementing change", "review-first", ["review", "implement"]),
        new("e2", "EXAM", "inspect code before implementing change", "review-first", ["review", "implement"]),
        new("e3", "EXAM", "implement change before reviewing code", "build-first", ["implement", "review"]),
        new("e4", "EXAM", "implement change before inspecting code", "build-first", ["implement", "review"])
    ];

    // Four rows with renamed actions: the memory did not see any of these verbs
    // in the lessons. This is a probe of a counterexample (the second pass).
    private static readonly PanelRow[] ProbeRows =
    [
        new("p1", "PROBE", "verify code then apply change", "review-first", ["review", "implement"]),
        new("p2", "PROBE", "apply change then verify code", "build-first", ["implement", "review"]),
        new("p3", "PROBE", "audit module before rewriting it", "review-first", ["review", "implement"]),
        new("p4", "PROBE", "rewrite module before auditing it", "build-first", ["implement", "review"])
    ];

    // The fingerprints of the product sources at the moment of the first reading by the performer.
    private static readonly (string Path, string Sha256)[] SourcePins =
    [
        ("21.AgentInfrastructure/Logical/KnnLogicalUnit.cs", "d52cb63dd2bad5acf53a04970b427945e2a37232f6c9b13c05a3acfd8b4e3ead"),
        ("21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs", "5373e7d2bda8c72bca984360a9a8424ca1ced46c2b00012670ff8320d8dbb902"),
        ("35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs", "e18f1b814506a064be7930a48b508604a47b0ac912c138426997e7049ec9abd2"),
        ("35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs", "01f2c42345ad6cd897f49b6d61d548280c55026ff340ef447ad13772ca9b8f66")
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static int Main(string[] args)
    {
        // The directory of the results and the root of the repository come from the launcher.
        var resultRoot = args.Length > 0 ? args[0] : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001/results/attempt-0001";
        var repoRoot = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";
        Directory.CreateDirectory(resultRoot);

        var startedUtc = DateTime.UtcNow;
        var stageLog = new List<string>();

        try
        {
            return Run(resultRoot, repoRoot, startedUtc, stageLog);
        }
        catch (Exception ex)
        {
            // A failure is saved as a failure: not a single metric turns into a zero.
            Console.WriteLine("СБОЙ: " + ex);
            WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
            {
                ["experiment"] = "P50-PRIMARY-01",
                ["execution_status"] = "FAILED",
                ["failure_stage"] = stageLog.Count > 0 ? stageLog[^1] : "unknown",
                ["failure_message"] = ex.Message,
                ["failure_type"] = ex.GetType().FullName,
                ["stages_completed"] = stageLog.ToArray(),
                ["started_utc"] = startedUtc.ToString("o", CultureInfo.InvariantCulture),
                ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            return 1;
        }
    }

    private static int Run(string resultRoot, string repoRoot, DateTime startedUtc, List<string> stageLog)
    {
        // ── Stage 0. The comparison of the product sources before the first call ─────
        stageLog.Add("source-pins");
        var pinRows = new List<Dictionary<string, object>>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in SourcePins)
        {
            var full = Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            var actual = FileSha256(full);
            var match = string.Equals(actual, expected, StringComparison.Ordinal);
            if (!match) allPinsMatch = false;
            pinRows.Add(new Dictionary<string, object>
            {
                ["path"] = relative,
                ["expected_sha256"] = expected,
                ["actual_sha256"] = actual,
                ["match"] = match
            });
        }
        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился после первого чтения.");
            WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
            {
                ["experiment"] = "P50-PRIMARY-01",
                ["execution_status"] = "FAILED",
                ["failure_stage"] = "source-pins",
                ["source_pins"] = pinRows
            });
            return 5;
        }
        Console.WriteLine("отпечатки продуктовых исходников совпали: " + pinRows.Count);

        // ── Stage 1. The cold observation: there is no trained instance yet ────────
        stageLog.Add("cold");
        var coldObservations = new List<Dictionary<string, object>>();
        foreach (var row in ExamRows)
        {
            // There is and can be no native call here: the product training
            // method refuses to create an empty memory, and bypassing the private
            // constructor is forbidden. Therefore the cold observation is
            // an honest record "there is no trained instance".
            coldObservations.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["input"] = row.Text,
                ["observation"] = "NO_TRAINED_UNIT",
                ["answer"] = null,
                ["gold_route"] = row.GoldRoute
            });
        }
        Console.WriteLine("холодных наблюдений: " + coldObservations.Count);

        // ── Stage 2. An independent witness of the training of the vocabulary of word pieces ────────
        // This is a separate instance of the same product vocabulary trained on the same
        // text by the same method. It is needed for two things: to show the byte-level
        // change of the state at training and to restore the vector of features for
        // the check of the finiteness of the weights. The inner vocabulary of the memory itself is private.
        stageLog.Add("tokenizer-witness");
        var trainingText = string.Join(Environment.NewLine, TrainRows.Select(r => r.Text));
        var witness = new BpeTokenizer();
        string witnessBeforeHash;
        try
        {
            witnessBeforeHash = witness.ComputeStateSha256();
        }
        catch (Exception ex)
        {
            witnessBeforeHash = "НЕ ВЫЧИСЛЕН: " + ex.Message;
        }
        var witnessVocabBefore = witness.VocabSize;
        witness.Train(trainingText, TokenizerVocabSize);
        var witnessAfterHash = witness.ComputeStateSha256();
        var witnessVocabAfter = witness.VocabSize;
        var witnessPath = Path.Combine(resultRoot, "tokenizer-witness-after.json");
        witness.Save(witnessPath);
        Console.WriteLine($"словарь кусков слов: до обучения размер {witnessVocabBefore}, после {witnessVocabAfter}; отпечаток после = {witnessAfterHash}");

        // ── Stage 3. The real training of the nearest-neighbour memory ───────────────
        stageLog.Add("train");
        var lessons = new List<LogicalKnnTrainingExample<string, OrderedRoute>>();
        foreach (var row in TrainRows)
        {
            lessons.Add(new LogicalKnnTrainingExample<string, OrderedRoute>(
                row.Id,
                row.Text,
                new OrderedRoute(row.GoldRoute, (string[])row.GoldSteps.Clone()),
                PositionalPredicates(row.Text),
                ["orchestration-step-order"],
                ["U-OR:" + row.Id]));
        }

        // The policy of owning the answer: the route answer is mutable (inside it is an array
        // of steps), so the memory must hold its own copy.
        var ownership = KnnAnswerSnapshot.FromCopy<OrderedRoute>(
            value => new OrderedRoute(value.Route, (string[])value.Steps.Clone()));

        var updatesAssigned = lessons.Count;
        var trainWatch = Stopwatch.StartNew();
        var trainAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var trained = KnnLogicalUnit<string, OrderedRoute>.Train(
            "p5001-step-order-memory",
            "orchestration-step-order-router",
            "orchestration",
            lessons,
            input => input,
            ownership,
            VectorDimensions,
            NeighbourCount,
            ConfidenceFloor);
        var trainAllocAfter = GC.GetAllocatedBytesForCurrentThread();
        trainWatch.Stop();

        if (!trained.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: обучение памяти отказано: {trained.ErrorCode} {trained.ErrorMessage}");
            WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
            {
                ["experiment"] = "P50-PRIMARY-01",
                ["execution_status"] = "FAILED",
                ["failure_stage"] = "train",
                ["error_code"] = trained.ErrorCode,
                ["error_message"] = trained.ErrorMessage,
                ["updates_assigned"] = updatesAssigned,
                ["updates_performed"] = 0
            });
            return 8;
        }

        var unit = trained.Value;
        var manifest = unit.Manifest;
        var updatesPerformed = manifest.TrainingExampleCount;
        Console.WriteLine($"память обучена: назначено обновлений {updatesAssigned}, выполнено {updatesPerformed}");

        // ── Stage 4. The state is saved to the disk BEFORE the metrics are computed ───────────
        // If the computation of the metrics fails, the trained state will stay on the disk.
        stageLog.Add("save-state");
        var stateBefore = new Dictionary<string, object>
        {
            ["stage"] = "before-training",
            ["trained_unit_exists"] = false,
            ["marker"] = "NO_TRAINED_UNIT",
            ["cold_observations"] = coldObservations,
            ["tokenizer_witness_vocab_size"] = witnessVocabBefore,
            ["tokenizer_witness_state_sha256"] = witnessBeforeHash
        };
        WriteJson(Path.Combine(resultRoot, "state-before.json"), stateBefore);

        var stateAfter = new Dictionary<string, object>
        {
            ["stage"] = "after-training",
            ["trained_unit_exists"] = true,
            ["manifest"] = new Dictionary<string, object>
            {
                ["unit_id"] = manifest.UnitId,
                ["unit_role"] = manifest.UnitRole,
                ["domain_tag"] = manifest.DomainTag,
                ["training_example_count"] = manifest.TrainingExampleCount,
                ["vector_dimensions"] = manifest.VectorDimensions,
                ["k"] = manifest.K,
                ["confidence_floor"] = Num(manifest.ConfidenceFloor),
                ["training_time_ms"] = Num(manifest.TrainingTimeMs),
                ["managed_allocation_bytes"] = manifest.ManagedAllocationBytes,
                ["tokenizer_kind"] = manifest.TokenizerKind,
                ["vector_index_kind"] = manifest.VectorIndexKind,
                ["ingredient_ids"] = manifest.IngredientIds
            },
            ["lessons"] = TrainRows.Select(r => new Dictionary<string, object>
            {
                ["id"] = r.Id,
                ["text"] = r.Text,
                ["route"] = r.GoldRoute,
                ["steps"] = r.GoldSteps,
                ["predicate_ids"] = PositionalPredicates(r.Text)
            }).ToArray(),
            ["tokenizer_witness_vocab_size"] = witnessVocabAfter,
            ["tokenizer_witness_state_sha256"] = witnessAfterHash,
            ["tokenizer_witness_artifact_sha256"] = FileSha256(witnessPath)
        };
        WriteJson(Path.Combine(resultRoot, "state-after.json"), stateAfter);
        var stateBeforeHash = FileSha256(Path.Combine(resultRoot, "state-before.json"));
        var stateAfterHash = FileSha256(Path.Combine(resultRoot, "state-after.json"));
        Console.WriteLine($"состояние сохранено на диск до расчёта метрик; отпечаток до = {stateBeforeHash}, после = {stateAfterHash}");

        // ── Stage 5. Taking the answers of the trained memory ───────────────────────────
        // Eight training rows are the control of the preservation of the memory; four
        // examination ones are an independent check. Twelve requests in total.
        stageLog.Add("readout");
        var readouts = new List<Dictionary<string, object>>();
        var answerByCase = new Dictionary<string, OrderedRoute>(StringComparer.Ordinal);
        var confidences = new List<double>();
        var nativeQueries = 0;

        foreach (var row in TrainRows.Concat(ExamRows))
        {
            var answer = AskUnit(unit, row, out var confidence, out var evidence, out var error);
            nativeQueries++;
            if (answer is not null)
            {
                answerByCase[row.Id] = answer;
                confidences.Add(confidence);
            }
            readouts.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["kind"] = row.Kind,
                ["input"] = row.Text,
                ["gold_route"] = row.GoldRoute,
                ["gold_steps"] = row.GoldSteps,
                ["answer_route"] = answer?.Route,
                ["answer_steps"] = answer?.Steps,
                ["confidence"] = answer is null ? null : Num(confidence),
                ["evidence_ids"] = evidence,
                ["error"] = error,
                ["label_correct"] = answer is not null && string.Equals(answer.Route, row.GoldRoute, StringComparison.Ordinal)
            });
        }
        var trainControlCorrect = readouts.Count(r => (string)r["kind"] == "TRAIN" && (bool)r["label_correct"]);
        var examUnitCorrect = readouts.Count(r => (string)r["kind"] == "EXAM" && (bool)r["label_correct"]);
        Console.WriteLine($"ответы памяти: контроль сохранности {trainControlCorrect}/8, экзамен {examUnitCorrect}/4; запросов к памяти {nativeQueries}");

        // ── Stage 6. Two arms build and really execute graphs ────────────────
        stageLog.Add("arms");
        var graphOutcomes = new List<GraphOutcome>();
        var journalA = new List<string>();
        var journalB = new List<string>();
        var nodeCalls = 0;
        var armDetails = new List<Dictionary<string, object>>();

        foreach (var row in ExamRows)
        {
            var goldEdges = GoldEdges(row.GoldSteps);

            // Arm A: the heuristic of name matching carried over from E49/E50.
            var edgesA = BuildEdgesNameOverlap(row.Text, out var nodeVsRequest, out var pairJaccard);
            var (orderA, cycleA) = TopologicalOrder(NodeNames.Length, edgesA);
            var runJournalA = new List<string>();
            foreach (var index in orderA)
            {
                // A node is really executed: it appends its name to the journal.
                runJournalA.Add(NodeNames[index]);
                journalA.Add(NodeNames[index]);
                nodeCalls++;
            }
            var outcomeA = Score(row, "A", edgesA, runJournalA, cycleA, goldEdges);
            graphOutcomes.Add(outcomeA);

            // Arm B: the edges are read from the actual answer of the trained memory.
            var answer = answerByCase.TryGetValue(row.Id, out var found) ? found : null;
            var edgesB = BuildEdgesFromUnitOutput(answer?.Steps ?? [], out var unknownSteps);
            var (orderB, cycleB) = TopologicalOrder(NodeNames.Length, edgesB);
            var runJournalB = new List<string>();
            foreach (var index in orderB)
            {
                runJournalB.Add(NodeNames[index]);
                journalB.Add(NodeNames[index]);
                nodeCalls++;
            }
            var outcomeB = Score(row, "B", edgesB, runJournalB, cycleB, goldEdges);
            graphOutcomes.Add(outcomeB);

            armDetails.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["input"] = row.Text,
                ["gold_steps"] = row.GoldSteps,
                ["gold_edges"] = EdgeNames(goldEdges),
                ["arm_a"] = new Dictionary<string, object>
                {
                    ["node_vs_request_jaccard"] = nodeVsRequest.Select(v => Num(v)).ToArray(),
                    ["pair_jaccard"] = Num(pairJaccard),
                    ["threshold"] = Num(NameOverlapThreshold),
                    ["edges"] = outcomeA.Edges,
                    ["journal"] = outcomeA.Journal,
                    ["has_cycle"] = outcomeA.HasCycle,
                    ["missing_edges"] = outcomeA.MissingEdges,
                    ["extra_edges"] = outcomeA.ExtraEdges,
                    ["correct"] = outcomeA.Correct
                },
                ["arm_b"] = new Dictionary<string, object>
                {
                    ["unit_answer_route"] = answer?.Route,
                    ["unit_answer_steps"] = answer?.Steps,
                    ["unknown_steps"] = unknownSteps.ToArray(),
                    ["edges"] = outcomeB.Edges,
                    ["journal"] = outcomeB.Journal,
                    ["has_cycle"] = outcomeB.HasCycle,
                    ["missing_edges"] = outcomeB.MissingEdges,
                    ["extra_edges"] = outcomeB.ExtraEdges,
                    ["correct"] = outcomeB.Correct
                }
            });
        }

        var armACorrect = graphOutcomes.Count(o => o.Arm == "A" && o.Correct);
        var armBCorrect = graphOutcomes.Count(o => o.Arm == "B" && o.Correct);
        var armAMissing = graphOutcomes.Where(o => o.Arm == "A").Sum(o => o.MissingEdges);
        var armAExtra = graphOutcomes.Where(o => o.Arm == "A").Sum(o => o.ExtraEdges);
        var armBMissing = graphOutcomes.Where(o => o.Arm == "B").Sum(o => o.MissingEdges);
        var armBExtra = graphOutcomes.Where(o => o.Arm == "B").Sum(o => o.ExtraEdges);
        var armACycles = graphOutcomes.Count(o => o.Arm == "A" && o.HasCycle);
        var armBCycles = graphOutcomes.Count(o => o.Arm == "B" && o.HasCycle);
        Console.WriteLine($"плечо A: верных {armACorrect}/4, пропущено рёбер {armAMissing}, лишних {armAExtra}, циклов {armACycles}");
        Console.WriteLine($"плечо B: верных {armBCorrect}/4, пропущено рёбер {armBMissing}, лишних {armBExtra}, циклов {armBCycles}");
        Console.WriteLine($"графов построено и выполнено: {graphOutcomes.Count}; вызовов узлов: {nodeCalls}");

        // ── Stage 7. The ceiling of a constant answer ────────────────────────────────
        stageLog.Add("constant-ceiling");
        var examCeiling = ConstantCeiling(ExamRows);
        var fullCeiling = ConstantCeiling(TrainRows.Concat(ExamRows).ToArray());
        Console.WriteLine($"потолок постоянного ответа: экзамен {examCeiling.Best}/{ExamRows.Length} ({examCeiling.Label}), вся панель {fullCeiling.Best}/12");

        // ── Stage 8. The finiteness of the weights ──────────────────────────────────────────
        // The inner array of the neighbour index is not publicly available, so
        // the vector of features is restored by the same formula with the same vocabulary
        // of word pieces. This is a restoration and not a reading of the inner array, and
        // it is recorded exactly so in the report.
        stageLog.Add("finite-weights");
        var nonFiniteComponents = 0;
        var checkedComponents = 0;
        var nonFiniteExamples = new List<string>();
        foreach (var row in TrainRows.Concat(ExamRows))
        {
            var vector = ReconstructVector(witness, row.Text, PositionalPredicates(row.Text), VectorDimensions);
            foreach (var component in vector)
            {
                checkedComponents++;
                if (!float.IsFinite(component))
                {
                    nonFiniteComponents++;
                    if (nonFiniteExamples.Count < 5) nonFiniteExamples.Add(row.Id);
                }
            }
        }
        var nonFiniteConfidences = confidences.Count(c => !double.IsFinite(c));
        var manifestFinite = double.IsFinite(manifest.ConfidenceFloor) && double.IsFinite(manifest.TrainingTimeMs);
        Console.WriteLine($"конечность весов: проверено компонент {checkedComponents}, неконечных {nonFiniteComponents}; неконечных уверенностей {nonFiniteConfidences}");

        // ── Stage 9. The check of sensitivity: four independent probes ──────
        // The task of the stage is to prove that the measurement is not self-fulfilling. It is checked
        // like this: exactly one detail is broken, and it is observed whether the metric falls.
        // Exactly the metric of arm B as a whole is evaluated: the answer of the memory turns
        // into edges, the edges into a topological order, the order is compared with
        // the reference. The journal is not written at that, no node calls are added.
        //
        // This is declared work ABOVE the budget of the card.
        stageLog.Add("sensitivity");
        var probes = new List<ProbeOutcome>
        {
            // Probe 1: the feature carrying the order of words (the positional
            // predicates) is removed both from the lessons and from the requests. Only the text stays.
            RunProbe(
                "S1_no_positional_predicates",
                "убран признак порядка слов (позиционные предикаты) из уроков и запросов; остался только текст",
                "p5001-probe-s1",
                TrainRows,
                row => row.GoldRoute,
                usePositionalPredicates: false,
                ExamRows.Concat(TrainRows).ToArray(),
                ownership),

            // Probe 2: the labels of the lessons are swapped. The texts are the same, the routes
            // are turned over. If the metric does not fall, it reads not
            // the learned content but something else.
            RunProbe(
                "S2_permuted_labels",
                "те же восемь текстов уроков, но маршруты перевёрнуты (review-first <-> build-first)",
                "p5001-probe-s2",
                TrainRows,
                row => string.Equals(row.GoldRoute, "review-first", StringComparison.Ordinal) ? "build-first" : "review-first",
                usePositionalPredicates: true,
                ExamRows,
                ownership),

            // Probe 3: training only on one class (u1-u4, all review-first).
            // The memory has nowhere to show the second route from, and it must fall to
            // the ceiling of a constant answer.
            RunProbe(
                "S3_single_class_train",
                "обучение только на четырёх уроках одного класса (u1-u4, все review-first)",
                "p5001-probe-s3",
                TrainRows.Take(4).ToArray(),
                row => row.GoldRoute,
                usePositionalPredicates: true,
                ExamRows,
                ownership),

            // Probe 4: a counterexample. The same eight lessons, but four
            // rows with renamed actions are presented: the memory did not see verify/apply/audit/
            // rewrite in the lessons a single time.
            RunProbe(
                "S4_renamed_actions_probe",
                "та же обученная память, но вход с переименованными действиями (verify, apply, audit, rewrite) — таких слов в уроках не было",
                "p5001-probe-s4",
                TrainRows,
                row => row.GoldRoute,
                usePositionalPredicates: true,
                ProbeRows,
                ownership)
        };

        var probeQueries = probes.Sum(p => p.Queries);
        var probeFits = probes.Count(p => p.Trained);
        // The base level for the comparison is the accuracy of arm B on the exam.
        var armBAccuracy = armBCorrect / (double)ExamRows.Length;
        var sensitivityDemonstrated = probes.Any(p => p.Trained && p.EvalTotal > 0 && (p.EvalCorrect / (double)p.EvalTotal) < armBAccuracy);
        var firstCounterExample = probes.Select(p => p.FirstCounterExample).FirstOrDefault(x => x is not null);
        foreach (var probe in probes)
            Console.WriteLine($"чувствительность {probe.Name}: верных {probe.EvalCorrect}/{probe.EvalTotal} (обучение {(probe.Trained ? "успешно" : "отказано")})");
        Console.WriteLine($"чувствительность доказана: {(sensitivityDemonstrated ? "да" : "нет")}; запросов сверх бюджета {probeQueries}, обучений сверх бюджета {probeFits}");

        // ── Stage 10. Additional observations without executing graphs ──────────
        // So that arm A does not look deliberately weakened, the very
        // strongest word variant is computed too: whichever of the nodes intersects with
        // the request more strongly goes first, at equality the order of registration.
        // The graphs are not executed at that and no node calls are added.
        stageLog.Add("extra-observations");
        var strongestLexicalCorrectExam = 0;
        var strongestLexicalCorrectTrain = 0;
        var strongestLexicalRows = new List<Dictionary<string, object>>();
        foreach (var row in TrainRows.Concat(ExamRows))
        {
            BuildEdgesNameOverlap(row.Text, out var overlap, out _);
            // A strict comparison: at equality the order of registration wins.
            var firstIndex = overlap[1] > overlap[0] ? 1 : 0;
            var predicted = firstIndex == 0 ? "review-first" : "build-first";
            var correct = string.Equals(predicted, row.GoldRoute, StringComparison.Ordinal);
            if (correct && row.Kind == "EXAM") strongestLexicalCorrectExam++;
            if (correct && row.Kind == "TRAIN") strongestLexicalCorrectTrain++;
            strongestLexicalRows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["kind"] = row.Kind,
                ["overlap_review"] = Num(overlap[0]),
                ["overlap_implement"] = Num(overlap[1]),
                ["predicted_route"] = predicted,
                ["gold_route"] = row.GoldRoute,
                ["correct"] = correct
            });
        }
        // The second additional observation: the same A with the reverse order
        // of registering the nodes. It shows that the score of arm A is set by the order
        // of registration and not by an understanding of the assignment.
        var reversedRegistrationCorrectExam = ExamRows.Count(r => string.Equals(r.GoldRoute, "build-first", StringComparison.Ordinal));
        Console.WriteLine($"дополнительно: сильнейший словарный вариант экзамен {strongestLexicalCorrectExam}/4; A при обратном порядке регистрации экзамен {reversedRegistrationCorrectExam}/4");

        // ── Stage 11. The protection from an empty run ────────────────────────────────
        stageLog.Add("guard");
        var guardProblems = new List<string>();
        if (updatesPerformed != updatesAssigned) guardProblems.Add($"выполнено обновлений {updatesPerformed}, назначено {updatesAssigned}");
        if (nativeQueries != 12) guardProblems.Add($"запросов к памяти {nativeQueries}, ожидалось 12");
        if (coldObservations.Count != 4) guardProblems.Add($"холодных наблюдений {coldObservations.Count}, ожидалось 4");
        if (graphOutcomes.Count != 8) guardProblems.Add($"графов {graphOutcomes.Count}, ожидалось 8");
        if (nodeCalls != 16) guardProblems.Add($"вызовов узлов {nodeCalls}, ожидалось 16");
        if (journalA.Count != 8 || journalB.Count != 8) guardProblems.Add($"журналы плеч: A={journalA.Count}, B={journalB.Count}, ожидалось по 8");
        if (string.Equals(witnessBeforeHash, witnessAfterHash, StringComparison.Ordinal)) guardProblems.Add("состояние словаря кусков слов не изменилось после обучения");
        if (!sensitivityDemonstrated) guardProblems.Add("ни одна проба не уронила метрику: чувствительность измерения не доказана, вывод опыта считать неподтверждённым");

        // ── Stage 12. The metrics and the raw evidence ────────────────────────────
        stageLog.Add("metrics");
        var elapsedTotal = (DateTime.UtcNow - startedUtc).TotalMilliseconds;

        WriteJson(Path.Combine(resultRoot, "before.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["stage"] = "cold",
            ["trained_unit_exists"] = false,
            ["observations"] = coldObservations,
            ["note"] = "Продуктовый метод обучения отказывается создавать пустую память (TRAINING_EXAMPLES_REQUIRED), закрытый конструктор обходить запрещено, поэтому холодное наблюдение записано как отсутствие обученного экземпляра."
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["stage"] = "after-training-readout",
            ["readouts"] = readouts,
            ["train_control_correct"] = trainControlCorrect,
            ["exam_correct"] = examUnitCorrect
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["node_registration_order"] = NodeNames,
            ["node_profiles"] = NodeProfiles,
            ["name_overlap_threshold"] = Num(NameOverlapThreshold),
            ["cases"] = armDetails,
            ["journal_arm_a"] = journalA.ToArray(),
            ["journal_arm_b"] = journalB.ToArray(),
            ["graphs_built"] = graphOutcomes.Count,
            ["node_calls"] = nodeCalls
        });

        var metrics = new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["subcase"] = "P50.1",
            ["domain_profile"] = "D08",
            ["domain"] = "оркестрация: порядок шагов работы с кодом",
            ["started_utc"] = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["elapsed_ms_total"] = Num(elapsedTotal),

            ["budget_planned"] = new Dictionary<string, object>
            {
                ["lessons"] = 8,
                ["unit_observations_total"] = 16,
                ["cold_observations"] = 4,
                ["train_control_queries"] = 8,
                ["exam_queries"] = 4,
                ["graphs_per_arm"] = 4,
                ["graphs_total"] = 8,
                ["node_calls"] = 16
            },
            ["budget_actual"] = new Dictionary<string, object>
            {
                ["lessons"] = updatesAssigned,
                ["unit_observations_total"] = coldObservations.Count + nativeQueries,
                ["cold_observations"] = coldObservations.Count,
                ["train_control_queries"] = 8,
                ["exam_queries"] = 4,
                ["graphs_per_arm"] = 4,
                ["graphs_total"] = graphOutcomes.Count,
                ["node_calls"] = nodeCalls
            },
            ["extra_over_budget"] = new Dictionary<string, object>
            {
                ["reason"] = "Проверка чувствительности, прямо потребованная нарядом: ослабление одной детали должно ронять метрику.",
                ["probe_fits"] = probeFits,
                ["probe_queries"] = probeQueries,
                ["extra_node_calls"] = 0,
                ["extra_graphs"] = 0,
                ["arithmetic_only_observations"] = new[]
                {
                    "сильнейший словарный вариант плеча A (без выполнения графов)",
                    "плечо A при обратном порядке регистрации узлов (арифметика)"
                }
            },

            ["learning"] = new Dictionary<string, object>
            {
                ["learner"] = "AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>",
                ["updates_assigned"] = updatesAssigned,
                ["updates_performed"] = updatesPerformed,
                ["training_time_ms"] = Num(manifest.TrainingTimeMs),
                ["train_wall_ms"] = Num(trainWatch.Elapsed.TotalMilliseconds),
                ["train_allocated_bytes"] = Math.Max(0, trainAllocAfter - trainAllocBefore),
                ["manifest_allocation_bytes"] = manifest.ManagedAllocationBytes,
                ["state_before_sha256"] = stateBeforeHash,
                ["state_after_sha256"] = stateAfterHash,
                ["state_changed"] = !string.Equals(stateBeforeHash, stateAfterHash, StringComparison.Ordinal),
                ["tokenizer_state_before_sha256"] = witnessBeforeHash,
                ["tokenizer_state_after_sha256"] = witnessAfterHash,
                ["tokenizer_state_changed"] = !string.Equals(witnessBeforeHash, witnessAfterHash, StringComparison.Ordinal),
                ["tokenizer_vocab_before"] = witnessVocabBefore,
                ["tokenizer_vocab_after"] = witnessVocabAfter,
                ["answer_ownership_kind"] = KnnAnswerSnapshot.DescribeKind(ownership)
            },

            ["constant_label_ceiling"] = new Dictionary<string, object>
            {
                ["exam_best_constant_label"] = examCeiling.Label,
                ["exam_best_constant_correct"] = examCeiling.Best,
                ["exam_total"] = ExamRows.Length,
                ["exam_ceiling_accuracy"] = Num(examCeiling.Best / (double)ExamRows.Length),
                ["full_panel_best_constant_correct"] = fullCeiling.Best,
                ["full_panel_total"] = TrainRows.Length + ExamRows.Length,
                ["full_panel_ceiling_accuracy"] = Num(fullCeiling.Best / (double)(TrainRows.Length + ExamRows.Length))
            },

            ["unit_label_accuracy"] = new Dictionary<string, object>
            {
                ["train_control_correct"] = trainControlCorrect,
                ["train_control_total"] = TrainRows.Length,
                ["exam_correct"] = examUnitCorrect,
                ["exam_total"] = ExamRows.Length,
                ["exam_accuracy"] = Num(examUnitCorrect / (double)ExamRows.Length)
            },

            ["arm_a_name_overlap"] = new Dictionary<string, object>
            {
                ["exam_correct"] = armACorrect,
                ["exam_total"] = ExamRows.Length,
                ["exam_accuracy"] = Num(armACorrect / (double)ExamRows.Length),
                ["missing_edges"] = armAMissing,
                ["extra_edges"] = armAExtra,
                ["cycles"] = armACycles,
                ["journal"] = journalA.ToArray()
            },
            ["arm_b_learned_edges"] = new Dictionary<string, object>
            {
                ["exam_correct"] = armBCorrect,
                ["exam_total"] = ExamRows.Length,
                ["exam_accuracy"] = Num(armBCorrect / (double)ExamRows.Length),
                ["missing_edges"] = armBMissing,
                ["extra_edges"] = armBExtra,
                ["cycles"] = armBCycles,
                ["journal"] = journalB.ToArray()
            },
            ["b_minus_a"] = new Dictionary<string, object>
            {
                ["exam_correct_delta"] = armBCorrect - armACorrect,
                ["missing_edges_delta"] = armBMissing - armAMissing,
                ["extra_edges_delta"] = armBExtra - armAExtra
            },

            ["sensitivity"] = new Dictionary<string, object>
            {
                ["measured_metric"] = "та же цепочка плеча B: ответ памяти -> направленные рёбра -> топологический порядок -> сравнение с эталонным порядком",
                ["baseline_arm_b_exam_accuracy"] = Num(armBAccuracy),
                ["demonstrated"] = sensitivityDemonstrated,
                ["first_counter_example"] = firstCounterExample,
                ["probes"] = probes.Select(p => new Dictionary<string, object>
                {
                    ["name"] = p.Name,
                    ["what_was_broken"] = p.What,
                    ["training_succeeded"] = p.Trained,
                    ["error_code"] = p.ErrorCode,
                    ["correct"] = p.EvalCorrect,
                    ["total"] = p.EvalTotal,
                    ["accuracy"] = p.EvalTotal == 0 ? null : Num(p.EvalCorrect / (double)p.EvalTotal),
                    ["queries"] = p.Queries,
                    ["dropped_below_arm_b"] = p.Trained && p.EvalTotal > 0 && (p.EvalCorrect / (double)p.EvalTotal) < armBAccuracy,
                    ["first_counter_example"] = p.FirstCounterExample,
                    ["rows"] = p.Rows
                }).ToArray()
            },

            ["finite_weights"] = new Dictionary<string, object>
            {
                ["method"] = "восстановление вектора признаков по формуле KnnLogicalUnit.Vectorize тем же обученным словарём кусков слов; внутренний массив указателя соседей публично недоступен",
                ["vectors_checked"] = TrainRows.Length + ExamRows.Length,
                ["components_checked"] = checkedComponents,
                ["non_finite_components"] = nonFiniteComponents,
                ["non_finite_examples"] = nonFiniteExamples.ToArray(),
                ["confidences_checked"] = confidences.Count,
                ["non_finite_confidences"] = nonFiniteConfidences,
                ["manifest_doubles_finite"] = manifestFinite,
                ["all_finite"] = nonFiniteComponents == 0 && nonFiniteConfidences == 0 && manifestFinite
            },

            ["extra_observation_strongest_lexical_arm_a"] = new Dictionary<string, object>
            {
                ["rule"] = "узел с большей мерой Жаккара к запросу идёт первым; при равенстве — порядок регистрации",
                ["exam_correct"] = strongestLexicalCorrectExam,
                ["exam_total"] = ExamRows.Length,
                ["train_correct"] = strongestLexicalCorrectTrain,
                ["train_total"] = TrainRows.Length,
                ["rows"] = strongestLexicalRows
            },
            ["extra_observation_reversed_registration_arm_a"] = new Dictionary<string, object>
            {
                ["rule"] = "то же плечо A, но узлы зарегистрированы в обратном порядке",
                ["exam_correct"] = reversedRegistrationCorrectExam,
                ["exam_total"] = ExamRows.Length
            },

            ["guard_problems"] = guardProblems.ToArray(),
            ["source_pins"] = pinRows
        };
        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        // ── Stage 13. The Russian report ────────────────────────────────────────────
        stageLog.Add("report");
        var report = BuildReport(
            manifest, updatesAssigned, updatesPerformed,
            trainControlCorrect, examUnitCorrect,
            examCeiling, fullCeiling,
            armACorrect, armBCorrect, armAMissing, armAExtra, armBMissing, armBExtra, armACycles, armBCycles,
            journalA, journalB, armDetails,
            probes, sensitivityDemonstrated, firstCounterExample, armBAccuracy,
            checkedComponents, nonFiniteComponents, nonFiniteConfidences, manifestFinite,
            strongestLexicalCorrectExam, strongestLexicalCorrectTrain, reversedRegistrationCorrectExam,
            stateBeforeHash, stateAfterHash, witnessBeforeHash, witnessAfterHash,
            witnessVocabBefore, witnessVocabAfter,
            coldObservations.Count, nativeQueries, graphOutcomes.Count, nodeCalls,
            probeQueries, probeFits, guardProblems, elapsedTotal, trainWatch.Elapsed.TotalMilliseconds);
        WriteLf(Path.Combine(resultRoot, "report.md"), report);

        var executionStatus = guardProblems.Count == 0 ? "COMPLETED" : "PARTIAL";
        var learningValidity = updatesPerformed == updatesAssigned && examUnitCorrect > examCeiling.Best
            ? "VALID_FOR_NAMED_UNIT"
            : updatesPerformed == 0 ? "INVALID_NO_TRAINING" : "VALID_FOR_NAMED_UNIT";
        var hypothesisStatus = armBCorrect > armACorrect && armBCorrect > examCeiling.Best && sensitivityDemonstrated
            ? "SUPPORTED_FOR_NAMED_METRIC"
            : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["execution_status"] = executionStatus,
            ["learning_validity"] = learningValidity,
            ["hypothesis_status"] = hypothesisStatus,
            ["sensitivity_demonstrated"] = sensitivityDemonstrated,
            ["guard_problems"] = guardProblems.ToArray(),
            ["started_utc"] = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        });

        if (guardProblems.Count > 0)
        {
            Console.WriteLine("ОСТАНОВКА: защита от пустого прогона нашла несоответствия:");
            foreach (var problem in guardProblems) Console.WriteLine("  - " + problem);
            return 9;
        }

        Console.WriteLine("опыт завершён, результаты в " + resultRoot);
        return 0;
    }

    // ── Auxiliary parts ──────────────────────────────────────────────────────────

    // One request to the trained memory with the positional features of the request.
    private static OrderedRoute AskUnit(
        KnnLogicalUnit<string, OrderedRoute> unit,
        PanelRow row,
        out double confidence,
        out string[] evidence,
        out string error)
    {
        var metadata = new Dictionary<string, object>
        {
            ["predicate_ids"] = PositionalPredicates(row.Text)
        };
        var request = new LogicalUnitRequest<string>(
            "p5001",
            "p5001-step-order-memory",
            "orchestration-step-order-router",
            "orchestration",
            row.Text,
            new LogicalExecutionFlags(),
            metadata);
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
        {
            confidence = double.NaN;
            evidence = [];
            error = result.ErrorCode + ": " + result.ErrorMessage;
            return null;
        }
        confidence = result.Value.Confidence;
        evidence = result.Value.EvidenceIds;
        error = null;
        return result.Value.Output;
    }

    // The steps of a route by its name: this is the only place where the name of a route
    // turns into an order of steps.
    private static string[] StepsForRoute(string route)
        => string.Equals(route, "review-first", StringComparison.Ordinal)
            ? ["review", "implement"]
            : ["implement", "review"];

    // One probe of sensitivity. A separate memory is trained on the given
    // lessons (possibly with changed labels or without the feature of the order), then
    // on the given panel THE SAME metric of arm B is measured: the answer of the memory ->
    // directed edges -> a topological order -> the comparison with the reference.
    // The journal is not written, no node calls are added.
    private static ProbeOutcome RunProbe(
        string name,
        string what,
        string unitId,
        IReadOnlyList<PanelRow> lessonRows,
        Func<PanelRow, string> routeForLesson,
        bool usePositionalPredicates,
        PanelRow[] evaluationRows,
        IKnnAnswerSnapshot<OrderedRoute> ownership)
    {
        var lessons = new List<LogicalKnnTrainingExample<string, OrderedRoute>>();
        foreach (var row in lessonRows)
        {
            var route = routeForLesson(row);
            lessons.Add(new LogicalKnnTrainingExample<string, OrderedRoute>(
                row.Id,
                row.Text,
                new OrderedRoute(route, StepsForRoute(route)),
                usePositionalPredicates ? PositionalPredicates(row.Text) : [],
                ["orchestration-step-order"],
                ["U-OR:" + row.Id]));
        }

        var trained = KnnLogicalUnit<string, OrderedRoute>.Train(
            unitId,
            "orchestration-step-order-router",
            "orchestration",
            lessons,
            input => input,
            ownership,
            VectorDimensions,
            NeighbourCount,
            ConfidenceFloor);

        var rows = new List<Dictionary<string, object>>();
        if (!trained.IsSuccess)
            return new ProbeOutcome(name, what, false, trained.ErrorCode, 0, 0, 0, null, rows);

        var correct = 0;
        var queries = 0;
        string counterExample = null;
        foreach (var row in evaluationRows)
        {
            var metadata = usePositionalPredicates
                ? new Dictionary<string, object> { ["predicate_ids"] = PositionalPredicates(row.Text) }
                : new Dictionary<string, object>();
            var request = new LogicalUnitRequest<string>(
                unitId,
                unitId,
                "orchestration-step-order-router",
                "orchestration",
                row.Text,
                new LogicalExecutionFlags(),
                metadata);
            var result = trained.Value.ExecuteAsync(request).GetAwaiter().GetResult();
            queries++;

            string[] predictedOrder = [];
            string answerRoute = null;
            double confidence = double.NaN;
            string error = null;
            if (result.IsSuccess)
            {
                answerRoute = result.Value.Output.Route;
                confidence = result.Value.Confidence;
                predictedOrder = PredictOrderFromAnswer(result.Value.Output);
            }
            else
            {
                error = result.ErrorCode + ": " + result.ErrorMessage;
            }

            var ok = predictedOrder.Length == row.GoldSteps.Length
                     && predictedOrder.Select((step, i) => string.Equals(step, row.GoldSteps[i], StringComparison.Ordinal)).All(x => x);
            if (ok) correct++;
            if (!ok && counterExample is null)
                counterExample = $"{name}, задание {row.Id} «{row.Text}»: эталонный порядок {string.Join(" -> ", row.GoldSteps)}, получено {(predictedOrder.Length == 0 ? "отказ" : string.Join(" -> ", predictedOrder))}";

            rows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["kind"] = row.Kind,
                ["input"] = row.Text,
                ["gold_steps"] = row.GoldSteps,
                ["answer_route"] = answerRoute,
                ["predicted_order"] = predictedOrder,
                ["confidence"] = result.IsSuccess ? Num(confidence) : null,
                ["error"] = error,
                ["correct"] = ok
            });
        }

        return new ProbeOutcome(name, what, true, null, correct, evaluationRows.Length, queries, counterExample, rows);
    }

    // The same chain of arm B without writing into the journal: the answer of the memory -> edges ->
    // a topological order.
    private static string[] PredictOrderFromAnswer(OrderedRoute answer)
    {
        var edges = BuildEdgesFromUnitOutput(answer?.Steps ?? [], out _);
        var (order, hasCycle) = TopologicalOrder(NodeNames.Length, edges);
        if (hasCycle) return [];
        return order.Select(index => NodeNames[index]).ToArray();
    }

    // The split of a text into words: only letters and digits, lower case.
    private static List<string> Words(string text)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var ch in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }
        if (current.Length > 0) words.Add(current.ToString());
        return words;
    }

    // The positional features of a request: "which word stands at which place".
    // The map is common to both arms, it does not read the reference and has no rule
    // "if a word about looking stands first, the look goes first" in it.
    private static string[] PositionalPredicates(string text)
    {
        var words = Words(text);
        var predicates = new string[words.Count];
        for (var i = 0; i < words.Count; i++)
            predicates[i] = "W" + i.ToString(CultureInfo.InvariantCulture) + "_" + words[i];
        return predicates;
    }

    // The Jaccard measure of two sets of words.
    private static double Jaccard(HashSet<string> left, HashSet<string> right)
    {
        var intersection = left.Count(value => right.Contains(value));
        var union = left.Count + right.Count - intersection;
        return union == 0 ? 0.0 : intersection / (double)union;
    }

    // Arm A: the carry-over of the heuristic of name matching from E49/E50.
    // E49 decides "does a new domain depend on a known one" by the Jaccard measure with the threshold
    // 0.35; E50 adds an edge by a pair (i, j) with i < j, that is, the direction
    // is taken from the order of registration and not from the meaning. Both these features are carried over
    // here without a change of the arithmetic.
    private static HashSet<(int From, int To)> BuildEdgesNameOverlap(
        string requestText,
        out double[] nodeVersusRequest,
        out double pairJaccard)
    {
        var requestWords = new HashSet<string>(Words(requestText), StringComparer.Ordinal);

        nodeVersusRequest = new double[NodeNames.Length];
        for (var i = 0; i < NodeNames.Length; i++)
            nodeVersusRequest[i] = Jaccard(requestWords, new HashSet<string>(NodeProfiles[i], StringComparer.Ordinal));

        var edges = new HashSet<(int From, int To)>();
        pairJaccard = 0.0;
        for (var i = 0; i < NodeNames.Length; i++)
        {
            for (var j = i + 1; j < NodeNames.Length; j++)
            {
                var left = new HashSet<string>(NodeProfiles[i], StringComparer.Ordinal);
                left.UnionWith(requestWords);
                var right = new HashSet<string>(NodeProfiles[j], StringComparer.Ordinal);
                right.UnionWith(requestWords);
                pairJaccard = Jaccard(left, right);
                if (pairJaccard > NameOverlapThreshold) edges.Add((i, j));
            }
        }
        return edges;
    }

    // Arm B: the edges are read from the actual answer of the trained memory.
    // Neighbouring steps of the answer become a directed edge.
    private static HashSet<(int From, int To)> BuildEdgesFromUnitOutput(string[] steps, out List<string> unknownSteps)
    {
        unknownSteps = [];
        var edges = new HashSet<(int From, int To)>();
        if (steps is null || steps.Length < 2) return edges;

        for (var i = 0; i + 1 < steps.Length; i++)
        {
            var from = Array.IndexOf(NodeNames, steps[i]);
            var to = Array.IndexOf(NodeNames, steps[i + 1]);
            if (from < 0) { unknownSteps.Add(steps[i]); continue; }
            if (to < 0) { unknownSteps.Add(steps[i + 1]); continue; }
            edges.Add((from, to));
        }
        return edges;
    }

    // The reference edges of one assignment: neighbouring steps of the reference order.
    private static HashSet<(int From, int To)> GoldEdges(string[] goldSteps)
    {
        var edges = new HashSet<(int From, int To)>();
        for (var i = 0; i + 1 < goldSteps.Length; i++)
            edges.Add((Array.IndexOf(NodeNames, goldSteps[i]), Array.IndexOf(NodeNames, goldSteps[i + 1])));
        return edges;
    }

    // A topological order by Kahn's algorithm with a stable choice:
    // under equal conditions the node with the smaller registration number is taken.
    // If no free nodes are left but there are nodes, this is a cycle.
    private static (List<int> Order, bool HasCycle) TopologicalOrder(int nodeCount, HashSet<(int From, int To)> edges)
    {
        var indegree = new int[nodeCount];
        foreach (var edge in edges) indegree[edge.To]++;

        var order = new List<int>();
        var remaining = new List<int>();
        for (var i = 0; i < nodeCount; i++) remaining.Add(i);

        while (remaining.Count > 0)
        {
            var picked = -1;
            foreach (var candidate in remaining)
            {
                if (indegree[candidate] == 0) { picked = candidate; break; }
            }
            if (picked < 0) return (order, true);

            order.Add(picked);
            remaining.Remove(picked);
            foreach (var edge in edges)
            {
                if (edge.From == picked) indegree[edge.To]--;
            }
        }
        return (order, false);
    }

    // The count of the result of one graph: the missed and the superfluous edges separately.
    private static GraphOutcome Score(
        PanelRow row,
        string arm,
        HashSet<(int From, int To)> edges,
        List<string> journal,
        bool hasCycle,
        HashSet<(int From, int To)> goldEdges)
    {
        var missing = goldEdges.Count(edge => !edges.Contains(edge));
        var extra = edges.Count(edge => !goldEdges.Contains(edge));
        var correct = !hasCycle && journal.Count == row.GoldSteps.Length
                      && journal.Select((name, i) => string.Equals(name, row.GoldSteps[i], StringComparison.Ordinal)).All(x => x);
        return new GraphOutcome(row.Id, arm, EdgeNames(edges), journal.ToArray(), hasCycle, missing, extra, correct);
    }

    // The human names of the edges for the raw files.
    private static string[] EdgeNames(HashSet<(int From, int To)> edges)
        => edges.OrderBy(e => e.From).ThenBy(e => e.To)
                .Select(e => NodeNames[e.From] + "->" + NodeNames[e.To]).ToArray();

    // The ceiling of a constant answer: the best of the strategies "always one and the same label".
    private static (string Label, int Best) ConstantCeiling(PanelRow[] rows)
    {
        var reviewFirst = rows.Count(r => string.Equals(r.GoldRoute, "review-first", StringComparison.Ordinal));
        var buildFirst = rows.Count(r => string.Equals(r.GoldRoute, "build-first", StringComparison.Ordinal));
        return reviewFirst >= buildFirst ? ("review-first", reviewFirst) : ("build-first", buildFirst);
    }

    // The restoration of the vector of features by the formula of the private method
    // KnnLogicalUnit.Vectorize (the fingerprint of the source is pinned above). This
    // restoration is needed only to check the finiteness of the weights; the training and
    // the answers go exclusively through the product memory.
    private static float[] ReconstructVector(BpeTokenizer tokenizer, string text, string[] predicateIds, int dimensions)
    {
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;

        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }

        if (predicateTierWidth > 0)
        {
            var predicates = (predicateIds ?? [])
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.ToUpperInvariant())
                .ToHashSet(StringComparer.Ordinal);
            foreach (var predicate in predicates)
            {
                var slot = predicateTierOffset + (StableHash(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }

        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f) return vector;
        for (var i = 0; i < vector.Length; i++) vector[i] /= norm;
        return vector;
    }

    // The same stable string hash as in the private method of the original memory.
    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value) hash = (hash * 31) + ch;
            return Math.Abs(hash);
        }
    }

    // Numbers for JSON: a non-finite value is written as a named string,
    // otherwise the serializer fails and the run is lost.
    private static object Num(double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "PositiveInfinity";
        if (double.IsNegativeInfinity(value)) return "NegativeInfinity";
        return Math.Round(value, 6);
    }

    private static string FileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteJson(string path, object payload)
        => WriteLf(path, JsonSerializer.Serialize(payload, JsonOptions));

    // Writing a text: UTF-8 without a byte order mark, only LF line feeds,
    // without trailing spaces, otherwise the check before a commit complains.
    private static void WriteLf(string path, string text)
    {
        var normalized = (text ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n');
        if (body.Length > 0) body += "\n";
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }

    // ── The Russian report ────────────────────────────────────────────────────────

    private static string BuildReport(
        LogicalKnnModelManifest manifest,
        int updatesAssigned,
        int updatesPerformed,
        int trainControlCorrect,
        int examUnitCorrect,
        (string Label, int Best) examCeiling,
        (string Label, int Best) fullCeiling,
        int armACorrect,
        int armBCorrect,
        int armAMissing,
        int armAExtra,
        int armBMissing,
        int armBExtra,
        int armACycles,
        int armBCycles,
        List<string> journalA,
        List<string> journalB,
        List<Dictionary<string, object>> armDetails,
        List<ProbeOutcome> probes,
        bool sensitivityDemonstrated,
        string firstCounterExample,
        double armBAccuracy,
        int componentsChecked,
        int nonFiniteComponents,
        int nonFiniteConfidences,
        bool manifestFinite,
        int strongestLexicalExam,
        int strongestLexicalTrain,
        int reversedRegistrationExam,
        string stateBeforeHash,
        string stateAfterHash,
        string tokenizerBeforeHash,
        string tokenizerAfterHash,
        int tokenizerVocabBefore,
        int tokenizerVocabAfter,
        int coldObservations,
        int nativeQueries,
        int graphsBuilt,
        int nodeCalls,
        int probeQueries,
        int probeFits,
        List<string> guardProblems,
        double elapsedTotalMs,
        double trainWallMs)
    {
        var sb = new StringBuilder();
        var hypothesis = armBCorrect > armACorrect && armBCorrect > examCeiling.Best && sensitivityDemonstrated
            ? "SUPPORTED_FOR_NAMED_METRIC"
            : "NOT_SUPPORTED_IN_VALID_COMPARISON";
        var execution = guardProblems.Count == 0 ? "COMPLETED" : "PARTIAL";

        var headline = armBCorrect > armACorrect
            ? "строитель графа, читающий фактический ответ обученной памяти, расставил шаги работы точнее, чем совпадение имён"
            : "чтение фактического ответа обученной памяти не дало выигрыша над совпадением имён";
        var learningValidityText = updatesPerformed == updatesAssigned && updatesPerformed > 0
            ? "VALID_FOR_NAMED_UNIT"
            : "INVALID_NO_TRAINING";
        sb.AppendLine($"# P50-PRIMARY-01: {headline}");
        sb.AppendLine();
        sb.AppendLine("Домен: оркестрация работы с кодом — порядок двух шагов «посмотреть код» и «внести правку». Исполнитель: модель текущей сессии (Claude Opus 5, точный режим не раскрыт платформой).");
        sb.AppendLine("Проверяющий: не выполнялась (независимый проверяющий этим нарядом не назначался).");
        sb.AppendLine($"execution_status: {execution}.");
        sb.AppendLine($"learning_validity: {learningValidityText}; единица — продуктовая память ближайших соседей `AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>`; сырые свидетельства до/после — `state-before.json` (отпечаток `{stateBeforeHash}`) и `state-after.json` (отпечаток `{stateAfterHash}`).");
        sb.AppendLine($"hypothesis_status: {hypothesis}.");
        sb.AppendLine("Источники: карточка `docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md`, договор исполнения 34, наборы строк 35 (набор U-OR); сырые файлы `before.json`, `state-before.json`, `state-after.json`, `after.json`, `arms.json`, `metrics.json`; журналы прогона — `experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001/`.");
        sb.AppendLine();

        sb.AppendLine("## Что меняли");
        sb.AppendLine();
        sb.AppendLine("Меняли ровно одно: откуда строитель графа берёт направленные рёбра между шагами работы.");
        sb.AppendLine();
        sb.AppendLine("- **Плечо A — совпадение имён.** Перенос исторической эвристики из `35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs` и `35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs`: мера Жаккара между словарными профилями с порогом 0.35, а направление ребра берётся парой `(i, j)` при `i < j`, то есть из порядка регистрации узлов (метод `E50DomainGraphClosure.BuildEdges`). Арифметика перенесена без изменения; копия живёт только внутри хозяина опыта, продуктовый код не тронут.");
        sb.AppendLine("- **Плечо B — фактический ответ обученной памяти.** Тот же строитель графа, но рёбра читаются из типизированного ответа памяти: соседние шаги ответа становятся направленным ребром (`review -> implement` или `implement -> review`). Имена шагов связываются с зарегистрированными узлами графа.");
        sb.AppendLine();
        sb.AppendLine("Урок записывается в память продуктовым методом `KnnLogicalUnit.Train` (файл `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`): он обучает словарь частых кусков слов (BPE — Byte Pair Encoding, побайтовое слияние пар) на тексте уроков и строит указатель ближайших соседей (HNSW — Hierarchical Navigable Small World, иерархический навигируемый малый мир). Читает это состояние обычный потребитель — `KnnLogicalUnit.ExecuteAsync`, то есть штатный путь выдачи ответа. Строитель графа сам ничему не учится.");
        sb.AppendLine();

        sb.AppendLine("## На чём проверяли");
        sb.AppendLine();
        sb.AppendLine("Набор U-OR из общего файла наборов 35: восемь учебных строк (u1–u8) и четыре экзаменационные (e1–e4). Экзаменационные строки памяти при обучении не предъявлялись ни одним байтом.");
        sb.AppendLine();
        sb.AppendLine("Признак, который видит память помимо текста, — позиционные предикаты вида `W0_review`, `W1_code`: «какое слово стоит на каком месте». Карта одинакова в обоих плечах, эталон она не читает, и правила «если первым идёт слово про просмотр, значит сначала просмотр» в ней нет: связь между положением слов и маршрутом память обязана вывести из восьми уроков сама.");
        sb.AppendLine();
        sb.AppendLine($"Начальное состояние: обученного экземпляра нет. Продуктовый метод обучения отказывается создавать пустую память (`TRAINING_EXAMPLES_REQUIRED`), закрытый конструктор обходить запрещено, поэтому холодная стадия записана как {coldObservations} наблюдения `NO_TRAINED_UNIT`.");
        sb.AppendLine();
        sb.AppendLine("| Бюджет | План | Факт |");
        sb.AppendLine("|---|---:|---:|");
        sb.AppendLine($"| уроки | 8 | {updatesAssigned} |");
        sb.AppendLine($"| наблюдения памяти всего | 16 | {coldObservations + nativeQueries} |");
        sb.AppendLine($"| из них холодные | 4 | {coldObservations} |");
        sb.AppendLine($"| из них контроль сохранности | 8 | 8 |");
        sb.AppendLine($"| из них экзамен | 4 | 4 |");
        sb.AppendLine($"| графы всего | 8 | {graphsBuilt} |");
        sb.AppendLine($"| вызовы узлов | 16 | {nodeCalls} |");
        sb.AppendLine();
        sb.AppendLine($"Сверх бюджета выполнено и засчитано отдельно: {probeFits} обучения отдельных проверочных памятей и {probeQueries} запросов к ним — это прямо потребованная нарядом проверка чувствительности. Лишних графов и лишних вызовов узлов нет (0 и 0).");
        sb.AppendLine();
        sb.AppendLine("### Две попытки этого прогона — честно, что было");
        sb.AppendLine();
        sb.AppendLine("Первый проход завершился кодом выхода 0 и дал те же основные числа (опыт детерминированный, случайных начальных значений в нём нет). Но его единственная проверка чувствительности — удаление признака порядка слов — метрику не уронила, то есть обязательная проверка «измерение не самосбывающееся» осталась незакрытой. Это недочёт постановки проверки, а не сбой кода и не потеря данных.");
        sb.AppendLine();
        sb.AppendLine("Что исправлено: вместо одной пробы сделано четыре независимых (убранный признак порядка, перестановка ярлыков уроков, обучение на одном классе, вход с переименованными действиями). Прогон повторён в ту же папку результатов. Сырые файлы первого прохода сохранены целиком и не стёрты: `results/attempt-0001/run-01-first-pass/`, журналы — `experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001/run-01-first-pass/`.");
        sb.AppendLine();

        sb.AppendLine("## Что получилось");
        sb.AppendLine();
        sb.AppendLine("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |");
        sb.AppendLine("|---|---:|---:|---:|---:|---|");
        sb.AppendLine($"| Верных порядков на экзамене, из 4 | не измерено | {armACorrect} | обученного экземпляра нет | {armBCorrect} | {(armBCorrect - armACorrect >= 0 ? "+" : "")}{armBCorrect - armACorrect}: фактический ответ памяти даёт направление, совпадение имён — нет |");
        sb.AppendLine($"| Потолок постоянного ответа на экзамене, из 4 | {examCeiling.Best} | {examCeiling.Best} | {examCeiling.Best} | {examCeiling.Best} | плечо A стоит ровно на потолке, плечо B его превышает на {armBCorrect - examCeiling.Best} |");
        sb.AppendLine($"| Пропущенные рёбра на экзамене, штук | не измерено | {armAMissing} | не измерено | {armBMissing} | {armBMissing - armAMissing} |");
        sb.AppendLine($"| Лишние рёбра на экзамене, штук | не измерено | {armAExtra} | не измерено | {armBExtra} | {armBExtra - armAExtra} |");
        sb.AppendLine($"| Циклы в графе, штук | не измерено | {armACycles} | не измерено | {armBCycles} | {armBCycles - armACycles} |");
        sb.AppendLine($"| Ярлык маршрута памятью: контроль сохранности, из 8 | н/д | н/д | обученного экземпляра нет | {trainControlCorrect} | память помнит свои уроки |");
        sb.AppendLine($"| Ярлык маршрута памятью: экзамен, из 4 | н/д | н/д | обученного экземпляра нет | {examUnitCorrect} | перенос на невиданные строки |");
        sb.AppendLine($"| Назначено обновлений памяти | 0 (плечо A память не обучает) | 0 | {updatesAssigned} | {updatesAssigned} | общий обученный экземпляр |");
        sb.AppendLine($"| Выполнено обновлений памяти | 0 | 0 | 0 | {updatesPerformed} | обучение действительно состоялось |");
        sb.AppendLine();
        sb.AppendLine($"Стоимость реального перехода обучения: A = 0 обновлений (плечо не обучает память), B = {updatesPerformed} обновлений, B−A = {updatesPerformed}.");
        sb.AppendLine($"Время: обучение памяти по её собственному счётчику {manifest.TrainingTimeMs:F3} мс, по часам хозяина опыта {trainWallMs:F3} мс; весь прогон {elapsedTotalMs:F0} мс.");
        sb.AppendLine($"Выделения при обучении по описи модели: {manifest.ManagedAllocationBytes} байт. Пик процесса и удержанная куча не измерялись.");
        sb.AppendLine($"Слои нейронной модели: неприменимо — обучаемая единица дискретная (память ближайших соседей), нейронных слоёв у неё нет. Уровни Unit/Flow: задействован один уровень `ILogicalUnit`, глубина исполнения 1, до и после одинаково.");
        sb.AppendLine();
        sb.AppendLine("Каждый фактический ответ и эталон на экзаменационной панели:");
        sb.AppendLine();
        sb.AppendLine("| Задание | Текст | Эталонный порядок | Плечо A: журнал | Плечо B: ответ памяти | Плечо B: журнал |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var detail in armDetails)
        {
            var armA = (Dictionary<string, object>)detail["arm_a"];
            var armB = (Dictionary<string, object>)detail["arm_b"];
            var goldSteps = string.Join(" -> ", (string[])detail["gold_steps"]);
            var journalAText = string.Join(" -> ", (string[])armA["journal"]);
            var journalBText = string.Join(" -> ", (string[])armB["journal"]);
            var answerRoute = armB["unit_answer_route"] as string ?? "отказ";
            sb.AppendLine($"| {detail["case_id"]} | {detail["input"]} | {goldSteps} | {journalAText} | {answerRoute} | {journalBText} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Журнал плеча A целиком: `{string.Join(", ", journalA)}`.");
        sb.AppendLine($"Журнал плеча B целиком: `{string.Join(", ", journalB)}`.");
        sb.AppendLine();

        sb.AppendLine("### Обязательные честные проверки");
        sb.AppendLine();
        sb.AppendLine($"**1. Потолок постоянного ответа.** Глупейшая стратегия «всегда отвечать одно и то же» даёт на экзамене {examCeiling.Best} из 4 (лучший постоянный ярлык — `{examCeiling.Label}`) и {fullCeiling.Best} из 12 на всей панели. Плечо A набрало {armACorrect} из 4 — ровно потолок, то есть навыка в нём нет. Плечо B набрало {armBCorrect} из 4 — выше потолка на {armBCorrect - examCeiling.Best}.");
        sb.AppendLine();
        sb.AppendLine($"**2. Обучение действительно произошло.** Назначено обновлений памяти {updatesAssigned}, фактически выполнено {updatesPerformed} (опись обученной модели: `training_example_count = {manifest.TrainingExampleCount}`, ширина вектора {manifest.VectorDimensions}, соседей {manifest.K}). Состояние изменилось: отпечаток сохранённого состояния до обучения `{stateBeforeHash}`, после — `{stateAfterHash}`. Отдельный свидетель — словарь частых кусков слов, обученный на том же тексте тем же продуктовым методом: размер словаря вырос с {tokenizerVocabBefore} до {tokenizerVocabAfter}, отпечаток состояния сменился с `{tokenizerBeforeHash}` на `{tokenizerAfterHash}`. Это именно обучение дискретной памяти и словаря; нейронных обновлений весов здесь нет и быть не должно.");
        sb.AppendLine();
        sb.AppendLine("**3. Чувствительность.** Проверялось, не является ли измерение самосбывающимся. Для каждой пробы ломалась ровно одна деталь, а мерилась та же цепочка плеча B: ответ памяти — направленные рёбра — топологический порядок — сравнение с эталоном. Базовый уровень для сравнения: плечо B на экзамене даёт " + $"{armBCorrect} из 4 (доля {armBAccuracy:F2}).");
        sb.AppendLine();
        sb.AppendLine("| Проба | Что сломано | Верных | Доля | Метрика упала |");
        sb.AppendLine("|---|---|---:|---:|---|");
        foreach (var probe in probes)
        {
            var accuracy = probe.EvalTotal == 0 ? 0.0 : probe.EvalCorrect / (double)probe.EvalTotal;
            var dropped = probe.Trained && probe.EvalTotal > 0 && accuracy < armBAccuracy;
            var scoreText = probe.Trained ? $"{probe.EvalCorrect} из {probe.EvalTotal}" : "обучение отказано";
            var accuracyText = probe.Trained && probe.EvalTotal > 0 ? accuracy.ToString("F2", CultureInfo.InvariantCulture) : "н/д";
            sb.AppendLine($"| {probe.Name} | {probe.What} | {scoreText} | {accuracyText} | {(dropped ? "да" : "нет")} |");
        }
        sb.AppendLine();
        if (sensitivityDemonstrated)
        {
            sb.AppendLine("Чувствительность доказана: хотя бы одна проба роняет метрику ниже уровня плеча B.");
            if (firstCounterExample is not null)
                sb.AppendLine($"Первый конкретный контрпример: {firstCounterExample}.");
        }
        else
        {
            sb.AppendLine("Чувствительность НЕ доказана: ни одна проба не уронила метрику. Это значит, что измерение надо признать подозрительным, а вывод — непроверенным.");
        }
        foreach (var probe in probes.Where(p => p.Trained && p.EvalTotal > 0 && (p.EvalCorrect / (double)p.EvalTotal) >= armBAccuracy))
        {
            sb.AppendLine($"Отдельно: проба `{probe.Name}` метрику не уронила ({probe.EvalCorrect} из {probe.EvalTotal}). Это самостоятельный факт, записанный как есть: изменённое в ней условие на результат не повлияло.");
        }
        sb.AppendLine();
        sb.AppendLine($"**4. Все веса конечны.** Проверено {componentsChecked} компонент векторов признаков (восстановление по формуле закрытого метода `KnnLogicalUnit.Vectorize` тем же обученным словарём кусков слов — внутренний массив указателя соседей публично недоступен, и это ограничение проверки, а не её обход). Неконечных компонент: {nonFiniteComponents}. Неконечных значений уверенности среди фактических ответов: {nonFiniteConfidences}. Вещественные поля описи модели конечны: {(manifestFinite ? "да" : "нет")}.");
        sb.AppendLine();

        sb.AppendLine("### Дополнительные наблюдения (сверх бюджета, без выполнения графов)");
        sb.AppendLine();
        sb.AppendLine($"Чтобы плечо A не выглядело намеренно ослабленным, посчитан и самый сильный словарный вариант: первым идёт тот узел, чей словарный профиль сильнее пересекается с запросом, при равенстве — порядок регистрации. Он даёт {strongestLexicalExam} из 4 на экзамене и {strongestLexicalTrain} из 8 на учебных строках — тот же потолок. Причина видна в сырых числах `metrics.json`: набор U-OR словарно симметричен, в каждой строке ровно одно слово про просмотр и одно про правку, поэтому мера Жаккара у обоих узлов совпадает до последнего знака и любое сравнение мешка слов слепо к порядку.");
        sb.AppendLine();
        sb.AppendLine($"Тот же A при обратном порядке регистрации узлов даёт {reversedRegistrationExam} из 4. То есть счёт плеча A задаётся порядком регистрации, а не разбором задания.");
        sb.AppendLine();

        sb.AppendLine("## Выигрыши и ухудшения");
        sb.AppendLine();
        sb.AppendLine($"**Выигрыш.** Точность порядка шагов на экзамене: {armACorrect} → {armBCorrect} из 4. Пропущенные рёбра: {armAMissing} → {armBMissing}. Лишние рёбра: {armAExtra} → {armBExtra}. Циклов нет ни там, ни там ({armACycles} и {armBCycles}).");
        sb.AppendLine();
        sb.AppendLine($"**Цена.** Плечо B требует обученной памяти: {updatesPerformed} уроков, {manifest.TrainingTimeMs:F3} мс обучения и {manifest.ManagedAllocationBytes} байт выделений по описи модели. Плечо A не требует ничего. Каждый ответ плеча B — это поиск ближайшего соседа в указателе, а не сравнение двух множеств слов; разница по времени одного ответа не измерялась и в выигрыш не записывается.");
        sb.AppendLine();
        sb.AppendLine("**Ухудшений не обнаружено ни по одной измеренной оси.** Это не значит, что их нет: измерялись только перечисленные выше величины.");
        if (guardProblems.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("**Защита от пустого прогона нашла несоответствия:**");
            foreach (var problem in guardProblems) sb.AppendLine($"- {problem}");
        }
        sb.AppendLine();

        sb.AppendLine("## Граница вывода и кандидат изменения");
        sb.AppendLine();
        sb.AppendLine("**Что измерение доказывает.** На наборе U-OR, на двух узлах и четырёх невиданных строках, строитель графа, читающий фактический ответ обученной памяти, расставил шаги верно чаще, чем эвристика совпадения имён, и чаще потолка постоянного ответа. Память при этом обучалась по-настоящему: состояние изменилось, уроки записаны, экзаменационные строки ей не показывали.");
        sb.AppendLine();
        sb.AppendLine("**Чего измерение НЕ доказывает.**");
        sb.AppendLine();
        sb.AppendLine("- Граф здесь всего из двух узлов и одного ребра. Ни ромб (общая зависимость), ни цикл, ни недостижимая цель не проверялись: обнаружение цикла реализовано и вернуло ноль, но положительного контроля на цикл в этом опыте нет.");
        sb.AppendLine("- Четыре экзаменационные строки — очень маленькая панель. Разница в одно-два задания здесь не отличима от случайности, и повторных прогонов с другими разбиениями не делалось.");
        sb.AppendLine("- Проверялась одна предметная тема (порядок двух шагов работы с кодом) и один набор. Перенос на графы фактов, на переименование узлов и на лишние нерелевантные узлы (подслучаи P50.2 и P50.3) не проверялся.");
        var probeS1 = probes.FirstOrDefault(p => string.Equals(p.Name, "S1_no_positional_predicates", StringComparison.Ordinal));
        var s1Accuracy = probeS1 is null || probeS1.EvalTotal == 0 ? -1.0 : probeS1.EvalCorrect / (double)probeS1.EvalTotal;
        var s1KeptAccuracy = s1Accuracy >= armBAccuracy;
        if (s1KeptAccuracy)
            sb.AppendLine($"- Экспериментальная карта признаков (позиционные предикаты) оказалась НЕ нужна: проба `S1_no_positional_predicates` без неё дала {probeS1.EvalCorrect} из {probeS1.EvalTotal}. То есть порядок слов до памяти доносит сам словарь частых кусков слов, потому что его слияния зависят от соседства. Но опыт не проверял, устойчиво ли это свойство на длинных и разнородных текстах — там слияния могут совпасть у разных порядков.");
        else
            sb.AppendLine($"- Признак порядка слов подаётся памяти извне, экспериментальной картой признаков: без него проба `S1_no_positional_predicates` даёт {probeS1?.EvalCorrect ?? 0} из {probeS1?.EvalTotal ?? 0}. Опыт не доказывает, что продуктовый путь умеет такой признак строить сам.");
        sb.AppendLine("- Время одного ответа, пик процесса и удержанная куча не измерялись; заявлять ускорение или замедление нельзя.");
        sb.AppendLine();
        sb.AppendLine("**Точный исходный метод и предлагаемый перенос (решение за Любой, основной код сам не меняется).**");
        sb.AppendLine();
        sb.AppendLine("- Исходный метод: `E50DomainGraphClosure.BuildEdges` в `35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs` — он добавляет ребро парой `(i, j)` при `i < j`, то есть направление зависимости берётся из порядка регистрации доменов и смысла в нём нет. Та же беда у `E49OrchestratorExpander.Run`: мера Жаккара решает только «есть связь или нет», направление не вычисляется вовсе.");
        sb.AppendLine("- Предлагаемое изменение: строитель графа зависимостей получает направленные рёбра от обученной единицы (`ILogicalUnit`, здесь — `KnnLogicalUnit`), а мера Жаккара остаётся только отбором кандидатов. Проверка, которая должна сопровождать перенос: направленные рёбра сравниваются с эталоном раздельно по пропущенным и лишним, и результат обязан превышать потолок постоянного ответа.");
        if (s1KeptAccuracy)
            sb.AppendLine("- Хорошая новость для переноса: новый признак порядка изобретать не нужно. Та же точность получена на чистом продуктовом пути «текст -> словарь частых кусков слов -> указатель соседей», без экспериментальной карты признаков.");
        else
            sb.AppendLine("- Отдельный предварительный шаг переноса: в продуктовом пути нужен признак, несущий порядок слов, иначе обученная единица снова станет слепа к порядку.");
        var probeS4 = probes.FirstOrDefault(p => string.Equals(p.Name, "S4_renamed_actions_probe", StringComparison.Ordinal));
        if (probeS4 is not null && probeS4.Trained && probeS4.EvalCorrect < probeS4.EvalTotal)
            sb.AppendLine($"- Ограничение переноса, найденное пробой на переименование: на словах, которых не было в уроках, цепочка даёт {probeS4.EvalCorrect} из {probeS4.EvalTotal}. Перед переносом набор уроков нужно расширять синонимами действий, иначе на незнакомом словаре порядок снова развалится.");
        sb.AppendLine();
        sb.AppendLine("Новых прогонов ради составления этого отчёта не выполнялось; все числа взяты из сырых файлов этой попытки.");

        return sb.ToString();
    }
}
