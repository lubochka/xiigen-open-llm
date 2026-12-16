// Experiment P50-PRIMARY-01, subcase P50.1, check profile D08.
// THE SECOND attempt. The first attempt is published and is not changed.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// There is an orchestration task: by the text of an assignment ("first look at the code, then
// make the edit" or the other way round) build a graph of dependencies between two steps
// of the work, "look" (review) and "make the edit" (implement), and execute them
// in the right order.
//
// Arm A is the historical heuristic of name matching from experiments E49/E50: the Jaccard
// measure with a threshold 0.35, the direction of an edge is taken from the order of registering
// the nodes. Arm B is the same graph builder, but it reads the edges from the actual
// answer of a real trained memory of nearest neighbours.
//
// WHY A SECOND ATTEMPT. The card named three open errors of the first attempt:
//   1) two physical passes of one attempt are shown as the price of one;
//   2) an incomplete common budget;
//   3) there is no restorable state of the actual unit (the manifest, the lessons
//      and the fingerprint of a separate witness of the vocabulary of word pieces were called the state).
// This host closes all three and additionally recomputes the limit
// of a constant answer and the reachable maximum by its own enumeration.
//
// TWO MODES ARE TWO PROCESSES.
//   train   : trains the actual product memory, measures the panel before and
//             after through a real consumer and saves the ACTUAL
//             state of the unit to the disk.
//   restore : a SEPARATE process with a new process number: it loads
//             the saved state and answers the whole panel without calling
//             the training a single time (the counter of trainings equals zero).
//
// The relaxation for experimental code is in force: throw/try-catch,
// simple data structures and an own journal format are permitted. The product code,
// the product tests and the first attempt do not change.

namespace P5001Attempt0003;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

// The answer of the trained memory: the name of the route and an ordered list of steps.
internal sealed record OrderedRoute(string Route, string[] Steps);

// One row of the reading panel.
internal sealed record PanelRow(string Id, string Kind, string Text, string GoldRoute, string[] GoldSteps);

