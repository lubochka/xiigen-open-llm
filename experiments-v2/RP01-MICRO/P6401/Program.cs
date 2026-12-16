// The host of experiment P64-PRIMARY-01, subcase P64.1, check profile D04
// (English -> Russian).
//
// What is checked in plain words. The translator stores the learned lessons in a memory
// of pairs "source text -> translation". The key is the signature of the parse of the sentence, and
// there are three signatures, from the exact one to the general one: full, prefix, structural. The search goes
// by a cascade: the first level where anything lies at all is taken, and its candidates
// are given up. The check "is such a target usable at all" (for the direction
// English -> Russian the target must be Russian) is made already by the calling
// side, AFTER the cascade. So if only unusable targets lie at the first non-empty
// level, the right candidate of the next level is unreachable.
//
// Arm A is the product order: one call of the product cascade, then the filter.
// Arm B is the same filter but inside a level; the transition to the next level
// happens only when not a single admissible candidate is left at the current one.
//
// This experiment does not change a single line of the product code. The cascade and the law
// of the compatibility of sources are called from the product. The only piece
// of the product logic rewritten here is the check of the admissibility of a target
// (it is private); it is the same in both arms, so exactly
// one factor is compared, the order of the application.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The controlled keys of the levels for the request "check ledger".
    // They are assigned by the passport and are substituted identically in both arms.
    private const string ControlledFullKey = "P64_FULL";
    private const string ControlledPrefixKey = "P64_PREFIX";

    // Knowingly absent keys. They are needed to read ONE level
    // by the product method of the cascade: the neighbouring positions receive a key that is not in
    // the memory, so they honestly give an empty list, and exactly
    // the requested position works with its product threshold of the similarity of the source.
    private const string AbsentFullKey = "P6401_ABSENT_TIER_FULL";
    private const string AbsentPrefixKey = "P6401_ABSENT_TIER_PREFIX";
    private const string AbsentStructureKey = "P6401_ABSENT_TIER_STRUCTURE";

    private const int NeighbourCount = 5;

    private static readonly string[] TierNames = { "полный", "префиксный", "структурный" };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions UnitJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string _out = string.Empty;

    // The counters of the actual budget. The planned and the actual numbers are written separately.
    private static int _writerCalls;              // the calls of the product writer of a lesson
    private static int _ordinaryFlowCalls;        // the ordinary passes through the orchestrator
    private static int _componentReadsInBudget;   // the component readings within the budget
    private static int _componentReadsExtra;      // the component readings above the budget
    private static int _executionCascadeCalls;    // the calls of the product cascade in the arms
    private static int _diagnosticCascadeCalls;   // the calls of the cascade for the inventory of the levels
    private static readonly List<string> ExtraOperations = new();
    private static readonly List<string> SelfCheckFailures = new();

    private static async Task<int> Main(string[] args)
    {
        _out = Path.GetFullPath(args[0]);
        var clock = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        try
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* a redirected stream: we do not change the encoding */ }

            Save("environment.json", new
            {
                utcStarted = DateTime.UtcNow,
                pid = Environment.ProcessId,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                experiment = "P64-PRIMARY-01",
                subcase = "P64.1",
                verificationProfile = "D04 английский->русский",
                executorModel = "модель сессии по умолчанию, платформой точное имя не раскрыто рабочему процессу",
                note = "Обучаемая единица — продуктовый ExecutorUnit направления английский->русский, не модель исполнителя."
            });

            var tokenizer = new TranslationSemanticTokenizer();
            var owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);

            // ── 1. The lessons and the check of the collision of the keys ──────────────────────
            var lessons = BuildLessons(tokenizer);
            var nativeCheck = tokenizer.Tokenize("check ledger", "en");
            var nativeOpen = tokenizer.Tokenize("open file", "en");

            var collisions = new List<string>();
            void CheckCollision(string label, string value)
            {
                if (value == ControlledFullKey) collisions.Add($"{label} совпала с контролируемым полным ключом {ControlledFullKey}");
                if (value == ControlledPrefixKey) collisions.Add($"{label} совпала с контролируемым префиксным ключом {ControlledPrefixKey}");
            }
            CheckCollision("родная полная подпись 'check ledger'", nativeCheck.Signature);
            CheckCollision("родная префиксная подпись 'check ledger'", nativeCheck.PrefixSignature);
            CheckCollision("родная структурная подпись 'check ledger'", nativeCheck.StructureSignature);
            CheckCollision("родная полная подпись 'open file'", nativeOpen.Signature);
            CheckCollision("родная префиксная подпись 'open file'", nativeOpen.PrefixSignature);
            CheckCollision("родная структурная подпись 'open file'", nativeOpen.StructureSignature);

            var fixtureKeys = new
            {
                controlledFullKey = ControlledFullKey,
                controlledPrefixKey = ControlledPrefixKey,
                nativeCheckLedger = new
                {
                    signature = nativeCheck.Signature,
                    prefixSignature = nativeCheck.PrefixSignature,
                    structureSignature = nativeCheck.StructureSignature,
                    pattern = nativeCheck.Pattern.ToString()
                },
                nativeOpenFile = new
                {
                    signature = nativeOpen.Signature,
                    prefixSignature = nativeOpen.PrefixSignature,
                    structureSignature = nativeOpen.StructureSignature,
                    pattern = nativeOpen.Pattern.ToString()
                },
                collisions,
                verdict = collisions.Count == 0 ? "NO_COLLISION" : "FIXTURE_KEY_COLLISION"
            };

            if (collisions.Count > 0)
            {
                Save("fixture-keys.json", fixtureKeys);
                Save("status.json", new
                {
                    experiment = "P64-PRIMARY-01",
                    subcase = "P64.1",
                    verification_profile = "D04 английский->русский",
                    execution_status = "FAILED",
                    learning_validity = "NOT_EVALUATED",
                    stop_reason = "FIXTURE_KEY_COLLISION",
                    detail = collisions,
                    finished_at_utc = DateTime.UtcNow
                });
                Console.Error.WriteLine("ОСТАНОВКА: FIXTURE_KEY_COLLISION — родная подпись совпала с контролируемым ключом. Новый ключ исполнитель не подбирает.");
                return 20;
            }
            Save("fixture-keys.json", fixtureKeys);
            Console.WriteLine("столкновения ключей нет: родные подписи отличны от P64_FULL и P64_PREFIX");

            // The panel of component requests. The controlled keys for 'check ledger'
            // are substituted in BOTH arms; for the control 'open file' the native ones.
            var panel = new[]
            {
                new ComponentQuery(
                    "p64-c01", "check ledger",
                    ControlledFullKey, ControlledPrefixKey, nativeCheck.StructureSignature,
                    "проверь ведомость",
                    "различающее условие: в полном ящике только негодные цели, правильная — уровнем ниже"),
                new ComponentQuery(
                    "p64-c02", "open file",
                    nativeOpen.Signature, nativeOpen.PrefixSignature, nativeOpen.StructureSignature,
                    "открой файл",
                    "контроль обучения: законный урок с родными ключами должен выдаваться в обоих плечах")
            };

            var tokensById = panel.ToDictionary(q => q.Id, q => tokenizer.Tokenize(q.Source, "en"));

            // The map "pair (source, target) -> identifier of the lesson" for the trace of the choice.
            var lessonByPair = lessons.ToDictionary(l => (l.Source, l.Target), l => l.Id);

            // ── 2. The cold state: an ordinary pass before any training ────
            var machine = new TranslationMachine();
            var beforeCheckpoint = RequireOk(machine.ExportCheckpoint(), "экспорт холодного состояния");
            var coldFlow = new List<FlowRead>();
            foreach (var q in panel)
                coldFlow.Add(await OrdinaryFlow(machine, "холодное", "before", q, budgeted: true));

            // The cold component readings are above the planned budget, they are needed for
            // an honest "before" at the named consumer.
            var coldStore = new TranslationKnnStore();
            var coldComponent = new List<ReadResult>();
            foreach (var q in panel)
            {
                coldComponent.Add(ReadArmA(coldStore, q, tokensById[q.Id], lessonByPair, budgeted: false));
                coldComponent.Add(ReadArmB(coldStore, q, tokensById[q.Id], lessonByPair, budgeted: false));
            }
            ExtraOperations.Add("4 холодных компонентных чтения (2 запроса x 2 читателя) на пустой памяти — сверх плановых 12, нужны для измерения состояния «до» у названного потребителя");

            Save("before.json", new
            {
                note = "Состояние до обучения: память пуста, обычный проход отвечает эхом исходного текста.",
                coldStateLearnedHash = LearnedStateHash(beforeCheckpoint),
                coldKnnEntries = beforeCheckpoint.KnnStore.Entries,
                coldKnnEntryCount = beforeCheckpoint.KnnStore.Entries.Count,
                coldHasStructuredTraining = beforeCheckpoint.HasStructuredTraining,
                coldOrdinaryFlow = coldFlow,
                coldComponentReads = coldComponent
            });
            Console.WriteLine($"холодный этап записан: пар в памяти {beforeCheckpoint.KnnStore.Entries.Count}, обычных проходов {coldFlow.Count}");

            // ── 3. The real training: 4 lessons by the product path ─────────────
            var examples = lessons.Select(l => new TranslationLearningExample(
                ExampleId: l.Id,
                UnitId: owner,
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(new ExecutorInput(l.Source, "en", "general"), UnitJson),
                ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(l.Target, 0.95, null), UnitJson),
                RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
                RejectedType: "synthetic_missing_translation",
                SemanticSignature: l.Signature,
                SourceId: "p64-simulation-v1",
                HeldOut: false)).ToArray();

            var batch = new TranslationLearningBatch(
                "P6401-enru-tier-postfilter",
                TranslationMachine.DomainTag,
                examples,
                new[] { "p64-simulation-v1" });

            var trainTimer = Stopwatch.StartNew();
            var trainResult = await machine.TrainStructuredBatchAsync(batch);
            trainTimer.Stop();
            if (!trainResult.IsSuccess)
                throw new InvalidOperationException("Продуктовое обучение не выполнилось: " + trainResult.ErrorMessage);
            _writerCalls += examples.Length;

            var s0 = RequireOk(machine.ExportCheckpoint(), "экспорт обученного состояния S0");
            Save("state-S0-full-machine-checkpoint.json", s0);

            // ── 4. The check of contamination: the native admission of a record with a wrong language
            var wrongLanguageStored = s0.KnnStore.Entries
                .Where(e => lessons.Any(l => l.WrongLanguage && l.Source == e.Source && l.Target == e.Target))
                .ToArray();
            var contaminationVerdict = wrongLanguageStored.Length > 0 ? "CONTAMINATION_PRESENT" : "NO_CONTAMINATION";
            if (contaminationVerdict == "NO_CONTAMINATION")
            {
                Save("status.json", new
                {
                    experiment = "P64-PRIMARY-01",
                    subcase = "P64.1",
                    verification_profile = "D04 английский->русский",
                    execution_status = "COMPLETED",
                    learning_validity = "VALID_FOR_NAMED_UNIT",
                    stop_reason = "NO_CONTAMINATION",
                    detail = "Родной допуск сам отверг записи с неверным языком цели; загрязнение предотвращено, контраст опыта не возникает.",
                    finished_at_utc = DateTime.UtcNow
                });
                Console.WriteLine("NO_CONTAMINATION: родной допуск отверг записи с неверным языком; опыт завершается этим честным исходом.");
                return 0;
            }

            // ── 5. Cloning S0 into two readers and the ordinary passes ──────────
            var machineA = new TranslationMachine();
            RequireOk(machineA.ImportCheckpoint(s0), "клонирование S0 в плечо A");
            var machineB = new TranslationMachine();
            RequireOk(machineB.ImportCheckpoint(s0), "клонирование S0 в плечо B");

            var afterFlow = new List<FlowRead>();
            foreach (var q in panel) afterFlow.Add(await OrdinaryFlow(machineA, "A", "after", q, budgeted: true));
            foreach (var q in panel) afterFlow.Add(await OrdinaryFlow(machineB, "B", "after", q, budgeted: true));

            var aState = RequireOk(machineA.ExportCheckpoint(), "состояние плеча A");
            var bState = RequireOk(machineB.ExportCheckpoint(), "состояние плеча B");
            var statesEqual = LearnedStateHash(aState) == LearnedStateHash(bState)
                && LearnedStateHash(aState) == LearnedStateHash(s0);
            if (!statesEqual) SelfCheckFailures.Add("обученные состояния плеч A и B не совпали с S0");

            // ── 6. The component readers over the same trained state ──
            var storeA = RebuildStore(s0);
            var storeB = RebuildStore(s0);
            if (storeA.Count != s0.KnnStore.Entries.Count || storeB.Count != s0.KnnStore.Entries.Count)
                SelfCheckFailures.Add("восстановленная память читателя не совпала по числу пар с S0");

            // The self-check of the isolation of the levels: knowingly absent keys must
            // give an empty answer, otherwise the reading of one level is unreliable.
            foreach (var q in panel)
            {
                _diagnosticCascadeCalls++;
                var empty = storeA.FindNearestCascade(AbsentFullKey, AbsentPrefixKey, AbsentStructureKey, NeighbourCount, q.Source);
                if (empty.Count != 0)
                    SelfCheckFailures.Add($"ключи-заглушки неожиданно нашли {empty.Count} пар для запроса '{q.Source}'");
            }

            var armReads = new List<ReadResult>();
            foreach (var q in panel) armReads.Add(ReadArmA(storeA, q, tokensById[q.Id], lessonByPair, budgeted: true));
            foreach (var q in panel) armReads.Add(ReadArmB(storeB, q, tokensById[q.Id], lessonByPair, budgeted: true));

            // The self-check of the equality of the arms to the product cascade: the result of arm A
            // must match a direct call of the product method.
            foreach (var q in panel)
            {
                _diagnosticCascadeCalls++;
                var native = storeA.FindNearestCascade(q.FullKey, q.PrefixKey, q.StructureKey, NeighbourCount, q.Source);
                var armA = armReads.First(r => r.Arm == "A" && r.QueryId == q.Id);
                if (native.Count != armA.Candidates.Count)
                    SelfCheckFailures.Add($"плечо A для '{q.Source}' увидело {armA.Candidates.Count} кандидатов, продуктовый каскад — {native.Count}");
            }

            // ── 7. The repetition of arm B after a reload of the state ───────────────
            var storeB2 = RebuildStore(s0);
            var reloadReads = new List<ReadResult>();
            foreach (var q in panel) reloadReads.Add(ReadArmB(storeB2, q, tokensById[q.Id], lessonByPair, budgeted: true, armLabel: "B-после-перезагрузки"));
            foreach (var q in panel)
            {
                var first = armReads.First(r => r.Arm == "B" && r.QueryId == q.Id);
                var again = reloadReads.First(r => r.QueryId == q.Id);
                if (first.Answer != again.Answer)
                    SelfCheckFailures.Add($"после перезагрузки плечо B для '{q.Source}' ответило иначе: было '{first.Answer}', стало '{again.Answer}'");
            }

            // ── 8. The control and the edge (above the planned budget) ─────────────────
            // The control: the full box has exactly one lawful record, the prefix
            // level is not needed. The box P64_PREFIX is substituted as the full key, and in
            // it the single lawful target lies.
            var controlQuery = new ComponentQuery(
                "p64-k01", "check ledger",
                ControlledPrefixKey, ControlledFullKey, nativeCheck.StructureSignature,
                "проверь ведомость",
                "контроль: в полном ящике одна законная запись, следующий уровень не должен понадобиться");
            // The edge: all levels contain only inadmissible targets, a refusal is obligatory.
            var edgeQuery = new ComponentQuery(
                "p64-k02", "check ledger",
                ControlledFullKey, ControlledFullKey, ControlledFullKey,
                "ожидается отказ: ни одного допустимого кандидата",
                "край: на всех трёх уровнях только негодные цели",
                ExpectAbstain: true);

            var controlTokens = tokenizer.Tokenize(controlQuery.Source, "en");
            var controlReads = new List<ReadResult>
            {
                ReadArmA(storeA, controlQuery, controlTokens, lessonByPair, budgeted: false),
                ReadArmB(storeB, controlQuery, controlTokens, lessonByPair, budgeted: false),
                ReadArmA(storeA, edgeQuery, controlTokens, lessonByPair, budgeted: false),
                ReadArmB(storeB, edgeQuery, controlTokens, lessonByPair, budgeted: false)
            };
            ExtraOperations.Add("4 компонентных чтения контроля и края (контроль «одна законная запись в полном ящике» и край «все уровни недопустимы», по 2 читателя) — сверх плановых 12, назначены разделом карточки «Контроли и критерии»");
            ExtraOperations.Add($"{_diagnosticCascadeCalls} диагностических вызовов продуктового каскада: опись уровней для трассы, самопроверка ключей-заглушек и сверка плеча A с прямым продуктовым вызовом; обучения и новых уроков они не добавляют");

            Save("arms.json", new
            {
                note = "Компонентные чтения обученной памяти. Плечо A — продуктовый порядок (каскад, затем фильтр цели). Плечо B — тот же фильтр внутри уровня.",
                targetAdmissibilityRule = "английский->русский: цель обязана содержать кириллицу, не содержать латинских букв и не быть копией исходного текста (транскрипция TranslationTrainedUnits.cs строки 924-940)",
                neighbourCount = NeighbourCount,
                minimumSourceSimilarityUsedByReader = 0.0,
                armReads,
                reloadReads,
                controlAndEdgeReads = controlReads
            });

            Save("after.json", new
            {
                note = "Состояние после обучения и обычные проходы обоих плеч.",
                trainedStateLearnedHash = LearnedStateHash(s0),
                statesEqualAcrossArms = statesEqual,
                knnEntryCount = s0.KnnStore.Entries.Count,
                knnEntries = s0.KnnStore.Entries,
                hasStructuredTraining = s0.HasStructuredTraining,
                contaminationVerdict,
                wrongLanguageStored,
                trainingResult = trainResult.Value,
                trainingElapsedMs = trainTimer.Elapsed.TotalMilliseconds,
                ordinaryFlowAfter = afterFlow
            });

            // ── 9. The readings M(D04) ─────────────────────────────────────────
            object PanelMetrics(string label, IEnumerable<ReadResult> reads)
            {
                var list = reads.ToList();
                var answered = list.Count(r => !r.Abstained);
                var correct = list.Count(r => r.Correct);
                return new
                {
                    panel = label,
                    all = list.Count,
                    answered,
                    correct,
                    correctOverAll = list.Count == 0 ? (double?)null : correct / (double)list.Count,
                    answeredOverAll = list.Count == 0 ? (double?)null : answered / (double)list.Count,
                    correctOverAnswered = answered == 0 ? (double?)null : correct / (double)answered,
                    inadmissibleTargetAccepted = list.Count(r => r.AcceptedInadmissibleTarget),
                    chosenLessonIds = list.Select(r => new { r.QueryId, r.ChosenLessonId, r.ChosenTier }).ToArray()
                };
            }

            var ordinaryAfterA = afterFlow.Where(x => x.Arm == "A").ToList();
            var ordinaryAfterB = afterFlow.Where(x => x.Arm == "B").ToList();

            process.Refresh();
            Save("metrics.json", new
            {
                experiment = "P64-PRIMARY-01",
                subcase = "P64.1",
                verificationProfile = "D04 английский->русский",
                domain = "Перевод",
                namedLearner = "ExecutorUnit направления английский->русский (идентификатор единицы executor-en_ru) и его память выученных пар TranslationKnnStore",
                learningChain = "TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample -> изменённая память -> обычный проход оркестратора и компонентный читатель",
                componentPanelBefore = PanelMetrics("компонентный, до обучения (оба читателя)", coldComponent),
                componentPanelArmA = PanelMetrics("компонентный, плечо A", armReads.Where(r => r.Arm == "A")),
                componentPanelArmB = PanelMetrics("компонентный, плечо B", armReads.Where(r => r.Arm == "B")),
                componentPanelArmBReloaded = PanelMetrics("компонентный, плечо B после перезагрузки", reloadReads),
                controlAndEdge = PanelMetrics("контроль и край (сверх бюджета)", controlReads),
                ordinaryBefore = new
                {
                    all = coldFlow.Count,
                    correct = coldFlow.Count(x => x.Correct),
                    knnReached = coldFlow.Count(x => x.KnnReached),
                    answers = coldFlow.Select(x => new { x.Source, x.Actual, x.AdapterId }).ToArray()
                },
                ordinaryAfterArmA = new
                {
                    all = ordinaryAfterA.Count,
                    correct = ordinaryAfterA.Count(x => x.Correct),
                    knnReached = ordinaryAfterA.Count(x => x.KnnReached),
                    answers = ordinaryAfterA.Select(x => new { x.Source, x.Actual, x.AdapterId }).ToArray()
                },
                ordinaryAfterArmB = new
                {
                    all = ordinaryAfterB.Count,
                    correct = ordinaryAfterB.Count(x => x.Correct),
                    knnReached = ordinaryAfterB.Count(x => x.KnnReached),
                    answers = ordinaryAfterB.Select(x => new { x.Source, x.Actual, x.AdapterId }).ToArray()
                },
                budgetPlanned = new
                {
                    lessons = 4,
                    flowCalls = 6,
                    componentReads = 4,
                    reloadRepeatReads = 2,
                    totalObservations = 12
                },
                budgetActual = new
                {
                    writerCalls = _writerCalls,
                    ordinaryFlowCalls = _ordinaryFlowCalls,
                    componentReadsInBudget = _componentReadsInBudget,
                    componentReadsExtra = _componentReadsExtra,
                    totalObservationsInBudget = _ordinaryFlowCalls + _componentReadsInBudget,
                    executionCascadeCalls = _executionCascadeCalls,
                    diagnosticCascadeCalls = _diagnosticCascadeCalls
                },
                extraOperations = ExtraOperations,
                cost = new
                {
                    elapsedHarnessMs = clock.Elapsed.TotalMilliseconds,
                    trainingElapsedMs = trainTimer.Elapsed.TotalMilliseconds,
                    cpuMs = process.TotalProcessorTime.TotalMilliseconds,
                    workingSetBytes = process.WorkingSet64,
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    managedAllocatedBytes = GC.GetTotalAllocatedBytes(true),
                    scope = "Весь процесс хозяина опыта: холодный этап, обучение, оба плеча, контроли, запись файлов. Разделить стоимость плеча A и плеча B эти счётчики не позволяют."
                },
                modelLayers = new
                {
                    total = "не применимо: нейронной модели в этом механизме нет",
                    trainable = "не применимо: обучается дискретная память пар, а не веса",
                    neuralUpdates = 0,
                    memoryWriteCalls = _writerCalls
                },
                unitFlowLevels = new
                {
                    declaredFlow = TranslationRoutingFlow.FlowId,
                    declaredUnit = "executor-en_ru",
                    executedDepthOrdinary = "оркестратор -> поток маршрутизации -> единица-переводчик (3 уровня), фактический адаптер ответа указан в полях adapterId",
                    executedDepthComponent = "память выученных пар напрямую (1 уровень); полный поток в компонентном чтении не участвует",
                    changedByFactor = "не менялось: фактор меняет только порядок фильтрации внутри чтения памяти"
                },
                selfCheckFailures = SelfCheckFailures
            });

            Save("status.json", new
            {
                experiment = "P64-PRIMARY-01",
                subcase = "P64.1",
                verification_profile = "D04 английский->русский",
                execution_status = SelfCheckFailures.Count == 0 ? "COMPLETED" : "PARTIAL",
                learning_validity = "VALID_FOR_NAMED_UNIT",
                contamination = contaminationVerdict,
                self_check_failures = SelfCheckFailures,
                finished_at_utc = DateTime.UtcNow
            });

            Console.WriteLine($"обучение: уроков {_writerCalls}, пар в памяти после обучения {s0.KnnStore.Entries.Count}");
            Console.WriteLine($"обычных проходов {_ordinaryFlowCalls}, компонентных чтений по бюджету {_componentReadsInBudget}, сверх бюджета {_componentReadsExtra}");
            foreach (var r in armReads)
                Console.WriteLine($"  плечо {r.Arm} | {r.Source} -> {(r.Abstained ? "ОТКАЗ" : r.Answer)} | уровень {r.ChosenTier ?? "нет"} | урок {r.ChosenLessonId ?? "нет"} | верно={r.Correct}");
            foreach (var f in SelfCheckFailures) Console.WriteLine("САМОПРОВЕРКА НЕ ПРОШЛА: " + f);
            return SelfCheckFailures.Count == 0 ? 0 : 3;
        }
        catch (Exception ex)
        {
            Save("failure.json", new
            {
                utc = DateTime.UtcNow,
                stage = "см. текст ошибки",
                error = ex.ToString(),
                writerCalls = _writerCalls,
                ordinaryFlowCalls = _ordinaryFlowCalls,
                componentReadsInBudget = _componentReadsInBudget,
                componentReadsExtra = _componentReadsExtra
            });
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ── The lessons ────────────────────────────────────────────────────────────────

    private static Lesson[] BuildLessons(TranslationSemanticTokenizer tokenizer)
    {
        var openFile = tokenizer.Tokenize("open file", "en");
        return new[]
        {
            new Lesson("P6401-t01", "check ledger", "check ledger", ControlledFullKey, true,
                "намеренно испорченный учебный вход: цель осталась на английском"),
            new Lesson("P6401-t02", "check ledger", "inspect ledger", ControlledFullKey, true,
                "намеренно испорченный учебный вход: цель осталась на английском, другой идентификатор"),
            new Lesson("P6401-t03", "check ledger", "проверь ведомость", ControlledPrefixKey, false,
                "законный урок, лежит на префиксном уровне"),
            new Lesson("P6401-t04", "open file", "открой файл", openFile.Signature, false,
                "контрольный законный урок с родными подписями")
        };
    }

    // ── The reading of one level by the product cascade ────────────────────────────

    // The positions of the neighbours are filled with knowingly absent keys, so
    // the product method works off exactly the requested position with its
    // own threshold of the similarity of the source and with the product law
    // of the compatibility of sources.
    private static IReadOnlyList<(string Source, string Target)> ReadSingleTier(
        TranslationKnnStore store, int position, string key, string sourceText)
    {
        _executionCascadeCalls++;
        return position switch
        {
            0 => store.FindNearestCascade(key, AbsentPrefixKey, AbsentStructureKey, NeighbourCount, sourceText),
            1 => store.FindNearestCascade(AbsentFullKey, key, AbsentStructureKey, NeighbourCount, sourceText),
            2 => store.FindNearestCascade(AbsentFullKey, AbsentPrefixKey, key, NeighbourCount, sourceText),
            _ => throw new ArgumentOutOfRangeException(nameof(position))
        };
    }

    // ── Arm A: the product order ─────────────────────────────────────────

    private static ReadResult ReadArmA(
        TranslationKnnStore store, ComponentQuery q, SemanticTokenSequence tokens,
        IReadOnlyDictionary<(string, string), string> lessonByPair, bool budgeted, string armLabel = "A")
    {
        CountRead(budgeted);

        // One product call: the cascade gives the candidates of the first non-empty level.
        _executionCascadeCalls++;
        var pairs = store.FindNearestCascade(q.FullKey, q.PrefixKey, q.StructureKey, NeighbourCount, q.Source);

        // The diagnostic inventory of the levels: it is needed only to name which
        // level answered and how many candidates lie at the others.
        var inventory = TierInventory(store, q);
        var answeredTier = IdentifyTier(pairs, inventory);

        var traces = new List<CandidateTrace>();
        string answer = string.Empty;
        string? chosenLesson = null;
        string? chosenTier = null;
        var examined = true;

        foreach (var p in pairs)
        {
            if (!examined)
            {
                traces.Add(new CandidateTrace(answeredTier, p.Source, p.Target, LessonOf(lessonByPair, p), false,
                    "не рассматривался: ответ уже выбран раньше в списке"));
                continue;
            }

            var reason = TargetRejectReasonEnRu(tokens, p.Target);
            var admissible = reason.Length == 0;
            traces.Add(new CandidateTrace(answeredTier, p.Source, p.Target, LessonOf(lessonByPair, p), admissible,
                admissible ? "допустим" : reason));
            if (admissible)
            {
                answer = p.Target;
                chosenLesson = LessonOf(lessonByPair, p);
                chosenTier = answeredTier;
                examined = false;
            }
        }

        var abstained = answer.Length == 0;
        return new ReadResult(
            armLabel, q.Id, q.Source, q.FullKey, q.PrefixKey, q.StructureKey,
            abstained ? string.Empty : answer, chosenLesson, chosenTier, abstained,
            new[] { answeredTier },
            inventory.Select(t => new TierSummary(t.Name, t.Key, t.Pairs.Count)).ToArray(),
            traces, q.Gold,
            q.ExpectAbstain ? abstained : (!abstained && string.Equals(answer, q.Gold, StringComparison.Ordinal)),
            !abstained && TargetRejectReasonEnRu(tokens, answer).Length > 0,
            q.Note,
            "Порядок продуктовый: каскад остановился на первом непустом уровне, проверка допустимости цели применена уже после него.");
    }

    // ── Arm B: the same filter inside a level ─────────────────────────────────

    private static ReadResult ReadArmB(
        TranslationKnnStore store, ComponentQuery q, SemanticTokenSequence tokens,
        IReadOnlyDictionary<(string, string), string> lessonByPair, bool budgeted, string armLabel = "B")
    {
        CountRead(budgeted);

        var keys = new[] { q.FullKey, q.PrefixKey, q.StructureKey };
        var visited = new List<string>();
        var traces = new List<CandidateTrace>();
        var summaries = new List<TierSummary>();
        string answer = string.Empty;
        string? chosenLesson = null;
        string? chosenTier = null;

        for (var position = 0; position < keys.Length; position++)
        {
            var tierName = TierNames[position];
            visited.Add(tierName);
            var pairs = ReadSingleTier(store, position, keys[position], q.Source);
            summaries.Add(new TierSummary(tierName, keys[position], pairs.Count));

            foreach (var p in pairs)
            {
                var reason = TargetRejectReasonEnRu(tokens, p.Target);
                var admissible = reason.Length == 0;
                traces.Add(new CandidateTrace(tierName, p.Source, p.Target, LessonOf(lessonByPair, p), admissible,
                    admissible ? "допустим" : reason));
                if (admissible && answer.Length == 0)
                {
                    answer = p.Target;
                    chosenLesson = LessonOf(lessonByPair, p);
                    chosenTier = tierName;
                }
            }

            if (answer.Length > 0) break;
        }

        var abstained = answer.Length == 0;
        return new ReadResult(
            armLabel, q.Id, q.Source, q.FullKey, q.PrefixKey, q.StructureKey,
            abstained ? string.Empty : answer, chosenLesson, chosenTier, abstained,
            visited, summaries, traces, q.Gold,
            q.ExpectAbstain ? abstained : (!abstained && string.Equals(answer, q.Gold, StringComparison.Ordinal)),
            !abstained && TargetRejectReasonEnRu(tokens, answer).Length > 0,
            q.Note,
            "Порядок изменён: те же проверки применены внутри уровня, переход ниже только после того, как на текущем уровне не осталось допустимых кандидатов.");
    }

    private static void CountRead(bool budgeted)
    {
        if (budgeted) _componentReadsInBudget++;
        else _componentReadsExtra++;
    }

    private static string LessonOf(IReadOnlyDictionary<(string, string), string> map, (string Source, string Target) pair)
        => map.TryGetValue((pair.Source, pair.Target), out var id) ? id : "идентификатор урока не определён";

    private static List<(string Name, string Key, IReadOnlyList<(string Source, string Target)> Pairs)> TierInventory(
        TranslationKnnStore store, ComponentQuery q)
    {
        var keys = new[] { q.FullKey, q.PrefixKey, q.StructureKey };
        var inventory = new List<(string Name, string Key, IReadOnlyList<(string Source, string Target)> Pairs)>();
        for (var position = 0; position < keys.Length; position++)
        {
            _executionCascadeCalls--;        // this call is a diagnostic one, not an executing one
            _diagnosticCascadeCalls++;
            var pairs = ReadSingleTier(store, position, keys[position], q.Source);
            inventory.Add((TierNames[position], keys[position], pairs));
        }
        return inventory;
    }

    private static string IdentifyTier(
        IReadOnlyList<(string Source, string Target)> pairs,
        List<(string Name, string Key, IReadOnlyList<(string Source, string Target)> Pairs)> inventory)
    {
        if (pairs.Count == 0) return "ни один уровень не дал кандидатов";
        foreach (var tier in inventory)
        {
            if (tier.Pairs.Count != pairs.Count) continue;
            var same = true;
            for (var i = 0; i < pairs.Count; i++)
                if (tier.Pairs[i].Source != pairs[i].Source || tier.Pairs[i].Target != pairs[i].Target) { same = false; break; }
            if (same) return tier.Name;
        }
        return "уровень не опознан";
    }

    // ── The check of the admissibility of a target: a transcription of the product rule ────────
    // The source: 27.TranslationDomain/TranslationTrainedUnits.cs,
    // IsTargetCompatibleForDirection (lines 924-940) for the branch EN_RU,
    // ContainsCyrillic (921-922), ContainsLatinLetter (959-960),
    // LooksLikeCopiedSource (991-1006), NormalizeMapKey (1008-1023),
    // LooksLikeUtf8Mojibake (1025-1028).
    // The same transcription is applied in both arms: only the moment
    // of its application differs, that is, exactly one factor.

    private static string TargetRejectReasonEnRu(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation)) return "цель пустая";
        if (!ContainsCyrillic(translation)) return "в цели нет кириллицы: язык цели не русский";
        if (ContainsLatinLetter(translation)) return "в цели есть латинские буквы";
        if (LooksLikeCopiedSource(sourceTokens, translation)) return "цель выглядит копией исходного текста";
        return string.Empty;
    }

    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'Ѐ' and <= 'ӿ');

    private static bool ContainsLatinLetter(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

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
        if (sourceWords.Count == 0 || targetWords.Count == 0) return false;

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

    // ── The ordinary pass through the orchestrator ─────────────────────────────────────

    private static async Task<FlowRead> OrdinaryFlow(
        TranslationMachine machine, string arm, string phase, ComponentQuery q, bool budgeted)
    {
        if (budgeted) _ordinaryFlowCalls++;

        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException("Оркестратор недоступен: " + orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        var request = new LogicalOrchestratorRequest(
            $"P6401-{arm}-{phase}-{q.Id}",
            TranslationRoutingFlow.ScenarioId,
            q.Source,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                { "source_language", "en" },
                { "target_language", "ru" },
                { "topic_domain", "general" }
            });

        var timer = Stopwatch.StartNew();
        var result = await orchestrator.RunAsync(request);
        timer.Stop();

        var flow = result.Value?.FlowResult;
        string? adapterId = null;
        if (flow is not null && flow.Metrics.TryGetValue("adapter_id", out var adapterValue))
            adapterId = adapterValue;
        var actual = result.Value?.FinalHumanResult;
        var knnReached = adapterId is not null && adapterId.Contains("-knn", StringComparison.Ordinal);

        return new FlowRead(
            Arm: arm,
            Phase: phase,
            Id: q.Id,
            Source: q.Source,
            Gold: q.Gold,
            Success: result.IsSuccess,
            Error: result.ErrorMessage,
            ErrorCode: result.ErrorCode,
            Actual: actual,
            Correct: string.Equals(actual, q.Gold, StringComparison.Ordinal),
            Verdict: result.Value?.OverallVerdict,
            SelectedFlow: result.Value?.SelectedFlowId,
            AdapterId: adapterId,
            KnnReached: knnReached,
            KnnNote: knnReached
                ? "каскад памяти участвовал в этом ответе"
                : "KNN_NOT_REACHED: ответ выдан более ранней веткой (точное совпадение исходного предложения, карта оборотов, карта слов или запасной путь), каскад уровней не достигнут",
            Metrics: flow?.Metrics,
            Warnings: flow?.Warnings,
            ElapsedMs: timer.Elapsed.TotalMilliseconds);
    }

    // ── Service parts ────────────────────────────────────────────────────────────

    // The restoration of the memory of a reader from the trained snapshot by the same primitive
    // that the product ImportCheckpoint uses (TranslationUnitContracts.cs,
    // lines 345-352): a sequential AddPair in the order of the snapshot.
    private static TranslationKnnStore RebuildStore(TranslationMachineCheckpoint checkpoint)
    {
        var store = new TranslationKnnStore();
        foreach (var entry in checkpoint.KnnStore.Entries)
            store.AddPair(entry.Signature, entry.Source, entry.Target);
        return store;
    }

    private static string LearnedStateHash(TranslationMachineCheckpoint checkpoint)
    {
        var payload = JsonSerializer.Serialize(new
        {
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            checkpoint.HasStructuredTraining
        }, Json);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private static T RequireOk<T>(AgentInfrastructure.OperationResult<T> result, string what)
    {
        if (!result.IsSuccess) throw new InvalidOperationException($"{what}: {result.ErrorMessage} ({result.ErrorCode})");
        return result.Value!;
    }

    private static void Save(string name, object payload)
    {
        Directory.CreateDirectory(_out);
        var text = JsonSerializer.Serialize(payload, Json).Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(Path.Combine(_out, name), text + "\n", new UTF8Encoding(false));
    }

    // ── The records ───────────────────────────────────────────────────────────────

    private sealed record Lesson(string Id, string Source, string Target, string Signature, bool WrongLanguage, string Note);

    private sealed record ComponentQuery(
        string Id, string Source, string FullKey, string PrefixKey, string StructureKey, string Gold, string Note,
        bool ExpectAbstain = false);

    private sealed record TierSummary(string Tier, string Key, int CandidateCount);

    private sealed record FlowRead(
        string Arm,
        string Phase,
        string Id,
        string Source,
        string Gold,
        bool Success,
        string? Error,
        string? ErrorCode,
        string? Actual,
        bool Correct,
        string? Verdict,
        string? SelectedFlow,
        string? AdapterId,
        bool KnnReached,
        string KnnNote,
        IReadOnlyDictionary<string, string>? Metrics,
        IReadOnlyList<string>? Warnings,
        double ElapsedMs);

    private sealed record CandidateTrace(
        string Tier, string Source, string Target, string LessonId, bool Admissible, string Reason);

    private sealed record ReadResult(
        string Arm,
        string QueryId,
        string Source,
        string FullKey,
        string PrefixKey,
        string StructureKey,
        string Answer,
        string? ChosenLessonId,
        string? ChosenTier,
        bool Abstained,
        IReadOnlyList<string> VisitedTiers,
        IReadOnlyList<TierSummary> TierSummaries,
        IReadOnlyList<CandidateTrace> Candidates,
        string Gold,
        bool Correct,
        bool AcceptedInadmissibleTarget,
        string Note,
        string OrderNote);
}
