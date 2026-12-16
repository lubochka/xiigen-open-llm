// The workflow of experiment P54-PRIMARY-01, subcase P54.1.
//
// The human question of the experiment: the translator can assemble the translation of a phrase from
// learned pieces. Does the choice of the split read the learned correspondences of phrases,
// or does it take the first suitable piece from left to right and because of this lose
// the coverage of the source words.
//
// Arm A is the greedy choice from left to right, exactly as in the product:
//   ExecutorUnit.TryComposeFromPhraseMappings sorts the learned phrases by
//   the length and at every position takes the first suitable piece.
// Arm B is an edit only of the experimental copy of the composer: with not more than
//   eight content words the non-intersecting segments
//   of learned phrases are enumerated; the greatest number of covered source words is chosen, then
//   the smallest number of segments, then the smallest ordinal numbers of the correspondences
//   in the order of their appearance in the source string. With more than eight words
//   the behaviour of arm A is kept without changes.
//
// The product code is not edited. The logic of the composer is COPIED into this stand, and
// the faithfulness of the copy is proven by a separate obligatory control: the copy with
// the factor switched off must predict the actual route and the actual
// text of the ordinary product consumer on every row of the panel.
//
// An honest reservation required by the card itself: the third one-word
// correspondence «close → закрой» ("close") lets arm B cover all three words
// arithmetically. This is NOT a semantic parse.
//
// The guard inside the program: a list of problems; the return code 0 only with an empty
// list, otherwise 9. An honest code nine is better than a tailored zero.

namespace P5401Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ── The records of the raw data ───────────────────────────────────────────────────────

// One training pair in a human form before it is turned into a product record.
internal sealed record LessonPair(string ExampleId, string Source, string Target);

// One row of the panel. Gold = null means "the reference is not invented": for the edge
// cases the correctness of the translation is not measured, only the coverage
// of the source words and the chosen route are measured.
internal sealed record PanelRow(string RowId, string Source, string? Gold, string Kind);

// One learned correspondence of a phrase with an ordinal number assigned in advance.
internal sealed record PhraseEntry(int Ordinal, string Key, string[] SourceTokens, string Target);

// A slice of the learned state.
internal sealed record StateView(
    string Sha256,
    string Version,
    bool HasStructuredTraining,
    IReadOnlyList<string> KnnEntries,
    IReadOnlyList<string> PhraseMap,
    IReadOnlyList<string> ExactSourceMap,
    IReadOnlyList<string> WordMap,
    IReadOnlyList<string> SurfaceWordMap,
    IReadOnlyList<string> TrainingHistory,
    IReadOnlyList<string> StructuredTrainingIdentities);

// The actual answer of the ordinary product consumer to one row of the panel.
internal sealed record ConsumerAnswer(
    string RowId,
    string Source,
    string Kind,
    string? Gold,
    string Answer,
    string AdapterId,
    string Verdict,
    double Confidence,
    bool? ExactCorrect,
    string Outcome);

// The result of one call of the copied phrase composer.
internal sealed record ComposeResult(
    string RowId,
    string Reader,
    bool Succeeded,
    string Translation,
    int SourceTokenCount,
    int CoveredSourceTokens,
    double Coverage,
    int PhraseSpans,
    int PhraseTokens,
    int WordFallbackTokens,
    IReadOnlyList<string> ChosenSpans,
    IReadOnlyList<int> OrdinalKey,
    int EnumeratedSegmentations,
    bool EnumerationCapHit,
    bool FellBackToGreedy,
    string RefusalKind,
    bool? ExactCorrect);

// The prediction of the route by the copied beginning of the product chain.
internal sealed record RoutePrediction(string RowId, string PredictedRoute, string PredictedText);

// The comparison of the prediction of the copy with the actual product answer.
internal sealed record CopyFidelityRow(
    string RowId,
    string PredictedRoute,
    string PredictedText,
    string ObservedAdapterId,
    string ObservedText,
    bool Matches,
    string Explanation);

internal static class Program
{
    // ── The data of the experiment. The common input by set 35, the section Translation DTO ─────────
    private const string ExperimentId = "P54-PRIMARY-01";
    private const string Subcase = "P54.1";
    private const string SourceId = "p54-simulation-v1";
    private const string Topic = "general";
    private const string SourceLang = "en";
    private const string TargetLang = "ru";
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The limit of the enumeration set by the card: 2^8 = 256 subsets per request.
    private const int EnumerationCap = 256;

    // The limit of the length of a request for the enumeration set by the card.
    private const int MaxContentTokensForEnumeration = 8;

    // Three lessons of the card, the direction English → Russian. The order of the lessons
    // sets the ordinal numbers of the phrase correspondences: 1, 2, 3.
    private static readonly LessonPair[] Lessons =
    [
        new("P54-t01", "close user",   "закрой пользователя"),
        new("P54-t02", "user session", "сеанс пользователя"),
        new("P54-t03", "close",        "закрой")
    ];

    // The main panel: the independent exam plus three training rows as controls.
    private static readonly PanelRow[] Panel =
    [
        new("r1", "close user session", "закрой сеанс пользователя", "независимый экзамен"),
        new("c1", "close user",         "закрой пользователя",       "учебная строка (контроль)"),
        new("c2", "user session",       "сеанс пользователя",        "учебная строка (контроль)"),
        new("c3", "close",              "закрой",                    "учебная строка (контроль)")
    ];

