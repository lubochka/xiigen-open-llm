// The isolated host of experiment P69-PRIMARY-01, subcase 69.1.
// The product code does not change. The only factor is the expression of the embedding window
// in the narrow copy src/ExperimentalEmbeddingWindowModel.cs.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using P6901.Experimental;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

namespace P6901;

// The input of the trained question-answer unit: the found context and the question.
public sealed record ContextQuestion(string Context, string Question);

// One document of the search panel.
public sealed record Doc(string Id, string Text);

public static class Program
{
    private static string _r = "";
    private static readonly List<object> _stages = new();
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    private const string UnitId = "p6901-doc-fact-qa";
    private const string UnitRole = "doc-fact-answer-reader";
    private const string DomainTag = "documentation-cedar";
    private const string RunId = "P6901-attempt-0001";

    // The common opening of all long documents. It is verbatim the same in all four.
    private const string CommonPrefix =
        "Project Cedar quarterly source bundle. This bundle collects the records that the review board keeps for the project. " +
        "Every record in this bundle repeats the same opening header so that the bundle can be checked for completeness. " +
        "The opening header lists the bundle name, the review board, the archive shelf and the retention period. " +
        "The bundle name is the quarterly source bundle. The review board is the internal records board. " +
        "The archive shelf is shelf seven. The retention period is seven years. " +
        "The opening header carries no project decision and no project detail. " +
        "The project decision and the project detail are recorded at the end of each record.\n";

    private static readonly string[] FactKeys = { "Cedar owner", "Cedar status", "Cedar release", "Cedar language" };
    private static readonly string[] Gold = { "Dana", "approved", "Friday", "C#" };
    private static readonly string[] FactTails =
    {
        "Record detail: Cedar owner is Dana.",
        "Record detail: Cedar status is approved.",
        "Record detail: Cedar release is Friday.",
        "Record detail: Cedar language is C#."
    };
    private static readonly string[] ShortTexts =
    {
        "Cedar owner is Dana.",
        "Cedar status is approved.",
        "Cedar release is Friday.",
        "Cedar language is C#."
    };
    // The examination questions DOC-FACT. They are not passed to the learner and are not presented to the tokenizer.
    private static readonly string[] ExamQuestions =
    {
        "Who owns Cedar?",
        "What is Cedar status?",
        "When is Cedar released?",
        "What language does Cedar use?"
    };
    private static readonly string[] DocIds = { "doc-owner", "doc-status", "doc-release", "doc-language" };

    public static int Main(string[] args)
    {
        _r = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        Directory.CreateDirectory(_r);
        var overall = Stopwatch.StartNew();
        try
        {
            return Run(overall);
        }
        catch (Exception ex)
        {
            WriteJson("status.json", new
            {
                execution_status = "FAILED",
                stage = "unhandled",
                error = ex.Message,
                error_type = ex.GetType().FullName,
                stack = ex.StackTrace,
                elapsed_ms = overall.Elapsed.TotalMilliseconds
            });
            Console.Error.WriteLine("ЭТАП НЕ ЗАВЕРШЁН: " + ex);
            return 21;
        }
    }

