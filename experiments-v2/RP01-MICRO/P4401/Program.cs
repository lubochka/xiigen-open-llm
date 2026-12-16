// The host of experiment P44-PRIMARY-01, subcase P44.1, check profile D07
// "The choice of the intent and the route".
//
// The question in one sentence: will the choice of a formatting template become more accurate
// if only those features of the answer are taken into account at the comparison that occur at all
// in the library of templates, and foreign marks are dropped.
//
// The main trap is laid by the card itself: the library contains two
// templates of one and the same two elements in a different order. The measure of similarity
// of sets does not distinguish the order in principle, so A TIE is expected.
//
// The generation of C# code is NOT claimed by this experiment: the set is an orchestration one.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;

namespace P4401Experiment;

// One row of the training set U-OR: the input, the route and the actual steps.
internal sealed record UOrRow(string Id, string Input, string Route, string[] Steps);

// One template of the experimental orchestration library.
internal sealed record OrchestrationTemplate(string Id, string[] Predicates, string HumanOrder);

internal static class Program
{
    // The root of the repository: all product paths are counted from it.
    private const string Repository = "C:/Projects/llm_mvp_core";

    // The directory of the results of this single attempt.
    private const string ResultRoot = Repository + "/experiments-v2/RP01-MICRO/P4401/results/attempt-0001";

    // The fingerprints of the product files at the moment of the FIRST reading by the performer.
    // The same comparison is performed by the launcher before the build and once more here,
    // in the workflow, before the first call of the mechanism.
    private static readonly (string Path, string Sha256)[] ProductPins =
    [
        ("21.AgentInfrastructure/Logical/KnnLogicalUnit.cs", "4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093"),
        ("06.VectorSearch/HnswIndex.cs", "ba13cfd8ac6cba051bd24ecac560d144eb6d1842084bc69a6f9fb0d59272a790"),
        ("01.Tokenizer/BpeTokenizer.cs", "1d5dd808bf8dbaa930b78cea538dbc707f072cbe2f6409907dfdd3f3618b122b"),
        ("00.Core/LogicalContracts.cs", "6c8b7ffa76b32fecaa79c6cbff6c78536447b9696d02a9e32b01859ced948eba"),
        ("35.ExperimentsV2/Experiments/E23Beautifier.cs", "da18be779b5c2a31f7e97da56a8290b5e0b842b6fe560b58ad4e6b7f5912679f"),
        ("35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs", "ebee32d935362bf07f946122443294af8422d4b060e959f3ce71c1040a05d533"),
        ("12.SemanticCompiler/Compression/LogicExtractor.cs", "3b52f52a38c017afd5af69f5d04e1ab35b272471886731aeab7c9e6c95f41bff")
    ];

    // The settings of writing JSON: readable indentation and unescaped Cyrillic.
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── The assigned set U-OR, verbatim from document 35 ──────────────────────
    // Eight lessons; the route and the actual steps are taken from the table of the set.
    private static readonly UOrRow[] Train =
    [
        new("u1", "review code then implement change",  "review-first", ["review", "implement"]),
        new("u2", "inspect code then implement change", "review-first", ["review", "implement"]),
        new("u3", "review module before editing it",    "review-first", ["review", "implement"]),
        new("u4", "inspect module before editing it",   "review-first", ["review", "implement"]),
        new("u5", "implement change then review code",  "build-first",  ["implement", "review"]),
        new("u6", "implement change then inspect code", "build-first",  ["implement", "review"]),
        new("u7", "edit module before reviewing it",    "build-first",  ["implement", "review"]),
        new("u8", "edit module before inspecting it",   "build-first",  ["implement", "review"])
    ];

    // Four examination rows of the same set; they were not presented to the learner.
    private static readonly UOrRow[] Exam =
    [
        new("e1", "review code before implementing change",   "review-first", ["review", "implement"]),
        new("e2", "inspect code before implementing change",  "review-first", ["review", "implement"]),
        new("e3", "implement change before reviewing code",   "build-first",  ["implement", "review"]),
        new("e4", "implement change before inspecting code",  "build-first",  ["implement", "review"])
    ];

    // The learned set of features for every route is a local refinement
    // of card P44 (line 9), it has priority over the column steps of set 35.
    private const string ReviewFirstPredicateSet = "VALIDATE_CHECK,NULL_LITERAL,RETURN";
    private const string BuildFirstPredicateSet = "ASSIGN_OP,RETURN";

    // The constant domain label of the feature: it is the same for all lessons and all
    // requests, carries no reference, so it has nothing to distinguish the routes by.
    private static readonly string[] ConstantPredicateTag = ["ORCHESTRATION_STEP_ORDER"];

    // ── The experimental orchestration library of templates ────────────────
    // Exactly the one assigned by the card: two templates of one and the same two
    // elements in a different order. The order in the library is T1, then T2.
    private static readonly OrchestrationTemplate[] Library =
    [
        new("T1", ["REVIEW", "IMPLEMENT"], "сначала проверить, потом сделать"),
        new("T2", ["IMPLEMENT", "REVIEW"], "сначала сделать, потом проверить")
    ];

    // The vocabulary of the library: all features that occur in at least one template.
    // This is a narrow copy of the product device of E23Beautifier.cs, lines 91-92.
    private static readonly HashSet<string> LibraryVocabulary =
        new(Library.SelectMany(t => t.Predicates), StringComparer.Ordinal);

    // The foreign features of an answer: they are added in BOTH arms identically.
    private static readonly string[] NoiseFeatures = ["LOG", "TRACE", "AUDIT"];

