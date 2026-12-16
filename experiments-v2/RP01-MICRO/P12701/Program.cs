// The experiment of queue 127 (the requirement KNN-ORDER-PERMUTATION-01), check profile D08.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// A person writes an assignment of one and the same words but in the opposite order:
// "first look at the code, then make the edit" and "first make the edit, then
// look at the code". The trained memory of nearest neighbours must give these two
// assignments DIFFERENT answers: a different order of the steps of work. The question of the experiment is whether
// the order of words reaches the memory at all and whether the existing positional
// features "which word stands at which place" help.
//
// THE ARMS. A is the lessons without positional features (an empty list of features).
// B is the same ten lessons with positional features both at training and at
// every question. C is a separate control of sensitivity: the features are as in B,
// but the answers of two lessons p1/p2 are swapped; everything else is untouched.
//
// THE TRAINING IS REAL. Every arm passes through the product training method
// KnnLogicalUnit.Train, which inside trains the vocabulary of frequent pieces of words
// (BPE, Byte Pair Encoding) and builds the index
// of nearest neighbours (HNSW, Hierarchical Navigable Small
// World). The examination rows are not presented at training.
//
// SEPARATELY, A PROBE OF A PERMUTATION OF THE CANDIDATES. A rule is in force in the project:
// a counter of the position of a candidate has no right to be the final authority over
// the choice. Therefore it is measured separately here whether the answer changes if the very
// same set of lessons is presented in the reverse order. If it changes, this is a leak
// of the order of candidates and not the quality of the memory. The cost of this probe is counted
// SEPARATELY from the scientific passport of the experiment.
//
// THE HONESTY OF THE MEASUREMENT. The prediction is recorded BEFORE the run and is compared with
// the fact. The ceiling of a constant answer is counted only by the reference answers and without
// a single call of the memory, and this is proven by the difference of the counter of calls.
// Not a single check receives its own result at its input. Counted separately
// are: a hit of the memory, the answers without an exact lesson and the answers equally
// right in all arms. A copy of the receipt of a graph is spoiled on purpose, and the unchanged
// checker must reject it.
//
// The relaxation for experimental code is in force: throw/try-catch,
// simple DTOs and an own journal format are permitted. The product code does not change.

namespace P12701Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;

// The answer of the trained memory: the name of the route and an ordered list of steps.
// This is the "typed output" from which the graph builder reads the edges.
internal sealed record OrderedRoute(string Route, string[] Steps);

// One row of the panel: a training or an examination one, with a reference answer.
internal sealed record PanelRow(string Id, string Kind, string Text, string GoldRoute, string[] GoldSteps);

// The result of one call of the trained memory.
internal sealed record ReadOutcome(
    string Arm,
    string CaseId,
    string Kind,
    string Input,
    string[] GoldSteps,
    string AnswerRoute,
    string[] AnswerSteps,
    double Confidence,
    string NeighbourId,
    string[] EvidenceIds,
    string[] Warnings,
    string Error,
    bool StepsCorrect);

// The result of one executed graph: the edges, the journal of execution, the mark of a cycle.
internal sealed record GraphOutcome(
    string Arm,
    string CaseId,
    string[] Edges,
    string[] Journal,
    bool HasCycle,
    int MissingEdges,
    int ExtraEdges,
    int NodeCalls,
    bool OrderCorrect);

// The description of one real training: what was presented and what the memory recorded.
internal sealed record LearningEvent(
    string Arm,
    string UnitId,
    string StartedUtc,
    string[] LessonIdsInPresentationOrder,
    string[] LessonRoutes,
    bool UsePositionalPredicates,
    bool SwappedP1P2,
    bool Trained,
    string ErrorCode,
    int ManifestTrainingExampleCount,
    int ManifestVectorDimensions,
    int ManifestK,
    double ManifestTrainingTimeMs,
    long ManifestManagedAllocationBytes,
    string ManifestTokenizerKind,
    string ManifestVectorIndexKind,
    string[] ManifestIngredientIds,
    double WallMs,
    double CpuMs,
    long AllocatedBytes,
    bool CountedInScientificPassport);

internal static class Program
{
    // The root of the host of the experiment. The name of the folder is set by a live instruction of the owner of the project.
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12701";

    // The width of the vector of features, the number of neighbours and the lower threshold of ordering a lesson
    // are exactly the values assigned by the card of the experiment.
    private const int VectorDimensions = 64;
    private const int NeighbourCount = 1;
    private const double ConfidenceFloor = 0.0;

    // The order of registering the nodes of the graph: first "look", then "make the edit".
    private static readonly string[] NodeNames = ["review", "implement"];

    // The names of the two classes of the route in the product DTO of this family of experiments.
    // The card calls the second class "implement-first"; the original DTO of experiment P50
    // calls it "build-first". The correspondence is fixed here once and
    // is applied identically to arms A, B and C.
    private const string RouteReviewFirst = "review-first";
    private const string RouteImplementFirst = "build-first";

    // Ten training rows in the exact order of the card: eight original ones plus two
    // rows with the prefix "please", on which the loss of the order is checked.
    private static readonly PanelRow[] TrainRows =
    [
        new("u1", "TRAIN", "review code then implement change", RouteReviewFirst, ["review", "implement"]),
        new("u2", "TRAIN", "inspect code then implement change", RouteReviewFirst, ["review", "implement"]),
        new("u3", "TRAIN", "review module before editing it", RouteReviewFirst, ["review", "implement"]),
        new("u4", "TRAIN", "inspect module before editing it", RouteReviewFirst, ["review", "implement"]),
        new("u5", "TRAIN", "implement change then review code", RouteImplementFirst, ["implement", "review"]),
        new("u6", "TRAIN", "implement change then inspect code", RouteImplementFirst, ["implement", "review"]),
        new("u7", "TRAIN", "edit module before reviewing it", RouteImplementFirst, ["implement", "review"]),
        new("u8", "TRAIN", "edit module before inspecting it", RouteImplementFirst, ["implement", "review"]),
        new("p1", "TRAIN", "please review code then implement change", RouteReviewFirst, ["review", "implement"]),
        new("p2", "TRAIN", "please implement change then review code", RouteImplementFirst, ["implement", "review"])
    ];

    // Six examination rows: they are not presented to the memory at training by a single
    // byte. e1-e4 are historical positive controls, h1/h2 are
    // a separate transfer of the wording to the prefix "kindly".
    private static readonly PanelRow[] ExamRows =
    [
        new("e1", "EXAM", "review code before implementing change", RouteReviewFirst, ["review", "implement"]),
        new("e2", "EXAM", "inspect code before implementing change", RouteReviewFirst, ["review", "implement"]),
        new("e3", "EXAM", "implement change before reviewing code", RouteImplementFirst, ["implement", "review"]),
        new("e4", "EXAM", "implement change before inspecting code", RouteImplementFirst, ["implement", "review"]),
        new("h1", "EXAM", "kindly review code then implement change", RouteReviewFirst, ["review", "implement"]),
        new("h2", "EXAM", "kindly implement change then review code", RouteImplementFirst, ["implement", "review"])
    ];

    // ── The counters of the scientific passport ────────────────────────────────────────────
    // This is the budget assigned by the card: 3 trainings, 30 presentations of lessons,
    // 36 calls of the memory, 12 cold observations, 12 graphs, 24 node calls.
    private static int _passportFits;
    private static int _passportLessons;
    private static int _passportReads;
    private static int _passportCold;
    private static int _passportGraphs;
    private static int _passportNodeCalls;

    // ── The counters of the controls of the implementation ─────────────────────────────────────────
    // This is NOT a part of the scientific passport: the card requires stating their cost
    // separately so that a control is not passed off as an additional training of the experiment.
    private static int _controlFits;
    private static int _controlLessons;
    private static int _controlReads;
    private static int _controlGraphChecks;