    private static int Run(Stopwatch overall)
    {
        // ---------- Stage 1: the frozen model, the tokenizer, the set ----------
        var cfg = new ModelConfig
        {
            VocabSize = 320, ContextLen = 128, HiddenDim = 32,
            NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 64
        };
        var model = new LlmModel(cfg);
        var maxLen = Math.Min(64, cfg.ContextLen);   // exactly as in the product, line 131

        var longDocs = new List<Doc>();
        for (var i = 0; i < 4; i++) longDocs.Add(new Doc(DocIds[i], CommonPrefix + FactTails[i]));
        var shortDocs = new List<Doc>();
        for (var i = 0; i < 4; i++) shortDocs.Add(new Doc(DocIds[i], ShortTexts[i]));

        // The tokenizer BPE320 is trained only on the training part: the long documents
        // and the training questions. The examination questions do not enter this text.
        var trainCorpus = string.Join("\n", longDocs.Select(d => d.Text).Concat(FactKeys));
        var tokenizer = new BpeTokenizer();
        var tokTimer = Stopwatch.StartNew();
        tokenizer.Train(trainCorpus, vocabSize: 320);
        tokTimer.Stop();

        var examLeak = ExamQuestions.Any(q => trainCorpus.Contains(q, StringComparison.Ordinal));

        // The measured length of the common opening in token codes.
        var docIds = longDocs.Select(d => tokenizer.Encode(d.Text)).ToList();
        var commonPrefixLen = 0;
        while (docIds.All(l => l.Count > commonPrefixLen)
               && docIds.Skip(1).All(l => l[commonPrefixLen] == docIds[0][commonPrefixLen]))
            commonPrefixLen++;

        // ---------- Stage 2: the equality of the start (the checkpoint) ----------
        var startControl = Fingerprint(model, "control", out var sumControl, out var fileShaControl);

        // ---------- Stage 3: the cold controls before training ----------
        var coldTrain = KnnLogicalUnit<ContextQuestion, string>.Train(
            UnitId, UnitRole, DomainTag,
            Array.Empty<LogicalKnnTrainingExample<ContextQuestion, string>>(),
            Selector, vectorDimensions: 64, k: 1, confidenceFloor: 0.70);

        var coldObservations = new List<object>();
        for (var i = 0; i < 4; i++)
            coldObservations.Add(new
            {
                question = ExamQuestions[i],
                gold = Gold[i],
                observation = "NO_TRAINED_UNIT",
                answer = (string?)null,
                correct = false,
                reason = coldTrain.IsSuccess ? "обученный экземпляр неожидаемо создан на пустом наборе" : coldTrain.ErrorCode
            });

        // ---------- Stage 4: training the question-answer memory ----------
        var lessons = new List<LogicalKnnTrainingExample<ContextQuestion, string>>();
        for (var i = 0; i < 4; i++)
            lessons.Add(new LogicalKnnTrainingExample<ContextQuestion, string>(
                "doc-fact-0" + (i + 1),
                new ContextQuestion(longDocs[i].Text, FactKeys[i]),
                Gold[i],
                new[] { "DOC_FACT_READ" },
                new[] { DomainTag },
                new[] { "evidence-" + DocIds[i] }));

        var allocBefore = GC.GetTotalAllocatedBytes();
        var trainTimer = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<ContextQuestion, string>.Train(
            UnitId, UnitRole, DomainTag, lessons, Selector,
            vectorDimensions: 64, k: 1, confidenceFloor: 0.70);
        trainTimer.Stop();
        var allocAfter = GC.GetTotalAllocatedBytes();

        if (!trained.IsSuccess)
        {
            WriteJson("status.json", new
            {
                execution_status = "FAILED",
                learning_validity = "INVALID_NO_TRAINING",
                stage = "train-qa-unit",
                error_code = trained.ErrorCode,
                error = trained.ErrorMessage
            });
            Console.Error.WriteLine("ЭТАП НЕ ЗАВЕРШЁН: обучение памяти отклонено: " + trained.ErrorCode);
            return 22;
        }
        var unit = trained.Value!;
        var unitFingerprintAfterTrain = UnitFingerprint(unit);

        // ---------- Stage 5: the trained exact control (before the contrast) ----------
        var learnedControls = new List<object>();
        var learnedCorrect = 0;
        for (var i = 0; i < 4; i++)
        {
            var sw = Stopwatch.StartNew();
            var res = Ask(unit, new ContextQuestion(longDocs[i].Text, FactKeys[i]));
            sw.Stop();
            var ok = res.IsSuccess && string.Equals(res.Value!.Output, Gold[i], StringComparison.Ordinal);
            if (ok) learnedCorrect++;
            learnedControls.Add(new
            {
                exact_lesson_input = DocIds[i],
                question = FactKeys[i],
                gold = Gold[i],
                answer = res.IsSuccess ? res.Value!.Output : null,
                confidence = res.IsSuccess ? res.Value!.Confidence : (double?)null,
                warnings = res.IsSuccess ? res.Value!.Warnings : new[] { res.ErrorCode },
                correct = ok,
                latency_ms = sw.Elapsed.TotalMilliseconds
            });
        }

        WriteJson("before.json", new
        {
            опыт = "P69-PRIMARY-01 / 69.1",
            профиль = "D09 DOC-FACT",
            модель = new
            {
                cfg.VocabSize, cfg.ContextLen, cfg.HiddenDim, cfg.NumLayers,
                cfg.NumHeads, cfg.NumKvHeads, cfg.FfnHiddenDim, cfg.HeadDim,
                окно_встраивания_maxLen = maxLen,
                окно_взято_как = "min(64, ContextLen) — как в 18.CapabilityTraining/LlmIngredientLogicalUnits.cs строка 131"
            },
            токенизатор = new
            {
                vocab_size_запрошен = 320,
                vocab_size_фактический = tokenizer.VocabSize,
                обучен_на = "4 длинных документа + 4 обучающих вопроса",
                экзамен_попал_в_обучающий_текст = examLeak,
                состояние_sha256 = tokenizer.ComputeStateSha256(),
                время_обучения_мс = tokTimer.Elapsed.TotalMilliseconds
            },
            набор = new
            {
                длинные_документы = longDocs.Select((d, i) => new
                {
                    d.Id,
                    всего_кодов = docIds[i].Count,
                    текст = d.Text
                }),
                короткие_документы = shortDocs.Select(d => new
                {
                    d.Id,
                    всего_кодов = tokenizer.Encode(d.Text).Count,
                    текст = d.Text
                }),
                общий_зачин_кодов = commonPrefixLen,
                требуется_не_меньше = maxLen,
                целевое_значение_паспорта = maxLen + 8,
                обучающие_вопросы = FactKeys,
                экзаменационные_вопросы = ExamQuestions,
                эталон = Gold
            },
            равенство_старта_контроль = startControl,
            холодные_контроли = new
            {
                обучение_на_пустом_наборе_успешно = coldTrain.IsSuccess,
                код_отказа = coldTrain.ErrorCode,
                текст_отказа = coldTrain.ErrorMessage,
                наблюдения = coldObservations
            },
            обучение_памяти = new
            {
                уроков = lessons.Count,
                принято_в_память = unit.Manifest.TrainingExampleCount,
                нейронных_обновлений = 0,
                время_мс = trainTimer.Elapsed.TotalMilliseconds,
                время_мс_по_описи = unit.Manifest.TrainingTimeMs,
                выделено_байт_по_описи = unit.Manifest.ManagedAllocationBytes,
                выделено_байт_по_процессу = allocAfter - allocBefore,
                размерность_вектора = unit.Manifest.VectorDimensions,
                k = unit.Manifest.K,
                порог_уверенности = unit.Manifest.ConfidenceFloor,
                составные_части = unit.Manifest.IngredientIds,
                отпечаток_памяти = unitFingerprintAfterTrain
            },
            обученный_точный_контроль = new
            {
                точных = learnedCorrect,
                из = 4,
                строки = learnedControls
            }
        });

        // ---------- The condition of an invalid start ----------
        var invalid = new List<string>();
        if (learnedCorrect != 4)
            invalid.Add($"обученный точный контроль {learnedCorrect}/4 до контраста");
        if (commonPrefixLen < maxLen)
            invalid.Add($"общий зачин {commonPrefixLen} кодов меньше окна {maxLen}");
        if (examLeak)
            invalid.Add("экзаменационный вопрос попал в обучающий текст токенизатора");
        if (invalid.Count > 0)
        {
            WriteJson("status.json", new
            {
                execution_status = "PARTIAL",
                learning_validity = "INVALID_UNQUALIFIED_BEFORE",
                hypothesis_status = "OPEN",
                invalid_start = true,
                причины = invalid,
                обученный_точный_контроль = learnedCorrect + "/4",
                общий_зачин_кодов = commonPrefixLen,
                окно = maxLen
            });
            Console.Error.WriteLine("INVALID_START: " + string.Join("; ", invalid));
            return 23;
        }

        // ---------- Stage 6: the contrast of A and B ----------
        var armResults = new List<object>();
        object startA = null;
        object startB = null;
        string sumA = null, sumB = null, fileShaA = null, fileShaB = null;
        string retentionA = null;
        string retentionB = null;
        var summary = new Dictionary<string, object>();
        var queryShas = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var answerStrings = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var fallbackByRun = new Dictionary<string, object>(StringComparer.Ordinal);
        var fallbackAnyTotal = 0;
        var fallbackHashTotal = 0;

        foreach (var group in new[] { "длинные", "короткие" })
        {
            var docs = group == "длинные" ? longDocs : shortDocs;
            foreach (var arm in new[] { "A", "B" })
            {
                if (group == "длинные" && arm == "A") startA = Fingerprint(model, "arm-A", out sumA, out fileShaA);
                if (group == "длинные" && arm == "B") startB = Fingerprint(model, "arm-B", out sumB, out fileShaB);

                var embedder = new ExperimentalEmbeddingWindowModel(model, tokenizer, maxLen);
                embedder.ExperimentArm = arm;

                var index = new HnswIndex(m: 8, efConstruction: 32, efSearch: 16);
                var embedTimer = Stopwatch.StartNew();
                long embeddedIds = 0;
                var docRows = new List<object>();
                var docVectorShas = new List<string>();
                foreach (var d in docs)
                {
                    // These are exactly the three actions that the product 08.GraphRag/Indexer.cs does:
                    // build the text of a node, embed it and add the vector to the index.
                    var vec = embedder.Embed(d.Text);
                    index.Add(vec, d.Id, new Dictionary<string, string> { ["name"] = d.Id, ["type"] = "record", ["filePath"] = d.Id + ".md" });
                    var ids = tokenizer.Encode(d.Text);
                    embeddedIds += Math.Min(ids.Count, maxLen);
                    docVectorShas.Add(Sha256Floats(vec));
                    docRows.Add(new
                    {
                        id = d.Id,
                        всего_кодов = ids.Count,
                        обрезка_сработала = ids.Count > maxLen,
                        окно_кодов_пересчёт_host = WindowOf(ids, maxLen, arm),
                        выброшено_кодов_позиции = DroppedRange(ids.Count, maxLen, arm),
                        вектор_sha256 = Sha256Floats(vec),
                        вектор = vec.Select(v => Math.Round(v, 6))
                    });
                }
                embedTimer.Stop();

                // The control of validity: the fallback path of a zero vector in the documents.
                var docFallbackAny = embedder.FallbackAnyCount;
                var docFallbackHash = embedder.FallbackHashCount;

                var indexPath = Path.Combine(_r, $"index-{group}-{arm}.json");
                index.Save(indexPath);

                var distinctDocVectors = docVectorShas.Distinct(StringComparer.Ordinal).Count();

                var rows = new List<object>();
                var correct = 0;
                var retrievalCorrect = 0;
                double retrLatency = 0, answerLatency = 0;
                var qShas = new List<string>();
                var aStrings = new List<string>();
                for (var i = 0; i < 4; i++)
                {
                    var rsw = Stopwatch.StartNew();
                    var qv = embedder.Embed(ExamQuestions[i]);
                    var hits = index.Search(qv, docs.Count);
                    rsw.Stop();
                    retrLatency += rsw.Elapsed.TotalMilliseconds;

                    var retrievedId = hits.Count > 0 ? hits[0].id : null;
                    // The context is the full text of the found document, as the ContextText of the product
                    // is assembled from the RawText of a node and not from the embedding window.
                    var context = retrievedId == null ? "" : docs.First(d => d.Id == retrievedId).Text;
                    var retrOk = string.Equals(retrievedId, DocIds[i], StringComparison.Ordinal);
                    if (retrOk) retrievalCorrect++;

                    var asw = Stopwatch.StartNew();
                    var res = Ask(unit, new ContextQuestion(context, ExamQuestions[i]));
                    asw.Stop();
                    answerLatency += asw.Elapsed.TotalMilliseconds;

                    var ok = res.IsSuccess && string.Equals(res.Value!.Output, Gold[i], StringComparison.Ordinal);
                    if (ok) correct++;
                    qShas.Add(Sha256Floats(qv));
                    aStrings.Add(res.IsSuccess ? res.Value!.Output : "ОШИБКА:" + res.ErrorCode);
                    rows.Add(new
                    {
                        вопрос = ExamQuestions[i],
                        эталон = Gold[i],
                        ожидаемый_документ = DocIds[i],
                        найденный_документ = retrievedId,
                        поиск_верен = retrOk,
                        вектор_запроса_sha256 = Sha256Floats(qv),
                        найденные = hits.Select(h => new { h.id, score = Math.Round(h.score, 6) }),
                        ответ_обученной_единицы = res.IsSuccess ? res.Value!.Output : null,
                        уверенность = res.IsSuccess ? res.Value!.Confidence : (double?)null,
                        предупреждения = res.IsSuccess ? res.Value!.Warnings : new[] { res.ErrorCode },
                        доказательства = res.IsSuccess ? res.Value!.EvidenceIds : Array.Empty<string>(),
                        ответ_верен = ok,
                        критическая_ошибка = !ok,
                        задержка_поиска_мс = rsw.Elapsed.TotalMilliseconds,
                        задержка_ответа_мс = asw.Elapsed.TotalMilliseconds
                    });
                }

                if (group == "длинные" && arm == "A") retentionA = UnitFingerprint(unit);
                if (group == "длинные" && arm == "B") retentionB = UnitFingerprint(unit);

                // The control of validity: the fallback path in the requests is the increment
                // of the counters after the phase of the documents.
                var queryFallbackAny = embedder.FallbackAnyCount - docFallbackAny;
                var queryFallbackHash = embedder.FallbackHashCount - docFallbackHash;
                fallbackAnyTotal += embedder.FallbackAnyCount;
                fallbackHashTotal += embedder.FallbackHashCount;
                fallbackByRun[$"{group}-{arm}"] = new
                {
                    резерв_у_документов = docFallbackAny,
                    резерв_хэша_у_документов = docFallbackHash,
                    резерв_у_запросов = queryFallbackAny,
                    резерв_хэша_у_запросов = queryFallbackHash,
                    ожидалось = 0
                };

                queryShas[$"{group}-{arm}"] = qShas;
                answerStrings[$"{group}-{arm}"] = aStrings;

                summary[$"{group}-{arm}"] = new
                {
                    ответов_верно = correct,
                    поиск_верно = retrievalCorrect,
                    из = 4,
                    различных_векторов_документов = distinctDocVectors,
                    документов = docs.Count,
                    резерв_нулевого_вектора_всего = embedder.FallbackAnyCount,
                    резерв_хэша_всего = embedder.FallbackHashCount
                };

                armResults.Add(new
                {
                    группа = group,
                    плечо = arm,
                    окно = arm == "A" ? $"первые {maxLen} кодов" : $"первые {maxLen / 2} + последние {maxLen - maxLen / 2} кодов",
                    документы = docRows,
                    различных_векторов_документов = distinctDocVectors,
                    построение_указателя = new
                    {
                        m = 8, efConstruction = 32, efSearch = 16,
                        записей = index.Count,
                        файл = Path.GetFileName(indexPath),
                        байт = new FileInfo(indexPath).Length,
                        время_встраивания_мс = embedTimer.Elapsed.TotalMilliseconds,
                        кодов_встроено = embeddedIds,
                        кодов_в_секунду = embedTimer.Elapsed.TotalSeconds > 0
                            ? Math.Round(embeddedIds / embedTimer.Elapsed.TotalSeconds, 2) : (double?)null
                    },
                    ответов_верно = correct,
                    поиск_верно = retrievalCorrect,
                    из = 4,
                    суммарная_задержка_поиска_мс = Math.Round(retrLatency, 3),
                    суммарная_задержка_ответа_мс = Math.Round(answerLatency, 3),
                    контроль_резервного_пути = fallbackByRun[$"{group}-{arm}"],
                    строки = rows
                });
            }
        }

        var startAfter = Fingerprint(model, "after", out var sumAfter, out var fileShaAfter);
        var proc = Process.GetCurrentProcess();

        // ---------- The controls of validity after the contrast ----------
        var startEqualByChecksum =
            string.Equals(sumControl, sumA, StringComparison.Ordinal)
            && string.Equals(sumControl, sumB, StringComparison.Ordinal)
            && string.Equals(sumControl, sumAfter, StringComparison.Ordinal);
        var startEqualByFile =
            string.Equals(fileShaControl, fileShaA, StringComparison.Ordinal)
            && string.Equals(fileShaControl, fileShaB, StringComparison.Ordinal)
            && string.Equals(fileShaControl, fileShaAfter, StringComparison.Ordinal);

        // A request is shorter than the window, so the cut is not applied to it: the vectors of a request
        // must match between the arms. A divergence would mean a leak of the factor.
        var queryVectorsEqualLong = queryShas["длинные-A"].SequenceEqual(queryShas["длинные-B"], StringComparer.Ordinal);
        var queryVectorsEqualShort = queryShas["короткие-A"].SequenceEqual(queryShas["короткие-B"], StringComparer.Ordinal);
        // The negative control: without a cut the arms must give the same answers.
        var shortAnswersIdentical = answerStrings["короткие-A"].SequenceEqual(answerStrings["короткие-B"], StringComparer.Ordinal);

        var validityBreaches = new List<string>();
        if (fallbackAnyTotal > 0)
            validityBreaches.Add($"резервный путь нулевого вектора сработал {fallbackAnyTotal} раз: вектор дал не энкодер, вывод о причине недействителен");
        if (fallbackHashTotal > 0)
            validityBreaches.Add($"ветка хэша строки сработала {fallbackHashTotal} раз: хэш рандомизирован на процесс, векторы невоспроизводимы между прогонами");
        if (!startEqualByChecksum)
            validityBreaches.Add("свёртка параметров различается у контроля и плеч: старт не равен");
        if (!queryVectorsEqualLong || !queryVectorsEqualShort)
            validityBreaches.Add("векторы запроса различаются между плечами: фактор вышел за пределы обрезки");
        if (!shortAnswersIdentical)
            validityBreaches.Add("отрицательный контроль нарушен: без обрезки плечи дали разные ответы");

        WriteJson("arms.json", new { плечи = armResults });

        WriteJson("after.json", new
        {
            равенство_старта = new { контроль = startControl, плечо_A = startA, плечо_B = startB, после_всего = startAfter },
            удержание_памяти = new
            {
                отпечаток_после_обучения = unitFingerprintAfterTrain,
                отпечаток_сразу_после_плеча_A = retentionA,
                отпечаток_сразу_после_плеча_B = retentionB,
                совпадает = string.Equals(unitFingerprintAfterTrain, retentionA, StringComparison.Ordinal)
                            && string.Equals(unitFingerprintAfterTrain, retentionB, StringComparison.Ordinal),
                как_проверено = "один и тот же экземпляр обученной единицы использован обоими плечами; отпечаток описи памяти снят сразу после каждого вмешательства, до любого восстановления; повторные ответы не расходовались (бюджет 24 ответа)"
            },
            контроли_действительности = new
            {
                равенство_старта_по_свёртке_параметров = startEqualByChecksum,
                равенство_старта_по_файлу_весов = startEqualByFile,
                примечание_о_файле = "свёртка параметров считается прямо по значениям весов и от содержимого контейнера не зависит; при расхождении именно она является решающим доказательством равенства старта",
                резерв_нулевого_вектора_всего = fallbackAnyTotal,
                резерв_хэша_строки_всего = fallbackHashTotal,
                резерв_ожидалось = 0,
                резерв_по_прогонам = fallbackByRun,
                векторы_запроса_совпали_длинные = queryVectorsEqualLong,
                векторы_запроса_совпали_короткие = queryVectorsEqualShort,
                отрицательный_контроль_ответы_коротких_совпали = shortAnswersIdentical,
                ответы_коротких_A = answerStrings["короткие-A"],
                ответы_коротких_B = answerStrings["короткие-B"],
                нарушения = validityBreaches,
                вывод_о_причине_действителен = validityBreaches.Count == 0
            },
            итог = summary,
            ресурсы = new
            {
                пик_рабочего_набора_байт = proc.PeakWorkingSet64,
                рабочий_набор_байт = proc.WorkingSet64,
                всего_выделено_байт = GC.GetTotalAllocatedBytes(),
                время_всего_мс = overall.Elapsed.TotalMilliseconds
            }
        });

        // ---------- Stage 7: the measurements M(D09) ----------
        var paramCount = model.GetCheckpointParameterEntries().Sum(e => (long)e.Parameter.Value.Data.Length);
        WriteJson("metrics.json", new
        {
            опыт = "P69-PRIMARY-01 / 69.1",
            профиль_проверки = "D09 — ответы по источникам, факты проекта Cedar",
            домен = "Документация",
            скорость_обучения = new
            {
                нейронных_обновлений = 0,
                секунд_на_обновление = (double?)null,
                причина = "обучение здесь — запись примеров в память обучаемой единицы; нейронных обновлений ноль по паспорту",
                принятых_примеров = unit.Manifest.TrainingExampleCount,
                секунд_на_принятый_пример = Math.Round(trainTimer.Elapsed.TotalSeconds / Math.Max(1, unit.Manifest.TrainingExampleCount), 6),
                время_записи_памяти_мс = trainTimer.Elapsed.TotalMilliseconds,
                время_обучения_токенизатора_мс = tokTimer.Elapsed.TotalMilliseconds,
                время_до_качества = "не применимо: обновлений 0, качество задано одной записью памяти",
                задержка_операции_мс = summary.Count > 0 ? "см. arms.json: задержка_поиска_мс и задержка_ответа_мс по каждой строке" : "не измерено"
            },
            предметная_точность = summary,
            память_и_состояние = new
            {
                пик_рабочего_набора_байт = proc.PeakWorkingSet64,
                всего_выделено_байт = GC.GetTotalAllocatedBytes(),
                VRAM = "не применимо: расчёт на процессоре, графического устройства опыт не использует",
                байт_контрольной_точки_модели = startControl,
                параметров_модели_всего = paramCount,
                параметров_обучаемых = 0,
                байт_указателя_по_плечам = "см. arms.json: построение_указателя.байт"
            },
            слои_и_уровни = new
            {
                слоёв_модели_всего = cfg.NumLayers,
                слоёв_модели_обучаемых = 0,
                правило_счёта = "блоки трансформера ModelConfig.NumLayers; модель заморожена, обновлений ноль",
                уровень_единицы = "уровень 2 — ILogicalUnit<ContextQuestion,string>",
                экземпляров_уровня_2 = 1,
                фактическая_глубина_исполнения = 1,
                до_равно_после = true,
                причина = "фактор меняет только выражение окна встраивания; архитектура уровней не менялась"
            },
            контроль_резервного_пути_встраивания = new
            {
                смысл = "сколько раз норма вектора оказалась не больше 1e-6 и вектор собрал резервный путь, а не выученный энкодер; отдельно — ветка хэша строки, рандомизированного на процесс",
                резерв_всего = fallbackAnyTotal,
                резерв_хэша_всего = fallbackHashTotal,
                ожидалось = 0,
                по_прогонам = fallbackByRun,
                если_не_ноль = "вывод о причине недействителен: найденный документ определился не энкодером, а резервным путём"
            },
            граница = new
            {
                измерялось = "выбор документа родным указателем приближённых соседей и ответ родной обученной единицы на найденном контексте",
                не_измерялось = new[]
                {
                    "родной HybridRetriever.ContextText не участвовал: продуктовые Indexer/LocalSearch/GlobalSearch принимают конкретный тип Embeddings.EmbeddingModel, а Embed/EmbedBatch не виртуальные, поэтому узкую копию окна в них не подставить",
                    "факт только в середине длинного текста (возможная потеря плеча B) — отдельная группа в бюджет 24 ответов не входит",
                    "повторные прогоны и разброс по запускам"
                }
            }
        });

        var causalValid = validityBreaches.Count == 0;
        WriteJson("status.json", new
        {
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            единица = "KnnLogicalUnit<ContextQuestion,string> " + UnitId,
            hypothesis_status = causalValid
                ? "см. report.md: сравнение плеч выполнено полностью при пройденных контролях"
                : "OPEN — контроль действительности не пройден",
            вывод_о_причине_действителен = causalValid,
            нарушения_действительности = validityBreaches,
            raw_before_after = new[] { "before.json", "arms.json", "after.json", "metrics.json" },
            холодные = "4 наблюдения NO_TRAINED_UNIT (" + coldTrain.ErrorCode + ")",
            обученный_точный_контроль = learnedCorrect + "/4",
            итог = summary,
            равенство_старта_свёртка_совпала = startEqualByChecksum,
            равенство_старта_файл_совпал = startEqualByFile,
            резерв_нулевого_вектора_всего = fallbackAnyTotal,
            резерв_хэша_строки_всего = fallbackHashTotal,
            elapsed_ms = overall.Elapsed.TotalMilliseconds
        });

        Console.WriteLine("P6901 завершён. Обученный точный контроль: " + learnedCorrect + "/4.");
        Console.WriteLine("Равенство старта по свёртке параметров: " + startEqualByChecksum + "; по файлу весов: " + startEqualByFile + ".");
        Console.WriteLine("Резервный путь нулевого вектора: " + fallbackAnyTotal + " (ожидалось 0); ветка хэша: " + fallbackHashTotal + " (ожидалось 0).");
        foreach (var kv in summary) Console.WriteLine("  " + kv.Key + " -> " + JsonSerializer.Serialize(kv.Value));
        if (!causalValid)
        {
            Console.Error.WriteLine("КОНТРОЛЬ ДЕЙСТВИТЕЛЬНОСТИ НЕ ПРОЙДЕН:");
            foreach (var b in validityBreaches) Console.Error.WriteLine("  - " + b);
        }
        return 0;
    }