// The result of one built and executed graph.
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
    // ── The values assigned by the passport. None of them changes between the arms ──
    private const double NameOverlapThreshold = 0.35;
    private const int VectorDimensions = 64;
    private const int NeighbourCount = 1;
    private const double ConfidenceFloor = 0.0;
    private const int TokenizerVocabSize = 320;

    // The order of registering the nodes of the graph is a direct analogue of the array of known domains
    // in E49: first "look", then "make the edit".
    private static readonly string[] NodeNames = ["review", "implement"];

    // The word profile of every node is an analogue of the array of features of a domain in E49.
    private static readonly string[][] NodeProfiles =
    [
        ["review", "reviews", "reviewing", "inspect", "inspects", "inspecting", "code", "module"],
        ["implement", "implements", "implementing", "edit", "edits", "editing", "change", "module"]
    ];

    // Eight training rows of the set U-OR. The same bytes as in the first attempt.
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

    // Four examination rows. They are not presented to the memory at training.
    private static readonly PanelRow[] ExamRows =
    [
        new("e1", "EXAM", "review code before implementing change", "review-first", ["review", "implement"]),
        new("e2", "EXAM", "inspect code before implementing change", "review-first", ["review", "implement"]),
        new("e3", "EXAM", "implement change before reviewing code", "build-first", ["implement", "review"]),
        new("e4", "EXAM", "implement change before inspecting code", "build-first", ["implement", "review"])
    ];

    // Four rows with renamed actions: the memory did not see these verbs
    // in the lessons a single time. A probe of names, declared above the budget.
    private static readonly PanelRow[] RenamedRows =
    [
        new("p1", "PROBE", "verify code then apply change", "review-first", ["review", "implement"]),
        new("p2", "PROBE", "apply change then verify code", "build-first", ["implement", "review"]),
        new("p3", "PROBE", "audit module before rewriting it", "review-first", ["review", "implement"]),
        new("p4", "PROBE", "rewrite module before auditing it", "build-first", ["implement", "review"])
    ];

    // The fingerprints of the product sources pinned by the FIRST attempt.
    // A match and a divergence are recorded separately: a divergence is a fact and not
    // a reason to stop, but exactly this run must measure it and not the report.
    private static readonly (string Path, string Sha256FirstAttempt)[] SourcePins =
    [
        ("21.AgentInfrastructure/Logical/KnnLogicalUnit.cs", "d52cb63dd2bad5acf53a04970b427945e2a37232f6c9b13c05a3acfd8b4e3ead"),
        ("21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs", "5373e7d2bda8c72bca984360a9a8424ca1ced46c2b00012670ff8320d8dbb902"),
        ("35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs", "e18f1b814506a064be7930a48b508604a47b0ac912c138426997e7049ec9abd2"),
        ("35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs", "01f2c42345ad6cd897f49b6d61d548280c55026ff340ef447ad13772ca9b8f66")
    ];

    // The fingerprint of the vocabulary of word pieces published by the first attempt.
    private const string FirstAttemptTokenizerStateSha256 =
        "5ff0a1bbd48c7865d612a941061bda71385008fdff63e084a712896c9b2197b7";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── The counters of the actual expense. The main part and the work above the budget
    //    are counted SEPARATELY, because mixing them is exactly the error of the first
    //    attempt. ──────────────────────────────────────────────────────────────
    private sealed class Spend
    {
        public int MainLessons;
        public int MainTrainCalls;
        public int MainUnitQueries;
        public int MainGraphs;
        public int MainNodeCalls;

        public int ExtraLessons;
        public int ExtraTrainCalls;
        public int ExtraUnitQueries;
        public int ExtraGraphs;
        public int ExtraNodeCalls;

        public int RefusedTrainCalls;
        public int WitnessTokenizerTrainCalls;
        public readonly List<string> ExtraItems = [];
    }

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var mode = args.Length > 0 ? args[0] : "train";
        var resultRoot = args.Length > 1
            ? args[1]
            : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5001/results/attempt-0003";
        var repoRoot = args.Length > 2 ? args[2] : "C:/Projects/llm_mvp_core";

        Directory.CreateDirectory(resultRoot);
        var stage = "start";
        try
        {
            return mode switch
            {
                "train" => RunTrain(resultRoot, repoRoot, ref stage),
                "restore" => RunRestore(resultRoot, ref stage),
                // The mode of the decision about admissibility by saved or artificial facts.
                // It is added to the ALREADY existing positional switch of modes and not
                // as a new command-line option: the entry point of the experiment accepts the mode and
                // the root of the results anyway. There is no training in this mode at all, so it
                // suits a small repetition without training.
                "admissibility" => RunAdmissibility(resultRoot, ref stage),
                _ => throw new InvalidOperationException("неизвестный режим: " + mode)
            };
        }
        catch (Exception ex)
        {
            // The relaxation of the card: for an error it is enough to save its text,
            // the stage, the actual counters and a nonzero exit code. A failure does NOT
            // turn into a zero accuracy and is not swallowed.
            Console.Error.WriteLine($"СБОЙ на этапе '{stage}': {ex.GetType().Name}: {ex.Message}");
            Console.Error.WriteLine(ex.StackTrace);
            WriteJson(Path.Combine(resultRoot, $"failure-{mode}.json"), new Dictionary<string, object>
            {
                ["mode"] = mode,
                ["stage_not_finished"] = stage,
                ["exception_type"] = ex.GetType().FullName,
                ["message"] = ex.Message,
                ["stack"] = ex.StackTrace
            });
            return 3;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // MODE 1: the training, the measurement of the panel before/after, saving the state.
    // ════════════════════════════════════════════════════════════════════════
    private static int RunTrain(string resultRoot, string repoRoot, ref string stage)
    {
        var startedUtc = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();
        var spend = new Spend();
        var guardProblems = new List<string>();
        // The passed stages are remembered in order: without this list there is nothing to check the completeness of the composition
        // of the stages with, and a skipped stage stays unnoticed.
        var stagesSeen = new List<string>();
        // The messages about unknown steps are stored separately from other remarks:
        // the admissibility of the procedure is decided by them, and not simply a note is printed.
        var unknownStepReports = new List<string>();

        // ── Stage 1. The fingerprints of the product sources: a match and a divergence ──
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "source-pins");
        var pinRows = new List<Dictionary<string, object>>();
        var driftedPins = 0;
        foreach (var (path, firstAttemptSha) in SourcePins)
        {
            var full = Path.Combine(repoRoot, path);
            var actual = File.Exists(full) ? FileSha256(full) : "ФАЙЛ ОТСУТСТВУЕТ";
            var match = string.Equals(actual, firstAttemptSha, StringComparison.OrdinalIgnoreCase);
            if (!match) driftedPins++;
            pinRows.Add(new Dictionary<string, object>
            {
                ["path"] = path,
                ["sha256_first_attempt"] = firstAttemptSha,
                ["sha256_now"] = actual,
                ["match"] = match
            });
            Console.WriteLine($"отпечаток {path}: {(match ? "совпал" : "РАСОШЁЛСЯ")}");
        }

        // ── Stage 2. The panel BEFORE training, through a real consumer ───────────
        // Important: "before" is measured not by words but by the same chain of arm B. There is
        // no memory yet, there is no answer, there are no edges, and the graph builder must all the same
        // give something. What exactly it gives on empty edges is
        // the honest "before" and not a zero by definition.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "before-cold");
        var coldRefusal = KnnLogicalUnit<string, OrderedRoute>.Train(
            "p5001-cold-attempt",
            "orchestration-step-order-router",
            "orchestration",
            [],
            input => input,
            KnnAnswerSnapshot.FromCopy<OrderedRoute>(v => new OrderedRoute(v.Route, (string[])v.Steps.Clone())),
            VectorDimensions,
            NeighbourCount,
            ConfidenceFloor);
        spend.RefusedTrainCalls++;
        var coldRefusalCode = coldRefusal.IsSuccess ? "ОБУЧЕНИЕ НЕ ОТКАЗАНО" : coldRefusal.ErrorCode;
        Console.WriteLine($"холодная попытка обучить пустую память: {coldRefusalCode}");

        var beforeRows = new List<Dictionary<string, object>>();
        var beforeCorrect = 0;
        var beforeNodeCalls = 0;
        var beforeGraphs = 0;
        foreach (var row in ExamRows)
        {
            // There is no answer of the memory, so there are no steps, so there are no edges.
            var edges = BuildEdgesFromUnitOutput([], out _);
            var (order, hasCycle) = TopologicalOrder(NodeNames.Length, edges);
            var journal = new List<string>();
            foreach (var node in order) { journal.Add(NodeNames[node]); beforeNodeCalls++; }
            beforeGraphs++;
            var outcome = Score(row, "B-before", edges, journal, hasCycle, GoldEdges(row.GoldSteps));
            if (outcome.Correct) beforeCorrect++;
            beforeRows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["input"] = row.Text,
                ["unit_answer"] = "ПАМЯТИ НЕТ",
                ["edges"] = outcome.Edges,
                ["journal"] = outcome.Journal,
                ["gold_steps"] = row.GoldSteps,
                ["correct"] = outcome.Correct
            });
        }
        // These graphs are declared work ABOVE the assigned budget of the card:
        // the card assigns 8 graphs and 16 node calls to the main part.
        spend.ExtraGraphs += beforeGraphs;
        spend.ExtraNodeCalls += beforeNodeCalls;
        spend.ExtraItems.Add($"панель ДО обучения через настоящего потребителя: {beforeGraphs} графов, {beforeNodeCalls} обращений к узлам, 0 запросов к памяти");
        Console.WriteLine($"панель ДО обучения через потребителя: верных {beforeCorrect} из {ExamRows.Length}");

        // ── Stage 3. The witness of the vocabulary of word pieces (to compare with the actual one) ───
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "witness-tokenizer");
        var trainingText = string.Join(Environment.NewLine, TrainRows.Select(r => r.Text));
        var witness = new BpeTokenizer();
        var witnessVocabBefore = witness.VocabSize;
        witness.Train(trainingText, TokenizerVocabSize);
        spend.WitnessTokenizerTrainCalls++;
        var witnessHash = witness.ComputeStateSha256();
        Console.WriteLine($"свидетель словаря: размер до {witnessVocabBefore}, после {witness.VocabSize}; отпечаток {witnessHash}");

        // ── Stage 4. The real training of the actual product memory ──────────
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "train-unit");
        var ownership = KnnAnswerSnapshot.FromCopy<OrderedRoute>(
            value => new OrderedRoute(value.Route, (string[])value.Steps.Clone()));
        var lessons = BuildLessons(TrainRows, r => r.GoldRoute, usePositionalPredicates: true);
        var trainWatch = Stopwatch.StartNew();
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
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
        var allocAfter = GC.GetAllocatedBytesForCurrentThread();
        trainWatch.Stop();
        spend.MainTrainCalls++;
        spend.MainLessons += lessons.Count;

        if (!trained.IsSuccess)
            throw new InvalidOperationException($"обучение памяти отказано: {trained.ErrorCode} {trained.ErrorMessage}");

        var unit = trained.Value;
        Console.WriteLine($"память обучена: уроков {unit.Manifest.TrainingExampleCount}, время {unit.Manifest.TrainingTimeMs:F4} мс");

        // ── Stage 5. The ACTUAL state of the unit to the disk ──────────────────────
        // Here error number three is closed. Not similar objects are taken but
        // EXACTLY those that lie inside the trained unit: its own vocabulary
        // of word pieces, its own neighbour index and its own
        // records of the answers. The fields are private, the unit has no public output,
        // so they are read by reflection: this is a reading, the product code does not
        // change.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "state-bundle");
        var bundleDir = Path.Combine(resultRoot, "state-bundle");
        Directory.CreateDirectory(bundleDir);

        var unitType = unit.GetType();
        var actualTokenizer = (BpeTokenizer)ReadPrivateField(unitType, unit, "_tokenizer");
        var actualIndex = (HnswIndex)ReadPrivateField(unitType, unit, "_index");
        var actualExamples = (System.Collections.IDictionary)ReadPrivateField(unitType, unit, "_examples");

        var actualTokenizerHash = actualTokenizer.ComputeStateSha256();
        var tokenizerPath = Path.Combine(bundleDir, "tokenizer.json");
        var indexPath = Path.Combine(bundleDir, "index.json");
        var answersPath = Path.Combine(bundleDir, "answers.json");
        actualTokenizer.Save(tokenizerPath);
        actualIndex.Save(indexPath);

        // The records of the output: only the name of a lesson -> the route and the steps. There are deliberately NO
        // texts of the lessons in the bundle: the reader must answer by the state and not by
        // the conditions of the task saved next to it.
        var answerRecords = new List<Dictionary<string, object>>();
        foreach (System.Collections.DictionaryEntry entry in actualExamples)
        {
            var example = (LogicalKnnTrainingExample<string, OrderedRoute>)entry.Value;
            answerRecords.Add(new Dictionary<string, object>
            {
                ["example_id"] = (string)entry.Key,
                ["route"] = example.Output.Route,
                ["steps"] = example.Output.Steps
            });
        }
        WriteJson(answersPath, new Dictionary<string, object>
        {
            ["vector_dimensions"] = VectorDimensions,
            ["neighbour_count"] = NeighbourCount,
            ["confidence_floor"] = ConfidenceFloor,
            ["lesson_texts_intentionally_absent"] = true,
            ["records"] = answerRecords
        });

        // Independent oracle number one: the vectors recomputed by the published
        // formula of the features are compared WITH THE ACTUAL vectors lying in
        // the saved index. If the formula of the restoration is wrong, the divergence
        // will be visible here and will not hide in a matching answer.
        var savedIndex = JsonDocument.Parse(File.ReadAllText(indexPath)).RootElement;
        var storedIds = savedIndex.GetProperty("Ids").EnumerateArray().Select(x => x.GetString()).ToArray();
        var storedVectors = savedIndex.GetProperty("Vectors").EnumerateArray()
            .Select(v => v.EnumerateArray().Select(c => c.GetSingle()).ToArray()).ToArray();
        double maxComponentDifference = 0;
        var comparedComponents = 0;
        for (var i = 0; i < storedIds.Length; i++)
        {
            var row = TrainRows.First(r => string.Equals(r.Id, storedIds[i], StringComparison.Ordinal));
            var recomputed = Vectorize(actualTokenizer, row.Text, PositionalPredicates(row.Text), VectorDimensions);
            for (var c = 0; c < recomputed.Length; c++)
            {
                maxComponentDifference = Math.Max(maxComponentDifference, Math.Abs(recomputed[c] - storedVectors[i][c]));
                comparedComponents++;
            }
        }
        Console.WriteLine($"состояние сохранено; наибольшее расхождение восстановленного вектора с фактическим: {maxComponentDifference:E3} по {comparedComponents} компонентам");

        // ── Stage 6. The panel AFTER training: 16 observations of the main part ────────
        // The count of the card: 4 cold + 8 training control ones + 4 examination ones.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "panel-after");
        spend.MainUnitQueries += ExamRows.Length; // 4 cold observations are already made without the memory
        var coldObservationsCounted = ExamRows.Length;
        var afterRows = new List<Dictionary<string, object>>();
        var trainControlCorrect = 0;
        var examCorrectUnit = 0;
        var answersByCase = new Dictionary<string, OrderedRoute>(StringComparer.Ordinal);
        var confidenceByCase = new Dictionary<string, double>(StringComparer.Ordinal);

        foreach (var row in TrainRows.Concat(ExamRows))
        {
            var answer = AskUnit(unit, row.Text, out var confidence, out var evidence, out var error);
            spend.MainUnitQueries++;
            if (answer is null) throw new InvalidOperationException($"память отказала на строке {row.Id}: {error}");
            answersByCase[row.Id] = answer;
            confidenceByCase[row.Id] = confidence;
            var correct = string.Equals(answer.Route, row.GoldRoute, StringComparison.Ordinal);
            if (row.Kind == "TRAIN" && correct) trainControlCorrect++;
            if (row.Kind == "EXAM" && correct) examCorrectUnit++;
            afterRows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["kind"] = row.Kind,
                ["input"] = row.Text,
                ["answer_route"] = answer.Route,
                ["answer_steps"] = answer.Steps,
                ["confidence"] = Num(confidence),
                ["evidence_ids"] = evidence,
                ["gold_route"] = row.GoldRoute,
                ["correct"] = correct
            });
        }
        Console.WriteLine($"память: обучающих контрольных верно {trainControlCorrect}/8, экзаменационных верно {examCorrectUnit}/4");

        // ── Stage 7. Two arms: 4 graphs per arm, 8 graphs, 16 node calls ─
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "arms");
        var armA = new List<GraphOutcome>();
        var armB = new List<GraphOutcome>();
        var nodeCalls = 0;
        var graphs = 0;
        var armARows = new List<Dictionary<string, object>>();

        foreach (var row in ExamRows)
        {
            // Arm A: the heuristic of name matching.
            var edgesA = BuildEdgesNameOverlap(row.Text, out var nodeVersusRequest, out var pairJaccard);
            var (orderA, cycleA) = TopologicalOrder(NodeNames.Length, edgesA);
            var journalA = new List<string>();
            foreach (var node in orderA) { journalA.Add(NodeNames[node]); nodeCalls++; }
            graphs++;
            armA.Add(Score(row, "A", edgesA, journalA, cycleA, GoldEdges(row.GoldSteps)));
            armARows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["overlap_with_review_node"] = Num(nodeVersusRequest[0]),
                ["overlap_with_implement_node"] = Num(nodeVersusRequest[1]),
                ["pair_jaccard"] = Num(pairJaccard),
                ["edges"] = EdgeNames(edgesA),
                ["journal"] = journalA.ToArray()
            });

            // Arm B: the edges from the actual answer of the trained memory.
            var edgesB = BuildEdgesFromUnitOutput(answersByCase[row.Id].Steps, out var unknown);
            // An unknown step is a violation of the obligatory condition "permitted steps",
            // so it gets into its own list and from there into the facts of the procedure.
            if (unknown.Count > 0) unknownStepReports.Add($"строка {row.Id}: неизвестные шаги {string.Join(",", unknown)}");
            var (orderB, cycleB) = TopologicalOrder(NodeNames.Length, edgesB);
            var journalB = new List<string>();
            foreach (var node in orderB) { journalB.Add(NodeNames[node]); nodeCalls++; }
            graphs++;
            armB.Add(Score(row, "B", edgesB, journalB, cycleB, GoldEdges(row.GoldSteps)));
        }
        spend.MainGraphs += graphs;
        spend.MainNodeCalls += nodeCalls;
        var armACorrect = armA.Count(o => o.Correct);
        var armBCorrect = armB.Count(o => o.Correct);
        Console.WriteLine($"плечо A верно {armACorrect}/4; плечо B верно {armBCorrect}/4; графов {graphs}; обращений к узлам {nodeCalls}");

        // Is arm A constant? It is checked directly: whether all journals match.
        var armAJournals = armA.Select(o => string.Join(">", o.Journal)).Distinct(StringComparer.Ordinal).ToArray();
        var armAIsConstant = armAJournals.Length == 1;
        // Whether the heuristic degenerated: whether the Jaccard measure of the request with the TWO
        // nodes matches on every row. If yes, the direction of an edge is always decided by
        // the order of registration and not by the meaning of the request.
        var armAOverlapsAllEqual = true;
        foreach (var detailRow in armARows)
        {
            var toReview = Convert.ToDouble(detailRow["overlap_with_review_node"], CultureInfo.InvariantCulture);
            var toImplement = Convert.ToDouble(detailRow["overlap_with_implement_node"], CultureInfo.InvariantCulture);
            if (toReview != toImplement) { armAOverlapsAllEqual = false; break; }
        }
        Console.WriteLine($"плечо A выдаёт один и тот же порядок на всех строках: {(armAIsConstant ? "да" : "нет")}; мера совпадения с двумя узлами всегда равна: {(armAOverlapsAllEqual ? "да" : "нет")}");

        // ── Stage 8. The limit of a constant answer BY ENUMERATION and not by a formula ─────────
        // ALL constant answers over the rows of the panel are enumerated: every
        // admissible order of steps is declared the answer to all rows at once.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "constant-ceiling");
        var allConstantAnswers = new[]
        {
            ("review-first / review>implement", new[] { "review", "implement" }),
            ("build-first / implement>review", new[] { "implement", "review" }),
            ("пустые рёбра (ответа нет) -> устойчивый топологический порядок", Array.Empty<string>())
        };
        var ceilingRows = new List<Dictionary<string, object>>();
        foreach (var (panelName, panel) in new[] { ("exam", ExamRows), ("train", TrainRows), ("full12", TrainRows.Concat(ExamRows).ToArray()) })
        {
            foreach (var (label, constantSteps) in allConstantAnswers)
            {
                var correct = 0;
                foreach (var row in panel)
                {
                    var edges = BuildEdgesFromUnitOutput(constantSteps, out _);
                    var (order, hasCycle) = TopologicalOrder(NodeNames.Length, edges);
                    var journal = order.Select(n => NodeNames[n]).ToList();
                    if (Score(row, "constant", edges, journal, hasCycle, GoldEdges(row.GoldSteps)).Correct) correct++;
                }
                ceilingRows.Add(new Dictionary<string, object>
                {
                    ["panel"] = panelName,
                    ["constant_answer"] = label,
                    ["correct"] = correct,
                    ["total"] = panel.Length,
                    ["accuracy"] = Num(correct / (double)panel.Length)
                });
            }
        }
        var examCeiling = ceilingRows.Where(r => (string)r["panel"] == "exam").Max(r => (int)r["correct"]);
        var fullCeiling = ceilingRows.Where(r => (string)r["panel"] == "full12").Max(r => (int)r["correct"]);
        Console.WriteLine($"предел постоянного ответа перебором: экзамен {examCeiling}/4, полная панель {fullCeiling}/12");

        // ── Stage 9. The reachable maximum over the inputs ──────────────────────────────
        // The maximum is below the full one only if one and the same input requires two
        // different references. It is checked by an enumeration of pairs.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "achievable-max");
        var conflicts = new List<string>();
        var allRows = TrainRows.Concat(ExamRows).ToArray();
        for (var i = 0; i < allRows.Length; i++)
        {
            for (var j = i + 1; j < allRows.Length; j++)
            {
                if (string.Equals(allRows[i].Text, allRows[j].Text, StringComparison.Ordinal)
                    && !string.Equals(allRows[i].GoldRoute, allRows[j].GoldRoute, StringComparison.Ordinal))
                    conflicts.Add($"{allRows[i].Id}+{allRows[j].Id}");
            }
        }
        var examMax = ExamRows.Length - conflicts.Count(c => c.Contains('e'));
        Console.WriteLine($"достижимый максимум: экзамен {examMax}/4; противоречивых входов {conflicts.Count}");

        // ── Stage 10. An exact return or a generalization ──────────────────────────────
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "recall-or-generalization");
        var recallRows = new List<Dictionary<string, object>>();
        var exactInputMatches = 0;
        foreach (var row in ExamRows)
        {
            var exact = TrainRows.Where(t => string.Equals(t.Text, row.Text, StringComparison.Ordinal)).Select(t => t.Id).ToArray();
            if (exact.Length > 0) exactInputMatches++;
            var examWords = new HashSet<string>(Words(row.Text), StringComparer.Ordinal);
            var examPredicates = new HashSet<string>(PositionalPredicates(row.Text), StringComparer.Ordinal);
            var best = TrainRows
                .Select(t => new
                {
                    t.Id,
                    SharedWords = new HashSet<string>(Words(t.Text), StringComparer.Ordinal).Count(examWords.Contains),
                    SharedPredicates = new HashSet<string>(PositionalPredicates(t.Text), StringComparer.Ordinal).Count(examPredicates.Contains)
                })
                .OrderByDescending(x => x.SharedPredicates).ThenByDescending(x => x.SharedWords).First();
            recallRows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["input"] = row.Text,
                ["exact_input_match_in_train"] = exact,
                ["gold_label_also_used_in_train"] = TrainRows.Any(t => string.Equals(t.GoldRoute, row.GoldRoute, StringComparison.Ordinal)),
                ["closest_train_row"] = best.Id,
                ["shared_words_with_closest"] = best.SharedWords,
                ["shared_positional_predicates_with_closest"] = best.SharedPredicates,
                ["nearest_neighbour_actually_used"] = answersByCase[row.Id].Route
            });
        }
        Console.WriteLine($"экзаменационных входов, дословно встречавшихся в уроках: {exactInputMatches} из {ExamRows.Length}");

        // ── Stage 11. A distinguisher by the sign: how many lessons of the second class ───────
        // If the advantage of arm B is given by THE TRAINING, the accuracy must GROW together
        // with the number of lessons of the second class. If it is given by THE CONSTRUCTION OF THE GRAPH,
        // the accuracy over this parameter will be FLAT: the graph builder knows nothing
        // about the composition of the lessons. This is a qualitative divergence of the direction and not
        // a comparison with a threshold. The work is declared above the budget.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "sign-discriminator-sweep");
        var sweepRows = new List<Dictionary<string, object>>();
        for (var buildFirstLessons = 0; buildFirstLessons <= 4; buildFirstLessons++)
        {
            var subset = TrainRows.Take(4).Concat(TrainRows.Skip(4).Take(buildFirstLessons)).ToArray();
            var sweepLessons = BuildLessons(subset, r => r.GoldRoute, usePositionalPredicates: true);
            var sweepTrained = KnnLogicalUnit<string, OrderedRoute>.Train(
                "p5001-sweep-" + buildFirstLessons.ToString(CultureInfo.InvariantCulture),
                "orchestration-step-order-router",
                "orchestration",
                sweepLessons,
                input => input,
                ownership,
                VectorDimensions,
                NeighbourCount,
                ConfidenceFloor);
            spend.ExtraTrainCalls++;
            spend.ExtraLessons += sweepLessons.Count;
            if (!sweepTrained.IsSuccess)
                throw new InvalidOperationException($"обучение на {buildFirstLessons} уроках второго класса отказано: {sweepTrained.ErrorCode}");

            var correctUnit = 0;
            var correctConsumer = 0;
            var localNodeCalls = 0;
            foreach (var row in ExamRows)
            {
                var answer = AskUnit(sweepTrained.Value, row.Text, out _, out _, out var err);
                spend.ExtraUnitQueries++;
                if (answer is null) throw new InvalidOperationException($"память развёртки отказала: {err}");
                if (string.Equals(answer.Route, row.GoldRoute, StringComparison.Ordinal)) correctUnit++;
                var edges = BuildEdgesFromUnitOutput(answer.Steps, out _);
                var (order, cyc) = TopologicalOrder(NodeNames.Length, edges);
                var journal = new List<string>();
                foreach (var n in order) { journal.Add(NodeNames[n]); localNodeCalls++; }
                if (Score(row, "B-sweep", edges, journal, cyc, GoldEdges(row.GoldSteps)).Correct) correctConsumer++;
            }
            spend.ExtraGraphs += ExamRows.Length;
            spend.ExtraNodeCalls += localNodeCalls;
            sweepRows.Add(new Dictionary<string, object>
            {
                ["build_first_lessons_in_train"] = buildFirstLessons,
                ["total_lessons"] = sweepLessons.Count,
                ["unit_exam_correct"] = correctUnit,
                ["consumer_exam_correct"] = correctConsumer,
                ["exam_total"] = ExamRows.Length
            });
            Console.WriteLine($"развёртка: уроков второго класса {buildFirstLessons} -> через потребителя верно {correctConsumer}/4");
        }
        spend.ExtraItems.Add($"различитель по знаку (развёртка по числу уроков второго класса): 5 обучений, {5 * 4} запросов, {5 * 4} графов");

        // ── Stage 12. The permutation of the order of registering the nodes ────────────────────
        // This is the second distinguisher: whether the arm reads the meaning or the order of registration.
        // The answers of the memory are reused, there are no new requests.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "registration-permutation");
        var permutationRows = new List<Dictionary<string, object>>();
        var permutationNodeCalls = 0;
        foreach (var registration in new[] { new[] { "review", "implement" }, new[] { "implement", "review" } })
        {
            var correctA = 0;
            var correctB = 0;
            foreach (var row in ExamRows)
            {
                // Arm A with this order of registration.
                var edgesA = BuildEdgesNameOverlapWithOrder(row.Text, registration, out _);
                var (orderA, cycA) = TopologicalOrder(registration.Length, edgesA);
                var journalA = new List<string>();
                foreach (var n in orderA) { journalA.Add(registration[n]); permutationNodeCalls++; }
                if (JournalMatchesGold(journalA, row.GoldSteps, cycA)) correctA++;

                // Arm B with this order of registration, the answer of the memory is the same.
                var edgesB = BuildEdgesFromStepsWithOrder(answersByCase[row.Id].Steps, registration);
                var (orderB, cycB) = TopologicalOrder(registration.Length, edgesB);
                var journalB = new List<string>();
                foreach (var n in orderB) { journalB.Add(registration[n]); permutationNodeCalls++; }
                if (JournalMatchesGold(journalB, row.GoldSteps, cycB)) correctB++;
            }
            permutationRows.Add(new Dictionary<string, object>
            {
                ["registration_order"] = registration,
                ["arm_a_exam_correct"] = correctA,
                ["arm_b_exam_correct"] = correctB,
                ["exam_total"] = ExamRows.Length
            });
            Console.WriteLine($"порядок регистрации [{string.Join(",", registration)}]: плечо A {correctA}/4, плечо B {correctB}/4");
        }
        spend.ExtraGraphs += 2 * 2 * ExamRows.Length;
        spend.ExtraNodeCalls += permutationNodeCalls;
        spend.ExtraItems.Add($"перестановка порядка регистрации узлов: {2 * 2 * ExamRows.Length} графов, {permutationNodeCalls} обращений к узлам, 0 запросов к памяти");

        // ── Stage 13. The check of the sensitivity declared by the first attempt ────────
        // The first attempt declared the sensitivity by swapping the labels
        // (0 of 4). Here it is repeated and two probes are put next to it that
        // the swap of the labels does NOT cover: the names and the positional feature.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "sensitivity-recheck");
        var sensitivityRows = new List<Dictionary<string, object>>();

        // (a) the swap of the labels.
        sensitivityRows.Add(RunProbe(
            "перестановка ярлыков уроков (маршруты перевёрнуты)",
            "p5001-a2-permuted",
            TrainRows,
            r => string.Equals(r.GoldRoute, "review-first", StringComparison.Ordinal) ? "build-first" : "review-first",
            usePositionalPredicates: true,
            ExamRows,
            ownership,
            spend));

        // (b) taking off the positional feature: in the first attempt this did NOT lower the metric.
        sensitivityRows.Add(RunProbe(
            "снят позиционный признак порядка слов (остался только текст)",
            "p5001-a2-nopos",
            TrainRows,
            r => r.GoldRoute,
            usePositionalPredicates: false,
            ExamRows,
            ownership,
            spend));

        // (c) renamed actions on THE SAME trained memory: the check of the names.
        var renamedCorrect = 0;
        var renamedDetail = new List<Dictionary<string, object>>();
        foreach (var row in RenamedRows)
        {
            var answer = AskUnit(unit, row.Text, out var conf, out _, out var err);
            spend.ExtraUnitQueries++;
            if (answer is null) throw new InvalidOperationException($"память отказала на переименованной строке {row.Id}: {err}");
            var correct = string.Equals(answer.Route, row.GoldRoute, StringComparison.Ordinal);
            if (correct) renamedCorrect++;
            answersByCase[row.Id] = answer;
            confidenceByCase[row.Id] = conf;
            renamedDetail.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["input"] = row.Text,
                ["answer_route"] = answer.Route,
                ["confidence"] = Num(conf),
                ["gold_route"] = row.GoldRoute,
                ["correct"] = correct
            });
        }
        sensitivityRows.Add(new Dictionary<string, object>
        {
            ["probe"] = "переименованные действия на той же обученной памяти (имена)",
            ["trained_new_memory"] = false,
            ["correct"] = renamedCorrect,
            ["total"] = RenamedRows.Length,
            ["rows"] = renamedDetail
        });
        spend.ExtraItems.Add($"проверка чувствительности: 2 обучения сверх бюджета, {2 * ExamRows.Length + RenamedRows.Length} запросов");
        Console.WriteLine($"переименованные действия: верно {renamedCorrect}/4");

        // ── Stage 14. The summary of the budget: assigned / the honest minimum of the card / actual ─
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "budget");
        var assignedOnePass = new Dictionary<string, object>
        {
            ["lessons"] = 8, ["unit_observations_total"] = 16, ["graphs_total"] = 8, ["node_calls"] = 16
        };
        var cardHonestMinimumTwoPasses = new Dictionary<string, object>
        {
            ["lessons"] = 16, ["graphs_total"] = 16, ["node_calls"] = 32
        };
        var budget = new Dictionary<string, object>
        {
            ["assigned_one_pass"] = assignedOnePass,
            ["card_honest_minimum_for_two_first_attempt_passes"] = cardHonestMinimumTwoPasses,
            ["this_pass_main"] = new Dictionary<string, object>
            {
                ["lessons"] = spend.MainLessons,
                ["train_calls"] = spend.MainTrainCalls,
                ["unit_observations_total"] = spend.MainUnitQueries,
                ["cold_observations"] = coldObservationsCounted,
                ["graphs_total"] = spend.MainGraphs,
                ["node_calls"] = spend.MainNodeCalls
            },
            ["this_pass_extra_declared"] = new Dictionary<string, object>
            {
                ["lessons"] = spend.ExtraLessons,
                ["train_calls"] = spend.ExtraTrainCalls,
                ["unit_queries"] = spend.ExtraUnitQueries,
                ["graphs"] = spend.ExtraGraphs,
                ["node_calls"] = spend.ExtraNodeCalls,
                ["refused_train_calls"] = spend.RefusedTrainCalls,
                ["witness_tokenizer_train_calls"] = spend.WitnessTokenizerTrainCalls,
                ["items"] = spend.ExtraItems
            }
        };
        // The checks of the dose no longer stand here as separate lines: the dose, the steps, the composition
        // of the stages, the finiteness of the measurements and the sufficiency of the inputs are obligatory conditions
        // of the execution, and ONE owner decides them, the pure decision DecideAdmissibility.
        // It is called below, at the stage of the verdict, when all measurements are already taken.

        // ── Stage 15. The fields of the verdict ARE COMPUTED from what was measured ──────────────────
        // No literal constants: next to every value the
        // expression is recorded from which it is received.
        // The stage is marked and remembered: its composition is checked by the guard of completeness.
        stage = RecordStage(stagesSeen, "verdict");
        var examTotal = ExamRows.Length;
        var trainingHappened = spend.MainTrainCalls > 0 && spend.MainLessons > 0;
        var beforeAccuracy = beforeCorrect / (double)examTotal;
        var afterAccuracy = armBCorrect / (double)examTotal;
        var ceilingAccuracy = examCeiling / (double)examTotal;
        var beatsCeiling = afterAccuracy > ceilingAccuracy;
        var improvedOverBefore = afterAccuracy > beforeAccuracy;
        // A distinguisher by the sign: the DIRECTION of the change is compared and not a threshold.
        var sweepFirstCorrect = (int)sweepRows.First(r => (int)r["build_first_lessons_in_train"] == 0)["consumer_exam_correct"];
        var sweepLastCorrect = (int)sweepRows.First(r => (int)r["build_first_lessons_in_train"] == 4)["consumer_exam_correct"];
        // The former value is kept as a separate field: the historical observation
        // compared only the edges of the row, and it stays comparable.
        var sweepEdgesRising = sweepLastCorrect > sweepFirstCorrect;
        // The name of the field promises the monotonicity of the WHOLE row, so every transition is checked:
        // the row 2, 4, 1, 4 grows by its edges but is not monotonically increasing.
        var sweepSeries = sweepRows
            .OrderBy(r => (int)r["build_first_lessons_in_train"])
            .Select(r => (int)r["consumer_exam_correct"])
            .ToArray();
        var sweepIsMonotoneRising = IsMonotoneRising(sweepSeries);
        var labelMutationDropped = (int)sensitivityRows[0]["correct"] < armBCorrect;
        // ── The admissibility of the procedure is decided HERE, before the scientific verdict ─────────
        // The facts are gathered from the measurements already taken: the assigned against the observed.
        // The assigned dose of this procedure is 8 lessons, 8 graphs, 16 node calls,
        // 16 observations of the memory; the assigned minimum of inputs of the panel is its 4 rows.
        var procedureFacts = new ProcedureFacts(
            AssignedLessons: 8, ObservedLessons: spend.MainLessons,
            AssignedGraphs: 8, ObservedGraphs: spend.MainGraphs,
            AssignedNodeCalls: 16, ObservedNodeCalls: spend.MainNodeCalls,
            AssignedUnitQueries: 16, ObservedUnitQueries: spend.MainUnitQueries,
            UnknownStepReports: unknownStepReports.ToArray(),
            // The decision is assigned the composition of the stages BEFORE the decision point: the stages of writing have not
            // come by this moment yet, and requiring them here was a false alarm.
            RequiredStages: StagesRequiredByVerdict, SeenStages: stagesSeen.ToArray(),
            RequiredExamRows: 4, ObservedExamRows: examTotal,
            MeasuredValues: new Dictionary<string, double>
            {
                // The finiteness is checked for the values from which the verdict is then derived.
                ["before_accuracy"] = beforeAccuracy,
                ["after_accuracy"] = afterAccuracy,
                ["ceiling_accuracy"] = ceilingAccuracy,
                ["gain_over_before"] = afterAccuracy - beforeAccuracy,
                ["gain_over_constant_ceiling"] = afterAccuracy - ceilingAccuracy
            });
        var admissibility = DecideAdmissibility(procedureFacts);
        // The remarks of admissibility get into the common list of remarks: it stays the place
        // from which a person reads BY WHAT exactly the procedure is violated.
        guardProblems.AddRange(admissibility.Problems);

        // The state of the execution now names the inadmissibility directly and not by the soft
        // "finished with remarks of the guards".
        var executionStatus = admissibility.Admissible
            ? "COMPLETED"
            : "INADMISSIBLE_PROCEDURE";
        // The validity of the training is evaluated ONLY inside an admissible procedure:
        // a training carried out inadmissibly does not become valid because of a good score.
        var learningValidity = !admissibility.Admissible
            ? "INVALID_INADMISSIBLE_PROCEDURE"
            : trainingHappened && improvedOverBefore && beatsCeiling
            ? "VALID_FOR_NAMED_UNIT"
            : trainingHappened ? "VALID_BUT_NO_GAIN_OVER_CEILING" : "INVALID_NO_TRAINING";
        // The scientific hypothesis is evaluated only inside an admissible procedure too:
        // a positive admission is not given out at an inadmissible procedure, however
        // many answers matched.
        var hypothesisStatus = !admissibility.Admissible
            ? "NOT_ASSESSED_INADMISSIBLE_PROCEDURE"
            : beatsCeiling && improvedOverBefore && sweepIsMonotoneRising
            ? "SUPPORTED_FOR_NAMED_METRIC"
            : "OPEN";

        var verdict = new Dictionary<string, object>
        {
            ["execution_status"] = executionStatus,
            // The explanation names the ACTUAL owner of the value, the admissibility of the procedure
            // and not the counter of the common list of remarks: the equivalence of the counter and the admissibility
            // is accidental today, and the first one who appends to this list will quietly break it.
            ["execution_status_expression"] = $"procedure_admissible({admissibility.Admissible}; обязательных условий нарушено {admissibility.Problems.Length}) ? COMPLETED : INADMISSIBLE_PROCEDURE",
            ["learning_validity"] = learningValidity,
            // The explanation names the precondition of admissibility as the first branch, like the decision itself:
            // without it the reader will not see that an inadmissible procedure is rejected before
            // any comparisons of accuracy.
            ["learning_validity_expression"] = $"!procedure_admissible({admissibility.Admissible}) ? INVALID_INADMISSIBLE_PROCEDURE : train_calls({spend.MainTrainCalls})>0 && lessons({spend.MainLessons})>0 && after({armBCorrect}/{examTotal}) > before({beforeCorrect}/{examTotal}) && after > ceiling({examCeiling}/{examTotal}) ? VALID_FOR_NAMED_UNIT : training_happened({trainingHappened}) ? VALID_BUT_NO_GAIN_OVER_CEILING : INVALID_NO_TRAINING",
            ["hypothesis_status"] = hypothesisStatus,
            // The explanation names the value on which the decision stands, the monotonicity of the WHOLE
            // row, and not the removed rule of comparing the edges. On the row 2,4,1,4 these two values
            // diverge, so the former text contradicted the decision exactly on the distinguishing
            // input. The precondition of admissibility is named as the first branch, as in the decision.
            ["hypothesis_status_expression"] = $"!procedure_admissible({admissibility.Admissible}) ? NOT_ASSESSED_INADMISSIBLE_PROCEDURE : beats_ceiling({beatsCeiling}) && improved_over_before({improvedOverBefore}) && sweep_monotone_rising({sweepIsMonotoneRising}; каждый переход ряда [{string.Join(",", sweepSeries)}]) ? SUPPORTED_FOR_NAMED_METRIC : OPEN",
            ["gain_over_before"] = Num(afterAccuracy - beforeAccuracy),
            ["gain_over_before_expression"] = $"{armBCorrect}/{examTotal} - {beforeCorrect}/{examTotal}",
            ["gain_over_constant_ceiling"] = Num(afterAccuracy - ceilingAccuracy),
            ["gain_over_constant_ceiling_expression"] = $"{armBCorrect}/{examTotal} - {examCeiling}/{examTotal}",
            ["b_minus_a"] = armBCorrect - armACorrect,
            ["b_minus_a_expression"] = $"armB({armBCorrect}) - armA({armACorrect})",
            ["arm_a_equals_constant_ceiling"] = armACorrect == examCeiling,
            ["arm_a_equals_constant_ceiling_expression"] = $"armA({armACorrect}) == exam_constant_ceiling({examCeiling})",
            ["exact_recall"] = exactInputMatches > 0,
            ["exact_recall_expression"] = $"exact_input_matches({exactInputMatches}) > 0",
            ["label_mutation_dropped_metric"] = labelMutationDropped,
            ["label_mutation_dropped_metric_expression"] = $"permuted_label_correct({(int)sensitivityRows[0]["correct"]}) < armB({armBCorrect})",
            // The admissibility of the procedure is a separate field of the outcome and not a shade of the state.
            ["procedure_admissible"] = admissibility.Admissible,
            ["procedure_admissible_expression"] = $"обязательных условий нарушено {admissibility.Problems.Length}: доза, шаги, состав стадий, конечность измерений, достаточность входов",
            ["procedure_inadmissibility_reasons"] = admissibility.Problems,
            // The names of the fields say what a number belongs to: the former "how many are required"
            // would say fifteen, and a reader would decide that the procedure has fifteen stages.
            ["stages_seen_at_verdict_count"] = stagesSeen.Count,
            ["stages_required_by_verdict_count"] = StagesRequiredByVerdict.Length,
            ["stages_required_for_recording_count"] = StagesRequiredForRecording.Length,
            ["stages_required_full_count"] = StagesRequiredFull().Length,
            // The former value of the edges of the row is kept next to it: the historical observation
            // compared only the edges, and it stays comparable with the new check.
            ["sweep_edges_rising"] = sweepEdgesRising,
            ["sweep_monotone_rising_expression"] = $"каждый переход ряда [{string.Join(",", sweepSeries)}] строго возрастает",
            ["source_pin_drift_count"] = driftedPins,
            ["source_pin_drift_count_expression"] = $"pins where sha256_now != sha256_first_attempt, of {SourcePins.Length}"
        };

        totalWatch.Stop();
        var finishedUtc = DateTime.UtcNow;

        // ── Writing the raw files ────────────────────────────────────────────────
        // THE ENTRY into the stage: the name is needed by the error message if the run fails inside the block.
        // The completion of this stage is appended BELOW, after the last record, otherwise the guard
        // of completeness would certify the entry into the block but speak of a completion.
        stage = EnterStage(StageWriteRaw);
        WriteJson(ResultPath(resultRoot, ResultFileBefore), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["stage"] = "before-training-through-real-consumer",
            ["cold_train_refusal_code"] = coldRefusalCode,
            ["consumer_rows"] = beforeRows,
            ["correct"] = beforeCorrect,
            ["total"] = examTotal,
            ["note"] = "Памяти нет, ответа нет, рёбер нет. Устойчивый топологический порядок на пустых рёбрах всё равно выдаёт порядок регистрации, поэтому «до» не равно нулю."
        });
        WriteJson(ResultPath(resultRoot, ResultFileAfter), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["unit_rows"] = afterRows,
            ["train_control_correct"] = trainControlCorrect,
            ["exam_correct"] = examCorrectUnit
        });
        WriteJson(ResultPath(resultRoot, ResultFileArms), new Dictionary<string, object>
        {
            ["node_registration_order"] = NodeNames,
            ["node_profiles"] = NodeProfiles,
            ["name_overlap_threshold"] = NameOverlapThreshold,
            ["arm_a_detail"] = armARows,
            ["arm_a_outcomes"] = armA,
            ["arm_b_outcomes"] = armB,
            ["arm_a_is_constant_answer"] = armAIsConstant,
            ["arm_a_distinct_journals"] = armAJournals,
            ["arm_a_overlap_tied_on_every_row"] = armAOverlapsAllEqual,
            ["graphs_built"] = graphs,
            ["node_calls"] = nodeCalls
        });
        WriteJson(ResultPath(resultRoot, ResultFileStateAfter), new Dictionary<string, object>
        {
            ["stage"] = "after-training",
            ["restorable_state_present"] = true,
            ["bundle_directory"] = "state-bundle",
            ["bundle_files"] = new[] { "tokenizer.json", "index.json", "answers.json" },
            ["actual_tokenizer_state_sha256"] = actualTokenizerHash,
            ["witness_tokenizer_state_sha256"] = witnessHash,
            ["witness_equals_actual"] = string.Equals(actualTokenizerHash, witnessHash, StringComparison.OrdinalIgnoreCase),
            ["first_attempt_published_tokenizer_sha256"] = FirstAttemptTokenizerStateSha256,
            ["reproduces_first_attempt_tokenizer_bytes"] = string.Equals(actualTokenizerHash, FirstAttemptTokenizerStateSha256, StringComparison.OrdinalIgnoreCase),
            ["actual_vocab_size"] = actualTokenizer.VocabSize,
            ["actual_index_entry_count"] = actualIndex.Count,
            ["actual_answer_record_count"] = answerRecords.Count,
            ["recomputed_vector_max_component_difference_vs_actual"] = Num(maxComponentDifference),
            ["recomputed_vector_components_compared"] = comparedComponents,
            ["manifest"] = new Dictionary<string, object>
            {
                ["unit_id"] = unit.Manifest.UnitId,
                ["training_example_count"] = unit.Manifest.TrainingExampleCount,
                ["vector_dimensions"] = unit.Manifest.VectorDimensions,
                ["k"] = unit.Manifest.K,
                ["training_time_ms"] = Num(unit.Manifest.TrainingTimeMs),
                ["managed_allocation_bytes"] = unit.Manifest.ManagedAllocationBytes,
                ["tokenizer_kind"] = unit.Manifest.TokenizerKind,
                ["vector_index_kind"] = unit.Manifest.VectorIndexKind
            }
        });
        WriteJson(ResultPath(resultRoot, ResultFileMetrics), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["subcase"] = "P50.1",
            ["domain_profile"] = "D08",
            ["domain"] = "оркестрация: порядок шагов работы с кодом",
            ["process_id"] = Environment.ProcessId,
            ["started_utc"] = startedUtc.ToString("O", CultureInfo.InvariantCulture),
            ["finished_utc"] = finishedUtc.ToString("O", CultureInfo.InvariantCulture),
            ["elapsed_ms_total"] = Num(totalWatch.Elapsed.TotalMilliseconds),
            ["source_pins"] = pinRows,
            ["budget"] = budget,
            ["learning"] = new Dictionary<string, object>
            {
                ["train_calls_main"] = spend.MainTrainCalls,
                ["lessons_main"] = spend.MainLessons,
                ["training_time_ms"] = Num(unit.Manifest.TrainingTimeMs),
                ["train_wall_ms"] = Num(trainWatch.Elapsed.TotalMilliseconds),
                ["train_allocated_bytes"] = Math.Max(0, allocAfter - allocBefore)
            },
            ["panel_before_through_consumer"] = new Dictionary<string, object>
            {
                ["correct"] = beforeCorrect, ["total"] = examTotal, ["accuracy"] = Num(beforeAccuracy)
            },
            ["panel_after_unit_label"] = new Dictionary<string, object>
            {
                ["train_control_correct"] = trainControlCorrect, ["train_control_total"] = TrainRows.Length,
                ["exam_correct"] = examCorrectUnit, ["exam_total"] = examTotal
            },
            ["arm_a_name_overlap"] = new Dictionary<string, object>
            {
                ["exam_correct"] = armACorrect, ["exam_total"] = examTotal,
                ["missing_edges"] = armA.Sum(o => o.MissingEdges), ["extra_edges"] = armA.Sum(o => o.ExtraEdges),
                ["cycles"] = armA.Count(o => o.HasCycle),
                ["is_constant_answer"] = armAIsConstant,
                ["overlap_tied_on_every_row"] = armAOverlapsAllEqual
            },
            ["arm_b_learned_edges"] = new Dictionary<string, object>
            {
                ["exam_correct"] = armBCorrect, ["exam_total"] = examTotal,
                ["missing_edges"] = armB.Sum(o => o.MissingEdges), ["extra_edges"] = armB.Sum(o => o.ExtraEdges),
                ["cycles"] = armB.Count(o => o.HasCycle)
            },
            ["constant_answer_ceiling_by_enumeration"] = ceilingRows,
            ["achievable_maximum"] = new Dictionary<string, object>
            {
                ["exam_max_correct"] = examMax, ["exam_total"] = examTotal,
                ["conflicting_input_pairs"] = conflicts,
                ["method"] = "перебор всех пар строк панели: максимум ниже полного только при одинаковом входе с разными эталонами"
            },
            ["recall_or_generalization"] = new Dictionary<string, object>
            {
                ["exact_input_matches_in_train"] = exactInputMatches,
                ["rows"] = recallRows
            },
            ["sign_discriminator_lesson_sweep"] = new Dictionary<string, object>
            {
                ["what_it_separates"] = "растущая точность = преимущество даёт обучение; плоская точность = преимущество даёт построение графа",
                ["rows"] = sweepRows,
                ["monotone_rising"] = sweepIsMonotoneRising,
                // The former edge value is kept as a separate field and is not replaced.
                ["edges_rising"] = sweepEdgesRising,
                ["series"] = sweepSeries
            },
            ["registration_order_permutation"] = permutationRows,
            ["sensitivity_recheck"] = sensitivityRows,
            ["hierarchy_level"] = new Dictionary<string, object>
            {
                ["arm_b_unit_runtime_type"] = unit.GetType().FullName,
                ["arm_b_implements_logical_unit"] = unit.GetType().GetInterfaces()
                    .Any(i => i.Name.StartsWith("ILogicalUnit", StringComparison.Ordinal)),
                ["arm_b_interfaces"] = unit.GetType().GetInterfaces().Select(i => i.Name).ToArray(),
                ["arm_a_level"] = "НИ ОДИН из пяти разрешённых: эвристика совпадения имён не является уровнем иерархии"
            },
            ["verdict"] = verdict,
            ["guard_problems"] = guardProblems
        });
        WriteJson(ResultPath(resultRoot, ResultFileStatus), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["process_id"] = Environment.ProcessId,
            ["execution_status"] = executionStatus,
            ["learning_validity"] = learningValidity,
            ["hypothesis_status"] = hypothesisStatus,
            // One result feeds three things: the JSON, the report and the return code of the process.
            ["procedure_admissible"] = admissibility.Admissible,
            // This file itself enters the composition of the obligatory records and is written BEFORE the mark
            // of the completion of the writing stage, so the word "final" here would be a lie. The name
            // of the field names the moment when the count is taken: at the writing of this file. The full composition is next to it.
            ["stages_completed_when_status_written_count"] = stagesSeen.Count,
            ["stages_required_full_count"] = StagesRequiredFull().Length,
            ["procedure_inadmissibility_reasons"] = admissibility.Problems,
            ["guard_problems"] = guardProblems,
            ["started_utc"] = startedUtc.ToString("O", CultureInfo.InvariantCulture),
            ["finished_utc"] = finishedUtc.ToString("O", CultureInfo.InvariantCulture)
        });
        // THE COMPLETION of the writing stage is here, after the last of the declared records and not at
        // the entry into the block. Now the mark means exactly what the guard of completeness says.
        CompleteStage(stagesSeen, StageWriteRaw);

        // The report for a person is fed by the same result as the JSON and the return code.
        Console.WriteLine(admissibility.Admissible
            ? $"ГОТОВО (обучение). процедура пригодна. состояние: {bundleDir}"
            : $"НЕПРИГОДНО (обучение). нарушено обязательных условий {admissibility.Problems.Length}: {string.Join("; ", admissibility.Problems)}");
        // The inadmissibility of the procedure is reported outside first of all: formerly an
        // unconditional zero stood here, and a procedure carried out inadmissibly reported a success.
        if (!admissibility.Admissible) return 4;

        // ── The last action of the run: the completeness of WRITING the result ──────────────
        // This is NOT a second decision about admissibility and not a second owner of it: the procedure is already
        // recognized as carried out as assigned. Here something else is asserted: that its
        // result is written completely. Therefore the return code is different too: "carried out not as
        // assigned" and "carried out right but the evidence is not written" are different things for
        // a person who reads this.
        // TWO different facts are asserted, each by its own declared owner:
        //   1) the writing stage is COMPLETED (its mark now stands after the last record);
        //   2) EVERY declared file of the result exists and is parsed as JSON.
        // Formerly only the composition of the stages was checked, and that was marked at the ENTRY into the block:
        // a skip of any of the six records that threw no exception returned a zero outside.
        var recordingProblems = new List<string>();
        var recordingMissing = StagesRequiredForRecording
            .Where(x => !stagesSeen.Contains(x, StringComparer.Ordinal))
            .ToArray();
        if (recordingMissing.Length > 0)
        {
            recordingProblems.Add(
                $"стадии записи результата не завершены: {string.Join(",", recordingMissing)};"
                + $" завершено {StagesRequiredForRecording.Length - recordingMissing.Length}"
                + $" из {StagesRequiredForRecording.Length}");
        }
        foreach (var name in RequiredResultFiles)
        {
            // The path is taken from the same single owner of the composition as that of the records.
            var writtenPath = ResultPath(resultRoot, name);
            if (!File.Exists(writtenPath))
            {
                recordingProblems.Add($"объявленного файла результата нет на диске: {name}");
                continue;
            }
            try
            {
                // The parse proves that the file is not cut off and not spoiled halfway:
                // the existence of a name says nothing about this.
                using var written = JsonDocument.Parse(File.ReadAllText(writtenPath));
            }
            catch (Exception ex)
            {
                recordingProblems.Add(
                    $"объявленный файл результата не разбирается как JSON: {name}: {ex.Message}");
            }
        }
        if (recordingProblems.Count > 0)
        {
            // The reason is a human one, like the others: what exactly is not written and how many.
            Console.Error.WriteLine(
                $"УЛИКИ НЕ ЗАПИСАНЫ ПОЛНОСТЬЮ: процедура проведена как назначено, но нарушений"
                + $" записи {recordingProblems.Count} при объявленных {RequiredResultFiles.Length}"
                + $" файлах результата: {string.Join("; ", recordingProblems)}");
            return 6;
        }

        return 0;
    }

    // ════════════════════════════════════════════════════════════════════════
    // MODE 2: a SEPARATE process. It loads the state and answers WITHOUT training.
    // ════════════════════════════════════════════════════════════════════════
    private static int RunRestore(string resultRoot, ref string stage)
    {
        var startedUtc = DateTime.UtcNow;
        stage = "restore-load";
        var bundleDir = Path.Combine(resultRoot, "state-bundle");
        var tokenizerPath = Path.Combine(bundleDir, "tokenizer.json");
        var indexPath = Path.Combine(bundleDir, "index.json");
        var answersPath = Path.Combine(bundleDir, "answers.json");
        if (!File.Exists(tokenizerPath) || !File.Exists(indexPath) || !File.Exists(answersPath))
            throw new FileNotFoundException("связка состояния неполна: " + bundleDir);

        // Not a single training call in this process. The counter stays zero and
        // is printed into a raw file.
        var trainCalls = 0;

        var tokenizer = BpeTokenizer.Load(tokenizerPath);
        var index = HnswIndex.Load(indexPath);
        var answersDoc = JsonDocument.Parse(File.ReadAllText(answersPath)).RootElement;
        var routeById = new Dictionary<string, (string Route, string[] Steps)>(StringComparer.Ordinal);
        foreach (var record in answersDoc.GetProperty("records").EnumerateArray())
        {
            routeById[record.GetProperty("example_id").GetString()] = (
                record.GetProperty("route").GetString(),
                record.GetProperty("steps").EnumerateArray().Select(x => x.GetString()).ToArray());
        }

        // For the independent oracle the saved vectors themselves are read: the nearest
        // neighbour is looked for by SIMPLE arithmetic, without calling the neighbour index.
        var savedIndex = JsonDocument.Parse(File.ReadAllText(indexPath)).RootElement;
        var oracleIds = savedIndex.GetProperty("Ids").EnumerateArray().Select(x => x.GetString()).ToArray();
        var oracleVectors = savedIndex.GetProperty("Vectors").EnumerateArray()
            .Select(v => v.EnumerateArray().Select(c => c.GetSingle()).ToArray()).ToArray();

        stage = "restore-answer";
        var rows = new List<Dictionary<string, object>>();
        var agreements = 0;
        var oracleAgreements = 0;
        foreach (var row in TrainRows.Concat(ExamRows).Concat(RenamedRows))
        {
            var query = Vectorize(tokenizer, row.Text, PositionalPredicates(row.Text), VectorDimensions);

            // Path 1: through the loaded actual neighbour index.
            var hits = index.Search(query, NeighbourCount);
            if (hits.Count == 0) throw new InvalidOperationException($"загруженный указатель не нашёл соседей для {row.Id}");
            var bestId = hits[0].id;
            var confidence = Math.Round(Math.Clamp(hits[0].score, 0.0f, 1.0f), 4);
            var answer = routeById[bestId];

            // Path 2 (the independent oracle): the same nearest neighbour by simple
            // arithmetic over the saved vectors, without the neighbour index.
            var oracleBest = -1;
            double oracleScore = double.NegativeInfinity;
            for (var i = 0; i < oracleVectors.Length; i++)
            {
                double dot = 0;
                for (var c = 0; c < query.Length; c++) dot += query[c] * oracleVectors[i][c];
                if (dot > oracleScore) { oracleScore = dot; oracleBest = i; }
            }
            var oracleId = oracleIds[oracleBest];
            var oracleRoundedScore = Math.Round(Math.Clamp(oracleScore, 0.0, 1.0), 4);
            var oracleAgrees = string.Equals(oracleId, bestId, StringComparison.Ordinal)
                               && Math.Abs(oracleRoundedScore - confidence) < 1e-9;
            if (oracleAgrees) oracleAgreements++;

            var correct = string.Equals(answer.Route, row.GoldRoute, StringComparison.Ordinal);
            if (correct) agreements++;
            rows.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id,
                ["kind"] = row.Kind,
                ["input"] = row.Text,
                ["nearest_lesson_id_from_loaded_index"] = bestId,
                ["answer_route"] = answer.Route,
                ["answer_steps"] = answer.Steps,
                ["confidence"] = Num(confidence),
                ["gold_route"] = row.GoldRoute,
                ["correct"] = correct,
                ["oracle_nearest_lesson_id_plain_arithmetic"] = oracleId,
                ["oracle_confidence"] = Num(oracleRoundedScore),
                ["oracle_agrees_with_loaded_index"] = oracleAgrees
            });
        }

        stage = "restore-write";
        WriteJson(Path.Combine(resultRoot, "restore.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["what_this_proves"] = "отдельный процесс с другим номером читает ФАКТИЧЕСКОЕ сохранённое состояние обученной единицы и отвечает на всю панель, не обучая ничего",
            ["process_id"] = Environment.ProcessId,
            ["train_calls_in_this_process"] = trainCalls,
            ["loaded_from"] = bundleDir,
            ["loaded_tokenizer_state_sha256"] = tokenizer.ComputeStateSha256(),
            ["loaded_tokenizer_vocab_size"] = tokenizer.VocabSize,
            ["loaded_index_entry_count"] = index.Count,
            ["loaded_answer_record_count"] = routeById.Count,
            ["lesson_texts_available_to_reader"] = false,
            ["rows"] = rows,
            ["correct_total"] = agreements,
            ["rows_total"] = rows.Count,
            ["independent_oracle_agreements"] = oracleAgreements,
            ["independent_oracle_method"] = "ближайший сосед скалярным произведением по сохранённым векторам, без вызова HnswIndex.Search",
            ["started_utc"] = startedUtc.ToString("O", CultureInfo.InvariantCulture),
            ["finished_utc"] = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        });
        Console.WriteLine($"ГОТОВО (восстановление). номер процесса {Environment.ProcessId}; обучений {trainCalls}; верных {agreements}/{rows.Count}; согласий независимого оракула {oracleAgreements}/{rows.Count}");
        return 0;
    }

    // ── Auxiliary ─────────────────────────────────────────────────────

    private static object ReadPrivateField(Type type, object instance, string name)
    {
        var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException($"закрытое поле '{name}' не найдено в типе {type.FullName}: состояние прочитать нечем");
        return field.GetValue(instance) ?? throw new InvalidOperationException($"закрытое поле '{name}' пусто");
    }

    private static List<LogicalKnnTrainingExample<string, OrderedRoute>> BuildLessons(
        IReadOnlyList<PanelRow> rows, Func<PanelRow, string> routeFor, bool usePositionalPredicates)
    {
        var lessons = new List<LogicalKnnTrainingExample<string, OrderedRoute>>();
        foreach (var row in rows)
        {
            var route = routeFor(row);
            lessons.Add(new LogicalKnnTrainingExample<string, OrderedRoute>(
                row.Id,
                row.Text,
                new OrderedRoute(route, StepsForRoute(route)),
                usePositionalPredicates ? PositionalPredicates(row.Text) : [],
                ["orchestration-step-order"],
                ["U-OR:" + row.Id]));
        }
        return lessons;
    }

    private static Dictionary<string, object> RunProbe(
        string name, string unitId, IReadOnlyList<PanelRow> lessonRows, Func<PanelRow, string> routeFor,
        bool usePositionalPredicates, PanelRow[] evaluationRows,
        IKnnAnswerSnapshot<OrderedRoute> ownership, Spend spend)
    {
        var lessons = BuildLessons(lessonRows, routeFor, usePositionalPredicates);
        var trained = KnnLogicalUnit<string, OrderedRoute>.Train(
            unitId, "orchestration-step-order-router", "orchestration", lessons,
            input => input, ownership, VectorDimensions, NeighbourCount, ConfidenceFloor);
        spend.ExtraTrainCalls++;
        spend.ExtraLessons += lessons.Count;
        if (!trained.IsSuccess)
            return new Dictionary<string, object>
            {
                ["probe"] = name, ["trained_new_memory"] = false,
                ["error_code"] = trained.ErrorCode, ["correct"] = 0, ["total"] = evaluationRows.Length
            };

        var correct = 0;
        var detail = new List<Dictionary<string, object>>();
        foreach (var row in evaluationRows)
        {
            var metadata = usePositionalPredicates ? PositionalPredicates(row.Text) : [];
            var answer = AskUnit(trained.Value, row.Text, out var conf, out _, out var err, metadata);
            spend.ExtraUnitQueries++;
            if (answer is null) throw new InvalidOperationException($"проба '{name}' отказала на {row.Id}: {err}");
            // The same chain of arm B: answer -> edges -> order -> comparison.
            var edges = BuildEdgesFromUnitOutput(answer.Steps, out _);
            var (order, cyc) = TopologicalOrder(NodeNames.Length, edges);
            var journal = order.Select(n => NodeNames[n]).ToList();
            var ok = JournalMatchesGold(journal, row.GoldSteps, cyc);
            if (ok) correct++;
            detail.Add(new Dictionary<string, object>
            {
                ["case_id"] = row.Id, ["input"] = row.Text,
                ["answer_route"] = answer.Route, ["predicted_order"] = journal.ToArray(),
                ["confidence"] = Num(conf), ["gold_steps"] = row.GoldSteps, ["correct"] = ok
            });
        }
        return new Dictionary<string, object>
        {
            ["probe"] = name, ["trained_new_memory"] = true, ["lessons"] = lessons.Count,
            ["correct"] = correct, ["total"] = evaluationRows.Length, ["rows"] = detail
        };
    }

    private static OrderedRoute AskUnit(
        KnnLogicalUnit<string, OrderedRoute> unit, string text,
        out double confidence, out string[] evidence, out string error, string[] predicateOverride = null)
    {
        var predicates = predicateOverride ?? PositionalPredicates(text);
        var metadata = new Dictionary<string, object> { ["predicate_ids"] = predicates };
        var request = new LogicalUnitRequest<string>(
            "p5001-a2", "p5001-step-order-memory", "orchestration-step-order-router",
            "orchestration", text, new LogicalExecutionFlags(), metadata);
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
        {
            confidence = double.NaN; evidence = []; error = result.ErrorCode + ": " + result.ErrorMessage;
            return null;
        }
        confidence = result.Value.Confidence;
        evidence = result.Value.EvidenceIds;
        error = null;
        return result.Value.Output;
    }

    private static string[] StepsForRoute(string route)
        => string.Equals(route, "review-first", StringComparison.Ordinal)
            ? ["review", "implement"]
            : ["implement", "review"];

    private static List<string> Words(string text)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var ch in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) current.Append(ch);
            else if (current.Length > 0) { words.Add(current.ToString()); current.Clear(); }
        }
        if (current.Length > 0) words.Add(current.ToString());
        return words;
    }

    private static string[] PositionalPredicates(string text)
    {
        var words = Words(text);
        var predicates = new string[words.Count];
        for (var i = 0; i < words.Count; i++)
            predicates[i] = "W" + i.ToString(CultureInfo.InvariantCulture) + "_" + words[i];
        return predicates;
    }

    private static double Jaccard(HashSet<string> left, HashSet<string> right)
    {
        var intersection = left.Count(right.Contains);
        var union = left.Count + right.Count - intersection;
        return union == 0 ? 0.0 : intersection / (double)union;
    }

    // Arm A: the carry-over of the arithmetic of E49/E50 without a change.
    private static HashSet<(int From, int To)> BuildEdgesNameOverlap(
        string requestText, out double[] nodeVersusRequest, out double pairJaccard)
    {
        var edges = BuildEdgesNameOverlapWithOrderCore(requestText, NodeNames, NodeProfiles, out nodeVersusRequest, out pairJaccard);
        return edges;
    }

    private static HashSet<(int From, int To)> BuildEdgesNameOverlapWithOrder(
        string requestText, string[] registration, out double[] nodeVersusRequest)
    {
        var profiles = registration.Select(n => NodeProfiles[Array.IndexOf(NodeNames, n)]).ToArray();
        return BuildEdgesNameOverlapWithOrderCore(requestText, registration, profiles, out nodeVersusRequest, out _);
    }

    private static HashSet<(int From, int To)> BuildEdgesNameOverlapWithOrderCore(
        string requestText, string[] registration, string[][] profiles,
        out double[] nodeVersusRequest, out double pairJaccard)
    {
        var requestWords = new HashSet<string>(Words(requestText), StringComparer.Ordinal);
        nodeVersusRequest = new double[registration.Length];
        for (var i = 0; i < registration.Length; i++)
            nodeVersusRequest[i] = Jaccard(requestWords, new HashSet<string>(profiles[i], StringComparer.Ordinal));

        var edges = new HashSet<(int From, int To)>();
        pairJaccard = 0.0;
        for (var i = 0; i < registration.Length; i++)
        {
            for (var j = i + 1; j < registration.Length; j++)
            {
                var left = new HashSet<string>(profiles[i], StringComparer.Ordinal);
                left.UnionWith(requestWords);
                var right = new HashSet<string>(profiles[j], StringComparer.Ordinal);
                right.UnionWith(requestWords);
                pairJaccard = Jaccard(left, right);
                if (pairJaccard > NameOverlapThreshold) edges.Add((i, j));
            }
        }
        return edges;
    }

    // Arm B: the edges from the actual answer of the memory.
    private static HashSet<(int From, int To)> BuildEdgesFromUnitOutput(string[] steps, out List<string> unknownSteps)
        => BuildEdgesFromStepsCore(steps, NodeNames, out unknownSteps);

    private static HashSet<(int From, int To)> BuildEdgesFromStepsWithOrder(string[] steps, string[] registration)
        => BuildEdgesFromStepsCore(steps, registration, out _);

    private static HashSet<(int From, int To)> BuildEdgesFromStepsCore(
        string[] steps, string[] registration, out List<string> unknownSteps)
    {
        unknownSteps = [];
        var edges = new HashSet<(int From, int To)>();
        if (steps is null || steps.Length < 2) return edges;
        for (var i = 0; i + 1 < steps.Length; i++)
        {
            var from = Array.IndexOf(registration, steps[i]);
            var to = Array.IndexOf(registration, steps[i + 1]);
            if (from < 0) { unknownSteps.Add(steps[i]); continue; }
            if (to < 0) { unknownSteps.Add(steps[i + 1]); continue; }
            edges.Add((from, to));
        }
        return edges;
    }

    private static HashSet<(int From, int To)> GoldEdges(string[] goldSteps)
    {
        var edges = new HashSet<(int From, int To)>();
        for (var i = 0; i + 1 < goldSteps.Length; i++)
            edges.Add((Array.IndexOf(NodeNames, goldSteps[i]), Array.IndexOf(NodeNames, goldSteps[i + 1])));
        return edges;
    }

    // A topological order by Kahn's algorithm with a stable choice: under equal
    // conditions the node with the smaller registration number is taken.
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
                if (indegree[candidate] == 0) { picked = candidate; break; }
            if (picked < 0) return (order, true);
            order.Add(picked);
            remaining.Remove(picked);
            foreach (var edge in edges) if (edge.From == picked) indegree[edge.To]--;
        }
        return (order, false);
    }

    private static bool JournalMatchesGold(List<string> journal, string[] goldSteps, bool hasCycle)
        => !hasCycle && journal.Count == goldSteps.Length
           && journal.Select((name, i) => string.Equals(name, goldSteps[i], StringComparison.Ordinal)).All(x => x);

    private static GraphOutcome Score(
        PanelRow row, string arm, HashSet<(int From, int To)> edges,
        List<string> journal, bool hasCycle, HashSet<(int From, int To)> goldEdges)
    {
        var missing = goldEdges.Count(edge => !edges.Contains(edge));
        var extra = edges.Count(edge => !goldEdges.Contains(edge));
        return new GraphOutcome(row.Id, arm, EdgeNames(edges), journal.ToArray(), hasCycle, missing, extra,
            JournalMatchesGold(journal, row.GoldSteps, hasCycle));
    }

    private static string[] EdgeNames(HashSet<(int From, int To)> edges)
        => edges.OrderBy(e => e.From).ThenBy(e => e.To)
                .Select(e => NodeNames[e.From] + "->" + NodeNames[e.To]).ToArray();

    // The same formula of features as in the private method of the trained memory.
    // That it is right is proven by a comparison with the ACTUAL vectors of the index.
    private static float[] Vectorize(BpeTokenizer tokenizer, string text, string[] predicateIds, int dimensions)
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

    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value) hash = (hash * 31) + ch;
            return Math.Abs(hash);
        }
    }

    private static object Num(double value)
        => double.IsNaN(value) || double.IsInfinity(value) ? "не измерено" : Math.Round(value, 6);

    private static string FileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // ════════════════════════════════════════════════════════════════════════
    // THE OBLIGATORY CONDITIONS OF THE EXECUTION: the admissibility of the procedure is decided here
    // ════════════════════════════════════════════════════════════════════════
    // The disease this treats: formerly the builder of the outcome declared the procedure
    // successful and the hypothesis supported for a good score of right answers even
    // when the procedure itself was carried out inadmissibly, and returned a zero outside.

    // Formerly one list mixed TWO different invariants: whether the procedure was carried out as
    // assigned and whether its result was written completely. The first is decided at the verdict by
    // construction, the second is not decided in any way before the writing; because of the mixing a healthy run
    // was declared inadmissible. Therefore every invariant has its own owner.

    // The stages that must be completed BY THE DECISION POINT about admissibility, in the assigned order.
    // A skip of any of them means that the measurement was not taken on the full procedure.
    private static readonly string[] StagesRequiredByVerdict =
    {
        "source-pins", "before-cold", "witness-tokenizer", "train-unit", "state-bundle",
        "panel-after", "arms", "constant-ceiling", "achievable-max",
        "recall-or-generalization", "sign-discriminator-sweep", "registration-permutation",
        "sensitivity-recheck", "budget", "verdict"
    };

    // The name of the writing stage is declared ONCE: it is named by the composition, by the entry into the stage and by its
    // completion. Otherwise the separation of two meanings would itself breed three copies of one name.
    private const string StageWriteRaw = "write-raw";

    // The stages of WRITING the result. The guard is not taken off them: exactly they produce the raw
    // evidence, and a run that silently did not write it must not be considered successful.
    private static readonly string[] StagesRequiredForRecording =
    {
        StageWriteRaw
    };

    // The full composition is a DERIVED union of two owners and not a third literal list:
    // a third list would diverge from them at the very first edit.
    private static string[] StagesRequiredFull() =>
        StagesRequiredByVerdict.Concat(StagesRequiredForRecording).ToArray();

    // ── The composition of the obligatory files of the result: ONE owner ──────────────────
    // The disease this treats: the guard of the completeness of writing certified that the writing block was
    // BEGUN, and the names of the six files stood as literals at the place of every call. A skip of any
    // record that threw no exception returned a zero outside.
    // Every name is declared EXACTLY ONCE; the array of the composition is ASSEMBLED from these names and does not
    // repeat them by a second list; every writing call takes the name from here too.
    private const string ResultFileBefore = "before.json";
    private const string ResultFileAfter = "after.json";
    private const string ResultFileArms = "arms.json";
    private const string ResultFileStateAfter = "state-after.json";
    private const string ResultFileMetrics = "metrics.json";
    private const string ResultFileStatus = "status.json";

    // The obligatory files of the result of the training mode in the order of writing. The file of the answers
    // of the trained unit (answers.json inside the directory of the state) is deliberately not named here:
    // it is written not into the root of the results, and its owner is the stage of the state.
    private static readonly string[] RequiredResultFiles =
    {
        ResultFileBefore, ResultFileAfter, ResultFileArms,
        ResultFileStateAfter, ResultFileMetrics, ResultFileStatus
    };

    // The path of an obligatory file of the result is given out ONLY for the declared composition: a record
    // added by a future edit past the composition is detected right here and stops
    // the run, and does not pass quietly by the guard of completeness.
    private static string ResultPath(string resultRoot, string name)
    {
        if (!RequiredResultFiles.Contains(name, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"файл результата «{name}» не объявлен в составе обязательных файлов результата:"
                + $" объявлено {RequiredResultFiles.Length} — {string.Join(",", RequiredResultFiles)}");
        }
        return Path.Combine(resultRoot, name);
    }

    // ── Two DIFFERENT meanings formerly glued into one action ───────────────────
    // "I enter a stage" is needed by the error message: it names the stage at which the run
    // failed. "The stage is completed" is needed by the guard of the completeness of the composition. Because of the gluing the guard
    // certified the ENTRY into a stage, while its human reason said "are not completed".
    private static string EnterStage(string name) => name;

    private static void CompleteStage(List<string> seen, string name) => seen.Add(name);

    // The stages BEFORE the decision point are marked and remembered by one action, as before: by
    // the decision point they are all already completed by construction, and this is proven by the measurements
    // they took. The separation is applied where the acceptance found a real gap, at the stage
    // of writing: its completion is appended AFTER the last record.
    private static string RecordStage(List<string> seen, string name)
    {
        CompleteStage(seen, name);
        return EnterStage(name);
    }

    // A monotonically increasing row: EVERY transition is strictly greater than the previous one.
    // The row 2, 4, 1, 4 differs by this from a comparison of the edges: the edges grow, the row does not.
    private static bool IsMonotoneRising(int[] series)
    {
        for (var i = 1; i < series.Length; i++)
        {
            if (series[i] <= series[i - 1]) return false;
        }
        return series.Length > 1;
    }

    // The facts of the procedure: the assigned against the observed. The decision must depend
    // ONLY on these values, so they are gathered into one record and passed as a whole.
    private sealed record ProcedureFacts(
        int AssignedLessons, int ObservedLessons,
        int AssignedGraphs, int ObservedGraphs,
        int AssignedNodeCalls, int ObservedNodeCalls,
        int AssignedUnitQueries, int ObservedUnitQueries,
        string[] UnknownStepReports,
        string[] RequiredStages, string[] SeenStages,
        int RequiredExamRows, int ObservedExamRows,
        Dictionary<string, double> MeasuredValues);

    // The outcome of the decision: whether the procedure is admissible and by what exactly it is violated.
    private sealed record AdmissibilityOutcome(bool Admissible, string[] Problems);

    // A pure decision: no files, clocks or state, only the facts at the input.
    // Therefore it can be checked both on saved and on artificial data.
    private static AdmissibilityOutcome DecideAdmissibility(ProcedureFacts f)
    {
        var problems = new List<string>();

        // Condition 1: the assigned dose. The dose is not the right one: the measurement belongs to another procedure.
        if (f.ObservedLessons != f.AssignedLessons)
            problems.Add($"уроков основной части {f.ObservedLessons}, назначено {f.AssignedLessons}");
        if (f.ObservedGraphs != f.AssignedGraphs)
            problems.Add($"графов основной части {f.ObservedGraphs}, назначено {f.AssignedGraphs}");
        if (f.ObservedNodeCalls != f.AssignedNodeCalls)
            problems.Add($"обращений к узлам основной части {f.ObservedNodeCalls}, назначено {f.AssignedNodeCalls}");
        if (f.ObservedUnitQueries != f.AssignedUnitQueries)
            problems.Add($"наблюдений памяти основной части {f.ObservedUnitQueries}, назначено {f.AssignedUnitQueries}");

        // Condition 2: the permitted steps. An unknown step means that the procedure went
        // beyond the assigned composition of actions, and its result is no longer about the assigned procedure.
        foreach (var report in f.UnknownStepReports) problems.Add("неизвестный шаг: " + report);

        // Condition 3: the full composition of the stages. A skipped stage is an unfinished
        // procedure and not a procedure with a bad result.
        var missing = f.RequiredStages.Where(x => !f.SeenStages.Contains(x, StringComparer.Ordinal)).ToArray();
        if (missing.Length > 0)
            problems.Add($"пропущены стадии: {string.Join(",", missing)}; пройдено {f.SeenStages.Length} из {f.RequiredStages.Length}");

        // Condition 4: the finiteness of the measurements. A non-finite value is not a measurement, and any
        // conclusion from it is invalid, however good the score looks.
        foreach (var pair in f.MeasuredValues)
        {
            if (!double.IsFinite(pair.Value))
                problems.Add($"измерение «{pair.Key}» не конечно: {pair.Value}");
        }

        // Condition 5: the sufficiency of the inputs. A panel shorter than the assigned one means that
        // the hypothesis was not checked on the assigned material.
        if (f.ObservedExamRows < f.RequiredExamRows)
            problems.Add($"входов панели {f.ObservedExamRows}, назначено не меньше {f.RequiredExamRows}");

        return new AdmissibilityOutcome(problems.Count == 0, problems.ToArray());
    }

    // ════════════════════════════════════════════════════════════════════════
    // MODE 3: the decision about admissibility by facts. Neither training nor memory nor a model.
    // ════════════════════════════════════════════════════════════════════════
    // Why it is here: the obligatory conditions of the execution must be checked on damaged
    // procedures, and a real run must not be damaged. The facts are read from a file,
    // the pure decision computes the admissibility, and ONE result feeds three things:
    // the file of the outcome, the human report into the output stream and the real return code.
    private static int RunAdmissibility(string resultRoot, ref string stage)
    {
        // The facts lie next to the results of the harness: the path is derived from the root
        // so that the value "where the facts are" does not get a second owner.
        stage = "admissibility-read-facts";
        var factsPath = Path.Combine(resultRoot, "facts.json");
        if (!File.Exists(factsPath))
        {
            // The absence of the facts is a refusal of the harness and not an admissible procedure.
            Console.Error.WriteLine("НЕТ ФАЙЛА ФАКТОВ: " + factsPath);
            return 5;
        }

        // The reading of the facts: all fields are obligatory, default values are not invented,
        // because a substituted value would turn a damaged harness into a healthy one.
        using var document = JsonDocument.Parse(File.ReadAllText(factsPath));
        var root = document.RootElement;
        int Int(string name) => root.GetProperty(name).GetInt32();
        string[] Strings(string name) => root.GetProperty(name)
            .EnumerateArray().Select(x => x.GetString() ?? string.Empty).ToArray();

        stage = "admissibility-decide";
        var measured = new Dictionary<string, double>();
        foreach (var pair in root.GetProperty("measured_values").EnumerateObject())
        {
            // A non-string "not a number" is read as it is: the decision checks the finiteness
            // and not the reading, otherwise a harness with a non-finite measurement would not reach the decision.
            measured[pair.Name] = pair.Value.ValueKind == JsonValueKind.String
                ? ParseNonFinite(pair.Value.GetString())
                : pair.Value.GetDouble();
        }

        var facts = new ProcedureFacts(
            AssignedLessons: Int("assigned_lessons"), ObservedLessons: Int("observed_lessons"),
            AssignedGraphs: Int("assigned_graphs"), ObservedGraphs: Int("observed_graphs"),
            AssignedNodeCalls: Int("assigned_node_calls"), ObservedNodeCalls: Int("observed_node_calls"),
            AssignedUnitQueries: Int("assigned_unit_queries"), ObservedUnitQueries: Int("observed_unit_queries"),
            UnknownStepReports: Strings("unknown_step_reports"),
            RequiredStages: Strings("required_stages"), SeenStages: Strings("seen_stages"),
            RequiredExamRows: Int("required_exam_rows"), ObservedExamRows: Int("observed_exam_rows"),
            MeasuredValues: measured);

        var admissibility = DecideAdmissibility(facts);

        // The contract of the monotonicity field is checked by the same real input and not by reading the code.
        // The field does NOT take part in the admissibility of the procedure: this is a separate contract of the outcome, and it
        // is printed here only when the harness named a row. The row 2,4,1,4 is a distinguishing one:
        // by its edges it grows, it is not monotonically increasing.
        int[]? sweepSeriesEcho = null;
        bool? monotoneEcho = null;
        bool? edgesEcho = null;
        if (root.TryGetProperty("sweep_series", out var seriesElement))
        {
            sweepSeriesEcho = seriesElement.EnumerateArray().Select(x => x.GetInt32()).ToArray();
            monotoneEcho = IsMonotoneRising(sweepSeriesEcho);
            edgesEcho = sweepSeriesEcho.Length > 1 && sweepSeriesEcho[^1] > sweepSeriesEcho[0];
        }

        // There is not a single training call in this mode, and this is recorded by a value
        // and not by words: the consumer of the harness compares exactly it.
        stage = "admissibility-write";
        WriteJson(Path.Combine(resultRoot, "admissibility.json"), new Dictionary<string, object>
        {
            ["experiment"] = "P50-PRIMARY-01",
            ["attempt"] = "0003",
            ["mode"] = "admissibility",
            ["train_calls"] = 0,
            ["procedure_admissible"] = admissibility.Admissible,
            ["procedure_inadmissibility_reasons"] = admissibility.Problems,
            // An echo of the contract of the row field: both values side by side so that the difference is visible.
            ["sweep_series"] = sweepSeriesEcho,
            ["sweep_monotone_rising"] = monotoneEcho,
            ["sweep_edges_rising"] = edgesEcho,
            ["facts_path"] = factsPath
        });

        // The human report is taken from the same result as the file and the return code.
        Console.WriteLine(admissibility.Admissible
            ? "ПРИГОДНА: обязательные условия исполнения соблюдены; вызовов обучения 0"
            : $"НЕПРИГОДНА: нарушено {admissibility.Problems.Length}: {string.Join("; ", admissibility.Problems)}; вызовов обучения 0");

        // The return code is derived from the same value of admissibility.
        return admissibility.Admissible ? 0 : 4;
    }

    // A non-finite measurement comes into the harness as a string, because JSON cannot
    // write infinity and "not a number" as a number. The parse is a named one and not a guess.
    private static double ParseNonFinite(string? text) => text switch
    {
        "NaN" => double.NaN,
        "Infinity" => double.PositiveInfinity,
        "-Infinity" => double.NegativeInfinity,
        _ => throw new InvalidOperationException("неизвестное значение измерения: " + text)
    };

    private static void WriteJson(string path, object payload)
        => File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions) + "\n", new UTF8Encoding(false));
}