    // ── The counters of the budget: the protection from an empty run reads exactly them ─────────
    private static int _coldObservations;        // the observations of the absence of a trained unit
    private static int _emptyTrainProbes;        // the real calls of Train with an empty set
    private static int _trainBatches;            // the fits of the memory
    private static int _lessonsPresented;        // the presented lessons
    private static int _trainControlCalls;       // the calls of the memory on the training rows
    private static int _examCalls;               // the calls of the memory on the exam
    private static int _libraryLookups;          // the calls of the library of templates
    private static int _jaccardComparisons;      // the comparisons "input against template"

    private static int Main()
    {
        // The output of the console is in UTF-8, otherwise the Russian text in the journal of the run will be spoiled.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* the stream is redirected */ }

        // The directory of the result is created before the first writing.
        Directory.CreateDirectory(ResultRoot);

        // ── Step 1. The comparison of the product snapshot in the workflow ─────────────
        // A result about code that no longer exists is unusable, so the fingerprints
        // are rechecked here once more, before the first call of the mechanism.
        var pinRows = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in ProductPins)
        {
            // The actual fingerprint of the file on the disk right now.
            var actual = Sha256OfFile(Path.Combine(Repository, relative));
            // The match with the first reading of the performer.
            var same = string.Equals(actual, expected, StringComparison.Ordinal);
            // A mismatch of at least one file stops the experiment.
            if (!same) allPinsMatch = false;
            pinRows.Add(new
            {
                путь = relative,
                отпечаток_сейчас = actual,
                отпечаток_при_первом_чтении = expected,
                совпал = same
            });
        }
        // The result of the repeated comparison is saved in a separate raw file.
        WriteJson("product-source-reconciliation-runtime.json", new
        {
            когда = "в рабочем процессе, до первого обращения к механизму",
            зачем = "в репозитории параллельно работает второй исполнитель; результат про исчезнувший код непригоден",
            все_файлы_совпали = allPinsMatch,
            файлы = pinRows
        });
        // If a product source changed, we make not a single call.
        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; обращений к механизму 0");
            return 8;
        }

        // ── Step 2. The cold panel: a trained unit does not exist yet ──────
        // The product constructor is private, there is nothing to create an empty model with. This
        // is checked by a real call and not asserted in words.
        var emptyAttempt = KnnLogicalUnit<string, string>.Train(
            "p4401-u-or-predicate-set-unit",
            "orchestration-step-predicate-reader",
            "orchestration",
            Array.Empty<LogicalKnnTrainingExample<string, string>>(),
            text => text,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.0);
        // The counter of a real probe of the infrastructure: it is above the budget.
        _emptyTrainProbes++;
        // The exact refusal code of the product is kept verbatim.
        var coldRefusalCode = emptyAttempt.IsSuccess ? "НЕОЖИДАННЫЙ_УСПЕХ" : emptyAttempt.ErrorCode;

        // Four cold observations, one for every examination row.
        var coldRows = new List<object>();
        foreach (var row in Exam)
        {
            // There is no trained instance, there is no prediction, there is no training error.
            _coldObservations++;
            coldRows.Add(new
            {
                строка = row.Id,
                вход = row.Input,
                наблюдение = "NO_TRAINED_UNIT",
                чем_доказано = $"KnnLogicalUnit.Train(пустой набор) вернул отказ {coldRefusalCode}",
                это_предсказание_модели = false
            });
        }

        // ── Step 3. Real training: eight lessons by one fit ─────────
        // Every lesson carries non-empty features, domain labels and references to
        // evidence: yesterday's edit of the memory rejects incomplete rows.
        var lessons = Train.Select(row => new LogicalKnnTrainingExample<string, string>(
            row.Id,
            row.Input,
            row.Route == "review-first" ? ReviewFirstPredicateSet : BuildFirstPredicateSet,
            ConstantPredicateTag,
            ["orchestration"],
            [$"U-OR/{row.Id}"])).ToArray();

        // The measurement of the cost of training: the time and the allocated memory of the thread.
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, string>.Train(
            "p4401-u-or-predicate-set-unit",
            "orchestration-step-predicate-reader",
            "orchestration",
            lessons,
            text => text,
            vectorDimensions: 64,
            k: 1,
            confidenceFloor: 0.0);
        trainWatch.Stop();
        var allocAfter = GC.GetAllocatedBytesForCurrentThread();
        // One fit of the memory, eight presented lessons.
        _trainBatches++;
        _lessonsPresented += lessons.Length;
        // A refusal of the training stops the experiment: there is nothing to continue with.
        if (!trained.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: обучение отказано: {trained.ErrorCode} {trained.ErrorMessage}");
            return 6;
        }
        // Further on the unit is used ONLY through the ordinary contract of the consumer.
        ILogicalUnit<string, string> consumer = trained.Value!;
        var manifest = trained.Value!.Manifest;

        // ── Step 4. A repetition of the formulas of the product, only for an explanation ───────
        // The construction of a vector and the stable hash are private in the product, so
        // the distances to all eight remembered rows are computed here by the same
        // formula and are compared below with the actual answer of the product.
        var explainTokenizer = new BpeTokenizer();
        var explainCorpus = string.Join(Environment.NewLine, Train.Select(r => r.Input));
        explainTokenizer.Train(explainCorpus, vocabSize: 320);
        var explainVectors = Train
            .Select(r => Vectorize(explainTokenizer, r.Input, ConstantPredicateTag, 64))
            .ToArray();

        // ── Step 5. The controls on the training rows: eight calls ───────────
        var unitCallRows = new List<object>();
        var explainNeighbourMatches = 0;   // the explanation matched by the chosen neighbour
        var explainScoreMatches = 0;       // the explanation matched by the measure of proximity
        var explainTotal = 0;              // the total number of comparisons of the explanation
        var controlCorrect = 0;            // the right answers on the training panel
        var controlExactReturn = 0;        // of them exact returns of the same row
        var distinctAnswers = new HashSet<string>(StringComparer.Ordinal); // the different answers of the mechanism

        foreach (var row in Train)
        {
            // The ordinary consumer: the same contract as in any call of a unit.
            var answer = Ask(consumer, row.Input, $"control-{row.Id}");
            _trainControlCalls++;
            distinctAnswers.Add(answer.Output);
            // The reference route of this row is known to us but is not passed to the mechanism.
            var goldSet = row.Route == "review-first" ? ReviewFirstPredicateSet : BuildFirstPredicateSet;
            var correct = string.Equals(answer.Output, goldSet, StringComparison.Ordinal);
            if (correct) controlCorrect++;
            // The chosen neighbour is visible in the first element of the references to evidence.
            var chosen = answer.EvidenceIds.Length > 0 ? answer.EvidenceIds[0] : "НЕТ";
            // An exact return is when EXACTLY the very same row gave the answer.
            var exactReturn = string.Equals(chosen, row.Id, StringComparison.Ordinal);
            if (exactReturn) controlExactReturn++;
            // The explanation: the repeated formula and its comparison with the answer of the product.
            var explanation = Explain(explainTokenizer, explainVectors, row.Input);
            explainTotal++;
            if (string.Equals(explanation.BestId, chosen, StringComparison.Ordinal)) explainNeighbourMatches++;
            if (Math.Abs(Math.Round(explanation.BestScore, 4) - answer.Confidence) <= 0.001) explainScoreMatches++;

            unitCallRows.Add(new
            {
                этап = "контроль на обучающей строке",
                строка = row.Id,
                вход = row.Input,
                эталон_передан_механизму = false,
                ответ_механизма = answer.Output,
                эталонный_набор = goldSet,
                верно = correct,
                выбранный_сосед = chosen,
                точный_возврат_той_же_строки = exactReturn,
                мера_близости_продукта = answer.Confidence,
                предупреждения = answer.Warnings,
                объяснение_выбранный_сосед = explanation.BestId,
                объяснение_мера_близости = Math.Round(explanation.BestScore, 4),
                объяснение_совпало_по_соседу = string.Equals(explanation.BestId, chosen, StringComparison.Ordinal),
                объяснение_все_близости = explanation.All
            });
        }

        // ── Step 6. The exam: four calls common to both arms ───────────
        var examAnswers = new List<(UOrRow Row, string Output, string Chosen, double Confidence)>();
        var examRouteCorrect = 0;
        foreach (var row in Exam)
        {
            // The same ordinary consumer, the same trained state.
            var answer = Ask(consumer, row.Input, $"exam-{row.Id}");
            _examCalls++;
            distinctAnswers.Add(answer.Output);
            var goldSet = row.Route == "review-first" ? ReviewFirstPredicateSet : BuildFirstPredicateSet;
            var correct = string.Equals(answer.Output, goldSet, StringComparison.Ordinal);
            if (correct) examRouteCorrect++;
            var chosen = answer.EvidenceIds.Length > 0 ? answer.EvidenceIds[0] : "НЕТ";
            // The same explanation and the same obligatory comparison with the answer of the product.
            var explanation = Explain(explainTokenizer, explainVectors, row.Input);
            explainTotal++;
            if (string.Equals(explanation.BestId, chosen, StringComparison.Ordinal)) explainNeighbourMatches++;
            if (Math.Abs(Math.Round(explanation.BestScore, 4) - answer.Confidence) <= 0.001) explainScoreMatches++;

            examAnswers.Add((row, answer.Output, chosen, answer.Confidence));
            unitCallRows.Add(new
            {
                этап = "экзамен",
                строка = row.Id,
                вход = row.Input,
                эталон_передан_механизму = false,
                ответ_механизма = answer.Output,
                эталонный_набор = goldSet,
                верно = correct,
                выбранный_сосед = chosen,
                точный_возврат_той_же_строки = false,
                мера_близости_продукта = answer.Confidence,
                предупреждения = answer.Warnings,
                объяснение_выбранный_сосед = explanation.BestId,
                объяснение_мера_близости = Math.Round(explanation.BestScore, 4),
                объяснение_совпало_по_соседу = string.Equals(explanation.BestId, chosen, StringComparison.Ordinal),
                объяснение_все_близости = explanation.All
            });
        }

        // ── Step 7. Two arms of choosing a template on one and the same answers ────────
        var lookupRows = new List<object>();
        var armACorrect = 0;
        var armBCorrect = 0;
        var tiesA = 0;
        var tiesB = 0;
        var orderWrongA = 0;
        var orderWrongB = 0;

        foreach (var arm in new[] { "A", "B" })
        {
            foreach (var (row, output, chosen, confidence) in examAnswers)
            {
                // The route is derived FROM THE ANSWER of the mechanism, the reference does not get here.
                var route = output == ReviewFirstPredicateSet ? "review-first"
                          : output == BuildFirstPredicateSet ? "build-first"
                          : "НЕИЗВЕСТНЫЙ";
                // The actual steps of this route by the set U-OR.
                var steps = route == "review-first" ? new[] { "review", "implement" }
                          : route == "build-first" ? new[] { "implement", "review" }
                          : Array.Empty<string>();
                // The adapter: the steps turn into names of predicates, the order is preserved.
                var features = steps.Select(ToPredicateName).Concat(NoiseFeatures).ToArray();
                // The only difference of the arms: what is used for the comparison.
                var compared = arm == "A"
                    ? features
                    : features.Where(p => LibraryVocabulary.Contains(p)).Distinct(StringComparer.Ordinal).ToArray();

                // One call of the library: the measure of similarity with every template.
                var pick = PickTemplate(compared);
                // The reference template of the row: the order "check before done".
                var goldTemplate = row.Route == "review-first" ? "T1" : "T2";
                var correct = pick.SelectedId == goldTemplate;
                if (arm == "A" && correct) armACorrect++;
                if (arm == "B" && correct) armBCorrect++;
                if (arm == "A" && pick.IsTie) tiesA++;
                if (arm == "B" && pick.IsTie) tiesB++;
                // The order in the output: it is there but it is not chosen by the measure of similarity.
                var selectedOrder = Library.First(t => t.Id == pick.SelectedId);
                var orderWrong = pick.SelectedId != goldTemplate;
                if (arm == "A" && orderWrong) orderWrongA++;
                if (arm == "B" && orderWrong) orderWrongB++;

                lookupRows.Add(new
                {
                    плечо = arm,
                    что_значит_плечо = arm == "A" ? "в сравнении участвуют все признаки входа"
                                                  : "в сравнении участвует только пересечение со словарём библиотеки",
                    строка = row.Id,
                    вход = row.Input,
                    ответ_механизма = output,
                    выбранный_сосед_памяти = chosen,
                    мера_близости_памяти = confidence,
                    выведенный_маршрут = route,
                    фактические_шаги = steps,
                    признаки_входа_все = features,
                    признаки_в_сравнении = compared,
                    отброшено_посторонних = features.Length - compared.Length,
                    сходство_с_T1 = Math.Round(pick.SimilarityT1, 6),
                    сходство_с_T2 = Math.Round(pick.SimilarityT2, 6),
                    расстояние_до_T1 = Math.Round(pick.DistanceT1, 6),
                    расстояние_до_T2 = Math.Round(pick.DistanceT2, 6),
                    меры_равны = pick.IsTie,
                    выбранный_шаблон = pick.SelectedId,
                    порядок_выбранного_шаблона = selectedOrder.Predicates,
                    порядок_по_человечески = selectedOrder.HumanOrder,
                    эталонный_шаблон = goldTemplate,
                    верно = correct,
                    чем_разрешён_выбор = pick.IsTie
                        ? "ничья: устойчивая сортировка оставила первым шаблон, записанный в библиотеке раньше"
                        : "мера сходства различила шаблоны",
                    эталон_передан_механизму = false
                });
            }
        }

        // ── Step 8. Two assigned readings after removing the feature "do" ──
        var removalRows = new List<object>();
        var removalTies = 0;
        foreach (var arm in new[] { "A", "B" })
        {
            // We take the canonical set of features of the route build-first and remove
            // IMPLEMENT from it. From review-first the same set comes out.
            var baseFeatures = new[] { "IMPLEMENT", "REVIEW" }.Concat(NoiseFeatures).ToArray();
            var reduced = baseFeatures.Where(p => p != "IMPLEMENT").ToArray();
            var compared = arm == "A"
                ? reduced
                : reduced.Where(p => LibraryVocabulary.Contains(p)).Distinct(StringComparer.Ordinal).ToArray();
            // For the comparison "before the removal" we take the same branch without removing the feature.
            var comparedBefore = arm == "A"
                ? baseFeatures
                : baseFeatures.Where(p => LibraryVocabulary.Contains(p)).Distinct(StringComparer.Ordinal).ToArray();
            // The numbers "before" are computed without calling the library: this is the same formula.
            var before = Measure(comparedBefore);
            // And this is the call of the library assigned by the card.
            var pick = PickTemplate(compared);
            // A tie here too means that the measure does not distinguish these two templates.
            if (pick.IsTie) removalTies++;

            removalRows.Add(new
            {
                плечо = arm,
                признаки_до_удаления = comparedBefore,
                признаки_после_удаления = compared,
                сходство_до_удаления_T1 = Math.Round(before.SimilarityT1, 6),
                сходство_до_удаления_T2 = Math.Round(before.SimilarityT2, 6),
                сходство_после_удаления_T1 = Math.Round(pick.SimilarityT1, 6),
                сходство_после_удаления_T2 = Math.Round(pick.SimilarityT2, 6),
                меры_равны_после_удаления = pick.IsTie,
                выбранный_шаблон_после_удаления = pick.SelectedId,
                выбор_изменился = pick.SelectedId != "T1",
                что_изменилось = "мера сходства упала, но выбор шаблона не изменился: множества остались неразличимы"
            });
        }

        // ── Step 9. The evidence from the real product library ────────
        // The vocabulary of features of the real library E23 is read directly from the product:
        // this proves that dropping foreign features is a native device.
        var productTemplates = ExperimentsV2.BeautifierTemplateLibrary.All;
        var productVocabulary = productTemplates.SelectMany(t => t.Predicates).Distinct().OrderBy(x => x).ToArray();
        // The check: whether the real library has pairs of templates of one stack with
        // the same SET of features, that is, indistinguishable by this measure.
        var productIdenticalPairs = new List<object>();
        for (var i = 0; i < productTemplates.Count; i++)
        {
            for (var j = i + 1; j < productTemplates.Count; j++)
            {
                var left = new HashSet<int>(productTemplates[i].Predicates);
                var right = new HashSet<int>(productTemplates[j].Predicates);
                // Indistinguishability means the equality of the sets with one stack.
                if (left.SetEquals(right) && productTemplates[i].Stack == productTemplates[j].Stack)
                {
                    productIdenticalPairs.Add(new
                    {
                        первый = productTemplates[i].Description,
                        второй = productTemplates[j].Description,
                        стек = productTemplates[i].Stack,
                        признаки = productTemplates[i].Predicates
                    });
                }
            }
        }

        // ── Step 10. The limit of a constant answer ────────────────────────────────
        // The examination panel: two references T1 and two references T2.
        var goldTemplates = Exam.Select(r => r.Route == "review-first" ? "T1" : "T2").ToArray();
        var constantTemplateLimit = goldTemplates.GroupBy(x => x).Max(g => g.Count());
        // The same measure for the own answer of the memory: two routes with two rows each.
        var goldRoutes = Exam.Select(r => r.Route).ToArray();
        var constantRouteLimit = goldRoutes.GroupBy(x => x).Max(g => g.Count());
        // And for the training panel.
        var goldTrainRoutes = Train.Select(r => r.Route).ToArray();
        var constantTrainLimit = goldTrainRoutes.GroupBy(x => x).Max(g => g.Count());

        // ── Step 11. The protection from an empty run ────────────────────────────────
        // The expected numbers are assigned by the card; a divergence or a zero gives code 9.
        var expectedCounters = new (string Name, int Actual, int Expected)[]
        {
            ("холодных наблюдений", _coldObservations, 4),
            ("подгонок памяти", _trainBatches, 1),
            ("предъявленных уроков", _lessonsPresented, 8),
            ("контролей на обучающих строках", _trainControlCalls, 8),
            ("экзаменационных обращений", _examCalls, 4),
            ("обращений к библиотеке шаблонов", _libraryLookups, 10),
            ("сравнений вход-против-шаблона", _jaccardComparisons, 20),
            ("сверок объяснения с ответом продукта", explainTotal, 12)
        };
        var guardRows = expectedCounters.Select(e => new
        {
            счётчик = e.Name,
            фактически = e.Actual,
            ожидалось = e.Expected,
            совпало = e.Actual == e.Expected,
            не_ноль = e.Actual > 0
        }).ToList();
        var guardPassed = expectedCounters.All(e => e.Actual == e.Expected && e.Actual > 0);

        // ── Step 12. The raw evidence ──────────────────────────────────────
        var process = Process.GetCurrentProcess();

        WriteJson("before.json", new
        {
            состояние_до_обучения = new
            {
                обученный_экземпляр_существует = false,
                как_доказано = $"KnnLogicalUnit<string,string>.Train с пустым набором вернул отказ {coldRefusalCode}; продуктовый конструктор закрыт, пустую модель создать нечем",
                это_наблюдение_инфраструктуры_а_не_предсказание = true,
                холодных_наблюдений = _coldObservations,
                строки = coldRows
            },
            набор = new
            {
                обучающих_строк = Train.Length,
                экзаменационных_строк = Exam.Length,
                маршрутов = 2,
                источник = "документ 35, раздел U-OR; выученный набор признаков — локальное уточнение карточки P44, строка 9",
                эталон_в_обучении_это_метка_урока = true,
                эталон_при_оценке_не_передавался = true
            },
            библиотека_шаблонов = new
            {
                шаблонов = Library.Length,
                состав = Library.Select(t => new { опознаватель = t.Id, порядок = t.Predicates, по_человечески = t.HumanOrder }),
                словарь = LibraryVocabulary.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                множества_двух_шаблонов_равны = new HashSet<string>(Library[0].Predicates, StringComparer.Ordinal)
                    .SetEquals(Library[1].Predicates),
                почему_это_важно = "мера сходства множеств порядок не различает; это намеренный контроль ограничений критерия"
            }
        });

        WriteJson("after.json", new
        {
            состояние_после_обучения = new
            {
                запомненных_строк = manifest.TrainingExampleCount,
                размерность_вектора = manifest.VectorDimensions,
                соседей = manifest.K,
                порог_уверенности = manifest.ConfidenceFloor,
                словарь_разборщика = manifest.TokenizerKind,
                указатель_векторов = manifest.VectorIndexKind,
                время_обучения_мс = manifest.TrainingTimeMs,
                выделено_байт_при_обучении = manifest.ManagedAllocationBytes,
                отпечаток_переданного_в_обучение = Sha256OfText(string.Join("\n", lessons.Select(l =>
                    $"{l.ExampleId}|{l.Input}|{l.Output}|{string.Join(",", l.PredicateIds)}|{string.Join(",", l.DomainTags)}|{string.Join(",", l.EvidenceIds)}"))),
                как_снят = "закрытые поля памяти не читались: отпечаток снят с того, что передано в Train"
            },
            доказательство_что_состояние_участвует_в_ответе = new
            {
                до_обучения_обученного_экземпляра_не_было = true,
                после_обучения_ответов_получено = _trainControlCalls + _examCalls,
                разных_ответов_механизма = distinctAnswers.Count,
                какие_именно_ответы = distinctAnswers.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                точных_возвратов_на_обучающей_панели = $"{controlExactReturn} из {Train.Length}",
                верных_ответов_на_обучающей_панели = $"{controlCorrect} из {Train.Length}",
                верных_маршрутов_на_экзамене = $"{examRouteCorrect} из {Exam.Length}"
            },
            выбор_шаблона = new
            {
                плечо_A_верных = $"{armACorrect} из {Exam.Length}",
                плечо_B_верных = $"{armBCorrect} из {Exam.Length}",
                приобретение = armBCorrect - armACorrect
            }
        });

        WriteJson("arms.json", new
        {
            обращения_к_обучаемой_единице = unitCallRows,
            обращения_к_библиотеке_шаблонов = lookupRows,
            два_чтения_после_удаления_признака_сделать = removalRows
        });

        WriteJson("metrics.json", new
        {
            опыт = "P44-PRIMARY-01",
            подслучай = "P44.1",
            профиль_проверки = "D07 «Выбор намерения и маршрута»; назначен архитектором родительской сессии",
            заголовок_вывода = $"выбор шаблона: плечо A {armACorrect} из {Exam.Length}, плечо B {armBCorrect} из {Exam.Length}; приобретение {armBCorrect - armACorrect}",
            что_это_поле_не_значит = "это не порождение кода на C#: набор оркестрационный, его элементы — «проверить» и «сделать»",
            главный_показатель = new
            {
                имя = "доля верно выбранных шаблонов на четырёх экзаменационных строках",
                плечо_A_все_признаки = $"{armACorrect}/{Exam.Length}",
                плечо_B_только_словарь_библиотеки = $"{armBCorrect}/{Exam.Length}",
                разница_B_минус_A = armBCorrect - armACorrect
            },
            неразличимость_двух_шаблонов = new
            {
                множества_равны = new HashSet<string>(Library[0].Predicates, StringComparer.Ordinal).SetEquals(Library[1].Predicates),
                обращений_где_меры_совпали = tiesA + tiesB + removalTies,
                обращений_всего = _libraryLookups,
                ничьих_в_плече_A = tiesA,
                ничьих_в_плече_B = tiesB,
                чем_разрешается_ничья = "устойчивая сортировка OrderBy оставляет первым шаблон, записанный в библиотеке раньше: это T1"
            },
            собственный_ответ_обучаемой_единицы = new
            {
                экзамен_верных = $"{examRouteCorrect}/{Exam.Length}",
                обучающая_панель_верных = $"{controlCorrect}/{Train.Length}",
                обучающая_панель_точных_возвратов = $"{controlExactReturn}/{Train.Length}"
            },
            предел_постоянного_ответа = new
            {
                экзамен_выбор_шаблона_предел = $"{constantTemplateLimit}/{Exam.Length}",
                плечо_A_превысило = armACorrect > constantTemplateLimit,
                плечо_B_превысило = armBCorrect > constantTemplateLimit,
                экзамен_маршрут_предел = $"{constantRouteLimit}/{Exam.Length}",
                маршрут_превысил = examRouteCorrect > constantRouteLimit,
                обучающая_панель_предел = $"{constantTrainLimit}/{Train.Length}",
                обучающая_панель_превысила = controlCorrect > constantTrainLimit,
                как_считан = "перебором постоянных меток по фактическому составу каждой панели"
            },
            сверка_объяснения_с_ответом_продукта = new
            {
                сверок_всего = explainTotal,
                совпало_по_выбранному_соседу = explainNeighbourMatches,
                совпало_по_мере_близости = explainScoreMatches,
                расхождений_по_соседу = explainTotal - explainNeighbourMatches,
                расхождений_по_мере = explainTotal - explainScoreMatches,
                оговорка = "повторённая формула служит только объяснением; ни один показатель опыта из неё не взят"
            },
            настоящая_продуктовая_библиотека_E23 = new
            {
                шаблонов = productTemplates.Count,
                словарь_признаков = productVocabulary,
                размер_словаря = productVocabulary.Length,
                пар_шаблонов_одного_стека_с_равными_множествами = productIdenticalPairs.Count,
                пары = productIdenticalPairs,
                зачем_прочитано = "доказать, что отбрасывание признаков вне словаря библиотеки — родной приём продукта E23Beautifier.cs, строки 88-108, а не выдумка опыта"
            },
            бюджет = new
            {
                уроков_назначено = 8,
                уроков_фактически = _lessonsPresented,
                обращений_к_единице_назначено = 16,
                обращений_к_единице_фактически = _coldObservations + _trainControlCalls + _examCalls,
                из_них_холодных = _coldObservations,
                из_них_контролей = _trainControlCalls,
                из_них_экзаменационных = _examCalls,
                обращений_к_библиотеке_назначено = 10,
                обращений_к_библиотеке_фактически = _libraryLookups
            },
            сверхбюджетные_обязательные_операции = new object[]
            {
                new
                {
                    группа = "настоящая проба отказа пустого обучения",
                    обращений = _emptyTrainProbes,
                    почему_обязательно = "четыре холодных наблюдения иначе были бы утверждением на словах; договор 34 требует наблюдать отсутствие обученного экземпляра настоящим вызовом",
                    почему_вне_бюджета = "бюджетная строка карточки считает холодные наблюдения, но не пробу инфраструктуры, которая их доказывает"
                },
                new
                {
                    группа = "объяснение ответов памяти повторением продуктовых формул",
                    обращений = 0,
                    подгонок_словаря_в_хозяине_опыта = 1,
                    почему_обязательно = "контроль карточки требует объяснить каждый ответ и сверить объяснение с фактическим ответом механизма; построение вектора и хэш в продукте закрыты",
                    почему_вне_бюджета = "ни одного обращения к продуктовой единице и к библиотеке шаблонов эта группа не делает"
                },
                new
                {
                    группа = "чтение настоящей продуктовой библиотеки шаблонов E23",
                    обращений = 0,
                    почему_обязательно = "доказать родство фактора с продуктом и проверить, есть ли неразличимые пары в настоящей библиотеке",
                    почему_вне_бюджета = "это чтение статического списка, а не обращение к единице или к экспериментальной библиотеке"
                }
            },
            операции_без_обращений = "предел постоянного ответа, ошибки по категориям и обе сводки посчитаны из уже сохранённых ответов; договор 32 это прямо разрешает",
            защита_от_пустого_прогона = new { пройдена = guardPassed, счётчики = guardRows },
            ресурсы = new
            {
                обучение_мс = manifest.TrainingTimeMs,
                обучение_мс_внешний_замер = trainWatch.Elapsed.TotalMilliseconds,
                выделено_байт_при_обучении = manifest.ManagedAllocationBytes,
                выделено_байт_при_обучении_внешний_замер = Math.Max(0, allocAfter - allocBefore),
                выделено_байт_за_весь_процесс = GC.GetAllocatedBytesForCurrentThread(),
                процессорное_время_мс = process.TotalProcessorTime.TotalMilliseconds,
                пик_рабочего_набора_байт = process.PeakWorkingSet64
            }
        });

        WriteJson("status.json", new
        {
            опыт = "P44-PRIMARY-01",
            подслучай = "P44.1",
            профиль_проверки = "D07 «Выбор намерения и маршрута»; назначен архитектором родительской сессии",
            execution_status = guardPassed ? "COMPLETED" : "PARTIAL",
            execution_status_доказательство = new
            {
                все_этапы_пройдены = guardPassed,
                бюджетных_обращений_к_единице = _coldObservations + _trainControlCalls + _examCalls,
                обращений_к_библиотеке = _libraryLookups,
                уроков = _lessonsPresented,
                сверхбюджетных_проб_инфраструктуры = _emptyTrainProbes,
                продуктовый_снимок_совпал = allPinsMatch,
                защита_от_пустого_прогона_пройдена = guardPassed
            },
            learning_validity = controlExactReturn > 0 || examRouteCorrect > 0 ? "VALID_FOR_NAMED_UNIT" : "INVALID_ZERO_TO_ZERO",
            learning_validity_доказательство = new
            {
                единица = "AgentInfrastructure.Logical.KnnLogicalUnit<string,string>, число соседей 1, размерность 64, порог 0",
                писатель = "KnnLogicalUnit<string,string>.Train(восемь уроков одной подгонкой)",
                состояние = $"{manifest.TrainingExampleCount} уроков в памяти единицы; словарь {manifest.TokenizerKind}; указатель {manifest.VectorIndexKind}",
                обычный_потребитель = "ILogicalUnit<string,string>.ExecuteAsync",
                сырое_до = "обученного экземпляра не существовало: NO_TRAINED_UNIT во всех четырёх холодных наблюдениях",
                сырое_после = $"обучающая панель {controlCorrect} из {Train.Length} верных, точных возвратов {controlExactReturn} из {Train.Length}; экзамен {examRouteCorrect} из {Exam.Length}",
                нейронных_обновлений = 0,
                почему_это_обучение = "обучение дискретной памяти и словаря разборщика; договор 34 называет его настоящим обучением соответствующей единицы"
            },
            hypothesis_status = armBCorrect > armACorrect ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            hypothesis_status_доказательство = new
            {
                гипотеза = "отбрасывание посторонних признаков делает выбор шаблона точнее",
                показатель = "доля верно выбранных шаблонов на четырёх экзаменационных строках",
                плечо_A = $"{armACorrect}/{Exam.Length}",
                плечо_B = $"{armBCorrect}/{Exam.Length}",
                приобретение = armBCorrect - armACorrect,
                почему_так = "оба шаблона библиотеки состоят из одних и тех же двух элементов, поэтому мера сходства множеств даёт одинаковое число и выбор решает порядок записи в библиотеке",
                чего_показатель_не_доказывает = "он ничего не говорит о библиотеках, шаблоны которых различаются составом признаков: там вопрос остаётся открытым"
            },
            независимая_проверка = "не выполнялась",
            исполнитель = "Claude Opus 5 (claude-opus-5); запрошенное усилие рассуждения xhigh, фактическое платформой не раскрывается"
        });

        // ── Step 13. A short human output into the journal of the run ─────────────
        Console.WriteLine($"уроков {_lessonsPresented}; обращений к единице {_coldObservations + _trainControlCalls + _examCalls}; обращений к библиотеке {_libraryLookups}");
        Console.WriteLine($"выбор шаблона: плечо A {armACorrect}/{Exam.Length}, плечо B {armBCorrect}/{Exam.Length}, приобретение {armBCorrect - armACorrect}");
        Console.WriteLine($"ничьих меры сходства: плечо A {tiesA}/{Exam.Length}, плечо B {tiesB}/{Exam.Length}");
        Console.WriteLine($"собственный ответ памяти: обучающая панель {controlCorrect}/{Train.Length}, точных возвратов {controlExactReturn}/{Train.Length}, экзамен {examRouteCorrect}/{Exam.Length}");
        Console.WriteLine($"сверка объяснения: по соседу {explainNeighbourMatches}/{explainTotal}, по мере близости {explainScoreMatches}/{explainTotal}");
        Console.WriteLine($"порядок в выходе неверен: плечо A {orderWrongA}/{Exam.Length}, плечо B {orderWrongB}/{Exam.Length}");
        Console.WriteLine($"защита от пустого прогона пройдена: {guardPassed}");

        // A mismatch of the counters or zero calls is a separate exit code 9.
        return guardPassed ? 0 : 9;
    }

    // One ordinary call of the trained unit through its consumer contract.
    private static LogicalUnitResult<string> Ask(ILogicalUnit<string, string> consumer, string input, string runId)
    {
        // The request carries the same constant label of the feature as the lessons; there is no reference in it.
        var request = new LogicalUnitRequest<string>(
            runId,
            "p4401-u-or-predicate-set-unit",
            "orchestration-step-predicate-reader",
            "orchestration",
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = ConstantPredicateTag });
        // The contract is asynchronous but the implementation is synchronous: we wait for the result on the spot.
        var result = consumer.ExecuteAsync(request).GetAwaiter().GetResult();
        // A refusal of the ordinary consumer stops the experiment: there is nothing to count further.
        if (!result.IsSuccess)
            throw new InvalidOperationException($"обычный потребитель отказал: {result.ErrorCode} {result.ErrorMessage}");
        return result.Value!;
    }

    // ── A NARROW COPY of the product measure of similarity ────────────────────────────────
    // The original: 35.ExperimentsV2/Experiments/E23Beautifier.cs, the method JaccardDist.
    // Copied one to one, the type of the element is replaced from int by string because
    // the elements of the orchestration library are names of steps and not numbers of predicates.
    private static double JaccardDist(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        var setA = new HashSet<string>(a, StringComparer.Ordinal);
        var setB = new HashSet<string>(b, StringComparer.Ordinal);
        var inter = setA.Count(x => setB.Contains(x));
        var union = setA.Count + setB.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    // The measures of similarity of the input with both templates WITHOUT calling the library.
    private static (double SimilarityT1, double SimilarityT2, double DistanceT1, double DistanceT2, bool IsTie, string SelectedId)
        Measure(IReadOnlyList<string> features)
    {
        // The distance to every template by the product formula.
        var d1 = JaccardDist(features, Library[0].Predicates);
        var d2 = JaccardDist(features, Library[1].Predicates);
        // A tie means that the measure does not tell these two templates apart at all.
        var tie = Math.Abs(d1 - d2) < 1e-12;
        // A stable sorting: at equality the one recorded earlier stays first.
        var selected = d1 <= d2 ? Library[0].Id : Library[1].Id;
        return (1.0 - d1, 1.0 - d2, d1, d2, tie, selected);
    }

    // One real call of the template library: it is counted into the budget.
    private static (double SimilarityT1, double SimilarityT2, double DistanceT1, double DistanceT2, bool IsTie, string SelectedId)
        PickTemplate(IReadOnlyList<string> features)
    {
        // A call of the library and two comparisons "input against template".
        _libraryLookups++;
        _jaccardComparisons += Library.Length;
        // ── A NARROW COPY of the product choice of the nearest template ───────────────
        // The original: E23Beautifier.cs, OrderBy(JaccardDist).First().
        var best = Library.OrderBy(t => JaccardDist(features, t.Predicates)).First();
        var measured = Measure(features);
        // The choice of the product formula and the choice of our summary must match.
        if (!string.Equals(best.Id, measured.SelectedId, StringComparison.Ordinal))
            throw new InvalidOperationException("внутреннее расхождение выбора шаблона");
        return measured;
    }

    // The adapter: an actual step turns into the name of a predicate.
    private static string ToPredicateName(string step) => step switch
    {
        "review" => "REVIEW",
        "implement" => "IMPLEMENT",
        _ => step.ToUpperInvariant()
    };

    // ── A REPETITION of the product formula of building a vector ────────────────────
    // The original: 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, the method Vectorize.
    // Repeated to explain the answers; the readings of the experiment are not taken from here.
    private static float[] Vectorize(BpeTokenizer tokenizer, string text, string[] predicates, int dimensions)
    {
        // The vector is divided into a half of tokens and a half of features.
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;
        // The counters of tokens are added up in the first half.
        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }
        // The counters of features are added up in the second half with the weight two.
        if (predicateTierWidth > 0)
        {
            foreach (var predicate in predicates.Select(p => p.Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal))
            {
                var slot = predicateTierOffset + (StableHash(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }
        // The vector is normalized, otherwise the cosine would not be comparable.
        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f) return vector;
        for (var i = 0; i < vector.Length; i++) vector[i] /= norm;
        return vector;
    }

    // ── A REPETITION of the product stable hash ─────────────────────────────
    // The original: the same file, the method StableHash.
    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value) hash = (hash * 31) + ch;
            return Math.Abs(hash);
        }
    }

    // The explanation of one answer: the proximities to all eight remembered rows.
    private static (string BestId, double BestScore, object[] All) Explain(
        BpeTokenizer tokenizer, float[][] memory, string query)
    {
        // The vector of the request is built by the same formula as the vectors of the memory.
        var q = Vectorize(tokenizer, query, ConstantPredicateTag, 64);
        // The cosine is computed the same way as in the product index of close vectors.
        var scored = memory
            .Select((v, i) => (Index: i, Id: Train[i].Id, Score: (double)Cosine(q, v)))
            .ToArray();
        // The order is the same as in the product: the larger cosine first, a tie by
        // the inner number, that is, by the order of writing the lesson into the memory.
        var ranked = scored.OrderByDescending(s => s.Score).ThenBy(s => s.Index).ToArray();
        var all = ranked.Select(s => (object)new
        {
            строка = s.Id,
            близость = Math.Round(s.Score, 4),
            маршрут = Train[s.Index].Route
        }).ToArray();
        return (ranked[0].Id, ranked[0].Score, all);
    }

    // The cosine of two vectors by the same formula as in the product index.
    private static float Cosine(float[] a, float[] b)
    {
        float dot = 0f, na = 0f, nb = 0f;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }
        var denom = MathF.Sqrt(na) * MathF.Sqrt(nb);
        return denom < 1e-9f ? 0f : dot / denom;
    }

    // The fingerprint of a file on the disk.
    private static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // The fingerprint of an arbitrary text.
    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // Writing a raw file: UTF-8 without a byte order mark and only LF.
    private static void WriteJson(string name, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOpts).Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(Path.Combine(ResultRoot, name), json, new UTF8Encoding(false));
    }
}