    private static string Selector(ContextQuestion cq) => cq.Context + "\n" + cq.Question;

    private static OperationResult<LogicalUnitResult<string>> Ask(
        KnnLogicalUnit<ContextQuestion, string> unit, ContextQuestion input)
    {
        var request = new LogicalUnitRequest<ContextQuestion>(
            RunId, UnitId, UnitRole, DomainTag, input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = new[] { "DOC_FACT_READ" } });
        return unit.ExecuteAsync(request).GetAwaiter().GetResult();
    }

    // The window is recomputed by the host only to prove which codes the policy chooses.
    // The measured vectors come from the narrow copy and not from here.
    private static object WindowOf(List<int> ids, int maxLen, string arm)
    {
        if (ids.Count <= maxLen) return new { применено = "без обрезки", кодов = ids.Count, коды = ids };
        if (arm == "A")
        {
            var w = ids.Take(maxLen).ToList();
            return new { применено = "первые " + maxLen, кодов = w.Count, коды = w };
        }
        var head = maxLen / 2;
        var tail = maxLen - head;
        var win = ids.Take(head).Concat(ids.Skip(ids.Count - tail)).ToList();
        return new { применено = $"первые {head} + последние {tail}", кодов = win.Count, коды = win };
    }

    private static object DroppedRange(int total, int maxLen, string arm)
    {
        if (total <= maxLen) return "ничего не выброшено";
        if (arm == "A") return new { с = maxLen, по = total - 1, кодов = total - maxLen };
        var head = maxLen / 2;
        var tail = maxLen - head;
        return new { с = head, по = total - tail - 1, кодов = total - maxLen };
    }

    private static object Fingerprint(LlmModel model, string label)
        => Fingerprint(model, label, out _, out _);

    private static object Fingerprint(LlmModel model, string label, out string paramChecksum, out string fileSha)
    {
        var path = Path.Combine(_r, $"weights-{label}.bin");
        model.SaveCheckpoint(path);
        fileSha = Sha256File(path);
        paramChecksum = ParameterChecksum(model);
        return new
        {
            метка = label,
            файл = Path.GetFileName(path),
            байт = new FileInfo(path).Length,
            файл_sha256 = fileSha,
            свёртка_параметров_sha256 = paramChecksum,
            параметров_значений = model.GetCheckpointParameterEntries().Sum(e => (long)e.Parameter.Value.Data.Length)
        };
    }

    private static string ParameterChecksum(LlmModel model)
    {
        using var sha = SHA256.Create();
        foreach (var entry in model.GetCheckpointParameterEntries())
        {
            var keyBytes = Encoding.UTF8.GetBytes(entry.Key + "|");
            sha.TransformBlock(keyBytes, 0, keyBytes.Length, null, 0);
            var data = entry.Parameter.Value.Data;
            var bytes = new byte[data.Length * sizeof(float)];
            Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }
        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
    }

    private static string UnitFingerprint(KnnLogicalUnit<ContextQuestion, string> unit)
    {
        var m = unit.Manifest;
        var text = string.Join("|", new[]
        {
            m.UnitId, m.UnitRole, m.DomainTag,
            m.TrainingExampleCount.ToString(CultureInfo.InvariantCulture),
            m.VectorDimensions.ToString(CultureInfo.InvariantCulture),
            m.K.ToString(CultureInfo.InvariantCulture),
            m.ConfidenceFloor.ToString("R", CultureInfo.InvariantCulture),
            m.TokenizerKind, m.VectorIndexKind,
            string.Join(",", m.IngredientIds)
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    private static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string Sha256Floats(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static void WriteJson(string name, object payload)
        => File.WriteAllText(Path.Combine(_r, name), JsonSerializer.Serialize(payload, _json));
}