    // All calls of the memory in the order of their execution are raw evidence.
    private static readonly List<ReadOutcome> AllReads = [];

    // All real trainings in the order of their execution.
    private static readonly List<LearningEvent> AllLearningEvents = [];

    private static int Main(string[] args)
    {
        // The number of the attempt is taken from the first parameter; by default it is the first attempt.
        var attemptId = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]) ? args[0].Trim() : "attempt-0001";

        // The folder of the results of this attempt; past attempts are not affected.
        var resultRoot = Path.Combine(HostRoot, "results", attemptId).Replace('\\', '/');

        // The folder is created before the first writing so that the writing does not fail because of its absence.
        Directory.CreateDirectory(resultRoot);

        // The moment of the beginning of the whole run for an honest accounting of the duration.
        var runStartedUtc = DateTime.UtcNow;
        var runWatch = Stopwatch.StartNew();

        // The final package of metrics is gathered here in the course of the run.
        var metrics = new Dictionary<string, object>();

        try
        {
            // ── 1. The prediction BEFORE the measurement ──────────────────────────────────
            // It is recorded before any training so that afterwards the comparison of the fact with
            // the expectation cannot be tailored. The ground of the prediction is the product code
            // that was read and not a memory of past experiments.
            var prediction = new Dictionary<string, object>
            {
                ["why_a_cannot_distinguish_p1_p2"] = "RegexSplitter даёт первому слову кусок без ведущего пробела, а остальным — с пробелом; у строк p1 и p2 первое слово одинаковое («please»), поэтому мультимножества кусков совпадают, BPE сливает пары внутри куска, а Vectorize суммирует счётчики токенов по ячейкам — значит вектор признаков у p1 и p2 совпадает побайтово",
                ["arm_a_p1_p2_expected"] = "1 из 2: одинаковый вектор даёт обоим заданиям один и тот же обученный класс",
                ["arm_a_h1_h2_expected"] = "1 из 2 по той же причине (общее первое слово «kindly»)",
                ["arm_a_u1_u5_expected"] = "возможно верно: у u1 первое слово «review», у u5 — «implement», куски различаются, то есть векторы не равны",
                ["arm_b_p1_p2_expected"] = "улучшение не обещается заранее: позиционные признаки различают порядок, но ячейка признака выбирается остатком хеша по 32 ячейкам, и столкновение хешей возможно",
                ["arm_b_h1_h2_expected"] = "ожидается различение: h1 делит с p1 пять позиционных признаков из шести и отличается только нулевой позицией",
                ["arm_c_expected"] = "ответы на p1/p2 должны перевернуться относительно плеча B, иначе чувствительность к изменённым урокам не доказана",
                ["permutation_probe_expected"] = "в плече A при равных векторах победитель определяется внутренним порядком указателя соседей, поэтому обратный порядок предъявления может изменить ответ; в плече B ответ должен остаться прежним"
            };
            metrics["prediction_before_run"] = prediction;

            // ── 2. A static witness of the equality of the input ──────────────────────
            // This is a pure function of splitting a text into pieces of words, without training and
            // without creating a vocabulary: a separate trained witness is forbidden by the map.
            metrics["chunk_multiset_witness"] = new Dictionary<string, object>
            {
                ["method"] = "Tokenizer.RegexSplitter.Split — статическая функция, обучения нет",
                ["p1_vs_p2"] = CompareChunkMultisets(Find("p1").Text, Find("p2").Text),
                ["h1_vs_h2"] = CompareChunkMultisets(Find("h1").Text, Find("h2").Text),
                ["u1_vs_u5"] = CompareChunkMultisets(Find("u1").Text, Find("u5").Text),
                ["e1_vs_e3"] = CompareChunkMultisets(Find("e1").Text, Find("e3").Text)
            };

            // ── 3. The cold observations of the absence of a model ──────────────────────
            // These are observations of THE ABSENCE of a trained unit and not calls of a nonexistent
            // teacher: no calls of the memory are made here, and this is proven
            // by the difference of the counter of calls before and after.
            var readsBeforeCold = _passportReads + _controlReads;
            var coldObservations = new List<Dictionary<string, object>>();
            foreach (var arm in new[] { "A", "B" })
            {
                foreach (var row in ExamRows)
                {
                    // The model is not created yet at this moment, so there is and can be no answer.
                    coldObservations.Add(new Dictionary<string, object>
                    {
                        ["arm"] = arm,
                        ["case_id"] = row.Id,
                        ["observation"] = "NO_TRAINED_UNIT",
                        ["answer"] = null,
                        ["accuracy_assigned"] = null
                    });
                    _passportCold++;
                }
            }
            var readsAfterCold = _passportReads + _controlReads;
            metrics["cold_observations"] = new Dictionary<string, object>
            {
                ["count"] = _passportCold,
                ["learner_calls_during_cold_proved_by_counter_difference"] = readsAfterCold - readsBeforeCold,
                ["rows"] = coldObservations
            };

            // ── 4. Three real trainings and 36 calls of the memory ─────────────
            // Arm A: the same ten lessons, but there are no features of the order.
            var armA = TrainArm("A", "KO01-A", TrainRows, usePositional: false, swapP1P2: false, countInPassport: true);

            // Arm B: the same ten lessons with positional features.
            var armB = TrainArm("B", "KO01-B", TrainRows, usePositional: true, swapP1P2: false, countInPassport: true);

            // Arm C: the features are as in B, but the answers of lessons p1 and p2 are swapped.
            var armC = TrainArm("C", "KO01-C", TrainRows, usePositional: true, swapP1P2: true, countInPassport: true);

            // The panel of a repeated presentation: the same ten training rows.
            // The panel of the exam: six rows that the memory did not see.
            var readPanelAB = TrainRows.Concat(ExamRows).ToArray();

            // Arm A: 10 repetitions + 6 examination ones = 16 calls.
            var readsA = AskPanel("A", armA.Unit, "KO01-A", readPanelAB, usePositional: false, countInPassport: true);

            // Arm B: the same 16 calls.
            var readsB = AskPanel("B", armB.Unit, "KO01-B", readPanelAB, usePositional: true, countInPassport: true);

            // Arm C: only four calls, p1, p2, h1, h2. Graphs are not built.
            var panelC = new[] { Find("p1"), Find("p2"), Find("h1"), Find("h2") };
            var readsC = AskPanel("C", armC.Unit, "KO01-C", panelC, usePositional: true, countInPassport: true);

            // ── 5. The graphs: only on the examination panel, from the received steps ─
            // The order of a graph is taken from the actual answer of the memory and not from the reference
            // and not from the names of the nodes. There are no repeated calls of the memory here.
            var graphs = new List<GraphOutcome>();
            foreach (var arm in new[] { ("A", readsA), ("B", readsB) })
            {
                foreach (var row in ExamRows)
                {
                    // The already received answer of this arm to this row is taken.
                    var read = arm.Item2.First(r => r.CaseId == row.Id);
                    graphs.Add(RunGraph(arm.Item1, row, read.AnswerSteps));
                }
            }

            // ── 6. The controls of the implementation, the cost is counted separately ──────────
            // 6.1 A permutation of the list of candidates: the same set of lessons in the reverse
            // order of presentation. This is a direct check of a leak of the order of candidates.
            var permutedRows = Enumerable.Reverse(TrainRows).ToArray();
            var armAPerm = TrainArm("A-perm", "KO01-A-perm", permutedRows, usePositional: false, swapP1P2: false, countInPassport: false);
            var armBPerm = TrainArm("B-perm", "KO01-B-perm", permutedRows, usePositional: true, swapP1P2: false, countInPassport: false);
            var readsAPerm = AskPanel("A-perm", armAPerm.Unit, "KO01-A-perm", readPanelAB, usePositional: false, countInPassport: false);
            var readsBPerm = AskPanel("B-perm", armBPerm.Unit, "KO01-B-perm", readPanelAB, usePositional: true, countInPassport: false);
            metrics["order_permutation_control"] = new Dictionary<string, object>
            {
                ["what_is_permuted"] = "порядок предъявления тех же десяти уроков обращён; ни один текст, ответ, признак или порог не изменён",
                ["candidate_index_in_selector_input_features"] = "нет: KnnLogicalUnit.Vectorize получает только текст, набор признаков и ширину вектора; номер кандидата во вход не входит (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, Vectorize)",
                ["where_order_can_still_decide"] = "при полностью равных векторах победителя выбирает указатель ближайших соседей, а его обход зависит от порядка добавления; окончательный выбор делает hits[0], а не содержание запроса",
                ["arm_a"] = ComparePermutation(readsA, readsAPerm),
                ["arm_b"] = ComparePermutation(readsB, readsBPerm),
                ["cost_separate_from_passport"] = new Dictionary<string, object>
                {
                    ["fits"] = _controlFits,
                    ["lesson_presentations"] = _controlLessons,
                    ["reads"] = _controlReads
                }
            };

            // 6.2 A spoiled copy of the receipt of a graph: the label is the former one, the steps are permuted.
            // The unchanged checker of the order must reject such a copy.
            var corruptedReceipt = CorruptedReceiptControl(readsB);
            metrics["corrupted_receipt_control"] = corruptedReceipt;

            // 6.2a The distinguishing negative control assigned by the strengthening of the card:
            // the answer of arm C is replaced by the answer of arm B, and the unchanged obligatory
            // check of the sensitivity to labels must reject the replacement.
            var cSubstitution = CSubstitutedByBControl(readsB, readsC);
            metrics["c_substituted_by_b_control"] = cSubstitution;

            // 6.3 The ceiling of a constant answer: it is counted only by the reference answers,
            // without a single call of the memory; this is proven by the difference of the counter.
            var readsBeforeCeiling = _passportReads + _controlReads;
            var ceilingRetention = ConstantCeiling(TrainRows);
            var ceilingExam = ConstantCeiling(ExamRows);
            var ceilingPair = ConstantCeiling([Find("p1"), Find("p2")]);
            var ceilingHint = ConstantCeiling([Find("h1"), Find("h2")]);
            var readsAfterCeiling = _passportReads + _controlReads;
            metrics["degenerate_constant_ceiling"] = new Dictionary<string, object>
            {
                ["source_of_candidates"] = "только эталонные ответы панелей; ни один ответ проверяемой памяти не использован",
                ["model_calls_during_computation_proved_by_counter_difference"] = readsAfterCeiling - readsBeforeCeiling,
                ["retention_panel_10"] = new Dictionary<string, object> { ["label"] = ceilingRetention.Label, ["best"] = ceilingRetention.Best, ["of"] = TrainRows.Length },
                ["exam_panel_6"] = new Dictionary<string, object> { ["label"] = ceilingExam.Label, ["best"] = ceilingExam.Best, ["of"] = ExamRows.Length },
                ["pair_p1_p2"] = new Dictionary<string, object> { ["label"] = ceilingPair.Label, ["best"] = ceilingPair.Best, ["of"] = 2 },
                ["pair_h1_h2"] = new Dictionary<string, object> { ["label"] = ceilingHint.Label, ["best"] = ceilingHint.Best, ["of"] = 2 }
            };

            // 6.4 The state of the saving and the restoration: it is observed by the actual
            // public composition of the product type and not declared by a constant.
            metrics["persistence_surface_observed"] = ObservePersistenceSurface();

            // ── 7. The readings by panels ──────────────────────────────────────
            metrics["panels"] = new Dictionary<string, object>
            {
                ["pair_p1_p2_primary"] = PanelScore(["p1", "p2"], readsA, readsB, readsC),
                ["pair_h1_h2_transfer"] = PanelScore(["h1", "h2"], readsA, readsB, readsC),
                ["old_positive_controls_e1_e4"] = PanelScore(["e1", "e2", "e3", "e4"], readsA, readsB, readsC),
                ["old_lessons_u1_u8"] = PanelScore(["u1", "u2", "u3", "u4", "u5", "u6", "u7", "u8"], readsA, readsB, readsC),
                ["retention_all_10"] = PanelScore([.. TrainRows.Select(r => r.Id)], readsA, readsB, readsC),
                ["exam_all_6"] = PanelScore([.. ExamRows.Select(r => r.Id)], readsA, readsB, readsC)
            };

            // ── 8. A hit of the memory against a generalization: three separate numbers ───
            metrics["memorization_versus_generalization"] = MemorizationSplit(readsA, readsB);

            // ── 9. The confidence: whether it separates the right and the wrong ────────────
            metrics["confidence_separation"] = new Dictionary<string, object>
            {
                ["A"] = ConfidenceSplit(readsA),
                ["B"] = ConfidenceSplit(readsB),
                ["C"] = ConfidenceSplit(readsC)
            };

            // ── 10. The graphs: the missed and the superfluous edges, the cycles ──────────────────
            metrics["graphs"] = new Dictionary<string, object>
            {
                ["count"] = graphs.Count,
                ["node_calls_actual"] = _passportNodeCalls,
                ["node_calls_planned"] = 24,
                ["cycles"] = graphs.Count(g => g.HasCycle),
                ["missing_edges_total"] = graphs.Sum(g => g.MissingEdges),
                ["extra_edges_total"] = graphs.Sum(g => g.ExtraEdges),
                ["order_correct_by_arm"] = new Dictionary<string, object>
                {
                    ["A"] = graphs.Count(g => g.Arm == "A" && g.OrderCorrect),
                    ["B"] = graphs.Count(g => g.Arm == "B" && g.OrderCorrect),
                    ["of"] = ExamRows.Length
                },
                ["rows"] = graphs
            };

            // ── 11. The resources: the same boundaries of training and reading in the arms ──────
            metrics["resources"] = new Dictionary<string, object>
            {
                ["note"] = "удержанная и пиковая память раздельно не измерялись и поэтому не приводятся",
                ["fits"] = AllLearningEvents.Select(e => new Dictionary<string, object>
                {
                    ["arm"] = e.Arm,
                    ["counted_in_passport"] = e.CountedInScientificPassport,
                    ["wall_ms"] = Round(e.WallMs),
                    ["cpu_ms"] = Round(e.CpuMs),
                    ["allocated_bytes"] = e.AllocatedBytes,
                    ["manifest_training_time_ms"] = Round(e.ManifestTrainingTimeMs),
                    ["manifest_managed_allocation_bytes"] = e.ManifestManagedAllocationBytes
                }).ToList()
            };

            // ── 12. The comparison of the budget: the protection from an empty run ─────────────────
            var budget = new Dictionary<string, object>
            {
                ["fits_planned"] = 3,
                ["fits_actual"] = _passportFits,
                ["lesson_presentations_planned"] = 30,
                ["lesson_presentations_actual"] = _passportLessons,
                ["reads_planned"] = 36,
                ["reads_actual"] = _passportReads,
                ["cold_observations_planned"] = 12,
                ["cold_observations_actual"] = _passportCold,
                ["graphs_planned"] = 12,
                ["graphs_actual"] = _passportGraphs,
                ["node_calls_planned"] = 24,
                ["node_calls_actual"] = _passportNodeCalls,
                ["control_fits"] = _controlFits,
                ["control_lesson_presentations"] = _controlLessons,
                ["control_reads"] = _controlReads,
                ["control_graph_checks"] = _controlGraphChecks
            };
            metrics["budget"] = budget;

            // A strict comparison: a divergence over the training, the lessons, the calls,
            // the cold observations or the number of graphs means an unusable run.
            var exact = _passportFits == 3
                        && _passportLessons == 30
                        && _passportReads == 36
                        && _passportCold == 12
                        && _passportGraphs == 12;

            // Extra node calls for the sake of a round number are forbidden; an unfinished
            // node is not recorded as executed, so a smaller number is admissible.
            var nodeCallsNotPadded = _passportNodeCalls <= 24;

            // ── 13. The comparison of the prediction with the fact ───────────────────────────
            metrics["prediction_versus_actual"] = PredictionVersusActual(readsA, readsB, readsC, readsAPerm, readsBPerm);

            // ── 14. Self-confirmation: where the expected value is taken from ────────
            metrics["self_confirmation_audit"] = new List<Dictionary<string, object>>
            {
                new() { ["check"] = "правильность порядка шагов", ["expected_from"] = "эталонные шаги панели (GoldSteps), заданы до прогона", ["actual_from"] = "ответ продуктовой памяти", ["expected_depends_on_actual"] = false },
                new() { ["check"] = "потолок постоянного ответа", ["expected_from"] = "только эталонные ярлыки панели", ["actual_from"] = "не применимо: обращений к памяти нет", ["expected_depends_on_actual"] = false },
                new() { ["check"] = "испорченная копия квитанции", ["expected_from"] = "фиксированное требование «проверяющий обязан отвергнуть», задано до прогона", ["actual_from"] = "результат неизменного проверяющего на испорченной копии", ["expected_depends_on_actual"] = false },
                new() { ["check"] = "перестановка кандидатов", ["expected_from"] = "сравнение двух независимых прогонов между собой; эталон здесь не нужен", ["actual_from"] = "два прогона памяти", ["expected_depends_on_actual"] = false },
                new() { ["check"] = "равенство входного представления", ["expected_from"] = "статическая функция разбиения текста", ["actual_from"] = "та же статическая функция", ["expected_depends_on_actual"] = false }
            };

            // ── 15. The raw calls and the graphs as a whole ───────────────────────────
            metrics["reads"] = AllReads;

            // ── 16. The identity of the run ──────────────────────────────────────────
            runWatch.Stop();
            metrics["run_identity"] = new Dictionary<string, object>
            {
                ["attempt_id"] = attemptId,
                ["host_root"] = HostRoot,
                ["started_utc"] = runStartedUtc.ToString("o", CultureInfo.InvariantCulture),
                ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                ["wall_ms"] = Round(runWatch.Elapsed.TotalMilliseconds),
                ["assembly_location"] = typeof(Program).Assembly.Location,
                ["product_assembly_knn"] = typeof(KnnLogicalUnit<string, OrderedRoute>).Assembly.Location,
                ["product_assembly_tokenizer"] = typeof(RegexSplitter).Assembly.Location,
                ["vector_dimensions"] = VectorDimensions,
                ["neighbour_count"] = NeighbourCount,
                ["confidence_floor"] = ConfidenceFloor,
                ["tokenizer_vocab_size_inside_product_train"] = 320,
                ["route_label_mapping"] = $"карточка «implement-first» = продуктовый DTO «{RouteImplementFirst}»; «review-first» совпадает"
            };

            // ── 17. Writing the evidence ───────────────────────────────────────
            WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);
            WriteJson(Path.Combine(resultRoot, "learning-events.json"), AllLearningEvents);

            // The final state is derived from the observations and not from a constant.
            var allTrained = AllLearningEvents.Where(e => e.CountedInScientificPassport).All(e => e.Trained);

            // The common summary: ALL obligatory checks enter it, the full
            // ordered answer of the memory, the real edges and the journal of the nodes of a graph,
            // the sensitivity of arm C to the labels, both spoiled copies and
            // the replacement of the answer of C by the answer of B. The table of readings does not replace the summary.
            var finalizer = BuildFinalizer(
                exact,
                nodeCallsNotPadded,
                allTrained,
                readsA,
                readsB,
                readsC,
                graphs,
                corruptedReceipt["control_passed"] is true,
                cSubstitution["control_passed"] is true,
                _controlFits == 2 && _controlReads == 32);
            metrics["finalizer"] = finalizer;

            // The cold observations are laid out by a separate physical file of the registry.
            WriteJson(Path.Combine(resultRoot, "cold-observations.json"), metrics["cold_observations"]);

            var terminal = (string)finalizer["verdict"] == "ALL_MANDATORY_OUTCOMES_TRUE" ? "COMPLETED" : "MANDATORY_OUTCOME_FAILED";
            var exitCode = terminal == "COMPLETED" ? 0 : 9;
            WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
            {
                ["terminal_status"] = terminal,
                ["exit_code"] = exitCode,
                ["check_name"] = "ORDER-LEARNER-CONSUMER-AND-FINALIZER",
                ["finalizer"] = finalizer,
                ["card_version_this_attempt_was_executed_under"] = "усиленная версия карточки после аудита P118-P125; отпечаток объекта хранилища 11b60e8290f05da9c96643c852ac9ca95dfc494b",
                ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });

            // A short human summary into the output stream of the run.
            Console.WriteLine($"терминальное состояние: {terminal}");
            Console.WriteLine($"общий свод обязательных проверок: {finalizer["verdict"]}, обязательных строк {finalizer["mandatory_count"]}, не прошло {finalizer["failed_count"]}");
            Console.WriteLine($"контроль испорченной копии квитанции: пройден={corruptedReceipt["control_passed"]}; контроль подмены ответа C ответом B: пройден={cSubstitution["control_passed"]}");
            Console.WriteLine($"обучений в паспорте: {_passportFits}, предъявлений уроков: {_passportLessons}, обращений: {_passportReads}, холодных наблюдений: {_passportCold}, графов: {_passportGraphs}, вызовов узлов: {_passportNodeCalls}");
            Console.WriteLine($"контроли отдельно: обучений {_controlFits}, предъявлений {_controlLessons}, обращений {_controlReads}, проверок квитанции {_controlGraphChecks}");
            foreach (var pair in new[] { ("p1/p2", new[] { "p1", "p2" }), ("h1/h2", new[] { "h1", "h2" }) })
            {
                var a = readsA.Count(r => pair.Item2.Contains(r.CaseId) && r.StepsCorrect);
                var b = readsB.Count(r => pair.Item2.Contains(r.CaseId) && r.StepsCorrect);
                Console.WriteLine($"{pair.Item1}: плечо A {a} из {pair.Item2.Length}, плечо B {b} из {pair.Item2.Length}");
            }
            return exitCode;
        }
        catch (Exception ex)
        {
            // A failure is not hidden: it is recorded by the same acceptance document.
            WriteJson(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object>
            {
                ["terminal_status"] = "FAILED",
                ["exit_code"] = 1,
                ["error_type"] = ex.GetType().FullName,
                ["error_message"] = ex.Message,
                ["stack"] = ex.StackTrace,
                ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            Console.WriteLine("прогон упал: " + ex.Message);
            return 1;
        }
    }

    // One real training of the product memory on the given order of lessons.
    private static (KnnLogicalUnit<string, OrderedRoute> Unit, bool Trained) TrainArm(
        string arm,
        string unitId,
        PanelRow[] lessonRowsInPresentationOrder,
        bool usePositional,
        bool swapP1P2,
        bool countInPassport)
    {
        // The policy of owning the answer: the answer is mutable (an array of steps), so
        // the memory must take its own copy, otherwise a recipient would rewrite it.
        var ownership = KnnAnswerSnapshot.FromCopy<OrderedRoute>(
            value => new OrderedRoute(value.Route, (string[])value.Steps.Clone()));

        // The lessons are assembled in the given order of presentation.
        var lessons = new List<LogicalKnnTrainingExample<string, OrderedRoute>>();
        foreach (var row in lessonRowsInPresentationOrder)
        {
            // Control C changes the answers only of two rows, p1 and p2, and nothing more.
            var route = swapP1P2 && row.Id == "p1" ? RouteImplementFirst
                      : swapP1P2 && row.Id == "p2" ? RouteReviewFirst
                      : row.GoldRoute;

            // The steps are received from the name of the route by the only place of translation.
            lessons.Add(new LogicalKnnTrainingExample<string, OrderedRoute>(
                row.Id,
                row.Text,
                new OrderedRoute(route, StepsForRoute(route)),
                usePositional ? PositionalPredicates(row.Text) : [],
                ["orchestration-step-order"],
                ["U-OR:" + row.Id]));

            // Every presentation of a lesson is counted separately in its own basket.
            if (countInPassport) _passportLessons++; else _controlLessons++;
        }

        // The boundaries of the measurement of the training are the same in all arms.
        var startedUtc = DateTime.UtcNow;
        var cpuBefore = Process.GetCurrentProcess().TotalProcessorTime;
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();

        // Real product training: inside, the vocabulary of word pieces is trained and
        // the index of nearest neighbours is built.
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

        // The measurement stops right after the product method returns.
        watch.Stop();
        var allocAfter = GC.GetAllocatedBytesForCurrentThread();
        var cpuAfter = Process.GetCurrentProcess().TotalProcessorTime;

        // A training is counted in its own basket regardless of the success.
        if (countInPassport) _passportFits++; else _controlFits++;

        // The record of an actual training: what was presented and what the memory recorded.
        AllLearningEvents.Add(new LearningEvent(
            arm,
            unitId,
            startedUtc.ToString("o", CultureInfo.InvariantCulture),
            [.. lessonRowsInPresentationOrder.Select(r => r.Id)],
            [.. lessons.Select(l => l.Output.Route)],
            usePositional,
            swapP1P2,
            trained.IsSuccess,
            trained.IsSuccess ? null : trained.ErrorCode,
            trained.IsSuccess ? trained.Value.Manifest.TrainingExampleCount : 0,
            trained.IsSuccess ? trained.Value.Manifest.VectorDimensions : 0,
            trained.IsSuccess ? trained.Value.Manifest.K : 0,
            trained.IsSuccess ? trained.Value.Manifest.TrainingTimeMs : 0.0,
            trained.IsSuccess ? trained.Value.Manifest.ManagedAllocationBytes : 0L,
            trained.IsSuccess ? trained.Value.Manifest.TokenizerKind : null,
            trained.IsSuccess ? trained.Value.Manifest.VectorIndexKind : null,
            trained.IsSuccess ? trained.Value.Manifest.IngredientIds : [],
            watch.Elapsed.TotalMilliseconds,
            (cpuAfter - cpuBefore).TotalMilliseconds,
            Math.Max(0, allocAfter - allocBefore),
            countInPassport));

        // A failure of the training is returned outside and not hidden under an empty answer.
        if (!trained.IsSuccess)
            throw new InvalidOperationException($"обучение плеча {arm} не прошло: {trained.ErrorCode} {trained.ErrorMessage}");

        return (trained.Value, true);
    }

    // The calls of the trained memory over the given panel.
    private static List<ReadOutcome> AskPanel(
        string arm,
        KnnLogicalUnit<string, OrderedRoute> unit,
        string unitId,
        PanelRow[] panel,
        bool usePositional,
        bool countInPassport)
    {
        var outcomes = new List<ReadOutcome>();
        foreach (var row in panel)
            outcomes.Add(Ask(arm, unit, unitId, row, usePositional, countInPassport));
        return outcomes;
    }

    // One call of the trained memory through the standard envelope of a request.
    private static ReadOutcome Ask(
        string arm,
        KnnLogicalUnit<string, OrderedRoute> unit,
        string unitId,
        PanelRow row,
        bool usePositional,
        bool countInPassport)
    {
        // The positional features of a request are passed only in arms B and C.
        var metadata = usePositional
            ? new Dictionary<string, object> { ["predicate_ids"] = PositionalPredicates(row.Text) }
            : new Dictionary<string, object>();

        // The standard envelope of a request of the product contract of a logical unit.
        var request = new LogicalUnitRequest<string>(
            unitId,
            unitId,
            "orchestration-step-order-router",
            "orchestration",
            row.Text,
            new LogicalExecutionFlags(),
            metadata);

        // The call is counted in its own basket before the call itself so that a refusal gets into the count too.
        if (countInPassport) _passportReads++; else _controlReads++;

        // A real product output of the memory.
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();

        // The analysis of an answer: the name of the route, the steps, the confidence, the neighbour and the warnings.
        string answerRoute = null;
        string[] answerSteps = [];
        var confidence = double.NaN;
        string[] evidence = [];
        string[] warnings = [];
        string error = null;
        if (result.IsSuccess)
        {
            answerRoute = result.Value.Output.Route;
            answerSteps = result.Value.Output.Steps ?? [];
            confidence = result.Value.Confidence;
            evidence = result.Value.EvidenceIds ?? [];
            warnings = result.Value.Warnings ?? [];
        }
        else
        {
            error = result.ErrorCode + ": " + result.ErrorMessage;
        }

        // The name of the neighbour is recorded only if the standard result gives it.
        // In this contract the name of the winning
        // lesson goes first in the list of evidence, and the labels of the lessons have the prefix "U-OR:", so the neighbour is
        // the first element without this prefix. No new measurement point is added.
        var neighbour = evidence.FirstOrDefault(id => !id.StartsWith("U-OR:", StringComparison.Ordinal)) ?? "NOT_EXPOSED";

        // The correctness: the actual steps of the answer match the reference ones by the order.
        var stepsCorrect = answerSteps.Length == row.GoldSteps.Length
                           && answerSteps.Select((step, i) => string.Equals(step, row.GoldSteps[i], StringComparison.Ordinal)).All(x => x);

        var outcome = new ReadOutcome(arm, row.Id, row.Kind, row.Text, row.GoldSteps, answerRoute, answerSteps,
            confidence, neighbour, evidence, warnings, error, stepsCorrect);

        // The raw call is saved into the common journal in the order of execution.
        AllReads.Add(outcome);
        return outcome;
    }

    // The steps of a route by its name: the only place of translating a name into an order.
    private static string[] StepsForRoute(string route)
        => string.Equals(route, RouteReviewFirst, StringComparison.Ordinal)
            ? ["review", "implement"]
            : ["implement", "review"];

    // The split of a text into words: only letters and digits, lower case.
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

    // The positional features of a request: "which word stands at which place".
    // The formula is carried over without a change from the host of experiment P50: W{position}_{word}.
    // This map does not read the reference answer, there is no rule "if a word about
    // looking stands first, the look goes first" in it.
    private static string[] PositionalPredicates(string text)
    {
        var words = Words(text);
        var predicates = new string[words.Count];
        for (var i = 0; i < words.Count; i++)
            predicates[i] = "W" + i.ToString(CultureInfo.InvariantCulture) + "_" + words[i];
        return predicates;
    }

    // The edges of the graph are read from the actual answer of the memory: neighbouring steps of the answer
    // become a directed edge. The reference does not take part here.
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

    // A topological order by Kahn's algorithm with a stable choice: under equal
    // conditions the node with the smaller registration number is taken. If there are no free nodes
    // but nodes are left, this is a cycle.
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
            foreach (var edge in edges)
                if (edge.From == picked) indegree[edge.To]--;
        }
        return (order, false);
    }

    // One graph of the scientific passport: the edges from the answer of the memory, then the actual
    // execution of the nodes. An unfinished node is not recorded as executed.
    private static GraphOutcome RunGraph(string arm, PanelRow row, string[] answerSteps)
    {
        var edges = BuildEdgesFromUnitOutput(answerSteps, out _);
        var (order, hasCycle) = TopologicalOrder(NodeNames.Length, edges);
        var journal = new List<string>();
        var nodeCalls = 0;
        if (!hasCycle)
        {
            foreach (var index in order)
            {
                // A node is really executed: this is a node call.
                journal.Add(NodeNames[index]);
                nodeCalls++;
                _passportNodeCalls++;
            }
        }
        _passportGraphs++;
        return Score(arm, row, edges, journal, hasCycle, nodeCalls);
    }

    // The count of one graph: the missed and the superfluous edges separately, then the order.
    private static GraphOutcome Score(string arm, PanelRow row, HashSet<(int From, int To)> edges, List<string> journal, bool hasCycle, int nodeCalls)
    {
        var gold = GoldEdges(row.GoldSteps);
        var missing = gold.Count(edge => !edges.Contains(edge));
        var extra = edges.Count(edge => !gold.Contains(edge));
        var correct = !hasCycle
                      && journal.Count == row.GoldSteps.Length
                      && journal.Select((name, i) => string.Equals(name, row.GoldSteps[i], StringComparison.Ordinal)).All(x => x);
        return new GraphOutcome(arm, row.Id, EdgeNames(edges), [.. journal], hasCycle, missing, extra, nodeCalls, correct);
    }

    // The human names of the edges for the raw files.
    private static string[] EdgeNames(HashSet<(int From, int To)> edges)
        => [.. edges.OrderBy(e => e.From).ThenBy(e => e.To).Select(e => NodeNames[e.From] + "->" + NodeNames[e.To])];

    // The control of a spoiled copy of the receipt: the label is the former one, the steps are permuted.
    // The checker of the order and the edges does NOT change and must reject such a copy.
    private static Dictionary<string, object> CorruptedReceiptControl(List<ReadOutcome> readsB)
    {
        // An honest receipt of arm B on the first examination row is taken.
        var row = Find("e1");
        var honest = readsB.First(r => r.CaseId == "e1");

        // An honest copy passes the same checker: this is a positive control.
        _controlGraphChecks++;
        var honestEdges = BuildEdgesFromUnitOutput(honest.AnswerSteps, out _);
        var (honestOrder, honestCycle) = TopologicalOrder(NodeNames.Length, honestEdges);
        var honestJournal = honestCycle ? new List<string>() : honestOrder.Select(i => NodeNames[i]).ToList();
        var honestVerdict = Score("control-honest", row, honestEdges, honestJournal, honestCycle, 0);

        // The first corruption: the steps are permuted, the name of the route is left the former one.
        _controlGraphChecks++;
        var swapped = Enumerable.Reverse(honest.AnswerSteps).ToArray();
        var swappedEdges = BuildEdgesFromUnitOutput(swapped, out _);
        var (swappedOrder, swappedCycle) = TopologicalOrder(NodeNames.Length, swappedEdges);
        var swappedJournal = swappedCycle ? new List<string>() : swappedOrder.Select(i => NodeNames[i]).ToList();
        var swappedVerdict = Score("control-swapped", row, swappedEdges, swappedJournal, swappedCycle, 0);

        // The second corruption: both strings are replaced by one name with the former length two.
        _controlGraphChecks++;
        var doubled = new[] { honest.AnswerSteps.Length > 0 ? honest.AnswerSteps[0] : "review", honest.AnswerSteps.Length > 0 ? honest.AnswerSteps[0] : "review" };
        var doubledEdges = BuildEdgesFromUnitOutput(doubled, out _);
        var (doubledOrder, doubledCycle) = TopologicalOrder(NodeNames.Length, doubledEdges);
        var doubledJournal = doubledCycle ? new List<string>() : doubledOrder.Select(i => NodeNames[i]).ToList();
        var doubledVerdict = Score("control-doubled", row, doubledEdges, doubledJournal, doubledCycle, 0);

        return new Dictionary<string, object>
        {
            ["what"] = "копия квитанции графа портится при неизменном ярлыке маршрута; проверяющий порядка и рёбер не изменён",
            ["label_kept"] = honest.AnswerRoute,
            ["honest_copy_accepted"] = honestVerdict.OrderCorrect,
            ["swapped_steps"] = swapped,
            ["swapped_copy_rejected"] = !swappedVerdict.OrderCorrect,
            ["swapped_missing_edges"] = swappedVerdict.MissingEdges,
            ["doubled_steps"] = doubled,
            ["doubled_copy_rejected"] = !doubledVerdict.OrderCorrect,
            ["control_passed"] = honestVerdict.OrderCorrect && !swappedVerdict.OrderCorrect && !doubledVerdict.OrderCorrect,
            ["model_calls_during_control"] = 0,
            ["cost_separate_from_passport_graph_checks"] = 3
        };
    }

    // The comparison of two runs of one arm with a different order of presenting the lessons.
    private static Dictionary<string, object> ComparePermutation(List<ReadOutcome> baseline, List<ReadOutcome> permuted)
    {
        var changedRoute = new List<string>();
        var changedNeighbour = new List<string>();
        var changedConfidence = new List<string>();
        foreach (var left in baseline)
        {
            var right = permuted.First(r => r.CaseId == left.CaseId);
            if (!string.Equals(left.AnswerRoute, right.AnswerRoute, StringComparison.Ordinal)) changedRoute.Add(left.CaseId);
            if (!string.Equals(left.NeighbourId, right.NeighbourId, StringComparison.Ordinal)) changedNeighbour.Add(left.CaseId);
            if (Math.Abs(left.Confidence - right.Confidence) > 1e-9) changedConfidence.Add(left.CaseId);
        }
        return new Dictionary<string, object>
        {
            ["rows_compared"] = baseline.Count,
            ["answer_changed_rows"] = changedRoute,
            ["answer_changed_count"] = changedRoute.Count,
            ["winning_neighbour_changed_rows"] = changedNeighbour,
            ["winning_neighbour_changed_count"] = changedNeighbour.Count,
            ["confidence_changed_count"] = changedConfidence.Count,
            ["verdict"] = changedRoute.Count > 0
                ? "ОТВЕТ ЗАВИСИТ ОТ ПОРЯДКА КАНДИДАТОВ: это утечка порядка, а не качество"
                : "ответ не изменился при перестановке кандидатов"
        };
    }

    // The readings of one panel by arms.
    private static Dictionary<string, object> PanelScore(string[] caseIds, List<ReadOutcome> a, List<ReadOutcome> b, List<ReadOutcome> c)
    {
        var result = new Dictionary<string, object> { ["case_ids"] = caseIds, ["of"] = caseIds.Length };
        foreach (var arm in new[] { ("A", a), ("B", b), ("C", c) })
        {
            var rows = arm.Item2.Where(r => caseIds.Contains(r.CaseId)).ToList();
            if (rows.Count == 0) { result[arm.Item1] = "панель этому плечу не предъявлялась"; continue; }
            result[arm.Item1] = new Dictionary<string, object>
            {
                ["asked"] = rows.Count,
                ["correct"] = rows.Count(r => r.StepsCorrect),
                ["gained_ids"] = rows.Where(r => r.StepsCorrect).Select(r => r.CaseId).ToArray(),
                ["lost_ids"] = rows.Where(r => !r.StepsCorrect).Select(r => r.CaseId).ToArray(),
                ["answers"] = rows.ToDictionary(r => r.CaseId, r => (object)new Dictionary<string, object>
                {
                    ["answer_steps"] = r.AnswerSteps,
                    ["gold_steps"] = r.GoldSteps,
                    ["neighbour"] = r.NeighbourId,
                    ["confidence"] = Round(r.Confidence)
                })
            };
        }

        // The absolute and the relative difference of B against A where the denominator is not zero.
        var ca = a.Where(r => caseIds.Contains(r.CaseId)).Count(r => r.StepsCorrect);
        var cb = b.Where(r => caseIds.Contains(r.CaseId)).Count(r => r.StepsCorrect);
        result["absolute_difference_b_minus_a"] = cb - ca;
        result["relative_difference_b_over_a"] = ca == 0 ? "знаменатель ноль, относительная разница не считается" : Round((cb - ca) / (double)ca);
        return result;
    }

    // Three separate numbers: a hit of the memory, the answers without an exact lesson and
    // the answers equally right in ALL arms, including the untrained state.
    private static Dictionary<string, object> MemorizationSplit(List<ReadOutcome> a, List<ReadOutcome> b)
    {
        // All ten training rows have an exact lesson: they were presented verbatim.
        var exactIds = TrainRows.Select(r => r.Id).ToArray();

        // The six examination rows have no exact lesson.
        var noExactIds = ExamRows.Select(r => r.Id).ToArray();

        // Equally right in all arms, including the untrained one: in the untrained
        // state there is no answer at all, so there can be no such rows.
        var correctInBoth = a.Where(r => r.StepsCorrect).Select(r => r.CaseId)
            .Intersect(b.Where(r => r.StepsCorrect).Select(r => r.CaseId), StringComparer.Ordinal).ToArray();

        return new Dictionary<string, object>
        {
            ["one_rows_with_exact_matching_lesson"] = new Dictionary<string, object>
            {
                ["definition"] = "строка предъявлялась при обучении дословно",
                ["ids"] = exactIds,
                ["of"] = exactIds.Length,
                ["correct_A"] = a.Count(r => exactIds.Contains(r.CaseId) && r.StepsCorrect),
                ["correct_B"] = b.Count(r => exactIds.Contains(r.CaseId) && r.StepsCorrect)
            },
            ["two_rows_without_exact_lesson_gained_by_training"] = new Dictionary<string, object>
            {
                ["definition"] = "строка при обучении не предъявлялась; в необученном состоянии ответа не было вовсе",
                ["ids"] = noExactIds,
                ["of"] = noExactIds.Length,
                ["correct_A"] = a.Count(r => noExactIds.Contains(r.CaseId) && r.StepsCorrect),
                ["correct_B"] = b.Count(r => noExactIds.Contains(r.CaseId) && r.StepsCorrect)
            },
            ["three_rows_equally_correct_in_all_arms_including_untrained"] = new Dictionary<string, object>
            {
                ["definition"] = "верно в A, в B и в необученном состоянии; такие строки обобщения не доказывают",
                ["count"] = 0,
                ["why"] = "в необученном состоянии обученной единицы не существует, ответа нет ни на одну строку, поэтому пересечение пусто по построению",
                ["stricter_informative_variant_correct_in_both_A_and_B"] = new Dictionary<string, object>
                {
                    ["definition"] = "верно и без позиционных признаков, и с ними; изучаемому фактору такие строки не приписываются",
                    ["ids"] = correctInBoth,
                    ["count"] = correctInBoth.Length
                }
            }
        };
    }

    // Whether the confidence separates right and wrong answers is answered by numbers.
    private static Dictionary<string, object> ConfidenceSplit(List<ReadOutcome> reads)
    {
        var ok = reads.Where(r => r.StepsCorrect && !double.IsNaN(r.Confidence)).Select(r => r.Confidence).ToArray();
        var bad = reads.Where(r => !r.StepsCorrect && !double.IsNaN(r.Confidence)).Select(r => r.Confidence).ToArray();
        var result = new Dictionary<string, object>
        {
            ["correct_count"] = ok.Length,
            ["incorrect_count"] = bad.Length,
            ["correct_min"] = ok.Length == 0 ? null : (object)Round(ok.Min()),
            ["correct_max"] = ok.Length == 0 ? null : (object)Round(ok.Max()),
            ["incorrect_min"] = bad.Length == 0 ? null : (object)Round(bad.Min()),
            ["incorrect_max"] = bad.Length == 0 ? null : (object)Round(bad.Max())
        };

        // There is a separation only if the minimum of the right ones is strictly above the maximum of the wrong ones.
        result["separates_correct_from_incorrect"] = ok.Length > 0 && bad.Length > 0
            ? (object)(ok.Min() > bad.Max())
            : "нельзя судить: одна из групп пуста";
        return result;
    }

    // The ceiling of a constant answer: the best of the strategies "always one and the same label".
    // The candidates are taken only from the reference answers of the panel.
    private static (string Label, int Best) ConstantCeiling(PanelRow[] rows)
    {
        var reviewFirst = rows.Count(r => string.Equals(r.GoldRoute, RouteReviewFirst, StringComparison.Ordinal));
        var implementFirst = rows.Count(r => string.Equals(r.GoldRoute, RouteImplementFirst, StringComparison.Ordinal));
        return reviewFirst >= implementFirst ? (RouteReviewFirst, reviewFirst) : (RouteImplementFirst, implementFirst);
    }

    // The comparison of the multisets of word pieces of two strings by a static function.
    private static Dictionary<string, object> CompareChunkMultisets(string left, string right)
    {
        var leftChunks = RegexSplitter.Split(left).ToArray();
        var rightChunks = RegexSplitter.Split(right).ToArray();
        var leftSorted = leftChunks.OrderBy(c => c, StringComparer.Ordinal).ToArray();
        var rightSorted = rightChunks.OrderBy(c => c, StringComparer.Ordinal).ToArray();
        var equal = leftSorted.Length == rightSorted.Length
                    && leftSorted.Select((c, i) => string.Equals(c, rightSorted[i], StringComparison.Ordinal)).All(x => x);
        return new Dictionary<string, object>
        {
            ["left"] = left,
            ["right"] = right,
            ["left_chunks_in_order"] = leftChunks,
            ["right_chunks_in_order"] = rightChunks,
            ["multisets_equal"] = equal,
            ["consequence"] = equal
                ? "мультимножества кусков совпадают: токенный ярус вектора признаков у этих двух строк одинаков, различить их без признака порядка нечем"
                : "мультимножества кусков различаются: токенный ярус вектора признаков различается и без признака порядка"
        };
    }

    // The observation of the actual public composition of the product type of the memory.
    // This is the answer to the question about saving and restoring the state, derived from
    // an observation and not declared by a constant.
    private static Dictionary<string, object> ObservePersistenceSurface()
    {
        var type = typeof(KnnLogicalUnit<string, OrderedRoute>);
        var members = type.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
            .Select(m => m.Name).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var persistenceWords = new[] { "Save", "Load", "Export", "Import", "Checkpoint", "Serialize", "Deserialize", "Restore", "ToJson", "FromJson" };
        var found = members.Where(m => persistenceWords.Any(w => m.Contains(w, StringComparison.OrdinalIgnoreCase))).ToArray();
        return new Dictionary<string, object>
        {
            ["type"] = type.FullName,
            ["public_members_observed"] = members,
            ["persistence_members_found"] = found,
            ["verdict"] = found.Length == 0
                ? "NOT_APPLICABLE_NO_PERSISTENCE_API: у этой памяти нет открытого способа сохранить или загрузить состояние, поэтому проверка восстановления в другом процессе и проверка «контрольная точка сохранена ПОСЛЕ обновления» в этом опыте неприменимы и не выдаются за выполненные"
                : "открытые члены сохранения найдены: проверку восстановления нужно назначать отдельно"
        };
    }

    // The comparison of the prediction recorded in advance with the fact.
    private static Dictionary<string, object> PredictionVersusActual(
        List<ReadOutcome> a, List<ReadOutcome> b, List<ReadOutcome> c,
        List<ReadOutcome> aPerm, List<ReadOutcome> bPerm)
    {
        // The fact over the pair p1/p2 in every arm.
        int Correct(List<ReadOutcome> reads, params string[] ids) => reads.Count(r => ids.Contains(r.CaseId) && r.StepsCorrect);

        // Whether the answers of arm C turned over relative to arm B on p1 and p2.
        var flipped = new[] { "p1", "p2" }.All(id =>
            !string.Equals(b.First(r => r.CaseId == id).AnswerRoute, c.First(r => r.CaseId == id).AnswerRoute, StringComparison.Ordinal));

        return new Dictionary<string, object>
        {
            ["a_p1_p2_predicted"] = "1 из 2",
            ["a_p1_p2_actual"] = $"{Correct(a, "p1", "p2")} из 2",
            ["a_h1_h2_predicted"] = "1 из 2",
            ["a_h1_h2_actual"] = $"{Correct(a, "h1", "h2")} из 2",
            ["b_p1_p2_predicted"] = "улучшение не обещалось",
            ["b_p1_p2_actual"] = $"{Correct(b, "p1", "p2")} из 2",
            ["b_h1_h2_predicted"] = "ожидалось различение",
            ["b_h1_h2_actual"] = $"{Correct(b, "h1", "h2")} из 2",
            ["c_flip_predicted"] = "ответы на p1/p2 должны перевернуться",
            ["c_flip_actual"] = flipped,
            ["permutation_predicted"] = "в A ответ может измениться, в B должен остаться прежним",
            ["permutation_actual_a_changed"] = a.Count(l => !string.Equals(l.AnswerRoute, aPerm.First(r => r.CaseId == l.CaseId).AnswerRoute, StringComparison.Ordinal)),
            ["permutation_actual_b_changed"] = b.Count(l => !string.Equals(l.AnswerRoute, bPerm.First(r => r.CaseId == l.CaseId).AnswerRoute, StringComparison.Ordinal))
        };
    }

    // The obligatory check of the sensitivity to the labels of the lessons: the answers of arm C
    // must differ from the answers of arm B on both changed rows p1 and p2.
    // This check looks at the actual answer and not at the name of the arm.
    private static bool LabelSensitivityHolds(List<ReadOutcome> armB, List<ReadOutcome> armC)
    {
        // Both changed rows must give another answer, otherwise the sensitivity is not proven.
        foreach (var id in new[] { "p1", "p2" })
        {
            var left = armB.FirstOrDefault(r => r.CaseId == id);
            var right = armC.FirstOrDefault(r => r.CaseId == id);

            // The absence of either of the two records means an unclosed check and not a success.
            if (left is null || right is null) return false;

            // A match of the answers means that the changed lessons affected nothing.
            if (string.Equals(left.AnswerRoute, right.AnswerRoute, StringComparison.Ordinal)) return false;
        }
        return true;
    }

    // The distinguishing negative control assigned by the strengthening of the card: the answer
    // of arm C is replaced by the answer of arm B, and the unchanged obligatory check
    // of sensitivity must reject such a replacement. The ground of the control
    // is an already honest package that passed and not one that refused.
    private static Dictionary<string, object> CSubstitutedByBControl(List<ReadOutcome> armB, List<ReadOutcome> armC)
    {
        // The honest package is checked first: it must pass, otherwise there is nothing to build the control on.
        var honestHolds = LabelSensitivityHolds(armB, armC);

        // The replacement: the records of arm C are replaced by the records of arm B with the former names of the rows.
        var substituted = armB.Where(r => r.CaseId == "p1" || r.CaseId == "p2")
            .Select(r => r with { Arm = "C-substituted-by-B" })
            .ToList();

        // The same unchanged check is applied to the replaced package.
        var substitutedHolds = LabelSensitivityHolds(armB, substituted);

        return new Dictionary<string, object>
        {
            ["what"] = "ответ плеча C подменён ответом плеча B при прежних именах строк; проверка чувствительности к меткам не изменена",
            ["base_packet_is_honest_and_passed"] = honestHolds,
            ["honest_packet_passes_check"] = honestHolds,
            ["substituted_packet_passes_check"] = substitutedHolds,
            ["substituted_packet_must_be_rejected"] = !substitutedHolds,
            ["control_passed"] = honestHolds && !substitutedHolds,
            ["model_calls_during_control"] = 0,
            ["why_this_matters"] = "без этого контроля проверка чувствительности могла бы проходить от самого факта наличия третьего плеча, а не от фактического различия ответов"
        };
    }

    // The common summary: every obligatory check enters here, and any value
    // "no", "absent" or "unknown" spoils the final verdict of the run.
    // The table of readings is not a summary and does not replace it.
    private static Dictionary<string, object> BuildFinalizer(
        bool budgetExact,
        bool nodeCallsNotPadded,
        bool allPassportFitsTrained,
        List<ReadOutcome> armA,
        List<ReadOutcome> armB,
        List<ReadOutcome> armC,
        List<GraphOutcome> graphs,
        bool corruptedReceiptControlPassed,
        bool cSubstitutionControlPassed,
        bool permutationControlExecuted)
    {
        // A full ordered answer must be present at every call:
        // two steps, both of the known names of nodes, without an empty output.
        var allReads = armA.Concat(armB).Concat(armC).ToList();
        var payloadComplete = allReads.All(r => r.AnswerSteps is { Length: 2 }
                                                && r.AnswerSteps.All(s => NodeNames.Contains(s))
                                                && r.Error is null);

        // Real edges and a journal of the execution of the nodes must be present at
        // every graph. The correctness of the order is not required here: it is a measured
        // result and not a condition of the fitness of the run.
        var traceComplete = graphs.All(g => g.Edges.Length >= 1 && g.Journal.Length == 2 && g.NodeCalls == 2 && !g.HasCycle);

        // The sensitivity to the changed labels of the lessons.
        var labelSensitivity = LabelSensitivityHolds(armB, armC);

        // Every obligatory check is named by a separate line of the summary.
        var mandatory = new Dictionary<string, object>
        {
            ["budget_exact"] = budgetExact,
            ["node_calls_not_padded"] = nodeCallsNotPadded,
            ["all_passport_fits_trained"] = allPassportFitsTrained,
            ["full_ordered_payload_present_for_every_read"] = payloadComplete,
            ["real_edges_and_node_trace_present_for_every_graph"] = traceComplete,
            ["label_sensitive_c_holds"] = labelSensitivity,
            ["corrupted_receipt_control_passed"] = corruptedReceiptControlPassed,
            ["c_substituted_by_b_control_passed"] = cSubstitutionControlPassed,
            ["order_permutation_control_executed"] = permutationControlExecuted
        };

        // Any "no" among the obligatory lines gets into the common verdict.
        var failed = mandatory.Where(kv => kv.Value is bool flag && !flag).Select(kv => kv.Key).ToArray();

        return new Dictionary<string, object>
        {
            ["check_name"] = "ORDER-LEARNER-CONSUMER-AND-FINALIZER",
            ["mandatory_outcomes"] = mandatory,
            ["failed_mandatory_outcomes"] = failed,
            ["mandatory_count"] = mandatory.Count,
            ["failed_count"] = failed.Length,
            ["verdict"] = failed.Length == 0 ? "ALL_MANDATORY_OUTCOMES_TRUE" : "MANDATORY_OUTCOME_FAILED",
            ["note"] = "возврат шага памятью, его исполнение графом и принятие результата имеют разных потребителей, и все три входят в этот общий свод"
        };
    }

    // The search for a row of the panel by its name among the training and the examination rows.
    private static PanelRow Find(string id)
        => TrainRows.Concat(ExamRows).First(r => string.Equals(r.Id, id, StringComparison.Ordinal));

    // A rounding to four digits; a non-numeric value does not get into the journal.
    private static object Round(double value)
        => double.IsNaN(value) || double.IsInfinity(value) ? null : Math.Round(value, 4);

    // A single record of evidence: UTF-8 without a byte order mark, only LF
    // line feeds, trailing spaces are removed at the writing in the source.
    private static void WriteJson(string path, object value)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        var json = JsonSerializer.Serialize(value, options);
        var normalized = json.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText(path, body, new UTF8Encoding(false));
    }
}