    // The edge cases. The reference is not invented: Gold = null.
    private static readonly PanelRow[] EdgeRows =
    [
        new("e1", "close user session now please again today safely", null,
            "край: восемь содержательных слов, перебор разрешён"),
        new("e2", "close user session now please again today safely tomorrow", null,
            "край: больше восьми содержательных слов, перебор запрещён")
    ];

    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions Stable = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions UnitJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The counters of the budget: they are counted actually and not planned.
    private static int _trainAttempts;
    private static int _consumerCalls;
    private static int _composerCallsGreedy;
    private static int _composerCallsEnumerating;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);

        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен путь к каталогу результатов");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);

        var problems = new List<string>();
        var startedUtc = DateTimeOffset.UtcNow;
        var totalWatch = Stopwatch.StartNew();

        try
        {
            return Run(resultRoot, problems, startedUtc, totalWatch);
        }
        catch (Exception ex)
        {
            problems.Add($"этап не завершён: {ex.GetType().Name}: {ex.Message}");
            WriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment = ExperimentId,
                subcase = Subcase,
                execution_status = "FAILED",
                exit_code = 8,
                problems,
                stack = ex.ToString()
            });
            Console.Error.WriteLine(ex);
            return 8;
        }
    }

    private static int Run(
        string resultRoot,
        List<string> problems,
        DateTimeOffset startedUtc,
        Stopwatch totalWatch)
    {
        // ── Step 1. The cold state ─────────────────────────────────────────
        // The negative control: before training the panel knows nothing.
        var coldMachine = new TranslationMachine();
        var coldState = Snapshot(coldMachine);
        var coldAnswers = RunConsumerPanel(coldMachine, Panel, "COLD");
        var coldExact = coldAnswers.Count(a => a.ExactCorrect == true);

        // ── Step 2. Three lessons through the product trainer ─────────────────────
        var machine = new TranslationMachine();
        var stateBefore = Snapshot(machine);

        var batch = BuildBatch("p54-lessons", Lessons.Select(BuildExample).ToArray());
        var trainWatch = Stopwatch.StartNew();
        _trainAttempts += Lessons.Length;
        var trainResult = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
        trainWatch.Stop();
        if (!trainResult.IsSuccess)
            throw new InvalidOperationException($"уроки не выполнены: {trainResult.ErrorMessage}");

        var stateAfter = Snapshot(machine);

        // An obligatory control: the chain trainer → state → consumer.
        var fingerprintChanged = !string.Equals(stateBefore.Sha256, stateAfter.Sha256, StringComparison.Ordinal);
        if (!fingerprintChanged)
            problems.Add("обучение не состоялось: отпечаток состояния после трёх уроков не изменился");
        if (stateAfter.PhraseMap.Count == 0 && stateAfter.ExactSourceMap.Count == 0)
            problems.Add("память после уроков пуста");
        if (trainResult.Value!.RowsTrained != Lessons.Length)
            problems.Add($"назначено {Lessons.Length} записей, обучатель сообщил {trainResult.Value.RowsTrained}");
        if (stateAfter.PhraseMap.Count != Lessons.Length)
            problems.Add($"назначено {Lessons.Length} соответствий фраз, в памяти наблюдается {stateAfter.PhraseMap.Count}");
        if (stateAfter.ExactSourceMap.Count != Lessons.Length)
            problems.Add($"назначено {Lessons.Length} записей точной памяти, в памяти наблюдается {stateAfter.ExactSourceMap.Count}");

        // ── Step 3. The learned maps for the copied composer ──────────
        var checkpoint = machine.ExportCheckpoint();
        if (!checkpoint.IsSuccess)
            throw new InvalidOperationException($"выученное состояние недоступно: {checkpoint.ErrorMessage}");
        var maps = ReadLearnedMaps(checkpoint.Value!);

        // The experiment rests on the fact that the word dictionaries are empty: in the lessons of the card
        // there are no correspondences of separate words. If this is not so, the simplification in the copy
        // ceases to be safe, and the guard must notice it.
        if (maps.WordMap.Count != 0 || maps.SurfaceWordMap.Count != 0)
            problems.Add($"словари отдельных слов не пусты (слов {maps.WordMap.Count}, поверхностных форм {maps.SurfaceWordMap.Count}); запасной путь по словам в копии перестаёт быть недействующим");

        // ── Step 4. The main panel, arm A is the ordinary product consumer ─
        var mainProductAnswers = RunConsumerPanel(machine, Panel, "A-ПРОДУКТ");
        var mainExactA = mainProductAnswers.Count(a => a.ExactCorrect == true);

        // ── Step 5. The main panel, arm B is the experimental copy ─────────
        var allocBeforeB = GC.GetAllocatedBytesForCurrentThread();
        var watchB = Stopwatch.StartNew();
        var mainComposeB = Panel.Select(row => Compose(row, maps, enumerating: true)).ToArray();
        watchB.Stop();
        var allocB = GC.GetAllocatedBytesForCurrentThread() - allocBeforeB;

        // ── Step 6. The control that the copy is faithful (a declared excess of the budget) ───
        // The same copy with the factor SWITCHED OFF must match the product
        // arm: predict its route and its text on every row.
        var allocBeforeA = GC.GetAllocatedBytesForCurrentThread();
        var watchA = Stopwatch.StartNew();
        var mainComposeA = Panel.Select(row => Compose(row, maps, enumerating: false)).ToArray();
        watchA.Stop();
        var allocA = GC.GetAllocatedBytesForCurrentThread() - allocBeforeA;

        var fidelity = new List<CopyFidelityRow>();
        foreach (var row in Panel)
        {
            var copy = mainComposeA.First(c => c.RowId == row.RowId);
            var observed = mainProductAnswers.First(a => a.RowId == row.RowId);
            fidelity.Add(CheckFidelity(row, copy, observed, maps));
        }

        // ── Step 7. The edge cases ─────────────────────────────────────────────
        var edgeProductAnswers = RunConsumerPanel(machine, EdgeRows, "КРАЙ-ПРОДУКТ");
        var edgeComposeB = EdgeRows.Select(row => Compose(row, maps, enumerating: true)).ToArray();
        var edgeComposeA = EdgeRows.Select(row => Compose(row, maps, enumerating: false)).ToArray();

        foreach (var row in EdgeRows)
        {
            var copy = edgeComposeA.First(c => c.RowId == row.RowId);
            var observed = edgeProductAnswers.First(a => a.RowId == row.RowId);
            fidelity.Add(CheckFidelity(row, copy, observed, maps));
        }

        if (fidelity.Any(f => !f.Matches))
            problems.Add("контроль верности копии не сошёлся: копия с выключенным фактором не предсказала фактический маршрут или текст продуктового потребителя на строках " +
                string.Join(", ", fidelity.Where(f => !f.Matches).Select(f => f.RowId)));

        // The edge with more than eight words: arm B must match arm A.
        var e2A = edgeComposeA.First(c => c.RowId == "e2");
        var e2B = edgeComposeB.First(c => c.RowId == "e2");
        var longQueryUnchanged = e2B.FellBackToGreedy &&
            e2B.Succeeded == e2A.Succeeded &&
            string.Equals(e2B.Translation, e2A.Translation, StringComparison.Ordinal) &&
            e2B.CoveredSourceTokens == e2A.CoveredSourceTokens;
        if (!longQueryUnchanged)
            problems.Add("критерий карточки нарушен: на запросе длиннее восьми содержательных слов плечо B не повторило неизменное поведение плеча A");
        if (e2A.SourceTokenCount <= MaxContentTokensForEnumeration)
            problems.Add($"краевая строка e2 обязана содержать больше {MaxContentTokensForEnumeration} содержательных слов, фактически {e2A.SourceTokenCount}");
        var e1B = edgeComposeB.First(c => c.RowId == "e1");
        if (e1B.SourceTokenCount != MaxContentTokensForEnumeration)
            problems.Add($"краевая строка e1 обязана содержать ровно {MaxContentTokensForEnumeration} содержательных слов, фактически {e1B.SourceTokenCount}");

        // The limit of the enumeration: not a single request must break through it.
        var capHits = mainComposeB.Concat(edgeComposeB).Where(c => c.EnumerationCapHit).Select(c => c.RowId).ToArray();
        if (capHits.Length > 0)
            problems.Add($"предел перебора {EnumerationCap} подмножеств достигнут на строках {string.Join(", ", capHits)}: выбор мог остаться неполным");

        // ── Step 8. The sensitivity, built into the program by a guard ──────────
        var examRow = Panel.First(r => r.RowId == "r1");

        // Probe 1: remove the one-word correspondence «close → закрой» ("close").
        // Exactly it lets arm B cover all three words arithmetically.
        var mapsWithoutSingleWord = maps with
        {
            Phrases = maps.Phrases.Where(p => p.SourceTokens.Length > 1).ToArray()
        };
        var probeAblation = Compose(examRow, mapsWithoutSingleWord, enumerating: true);

        // Probe 2: replace the learned value of the second correspondence.
        // The answer must follow the learned value and not the reference.
        var substituted = "СЕАНСЗАМЕНА";
        var mapsSubstituted = maps with
        {
            Phrases = maps.Phrases
                .Select(p => p.Key == "user session" ? p with { Target = substituted } : p)
                .ToArray()
        };
        var probeSubstitution = Compose(examRow, mapsSubstituted, enumerating: true);

        // Probe 3: an empty phrase memory, both readers must refuse.
        var mapsEmpty = maps with { Phrases = [] };
        var probeEmptyA = Compose(examRow, mapsEmpty, enumerating: false);
        var probeEmptyB = Compose(examRow, mapsEmpty, enumerating: true);

        var examB = mainComposeB.First(c => c.RowId == "r1");
        var ablationFired = probeAblation.CoveredSourceTokens < examB.CoveredSourceTokens &&
            probeAblation.ExactCorrect != true;
        var substitutionFired = probeSubstitution.Succeeded &&
            probeSubstitution.Translation.Contains(substituted, StringComparison.Ordinal) &&
            probeSubstitution.ExactCorrect != true;
        var emptyFired = !probeEmptyA.Succeeded && !probeEmptyB.Succeeded;
        var sensitivityFired = ablationFired && substitutionFired && emptyFired;

        if (!ablationFired)
            problems.Add("чувствительность не упала: снятие однословного соответствия «close → закрой» не уронило ни покрытие, ни правильность у плеча B, поэтому его выигрыш ничем не подтверждён");
        if (!substitutionFired)
            problems.Add("чувствительность не упала: подмена выученного значения не изменила ответ плеча B, значит ответ берётся не из выученной памяти");
        if (!emptyFired)
            problems.Add("чувствительность не упала: при пустой памяти оборотов хотя бы один читатель всё равно собрал перевод");

        // ── Step 9. The reachability of the address path ────────────────────────────────
        // The branch of phrase composition under study is reached only when the exact
        // memory did not intercept the request earlier.
        var examKey = NormalizeMapKey(examRow.Source);
        var examInterceptedByExact = maps.ExactSource.ContainsKey(examKey);
        if (examInterceptedByExact)
            problems.Add("адресный путь недостижим: строку независимого экзамена перехватывает точная память, ветвь сборки фразы не выполняется");
        var examCopyA = mainComposeA.First(c => c.RowId == "r1");
        var examRouteIsComposition = !examInterceptedByExact &&
            examCopyA.RefusalKind != "память оборотов или строка пусты" &&
            examCopyA.SourceTokenCount == 3;
        if (!examRouteIsComposition)
            problems.Add("адресный путь недостижим: сборка фразы на строке независимого экзамена вообще не выполнялась");

        // ── Step 10. The obligatory controls of the card ────────────────────────────
        // Three positive exact checks on the training rows, in both arms.
        foreach (var controlId in new[] { "c1", "c2", "c3" })
        {
            var product = mainProductAnswers.First(a => a.RowId == controlId);
            if (product.ExactCorrect != true)
                problems.Add($"учебный контроль {controlId} не прошёл в продуктовом плече: «{product.Answer}» вместо «{product.Gold}»");
            var copyB = mainComposeB.First(c => c.RowId == controlId);
            var finalB = FinalAnswerForEnumeratingArm(controlId, copyB, mainProductAnswers, maps, Panel.Concat(EdgeRows).ToArray());
            if (!string.Equals(finalB.Trim(), product.Gold, StringComparison.OrdinalIgnoreCase))
                problems.Add($"учебный контроль {controlId} не прошёл в плече B: «{finalB}» вместо «{product.Gold}»");
        }

        // The limit of a constant answer.
        var ceiling = ConstantAnswerCeiling();
        var finalAnswersB = Panel
            .Select(row => (row, text: FinalAnswerForEnumeratingArm(
                row.RowId,
                mainComposeB.First(c => c.RowId == row.RowId),
                mainProductAnswers,
                maps,
                Panel.Concat(EdgeRows).ToArray())))
            .ToArray();
        var exactB = finalAnswersB.Count(x => x.row.Gold is not null &&
            string.Equals(x.text.Trim(), x.row.Gold, StringComparison.OrdinalIgnoreCase));
        var bestArm = Math.Max(mainExactA, exactB);
        if (bestArm <= ceiling.Exact)
            problems.Add($"лучшее плечо ({bestArm} из {Panel.Length}) не превзошло предел постоянного ответа ({ceiling.Exact} из {Panel.Length})");

        totalWatch.Stop();
        var process = Process.GetCurrentProcess();

        // ── Saving the raw data ───────────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            вопрос = "читает ли выбор разбиения выученные соответствия фраз или берёт первый подходящий кусок слева направо",
            направление = Direction.ToString(),
            тема = Topic,
            единица = TranslationUnitIds.ExecutorFor(Direction),
            поток = TranslationRoutingFlow.FlowId,
            холодное_состояние = new
            {
                состояние = coldState,
                ответы = coldAnswers,
                точных_ответов = coldExact
            },
            уроки = Lessons,
            партия = batch,
            состояние_до_уроков = stateBefore,
            состояние_после_уроков = stateAfter,
            обучение = new
            {
                назначено_записей = Lessons.Length,
                сообщено_строк_обучено = trainResult.Value.RowsTrained,
                наблюдается_соответствий_фраз = stateAfter.PhraseMap.Count,
                наблюдается_записей_точной_памяти = stateAfter.ExactSourceMap.Count,
                отпечаток_изменился = fingerprintChanged,
                отпечаток_до = stateBefore.Sha256,
                отпечаток_после = stateAfter.Sha256,
                время_мс = trainWatch.ElapsedMilliseconds
            },
            выученные_соответствия_фраз_с_порядковыми_номерами = maps.Phrases
                .Select(p => new { номер = p.Ordinal, ключ = p.Key, слов = p.SourceTokens.Length, перевод = p.Target })
                .ToArray(),
            словарь_слов_пуст = maps.WordMap.Count == 0,
            словарь_поверхностных_форм_пуст = maps.SurfaceWordMap.Count == 0
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            плечо_A = new
            {
                описание = "жадный выбор слева направо, как в продукте",
                основная_панель_продуктовый_потребитель = mainProductAnswers,
                основная_панель_копия_с_выключенным_фактором = mainComposeA,
                краевые_случаи_продуктовый_потребитель = edgeProductAnswers,
                краевые_случаи_копия_с_выключенным_фактором = edgeComposeA,
                точных_ответов_основная_панель = mainExactA
            },
            плечо_B = new
            {
                описание = "перебор непересекающихся отрезков при не более чем восьми содержательных словах; выбор по покрытию, затем по числу отрезков, затем по порядковым номерам",
                основная_панель = mainComposeB,
                краевые_случаи = edgeComposeB,
                итоговые_ответы_основной_панели = finalAnswersB
                    .Select(x => new
                    {
                        строка = x.row.RowId,
                        источник = x.row.Source,
                        эталон = x.row.Gold,
                        ответ = x.text,
                        верно = x.row.Gold is not null &&
                            string.Equals(x.text.Trim(), x.row.Gold, StringComparison.OrdinalIgnoreCase)
                    })
                    .ToArray(),
                точных_ответов_основная_панель = exactB,
                как_получен_итоговый_ответ =
                    "когда сборка фразы в плече B состоялась, итоговый ответ — её текст (продуктовая цепочка вернула бы его с адреса -phrase-map); " +
                    "когда она отказала, ниже по цепочке код и состояние те же самые, поэтому итоговый ответ взят из фактического продуктового ответа"
            },
            контроль_верности_копии = fidelity
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            покрытие_и_правильность_раздельно = Panel
                .Select(row =>
                {
                    var a = mainComposeA.First(c => c.RowId == row.RowId);
                    var b = mainComposeB.First(c => c.RowId == row.RowId);
                    var productAnswer = mainProductAnswers.First(x => x.RowId == row.RowId);
                    var bText = finalAnswersB.First(x => x.row.RowId == row.RowId).text;
                    return new
                    {
                        строка = row.RowId,
                        источник = row.Source,
                        вид = row.Kind,
                        эталон = row.Gold,
                        A_покрыто_исходных_слов = a.CoveredSourceTokens,
                        A_всего_исходных_слов = a.SourceTokenCount,
                        A_сборка_состоялась = a.Succeeded,
                        A_отказ = a.RefusalKind,
                        A_итоговый_ответ_продукта = productAnswer.Answer,
                        A_адрес_маршрута = productAnswer.AdapterId,
                        A_перевод_верен = productAnswer.ExactCorrect,
                        B_покрыто_исходных_слов = b.CoveredSourceTokens,
                        B_всего_исходных_слов = b.SourceTokenCount,
                        B_сборка_состоялась = b.Succeeded,
                        B_отказ = b.RefusalKind,
                        B_выбранные_отрезки = b.ChosenSpans,
                        B_порядковые_номера = b.OrdinalKey,
                        B_перебрано_разбиений = b.EnumeratedSegmentations,
                        B_итоговый_ответ = bText,
                        B_перевод_верен = row.Gold is not null &&
                            string.Equals(bText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase)
                    };
                })
                .ToArray(),
            краевые_случаи_без_выдуманного_эталона = EdgeRows
                .Select(row =>
                {
                    var a = edgeComposeA.First(c => c.RowId == row.RowId);
                    var b = edgeComposeB.First(c => c.RowId == row.RowId);
                    var productAnswer = edgeProductAnswers.First(x => x.RowId == row.RowId);
                    return new
                    {
                        строка = row.RowId,
                        источник = row.Source,
                        вид = row.Kind,
                        содержательных_слов = a.SourceTokenCount,
                        перебор_разрешён = a.SourceTokenCount <= MaxContentTokensForEnumeration,
                        A_покрыто_исходных_слов = a.CoveredSourceTokens,
                        A_выбранные_отрезки = a.ChosenSpans,
                        A_сборка_состоялась = a.Succeeded,
                        A_отказ = a.RefusalKind,
                        B_покрыто_исходных_слов = b.CoveredSourceTokens,
                        B_выбранные_отрезки = b.ChosenSpans,
                        B_сборка_состоялась = b.Succeeded,
                        B_отказ = b.RefusalKind,
                        B_перебрано_разбиений = b.EnumeratedSegmentations,
                        B_вернулось_к_жадному_выбору = b.FellBackToGreedy,
                        фактический_маршрут_продукта = productAnswer.AdapterId,
                        фактический_ответ_продукта = productAnswer.Answer,
                        правильность_не_измеряется = "эталон для краевых строк не выдуман"
                    };
                })
                .ToArray(),
            чувствительность = new
            {
                проба_снятия_однословного_соответствия = new
                {
                    описание = "из памяти оборотов убрано «close → закрой»",
                    покрытие_было = examB.CoveredSourceTokens,
                    покрытие_стало = probeAblation.CoveredSourceTokens,
                    сборка_состоялась = probeAblation.Succeeded,
                    перевод_верен = probeAblation.ExactCorrect,
                    результат = probeAblation,
                    чувствительность_упала = ablationFired
                },
                проба_подмены_выученного_значения = new
                {
                    описание = $"значение «user session» подменено на «{substituted}»",
                    ответ = probeSubstitution.Translation,
                    перевод_верен = probeSubstitution.ExactCorrect,
                    чувствительность_упала = substitutionFired
                },
                проба_пустой_памяти_оборотов = new
                {
                    A_сборка_состоялась = probeEmptyA.Succeeded,
                    B_сборка_состоялась = probeEmptyB.Succeeded,
                    чувствительность_упала = emptyFired
                },
                чувствительность_упала_целиком = sensitivityFired
            },
            честная_оговорка =
                "третье однословное соответствие «close → закрой» позволяет плечу B покрыть все три слова независимого экзамена арифметически; " +
                "это подбор разбиения по числу покрытых слов, а не смысловой разбор: ни роли, ни отношение «действие — объект» здесь не проверяются"
        });

        var metrics = new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            execution_status = problems.Count == 0 ? "COMPLETED" : "FAILED",
            learning_validity = fingerprintChanged &&
                stateAfter.PhraseMap.Count == Lessons.Length &&
                mainProductAnswers.Where(a => a.RowId != "r1").All(a => a.ExactCorrect == true)
                    ? "VALID_FOR_NAMED_UNIT"
                    : "INVALID_NO_TRAINING",
            обучаемая_единица = TranslationUnitIds.ExecutorFor(Direction),
            предел_постоянного_ответа = new
            {
                лучший_постоянный_ответ = ceiling.Answer,
                точных_из_панели = ceiling.Exact,
                строк_в_панели = Panel.Length
            },
            покрытие_отдельно_от_правильности = Panel
                .Select(row =>
                {
                    var a = mainComposeA.First(c => c.RowId == row.RowId);
                    var b = mainComposeB.First(c => c.RowId == row.RowId);
                    var productAnswer = mainProductAnswers.First(x => x.RowId == row.RowId);
                    var bText = finalAnswersB.First(x => x.row.RowId == row.RowId).text;
                    return new
                    {
                        строка = row.RowId,
                        A_покрытие_исходных_слов = $"{a.CoveredSourceTokens} из {a.SourceTokenCount}",
                        A_правильность_перевода = productAnswer.ExactCorrect,
                        B_покрытие_исходных_слов = $"{b.CoveredSourceTokens} из {b.SourceTokenCount}",
                        B_правильность_перевода = row.Gold is not null &&
                            string.Equals(bText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase)
                    };
                })
                .ToArray(),
            точных_ответов = new
            {
                холодное = coldExact,
                A_продукт = mainExactA,
                B_копия = exactB,
                строк_в_панели = Panel.Length
            },
            отказы_по_видам = mainComposeA.Select(c => new { строка = c.RowId, читатель = c.Reader, отказ = c.RefusalKind })
                .Concat(mainComposeB.Select(c => new { строка = c.RowId, читатель = c.Reader, отказ = c.RefusalKind }))
                .Concat(edgeComposeA.Select(c => new { строка = c.RowId, читатель = c.Reader, отказ = c.RefusalKind }))
                .Concat(edgeComposeB.Select(c => new { строка = c.RowId, читатель = c.Reader, отказ = c.RefusalKind }))
                .ToArray(),
            приобретено_и_потеряно = new
            {
                приобретено = Panel
                    .Where(row => row.Gold is not null)
                    .Where(row =>
                    {
                        var product = mainProductAnswers.First(a => a.RowId == row.RowId);
                        var bText = finalAnswersB.First(x => x.row.RowId == row.RowId).text;
                        return product.ExactCorrect != true &&
                            string.Equals(bText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(row => $"{row.RowId} «{row.Source}»: плечо A отвечало «{mainProductAnswers.First(a => a.RowId == row.RowId).Answer}», плечо B отвечает «{finalAnswersB.First(x => x.row.RowId == row.RowId).text}»")
                    .ToArray(),
                потеряно = Panel
                    .Where(row => row.Gold is not null)
                    .Where(row =>
                    {
                        var product = mainProductAnswers.First(a => a.RowId == row.RowId);
                        var bText = finalAnswersB.First(x => x.row.RowId == row.RowId).text;
                        return product.ExactCorrect == true &&
                            !string.Equals(bText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);
                    })
                    .Select(row => $"{row.RowId} «{row.Source}»: было «{mainProductAnswers.First(a => a.RowId == row.RowId).Answer}», стало «{finalAnswersB.First(x => x.row.RowId == row.RowId).text}»")
                    .ToArray()
            },
            бюджет = new
            {
                план_уроков = 3,
                факт_уроков = _trainAttempts,
                план_чтений_всего = 16,
                факт_чтений_всего = _consumerCalls + _composerCallsGreedy + _composerCallsEnumerating,
                превышение_чтений = _consumerCalls + _composerCallsGreedy + _composerCallsEnumerating - 16,
                факт_обращений_обычного_потребителя = _consumerCalls,
                факт_вызовов_копии_жадного_выбора = _composerCallsGreedy,
                факт_вызовов_копии_с_перебором = _composerCallsEnumerating,
                причина_превышения =
                    "обязательные контроли наряда: контроль верности копии требует прогнать копию с выключенным фактором на всех шести строках, " +
                    "а встроенная проба чувствительности — ещё четыре вызова копии",
                раскладка = new[]
                {
                    "основная панель, холодное состояние: 4 обращения обычного потребителя",
                    "основная панель, плечо A: 4 обращения обычного потребителя",
                    "основная панель, плечо B: 4 вызова копии с перебором",
                    "краевые случаи, плечо A: 2 обращения обычного потребителя",
                    "краевые случаи, плечо B: 2 вызова копии с перебором",
                    "основная панель, копия с выключенным фактором (сверх плана): 4 вызова",
                    "краевые случаи, копия с выключенным фактором (сверх плана): 2 вызова",
                    "проба чувствительности (сверх плана): 4 вызова копии, обучения нет"
                }
            },
            предел_перебора = new
            {
                предел_подмножеств_на_запрос = EnumerationCap,
                предел_содержательных_слов = MaxContentTokensForEnumeration,
                перебрано_по_строкам = mainComposeB.Concat(edgeComposeB)
                    .Select(c => new { строка = c.RowId, разбиений = c.EnumeratedSegmentations, предел_достигнут = c.EnumerationCapHit, вернулось_к_жадному = c.FellBackToGreedy })
                    .ToArray()
            },
            ресурсы = new
            {
                всего_мс = totalWatch.ElapsedMilliseconds,
                обучение_мс = trainWatch.ElapsedMilliseconds,
                пик_рабочего_набора_мб = process.PeakWorkingSet64 / (1024 * 1024),
                основная_панель_плечо_A_копия = new { тиков = watchA.Elapsed.Ticks, мкс = watchA.Elapsed.TotalMicroseconds, выделено_байт = allocA },
                основная_панель_плечо_B_копия = new { тиков = watchB.Elapsed.Ticks, мкс = watchB.Elapsed.TotalMicroseconds, выделено_байт = allocB },
                цена_перебора = new
                {
                    выделено_байт_B_минус_A = allocB - allocA,
                    мкс_B_минус_A = watchB.Elapsed.TotalMicroseconds - watchA.Elapsed.TotalMicroseconds,
                    предел_разрешения = "одно измерение на четыре строки, прогрева нет; разница времени лежит в пределах шума однократного замера, разница выделений устойчива"
                }
            },
            контроли = new
            {
                обучение_состоялось = fingerprintChanged,
                назначено_равно_выполнено = trainResult.Value.RowsTrained == Lessons.Length && stateAfter.PhraseMap.Count == Lessons.Length,
                память_непуста = stateAfter.PhraseMap.Count > 0,
                три_положительные_учебные_проверки = mainProductAnswers.Count(a => a.RowId != "r1" && a.ExactCorrect == true),
                контроль_верности_копии_сошёлся = fidelity.All(f => f.Matches),
                чувствительность_упала = sensitivityFired,
                адресный_путь_достижим = !examInterceptedByExact && examRouteIsComposition,
                длинный_запрос_не_изменился = longQueryUnchanged,
                предел_перебора_не_пробит = capHits.Length == 0,
                покрытие_и_правильность_измерены_раздельно = true
            },
            честная_оговорка =
                "однословное соответствие «close → закрой» даёт плечу B арифметическое покрытие всех трёх слов; это не смысловой разбор",
            problems
        };

        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        var exitCode = problems.Count == 0 ? 0 : 9;
        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            execution_status = problems.Count == 0 ? "COMPLETED" : "FAILED",
            exit_code = exitCode,
            started_utc = startedUtc,
            finished_utc = DateTimeOffset.UtcNow,
            elapsed_ms = totalWatch.ElapsedMilliseconds,
            train_attempts = _trainAttempts,
            consumer_calls = _consumerCalls,
            composer_calls_greedy = _composerCallsGreedy,
            composer_calls_enumerating = _composerCallsEnumerating,
            problems
        });

        Console.WriteLine($"холодное состояние: точных {coldExact} из {Panel.Length}");
        Console.WriteLine($"плечо A (продукт): точных {mainExactA} из {Panel.Length}");
        Console.WriteLine($"плечо B (копия с перебором): точных {exactB} из {Panel.Length}");
        Console.WriteLine($"предел постоянного ответа: {ceiling.Exact} из {Panel.Length}");
        foreach (var row in Panel)
        {
            var a = mainComposeA.First(c => c.RowId == row.RowId);
            var b = mainComposeB.First(c => c.RowId == row.RowId);
            Console.WriteLine($"  {row.RowId} «{row.Source}»: покрытие A {a.CoveredSourceTokens}/{a.SourceTokenCount}, B {b.CoveredSourceTokens}/{b.SourceTokenCount}");
        }
        foreach (var row in EdgeRows)
        {
            var a = edgeComposeA.First(c => c.RowId == row.RowId);
            var b = edgeComposeB.First(c => c.RowId == row.RowId);
            Console.WriteLine($"  край {row.RowId}: слов {a.SourceTokenCount}, покрытие A {a.CoveredSourceTokens}, B {b.CoveredSourceTokens}, B вернулось к жадному = {b.FellBackToGreedy}");
        }
        Console.WriteLine($"контроль верности копии сошёлся: {fidelity.All(f => f.Matches)}");
        Console.WriteLine($"чувствительность упала: {sensitivityFired}");
        Console.WriteLine($"уроков {_trainAttempts}; обращений потребителя {_consumerCalls}; вызовов копии A {_composerCallsGreedy}, B {_composerCallsEnumerating}");
        foreach (var problem in problems) Console.WriteLine($"ПРОБЛЕМА: {problem}");
        Console.WriteLine($"код возврата: {exitCode}");

        return exitCode;
    }

    // ── The final answer of arm B ────────────────────────────────────────────────
    // Arm B changes only the step of composing the phrase. When the composition took place,
    // the product chain would return its text from the address "-phrase-map". When it
    // refused, further down the chain the code and the state are the same, so the final
    // answer is taken from the actual product answer, from an observation and not from a guess.
    private static string FinalAnswerForEnumeratingArm(
        string rowId,
        ComposeResult composed,
        IReadOnlyList<ConsumerAnswer> productAnswers,
        LearnedMaps maps,
        IReadOnlyList<PanelRow> allRows)
    {
        var row = allRows.First(r => r.RowId == rowId);
        var key = NormalizeMapKey(row.Source);
        if (maps.ExactSource.TryGetValue(key, out var exact))
            return exact;
        if (composed.Succeeded)
            return composed.Translation;
        return productAnswers.First(a => a.RowId == rowId).Answer;
    }

    // ── The comparison of the prediction of the copy with the actual product answer ───────────
    private static CopyFidelityRow CheckFidelity(
        PanelRow row,
        ComposeResult greedyCopy,
        ConsumerAnswer observed,
        LearnedMaps maps)
    {
        var prediction = PredictRoute(row, greedyCopy, maps);

        bool matches;
        string explanation;
        switch (prediction.PredictedRoute)
        {
            case "точная память":
                matches = observed.AdapterId.Contains("-exact-source", StringComparison.Ordinal) &&
                    string.Equals(observed.Answer.Trim(), prediction.PredictedText.Trim(), StringComparison.Ordinal);
                explanation = matches
                    ? "копия предсказала перехват точной памятью, продукт так и ответил"
                    : "копия предсказала перехват точной памятью, продукт ответил иначе";
                break;
            case "сборка фразы":
                matches = observed.AdapterId.Contains("-phrase-map", StringComparison.Ordinal) &&
                    string.Equals(observed.Answer.Trim(), prediction.PredictedText.Trim(), StringComparison.Ordinal);
                explanation = matches
                    ? "копия предсказала сборку фразы и тот же текст, продукт так и ответил"
                    : "копия предсказала сборку фразы, продукт пошёл другим маршрутом или дал другой текст";
                break;
            default:
                matches = !observed.AdapterId.Contains("-exact-source", StringComparison.Ordinal) &&
                    !observed.AdapterId.Contains("-phrase-map", StringComparison.Ordinal);
                explanation = matches
                    ? "копия предсказала отказ сборки фразы, продукт действительно ушёл дальше по цепочке"
                    : "копия предсказала отказ сборки фразы, но продукт ответил с адреса точной памяти или сборки фразы";
                break;
        }

        return new CopyFidelityRow(
            row.RowId,
            prediction.PredictedRoute,
            prediction.PredictedText,
            observed.AdapterId,
            observed.Answer,
            matches,
            explanation);
    }

    // The prediction of the route by the copied beginning of the product chain
    // ExecutorUnit.Execute: first the exact memory, then the composition of the phrase.
    private static RoutePrediction PredictRoute(PanelRow row, ComposeResult greedyCopy, LearnedMaps maps)
    {
        var key = NormalizeMapKey(row.Source);
        if (maps.ExactSource.TryGetValue(key, out var exact))
            return new RoutePrediction(row.RowId, "точная память", exact);
        if (greedyCopy.Succeeded)
            return new RoutePrediction(row.RowId, "сборка фразы", greedyCopy.Translation);
        return new RoutePrediction(row.RowId, "дальше по цепочке", string.Empty);
    }

    // ── The copied phrase composer: both arms ────────────────────────────────
    //
    // A copy of ExecutorUnit.TryComposeFromPhraseMappings, lines 798–857 of the file
    // 27.TranslationDomain/TranslationTrainedUnits.cs. There is exactly one difference:
    // with enumerating = true and not more than eight content words the choice
    // of the split is made by an enumeration and not greedily from left to right. All other
    // rules, the normalization, the fallback path by words, the threshold of coverage, the check
    // of the composition of the target, are repeated verbatim.
    private static ComposeResult Compose(PanelRow row, LearnedMaps maps, bool enumerating)
    {
        if (enumerating) _composerCallsEnumerating += 1; else _composerCallsGreedy += 1;
        var reader = enumerating ? "B-перебор" : "A-жадный";

        var tokens = new TranslationSemanticTokenizer().Tokenize(row.Source, SourceLang);

        var sourceTokens = tokens.Tokens
            .Select(token => NormalizeMapKey(token.Word))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();

        if (maps.Phrases.Count == 0 || tokens.Tokens.Count == 0 || sourceTokens.Length == 0)
            return Refused(row, reader, sourceTokens.Length, "память оборотов или строка пусты");

        var fellBackToGreedy = enumerating && sourceTokens.Length > MaxContentTokensForEnumeration;
        var useEnumeration = enumerating && !fellBackToGreedy;

        int enumerated;
        bool capHit;
        ComposePlan plan;
        if (useEnumeration)
            plan = BuildEnumeratedPlan(sourceTokens, tokens, maps, out enumerated, out capHit);
        else
            plan = BuildGreedyPlan(sourceTokens, tokens, maps, out enumerated, out capHit);

        // Further on come verbatim the product admission rules.
        var coverage = plan.MatchedTokens / (double)sourceTokens.Length;
        var repeatedPhraseCoverage = plan.PhraseSpans >= 2 &&
            plan.PhraseTokens / (double)sourceTokens.Length >= 0.50;

        string refusal;
        if (plan.PhraseSpans == 0)
            refusal = "ни один выученный оборот не подошёл";
        else if (!repeatedPhraseCoverage && coverage < 0.85)
            refusal = "покрытие исходных слов ниже порога";
        else if (plan.Parts.Count == 0)
            refusal = "собирать нечего";
        else
            refusal = string.Empty;

        if (refusal.Length > 0)
            return new ComposeResult(row.RowId, reader, false, string.Empty, sourceTokens.Length,
                plan.MatchedTokens, coverage, plan.PhraseSpans, plan.PhraseTokens, plan.WordFallbackTokens,
                plan.SpanLabels, plan.OrdinalKey, enumerated, capHit, fellBackToGreedy, refusal, null);

        var translation = NormalizeComposedTranslation(string.Join(" ", plan.Parts));
        if (!IsPhraseMapTargetCompatibleForDirection(tokens, translation))
            return new ComposeResult(row.RowId, reader, false, string.Empty, sourceTokens.Length,
                plan.MatchedTokens, coverage, plan.PhraseSpans, plan.PhraseTokens, plan.WordFallbackTokens,
                plan.SpanLabels, plan.OrdinalKey, enumerated, capHit, fellBackToGreedy,
                "состав цели не подходит направлению", null);

        if (string.IsNullOrWhiteSpace(translation))
            return new ComposeResult(row.RowId, reader, false, string.Empty, sourceTokens.Length,
                plan.MatchedTokens, coverage, plan.PhraseSpans, plan.PhraseTokens, plan.WordFallbackTokens,
                plan.SpanLabels, plan.OrdinalKey, enumerated, capHit, fellBackToGreedy,
                "собранный текст пуст", null);

        bool? correct = row.Gold is null
            ? null
            : string.Equals(translation.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);

        return new ComposeResult(row.RowId, reader, true, translation, sourceTokens.Length,
            plan.MatchedTokens, coverage, plan.PhraseSpans, plan.PhraseTokens, plan.WordFallbackTokens,
            plan.SpanLabels, plan.OrdinalKey, enumerated, capHit, fellBackToGreedy, "сборка состоялась", correct);
    }

    private static ComposeResult Refused(PanelRow row, string reader, int sourceTokenCount, string refusal)
        => new(row.RowId, reader, false, string.Empty, sourceTokenCount, 0, 0.0, 0, 0, 0, [], [], 0, false, false, refusal, null);

    // The plan of the composition: what is taken, how much is covered, what the translation is glued of.
    private sealed record ComposePlan(
        List<string> Parts,
        int MatchedTokens,
        int PhraseSpans,
        int PhraseTokens,
        int WordFallbackTokens,
        List<string> SpanLabels,
        List<int> OrdinalKey);

    // ── Arm A: the greedy choice from left to right, verbatim as in the product ──────────
    private static ComposePlan BuildGreedyPlan(
        string[] sourceTokens,
        SemanticTokenSequence tokens,
        LearnedMaps maps,
        out int enumerated,
        out bool capHit)
    {
        enumerated = 0;
        capHit = false;

        // The product sorts the phrases by the descending length and takes the first suitable one.
        var ordered = maps.Phrases.OrderByDescending(p => p.SourceTokens.Length).ToArray();

        var parts = new List<string>();
        var spanLabels = new List<string>();
        var ordinalKey = new List<int>();
        var matchedTokens = 0;
        var phraseSpans = 0;
        var phraseTokens = 0;
        var wordFallbackTokens = 0;

        var i = 0;
        while (i < sourceTokens.Length)
        {
            var phrase = ordered.FirstOrDefault(entry => MatchesAt(sourceTokens, i, entry.SourceTokens));
            if (phrase is not null)
            {
                parts.Add(phrase.Target);
                spanLabels.Add($"[{i}..{i + phrase.SourceTokens.Length - 1}] {phrase.Key} -> {phrase.Target}");
                ordinalKey.Add(phrase.Ordinal);
                matchedTokens += phrase.SourceTokens.Length;
                phraseSpans++;
                phraseTokens += phrase.SourceTokens.Length;
                i += phrase.SourceTokens.Length;
                continue;
            }

            // Verbatim a product line: the index of the filtered list
            // is applied to the unfiltered one. This is a separate subcase P54.2,
            // here it is copied without changes in both arms.
            var token = tokens.Tokens[Math.Min(i, tokens.Tokens.Count - 1)];
            if (TryGetAcceptedWordMapping(token, maps, out var mapped))
            {
                parts.Add(mapped);
                matchedTokens++;
                wordFallbackTokens++;
                spanLabels.Add($"[{i}] слово {token.Word} -> {mapped}");
            }

            i++;
        }

        return new ComposePlan(parts, matchedTokens, phraseSpans, phraseTokens, wordFallbackTokens, spanLabels, ordinalKey);
    }

    // ── Arm B: the enumeration of non-intersecting segments and the choice of the best ────────────
    private static ComposePlan BuildEnumeratedPlan(
        string[] sourceTokens,
        SemanticTokenSequence tokens,
        LearnedMaps maps,
        out int enumerated,
        out bool capHit)
    {
        var segmentations = EnumerateSegmentations(sourceTokens, maps.Phrases, out capHit);
        enumerated = segmentations.Count;

        ComposePlan? best = null;
        (int Covered, int Spans, string OrdinalKey) bestKey = (-1, int.MaxValue, string.Empty);

        foreach (var segmentation in segmentations)
        {
            var plan = BuildPlanFromSegmentation(sourceTokens, tokens, maps, segmentation);
            var key = (
                Covered: plan.MatchedTokens,
                Spans: plan.PhraseSpans,
                OrdinalKey: string.Join(",", plan.OrdinalKey.Select(o => o.ToString("D4", CultureInfo.InvariantCulture))));

            // First the greatest number of covered source words, then the smallest
            // number of segments, then the smallest ordinal numbers of the correspondences
            // in the order of their appearance in the source string.
            var better = key.Covered > bestKey.Covered ||
                (key.Covered == bestKey.Covered && key.Spans < bestKey.Spans) ||
                (key.Covered == bestKey.Covered && key.Spans == bestKey.Spans &&
                 string.CompareOrdinal(key.OrdinalKey, bestKey.OrdinalKey) < 0);

            if (best is null || better)
            {
                best = plan;
                bestKey = key;
            }
        }

        return best ?? new ComposePlan([], 0, 0, 0, 0, [], []);
    }

    // All non-intersecting sets of segments of learned phrases. The limit of the enumeration is
    // 2^8 = 256 finished splits per request, as set by the card.
    private static List<List<(int Start, PhraseEntry Phrase)>> EnumerateSegmentations(
        string[] sourceTokens,
        IReadOnlyList<PhraseEntry> phrases,
        out bool capHit)
    {
        var results = new List<List<(int Start, PhraseEntry Phrase)>>();
        var current = new List<(int Start, PhraseEntry Phrase)>();
        var hit = false;

        void Walk(int i)
        {
            if (hit) return;
            if (i >= sourceTokens.Length)
            {
                if (results.Count >= EnumerationCap) { hit = true; return; }
                results.Add([.. current]);
                return;
            }

            // A position can stay uncovered by a segment of a phrase.
            Walk(i + 1);
            if (hit) return;

            foreach (var phrase in phrases)
            {
                if (!MatchesAt(sourceTokens, i, phrase.SourceTokens)) continue;
                current.Add((i, phrase));
                Walk(i + phrase.SourceTokens.Length);
                current.RemoveAt(current.Count - 1);
                if (hit) return;
            }
        }

        Walk(0);
        capHit = hit;
        return results;
    }

    // The composition of the translation by the chosen split: the segments of phrases in the order of the string,
    // the uncovered positions through the same fallback path by words as in the product.
    private static ComposePlan BuildPlanFromSegmentation(
        string[] sourceTokens,
        SemanticTokenSequence tokens,
        LearnedMaps maps,
        List<(int Start, PhraseEntry Phrase)> segmentation)
    {
        var byStart = segmentation.ToDictionary(s => s.Start, s => s.Phrase);

        var parts = new List<string>();
        var spanLabels = new List<string>();
        var ordinalKey = new List<int>();
        var matchedTokens = 0;
        var phraseSpans = 0;
        var phraseTokens = 0;
        var wordFallbackTokens = 0;

        var i = 0;
        while (i < sourceTokens.Length)
        {
            if (byStart.TryGetValue(i, out var phrase))
            {
                parts.Add(phrase.Target);
                spanLabels.Add($"[{i}..{i + phrase.SourceTokens.Length - 1}] {phrase.Key} -> {phrase.Target}");
                ordinalKey.Add(phrase.Ordinal);
                matchedTokens += phrase.SourceTokens.Length;
                phraseSpans++;
                phraseTokens += phrase.SourceTokens.Length;
                i += phrase.SourceTokens.Length;
                continue;
            }

            var token = tokens.Tokens[Math.Min(i, tokens.Tokens.Count - 1)];
            if (TryGetAcceptedWordMapping(token, maps, out var mapped))
            {
                parts.Add(mapped);
                matchedTokens++;
                wordFallbackTokens++;
                spanLabels.Add($"[{i}] слово {token.Word} -> {mapped}");
            }

            i++;
        }

        return new ComposePlan(parts, matchedTokens, phraseSpans, phraseTokens, wordFallbackTokens, spanLabels, ordinalKey);
    }

    // ── The learned maps from the product snapshot of the state ────────────────
    internal sealed record LearnedMaps(
        IReadOnlyList<PhraseEntry> Phrases,
        IReadOnlyDictionary<string, string> ExactSource,
        IReadOnlyDictionary<string, string> WordMap,
        IReadOnlyDictionary<string, string> SurfaceWordMap);

    private static LearnedMaps ReadLearnedMaps(TranslationMachineCheckpoint checkpoint)
    {
        var executor = checkpoint.Executors.First(e => e.Direction == Direction);

        // The ordinal numbers of the correspondences are assigned in advance by the order of the lessons.
        var lessonOrder = Lessons
            .Select((lesson, index) => (Key: NormalizeMapKey(lesson.Source), Ordinal: index + 1))
            .ToDictionary(x => x.Key, x => x.Ordinal, StringComparer.OrdinalIgnoreCase);

        var next = Lessons.Length + 1;
        var phrases = new List<PhraseEntry>();
        foreach (var entry in executor.PhraseMap)
        {
            var ordinal = lessonOrder.TryGetValue(entry.Key, out var known) ? known : next++;
            phrases.Add(new PhraseEntry(
                ordinal,
                entry.Key,
                entry.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                entry.Value));
        }

        return new LearnedMaps(
            phrases,
            executor.ExactSourceMap.ToDictionary(e => e.Key, e => e.Value, StringComparer.OrdinalIgnoreCase),
            executor.WordMap.ToDictionary(e => $"{e.Lemma}|{e.Concept}", e => e.Target, StringComparer.OrdinalIgnoreCase),
            executor.SurfaceWordMap.ToDictionary(e => e.Key, e => e.Value, StringComparer.OrdinalIgnoreCase));
    }

    // ── The independent exam through the ordinary product consumer ───────────
    private static IReadOnlyList<ConsumerAnswer> RunConsumerPanel(
        TranslationMachine machine,
        IReadOnlyList<PanelRow> rows,
        string armId)
    {
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException($"ветвь {armId}: обычный потребитель недоступен: {orchestratorResult.ErrorMessage}");

        var orchestrator = orchestratorResult.Value!;
        var answers = new List<ConsumerAnswer>(rows.Count);

        foreach (var row in rows)
        {
            var request = new LogicalOrchestratorRequest(
                RunId: $"p5401-{armId}-{row.RowId}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = SourceLang,
                    ["target_language"] = TargetLang,
                    ["topic_domain"] = Topic
                });

            _consumerCalls += 1;
            var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            if (!run.IsSuccess)
                throw new InvalidOperationException($"ветвь {armId}, строка {row.RowId}: {run.ErrorMessage}");

            var value = run.Value!;
            var text = value.FinalHumanResult ?? string.Empty;
            var flowMetrics = value.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterId = flowMetrics.TryGetValue("adapter_id", out var ad) ? ad : "не сообщено";
            var confidence = flowMetrics.TryGetValue("confidence", out var cf) &&
                double.TryParse(cf, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0.0;

            // The reference is not substituted into the answer: the actual text is compared.
            bool? exactCorrect = row.Gold is null
                ? null
                : string.Equals(text.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);
            var accepted = string.Equals(value.OverallVerdict, "TRANSLATED", StringComparison.Ordinal);
            var outcome = exactCorrect == true
                ? "верно"
                : exactCorrect == false
                    ? (accepted ? "ложное принятие" : "честный отказ")
                    : (accepted ? "ответ принят, эталон не задан" : "отказ, эталон не задан");

            answers.Add(new ConsumerAnswer(
                row.RowId, row.Source, row.Kind, row.Gold,
                text, adapterId, value.OverallVerdict, confidence, exactCorrect, outcome));
        }

        return answers;
    }

    // ── Building the training records by the common input of set 35 ──────────────────
    private static TranslationLearningBatch BuildBatch(string batchId, IReadOnlyList<TranslationLearningExample> examples)
        => new(batchId, TranslationMachine.DomainTag, examples, [SourceId]);

    private static TranslationLearningExample BuildExample(LessonPair pair)
    {
        var signature = new TranslationSemanticTokenizer().Tokenize(pair.Source, SourceLang).Signature;
        // The phrase correspondence is set by the card verbatim for every lesson.
        var phraseMappings = new[] { new ExecutorPhraseMapping(pair.Source, pair.Target) };
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(pair.Target, 0.95, null, phraseMappings), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // ── The snapshot of the state ──────────────────────────────────────────────────────
    private static StateView Snapshot(TranslationMachine machine)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException($"состояние недоступно: {exported.ErrorMessage}");
        var c = exported.Value!;
        var executor = c.Executors.FirstOrDefault(e => e.Direction == Direction);

        return new StateView(
            Sha256: Sha256(StableState(c)),
            Version: c.Version,
            HasStructuredTraining: c.HasStructuredTraining,
            KnnEntries: c.KnnStore.Entries.Select(e => $"{e.Signature} :: {e.Source} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            PhraseMap: executor?.PhraseMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            ExactSourceMap: executor?.ExactSourceMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            WordMap: executor?.WordMap.Select(e => $"{e.Lemma}/{e.Concept} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            SurfaceWordMap: executor?.SurfaceWordMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            TrainingHistory: c.TrainingHistory.Select(h => $"{h.BatchId}: строк {h.RowsTrained}, точность {h.AccuracyBefore.ToString("F4", CultureInfo.InvariantCulture)} -> {h.AccuracyAfter.ToString("F4", CultureInfo.InvariantCulture)}").ToArray(),
            StructuredTrainingIdentities: (c.StructuredTrainingIdentities ?? [])
                .Select(i => $"{i.ExampleId} | {i.UnitId} | {i.BatchId} | {i.SourceId}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray());
    }

    // The limit of a constant answer: the best result of the strategy "always one and the same thing".
    private static (int Exact, string Answer) ConstantAnswerCeiling()
    {
        var candidates = Panel.Where(r => r.Gold is not null).Select(r => r.Gold!).Distinct(StringComparer.Ordinal).Append(string.Empty);
        var best = (Exact: -1, Answer: string.Empty);
        foreach (var candidate in candidates)
        {
            var exact = Panel.Count(r => r.Gold is not null &&
                string.Equals(candidate.Trim(), r.Gold, StringComparison.OrdinalIgnoreCase));
            if (exact > best.Exact) best = (exact, candidate);
        }
        return best;
    }

    // ── Verbatim copies of the product auxiliary rules ────────────────────
    //
    // The source: 27.TranslationDomain/TranslationTrainedUnits.cs.

    private static bool MatchesAt(IReadOnlyList<string> sourceTokens, int start, IReadOnlyList<string> phraseTokens)
    {
        if (start + phraseTokens.Count > sourceTokens.Count)
            return false;

        for (var j = 0; j < phraseTokens.Count; j++)
            if (!string.Equals(sourceTokens[start + j], phraseTokens[j], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    // The fallback path by words. In this experiment the word dictionaries are empty: the lessons of the card
    // set only the phrase correspondences. That the dictionaries are empty is checked by the guard,
    // so the simplified admission check cannot affect anything here.
    private static bool TryGetAcceptedWordMapping(SemanticToken token, LearnedMaps maps, out string mapped)
    {
        var lemmaKey = NormalizeMapKey(token.Lemma);
        var wordKey = NormalizeMapKey(token.Word);

        if (maps.WordMap.TryGetValue($"{lemmaKey}|{token.Concept}", out var byLemma) && !string.IsNullOrWhiteSpace(byLemma))
        {
            mapped = byLemma;
            return true;
        }

        if (maps.WordMap.TryGetValue($"{wordKey}|{token.Concept}", out var byWord) && !string.IsNullOrWhiteSpace(byWord))
        {
            mapped = byWord;
            return true;
        }

        if (maps.SurfaceWordMap.TryGetValue(lemmaKey, out var bySurfaceLemma) && !string.IsNullOrWhiteSpace(bySurfaceLemma))
        {
            mapped = bySurfaceLemma;
            return true;
        }

        if (maps.SurfaceWordMap.TryGetValue(wordKey, out var bySurfaceWord) && !string.IsNullOrWhiteSpace(bySurfaceWord))
        {
            mapped = bySurfaceWord;
            return true;
        }

        mapped = string.Empty;
        return false;
    }

    private static string NormalizeComposedTranslation(string value)
        => string.Join(" ", (value ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace(" !", "!", StringComparison.Ordinal)
            .Replace(" .", ".", StringComparison.Ordinal)
            .Replace(" ,", ",", StringComparison.Ordinal);

    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'Ѐ' and <= 'ӿ');

    private static bool IsPhraseMapTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
            return false;

        // The direction of the experiment is English → Russian.
        return ContainsCyrillic(translation) && !LooksLikeCopiedSource(sourceTokens, translation);
    }

    private static bool LooksLikeCopiedSource(SemanticTokenSequence sourceTokens, string translation)
    {
        var sourceWords = sourceTokens.Tokens
            .Where(token => token.Pos != TranslationPos.CODE_IDENTIFIER)
            .Select(token => NormalizeMapKey(token.Word))
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targetWords = NormalizeMapKey(translation)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (sourceWords.Count == 0 || targetWords.Count == 0)
            return false;

        var overlap = sourceWords.Intersect(targetWords, StringComparer.OrdinalIgnoreCase).Count();
        return overlap / (double)Math.Max(sourceWords.Count, targetWords.Count) >= 0.80;
    }

    private static string NormalizeMapKey(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (LooksLikeUtf8Mojibake(trimmed))
            return string.Join(" ", trimmed
                .ToLowerInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => token.Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '(', ')', '[', ']'))
                .Where(token => !string.IsNullOrWhiteSpace(token)));

        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool LooksLikeUtf8Mojibake(string value)
        => (value ?? string.Empty).Contains("Ð", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ñ", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ã", StringComparison.Ordinal);

    // A stable fingerprint of the learned state: the timestamp of the export and
    // the clock readings from the training history are excluded.
    private static string StableState(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(new
        {
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            История = checkpoint.TrainingHistory
                .Select(h => new { h.BatchId, h.RowsTrained, h.AccuracyBefore, h.AccuracyAfter, h.PromotedUnitIds })
                .ToArray(),
            checkpoint.StructuredTrainingIdentities
        }, Stable);

    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // All saved JSON files are written at once with Unix line feeds.
    private static void WriteJson(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, Pretty);
        var lf = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!lf.EndsWith('\n')) lf += "\n";
        File.WriteAllText(path, lf, new UTF8Encoding(false));
    }
}
