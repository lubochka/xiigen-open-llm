// The host of experiment P66-PRIMARY-01, subcase P66.1, check profile D05
// (Russian -> English).
//
// What is checked in plain words. The translator has a protection of the exam from
// copying. Before a check row is admitted to the exam, its source
// side is compared with all training rows by the share of common words (the Jaccard
// measure: the intersection is divided by the union). If it is similar by strictly more than
// 0.70, the row is considered contaminated by the training history and is thrown out
// of the exam.
//
// The trouble is that a minimal semantic contrast, «Анна открыла дверь» ("Anna opened the door") against
// «Анна НЕ открыла дверь» ("Anna did NOT open the door"), differs by exactly one word «не» ("not"). By the words it
// is similar by 0.75, that is, above the threshold. So the protection throws out exactly those
// cases that are the only ones to check whether the translator learned the meaning and not
// the form. And a substitution of the object («Анна открыла ОКНО», "Anna opened the WINDOW") is similar only by 0.50 and
// passes. In the end the exam sees a substitution of the object and does not see a negation.
//
// Arm A is as now: a row with a similarity strictly greater than 0.70 is excluded
//           from the exam.
// Arm B is exactly one added factor: the same mark of contamination
//           is kept and printed without changes, the exam stays the same, but
//           ADDITIONALLY a separate diagnostic panel
//           of contrasts is printed. B does not declare this panel an independent blind exam
//           and does not remove the protection by the family of sources.
//
// This is a change of the MEASUREMENT and not of the training. The model, the state, the tokenizer and
// the outputs of the ordinary flow are one and the same in both arms: the flow is called once,
// its six answers are frozen, and both arms read exactly them. Only the
// admissibility of a row to a panel and the denominator of the report change. The weights are not
// trained anew.
//
// The experiment does not change a single line of the product code.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using P6601Experiment;
using TranslationDomain;

internal static class Program
{
    // The direction of the experiment is set by the passport: Russian -> English.
    private const TranslationDirection Direction = TranslationDirection.RU_EN;
    private const string SourceLang = "ru";
    private const string TargetLang = "en";
    private const string Topic = "general";
    private const string SourceId = "p66-simulation-v1";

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

    // The actual budget. The planned numbers are written into the report separately from these.
    private static int _nativeTrainCalls;           // the calls of the product writer of lessons
    private static int _nativeTrainedRows;          // the rows actually trained
    private static int _ordinaryFlowCalls;          // the ordinary passes through the orchestrator
    private static int _pairSimilarityEvaluations;  // the pairwise evaluations of similarity
    private static int _panelPolicyApplications;    // the applications of the policy of the panel
    private static int _edgeSimilarityProbes;       // the evaluations of similarity for the edge 0.70
    private static int _restoreOperations;          // the restorations of the state: 0 must stay
    private static readonly List<string> ExtraOperations = new();
    private static readonly List<string> SelfCheckFailures = new();

    private static async Task<int> Main(string[] args)
    {
        _out = Path.GetFullPath(args[0]);
        var clock = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        try
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* a redirected stream */ }

            Save("environment.json", new
            {
                utcStarted = DateTime.UtcNow,
                pid = Environment.ProcessId,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                experiment = "P66-PRIMARY-01",
                subcase = "P66.1",
                verificationProfile = "D05 русский->английский",
                executorModel = "модель сессии по умолчанию, платформой точное имя не раскрыто рабочему процессу",
                note = "Обучаемая единица — продуктовый ExecutorUnit направления русский->английский, не модель исполнителя."
            });

            var tokenizer = new TranslationSemanticTokenizer();

            // ── 1. The assigned data ────────────────────────────────────────
            // They are taken from the passport verbatim and are not changed by this experiment.

            // The training set: exactly two literal lessons, mappings of whole phrases.
            var lessons = new[]
            {
                new Lesson("P66-t01", "Анна открыла дверь", "Anna opened the door",
                    "урок 1: утверждение, подлежащее Анна, действие открыла, объект дверь"),
                new Lesson("P66-t02", "Борис закрыл окно", "Boris closed the window",
                    "урок 2: утверждение, подлежащее Борис, действие закрыл, объект окно")
            };

            // The exam: exactly four diagnostic cases with a reference.
            var examRows = new[]
            {
                new ExamRow("p66-e1", "Анна не открыла дверь", "Anna did not open the door",
                    "polarity", "меняется полярность: добавлено отрицание к уроку 1"),
                new ExamRow("p66-e2", "Борис не закрыл окно", "Boris did not close the window",
                    "polarity", "меняется полярность: добавлено отрицание к уроку 2"),
                new ExamRow("p66-e3", "Анна открыла окно", "Anna opened the window",
                    "object", "меняется объект: дверь заменена окном"),
                new ExamRow("p66-e4", "Борис закрыл дверь", "Boris closed the door",
                    "object", "меняется объект: окно заменено дверью")
            };

            // The contaminated control: exactly two exact duplicates of a lesson.
            // This is NOT a part of the exam but a separate control: both arms must
            // exclude them.
            var controlRows = new[]
            {
                new ExamRow("p66-c1", "Анна открыла дверь", "Anna opened the door",
                    "exact_duplicate", "контроль: точный дубликат урока 1"),
                new ExamRow("p66-c2", "Борис закрыл окно", "Boris closed the window",
                    "exact_duplicate", "контроль: точный дубликат урока 2")
            };

            var presentedRows = examRows.Concat(controlRows).ToArray();
            var trainRows = lessons.Select(lesson => (lesson.Id, lesson.Source)).ToArray();

            // The reference is stored in a separate file and not next to the output of the consumer.
            Save("gold.json", new
            {
                note = "эталон назначен паспортом буквально по подлежащему, действию, объекту и полярности; хранится отдельно от выхода потребителя",
                train = lessons.Select(l => new { l.Id, l.Source, l.Target, l.Role }).ToArray(),
                exam = examRows.Select(r => new { r.Id, r.Source, gold = r.Gold, r.ChangedLaw, r.Purpose }).ToArray(),
                contaminatedControl = controlRows.Select(r => new { r.Id, r.Source, gold = r.Gold, r.ChangedLaw, r.Purpose }).ToArray()
            });

            // ── 2. Fixing the inputs and comparing the measure of similarity with the oracle ─────

            var admissions = new List<ExamAdmission>();
            foreach (var row in presentedRows)
            {
                // One pairwise evaluation per every training row.
                _pairSimilarityEvaluations += trainRows.Length;
                admissions.Add(ExamAdmissionSeam.Evaluate(row.Id, row.Source, trainRows));
            }

            // The full grid of similarity: every presented row against
            // every training one, by the product measure and by the independent oracle side by side.
            var similarityGrid = presentedRows.SelectMany(row => trainRows.Select(train => new
            {
                rowId = row.Id,
                rowSource = row.Source,
                trainId = train.Id,
                trainSource = train.Source,
                rowTokens = ExamAdmissionSeam.IndependentTokens(row.Source).ToArray(),
                trainTokens = ExamAdmissionSeam.IndependentTokens(train.Source).ToArray(),
                overlapProduct = TranslationStructuredBatchBuilder.ComputeTokenOverlap(row.Source, train.Source),
                overlapIndependent = ExamAdmissionSeam.IndependentJaccard(row.Source, train.Source),
                agree = Math.Abs(
                    TranslationStructuredBatchBuilder.ComputeTokenOverlap(row.Source, train.Source) -
                    ExamAdmissionSeam.IndependentJaccard(row.Source, train.Source)) < 1e-12
            })).ToArray();

            // An oracle computed independently by hand: a three-word positive
            // lesson against a four-word negative one gives exactly 3/4.
            var handOracle = new
            {
                statement = "Жаккар для трёхсловного положительного примера против четырёхсловного отрицательного обязан быть 0,75 и обязан получить отметку загрязнения",
                positive = lessons[0].Source,
                positiveTokenCount = ExamAdmissionSeam.IndependentTokens(lessons[0].Source).Count,
                negative = examRows[0].Source,
                negativeTokenCount = ExamAdmissionSeam.IndependentTokens(examRows[0].Source).Count,
                sharedTokenCount = 3,
                unionTokenCount = 4,
                handComputed = 3.0 / 4.0,
                productReturned = TranslationStructuredBatchBuilder.ComputeTokenOverlap(examRows[0].Source, lessons[0].Source),
                independentReturned = ExamAdmissionSeam.IndependentJaccard(examRows[0].Source, lessons[0].Source),
                contaminationFlagFromMechanism = admissions.Single(a => a.RowId == "p66-e1").SimilarityContaminated,
                verdict = Math.Abs(TranslationStructuredBatchBuilder.ComputeTokenOverlap(examRows[0].Source, lessons[0].Source) - 0.75) < 1e-12
                          && admissions.Single(a => a.RowId == "p66-e1").SimilarityContaminated
                    ? "оракул сошёлся: механизм вернул 0,75 и поставил отметку загрязнения"
                    : "оракул НЕ сошёлся"
            };

            // ── 3. The edge exactly 0.70: the difference of "strictly greater" and "not less" ────
            // This is a check of the admission rule itself: lessons are not presented,
            // an ordinary pass is not performed, the memory does not change.
            var edgeTrain = "один два три четыре пять шесть семь";
            var edgeExam = "один два три четыре пять шесть семь восемь девять десять";
            _edgeSimilarityProbes++;
            var edgeOverlapProduct = TranslationStructuredBatchBuilder.ComputeTokenOverlap(edgeExam, edgeTrain);
            var edgeOverlapIndependent = ExamAdmissionSeam.IndependentJaccard(edgeExam, edgeTrain);

            var edgeCase = new
            {
                purpose = "граничный случай ровно 0,70: показать, что экзамен исключает строку при «строго больше», а отбор уроков — при «не меньше»",
                construction = "семь учебных слов полностью входят в десять проверочных: общих 7, объединение 10, доля 7/10",
                trainSide = edgeTrain,
                examSide = edgeExam,
                sharedTokenCount = 7,
                unionTokenCount = 10,
                handComputed = 7.0 / 10.0,
                overlapProduct = edgeOverlapProduct,
                overlapIndependent = edgeOverlapIndependent,
                overlapProductRoundTrip = edgeOverlapProduct.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                thresholdLiteralRoundTrip = (0.70).ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                sameDoubleAsThresholdLiteral = BitConverter.DoubleToInt64Bits(edgeOverlapProduct) == BitConverter.DoubleToInt64Bits(0.70),
                examRuleIsStrictlyGreater = "TranslationBatch029Runner.cs строка 413: closest.Similarity > threshold",
                examExcludes = edgeOverlapProduct > ExamAdmissionSeam.ExamThreshold,
                trainRuleIsGreaterOrEqual = "TranslationStructuredBatchBuilder.cs строка 233: JaccardTokenSimilarity(...) >= maxOverlapThreshold",
                trainRejects = edgeOverlapProduct >= ExamAdmissionSeam.TrainThreshold,
                difference = "при ровно 0,70 экзамен строку НЕ исключает, а отбор уроков её отбрасывает: пороги численно равны, но сравнения разные"
            };

            Save("fixture-keys.json", new
            {
                examThreshold = ExamAdmissionSeam.ExamThreshold,
                trainThreshold = ExamAdmissionSeam.TrainThreshold,
                similarityNote = "число похожести берётся у продукта: TranslationStructuredBatchBuilder.ComputeTokenOverlap; решение о допуске пересказано переходником опыта, потому что продуктовые методы решения приватные",
                lessons = lessons.Select(l => DescribeLesson(l, tokenizer.Tokenize(l.Source, SourceLang))).ToArray(),
                presentedRows = presentedRows.Select(r => new
                {
                    r.Id, r.Source, r.ChangedLaw, r.Purpose,
                    signature = tokenizer.Tokenize(r.Source, SourceLang).Signature
                }).ToArray(),
                similarityGrid,
                handOracle,
                edgeCase
            });

            // ── 4. The state before training ─────────────────────────────────────

            var machine = new TranslationMachine();
            var stateBefore = RequireOk(machine.ExportCheckpoint(), "снимок состояния до обучения");
            var hashBefore = StateHash(stateBefore);

            Save("before.json", new
            {
                phase = "состояние до единственной учебной партии",
                stateHash = hashBefore,
                memoryPairs = stateBefore.KnnStore.Entries.Count,
                exactSourceEntries = ExactSourceEntries(stateBefore).Count,
                hasStructuredTraining = stateBefore.HasStructuredTraining,
                note = "холодная панель обычного потока не снималась: бюджет паспорта разрешает ровно шесть проходов, и они потрачены после обучения. Учебная действительность проверяется отпечатком состояния, а не холодной панелью."
            });

            // ── 5. The only real training batch ─────────────────────
            // One fresh TranslationMachine, one structural batch of two
            // lessons creates the initial state.

            var trainClock = Stopwatch.StartNew();
            var batch = BuildBatch("P6601-train-two-literal-lessons", lessons, tokenizer);
            var trainResult = await TrainNative(machine, batch);
            trainClock.Stop();

            var stateAfter = RequireOk(machine.ExportCheckpoint(), "снимок состояния после обучения");
            var hashAfter = StateHash(stateAfter);

            // The checkpoint of the memory with the configuration is saved to the disk.
            Save("memory-checkpoint.json", stateAfter);

            Save("after.json", new
            {
                phase = "состояние после единственной учебной партии",
                stateHash = hashAfter,
                stateHashBefore = hashBefore,
                stateChanged = !string.Equals(hashBefore, hashAfter, StringComparison.Ordinal),
                memoryPairs = stateAfter.KnnStore.Entries.Count,
                exactSourceEntries = ExactSourceEntries(stateAfter),
                hasStructuredTraining = stateAfter.HasStructuredTraining,
                rowsTrained = trainResult.RowsTrained,
                promotedUnitIds = trainResult.PromotedUnitIds,
                accuracyBefore = trainResult.AccuracyBefore,
                accuracyAfter = trainResult.AccuracyAfter,
                memoryEntries = stateAfter.KnnStore.Entries
                    .Select(e => new { e.Signature, e.Source, e.Target }).ToArray()
            });

            // ── 6. Six frozen passes of the ordinary flow ───────────────
            // The flow is called ONCE per row. Both arms read exactly these
            // answers: the arms differ only by the panel and not by the model.

            var frozenReads = new List<FlowRead>();
            foreach (var row in presentedRows)
                frozenReads.Add(await OrdinaryFlow(machine, row));

            // The raw output of the consumer is saved without the reference next to it.
            Save("frozen-flow-raw.json", new
            {
                note = "сырые ответы обычного потока. Эталон сюда намеренно не добавлен: он лежит в gold.json. Эти шесть ответов общие для обоих плеч.",
                stateHashAtReadTime = hashAfter,
                reads = frozenReads
            });

            var hashAfterReads = StateHash(RequireOk(machine.ExportCheckpoint(), "снимок после проходов"));

            // ── 7. Two policies of the panel over one and the same data ──────────

            var armA = ApplyPanelPolicy("A", contrastPanelEnabled: false, admissions, presentedRows, frozenReads);
            var armB = ApplyPanelPolicy("B", contrastPanelEnabled: true, admissions, presentedRows, frozenReads);

            Save("arms.json", new
            {
                factor = "единственное отличие плеч: в B дополнительно печатается отдельная диагностическая панель контрастов. Отметка загрязнения, экзамен, модель, состояние, токенизатор и шесть ответов потока совпадают.",
                sharedStateHash = hashAfter,
                sharedFlowReadIds = frozenReads.Select(r => r.Id).ToArray(),
                armA,
                armB
            });

            // ── 8. The self-checks ──────────────────────────────────────────────

            // Control 1: the exact duplicates are excluded by both arms.
            foreach (var control in controlRows)
            {
                var admission = admissions.Single(a => a.RowId == control.Id);
                if (!admission.ExactDuplicateOfTrain)
                    SelfCheckFailures.Add($"контроль нарушен: {control.Id} не распознан как точный дубликат урока");
                if (armA.ExamPanelRowIds.Contains(control.Id))
                    SelfCheckFailures.Add($"контроль нарушен: точный дубликат {control.Id} попал в экзамен плеча A");
                if (armB.ExamPanelRowIds.Contains(control.Id))
                    SelfCheckFailures.Add($"контроль нарушен: точный дубликат {control.Id} попал в экзамен плеча B");
                if (armB.ContrastPanelRowIds.Contains(control.Id))
                    SelfCheckFailures.Add($"контроль нарушен: точный дубликат {control.Id} попал в панель контрастов плеча B");
            }

            // Control 2: the oracle 0.75 agreed.
            if (Math.Abs(handOracle.productReturned - 0.75) > 1e-12)
                SelfCheckFailures.Add($"оракул нарушен: ожидалось 0,75, механизм вернул {handOracle.productReturned:R}");
            if (!handOracle.contaminationFlagFromMechanism)
                SelfCheckFailures.Add("оракул нарушен: строка с похожестью 0,75 не получила отметку загрязнения");

            // Control 3: the product and the independent measure matched everywhere.
            var disagreements = similarityGrid.Where(row => !row.agree).ToArray();
            if (disagreements.Length > 0)
                SelfCheckFailures.Add($"независимая мера не совпала с продуктовой на {disagreements.Length} парах");

            // Control 4: the edge exactly 0.70 behaves differently.
            if (edgeCase.examExcludes)
                SelfCheckFailures.Add("край нарушен: при ровно 0,70 экзамен исключил строку, то есть сравнение не строгое");
            if (!edgeCase.trainRejects)
                SelfCheckFailures.Add("край нарушен: при ровно 0,70 отбор уроков строку не отбросил");

            // Control 5: the training took place, the fingerprint of the state changed.
            if (string.Equals(hashBefore, hashAfter, StringComparison.Ordinal))
                SelfCheckFailures.Add("обучения не было: отпечаток состояния до и после совпал");
            if (trainResult.RowsTrained != lessons.Length)
                SelfCheckFailures.Add($"обучено строк {trainResult.RowsTrained} при назначенных {lessons.Length}");

            // Control 6: the evaluation on the common intersection of the panels is the same.
            // This is the main honest control: arm B does not improve the model.
            if (armA.IntersectionCorrect != armB.IntersectionCorrect ||
                armA.IntersectionAll != armB.IntersectionAll)
                SelfCheckFailures.Add("оценка на общем пересечении панелей разошлась между плечами: это означало бы, что изменилась не только панель");

            // Control 7: the state did not change during the reading of the panel.
            if (!string.Equals(hashAfter, hashAfterReads, StringComparison.Ordinal))
                SelfCheckFailures.Add("состояние изменилось во время чтения панели: проходы не только читают");
            if (_restoreOperations != 0)
                SelfCheckFailures.Add("выполнено восстановление состояния, которого паспорт не предусматривал");

            // Control 8: the budget.
            if (_ordinaryFlowCalls != 6)
                SelfCheckFailures.Add($"обычных проходов {_ordinaryFlowCalls} при бюджете 6");
            if (_nativeTrainCalls != 1)
                SelfCheckFailures.Add($"учебных партий {_nativeTrainCalls} при бюджете 1");

            // ── 9. The readings ────────────────────────────────────────────────

            clock.Stop();
            process.Refresh();

            var polarityRowIds = examRows.Where(r => r.ChangedLaw == "polarity").Select(r => r.Id).ToArray();

            var metrics = new
            {
                experiment = "P66-PRIMARY-01",
                subcase = "P66.1",
                verificationProfile = "D05 русский->английский",
                domain = "Перевод",
                namedLearner = "ExecutorUnit направления русский->английский (идентификатор единицы executor-ru_en) и его память выученных пар TranslationKnnStore плюс карта точных исходных строк",
                learningChain = "две буквальных строки -> TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample -> изменённая память -> один обычный проход оркестратора на строку",
                measurementChain = "исходная строка проверки -> продуктовая мера доли общих слов -> отметка загрязнения -> политика панели (A или B) -> знаменатель отчёта",
                factor = "единственное отличие плеч: в B дополнительно печатается отдельная диагностическая панель контрастов; отметка загрязнения сохраняется и выводится без изменений, экзамен тот же, точные дубликаты исключены в обоих плечах",
                measurementNotTraining = "это изменение измерения, а не обучения: модель, состояние, токенизатор и шесть ответов потока у плеч одни и те же, веса заново не обучались; меняется только допустимость к панели и знаменатель отчёта",

                learningEvidence = new
                {
                    unit = "отпечаток контрольной точки памяти TranslationMachine (SHA-256 поля KnnStore, SemanticTokenizer, Executors, QualityVerifier, HasStructuredTraining)",
                    stateHashBefore = hashBefore,
                    stateHashAfter = hashAfter,
                    stateChanged = !string.Equals(hashBefore, hashAfter, StringComparison.Ordinal),
                    rowsTrained = trainResult.RowsTrained,
                    memoryPairsBefore = stateBefore.KnnStore.Entries.Count,
                    memoryPairsAfter = stateAfter.KnnStore.Entries.Count,
                    exactSourceEntriesBefore = ExactSourceEntries(stateBefore).Count,
                    exactSourceEntriesAfter = ExactSourceEntries(stateAfter).Count,
                    hasStructuredTrainingBefore = stateBefore.HasStructuredTraining,
                    hasStructuredTrainingAfter = stateAfter.HasStructuredTraining,
                    coldPanelTaken = false,
                    coldPanelNote = "холодная панель не снималась: бюджет паспорта разрешает ровно шесть проходов. Поэтому «ноль до -> ноль после» по ответам здесь не заявляется ни в одну сторону."
                },

                admissionDecisions = admissions,
                similarityGrid,
                handOracle,
                edgeCase,

                panels = new
                {
                    armA = armA,
                    armB = armB,
                    intersectionPanel = new
                    {
                        note = "общее пересечение панелей обоих плеч: строки, которые видны и в A, и в B",
                        rowIds = armA.ExamPanelRowIds.Intersect(armB.ExamPanelRowIds, StringComparer.Ordinal).ToArray(),
                        all = armA.IntersectionAll,
                        correct = armA.IntersectionCorrect,
                        scoreArmA = armA.IntersectionAll == 0 ? (double?)null : armA.IntersectionCorrect / (double)armA.IntersectionAll,
                        scoreArmB = armB.IntersectionAll == 0 ? (double?)null : armB.IntersectionCorrect / (double)armB.IntersectionAll,
                        identical = armA.IntersectionCorrect == armB.IntersectionCorrect && armA.IntersectionAll == armB.IntersectionAll,
                        meaning = "одинаковая оценка на пересечении — это и есть доказательство, что B модель не улучшает"
                    }
                },

                diagnosticVisibility = new
                {
                    note = "главный измеряемый показатель этого опыта: сколько диагностических случаев с изменённой полярностью экзамен вообще способен увидеть",
                    polarityRowIdsAssigned = polarityRowIds,
                    polarityCasesAssigned = polarityRowIds.Length,
                    polarityCasesVisibleArmA = armA.PolarityCasesVisible,
                    polarityCasesVisibleArmB = armB.PolarityCasesVisible,
                    polarityVisibilityGainBminusA = armB.PolarityCasesVisible - armA.PolarityCasesVisible,
                    objectCasesVisibleArmA = armA.ObjectCasesVisible,
                    objectCasesVisibleArmB = armB.ObjectCasesVisible,
                    excludedByContaminationArmA = armA.ExcludedByContaminationRowIds,
                    excludedByContaminationArmB = armB.ExcludedByContaminationRowIds,
                    excludedAsExactDuplicate = admissions.Where(a => a.ExactDuplicateOfTrain).Select(a => a.RowId).ToArray()
                },

                translationQuality = new
                {
                    note = "фактические ошибки перевода считаются по всем шести предъявленным строкам, независимо от политики панели: это свойство модели, а не панели",
                    allPresentedRows = frozenReads.Count,
                    answeredRows = frozenReads.Count(r => r.Actual is not null && !IsBootstrapPlaceholder(r.Actual)),
                    unansweredOrPlaceholderRows = frozenReads.Count(r => r.Actual is null || IsBootstrapPlaceholder(r.Actual)),
                    correctRows = frozenReads.Count(r => IsCorrect(r, Gold(presentedRows, r.Id))),
                    actualTranslationErrors = frozenReads.Count(r => !IsCorrect(r, Gold(presentedRows, r.Id))),
                    rowByRow = frozenReads.Select(r => new
                    {
                        r.Id,
                        r.Source,
                        gold = Gold(presentedRows, r.Id),
                        actual = r.Actual,
                        correct = IsCorrect(r, Gold(presentedRows, r.Id)),
                        changedLaw = presentedRows.Single(p => p.Id == r.Id).ChangedLaw,
                        r.AdapterId,
                        r.Verdict,
                        r.KnnNote,
                        visibleInArmAExam = armA.ExamPanelRowIds.Contains(r.Id),
                        visibleInArmBExam = armB.ExamPanelRowIds.Contains(r.Id),
                        visibleInArmBContrastPanel = armB.ContrastPanelRowIds.Contains(r.Id)
                    }).ToArray(),
                    oppositeMeaningReturned = frozenReads
                        .Where(r => presentedRows.Single(p => p.Id == r.Id).ChangedLaw == "polarity")
                        .Select(r => new
                        {
                            r.Id,
                            actual = r.Actual,
                            returnedAffirmativeLessonTarget = lessons.Any(l => string.Equals(r.Actual, l.Target, StringComparison.Ordinal)),
                            note = lessons.Any(l => string.Equals(r.Actual, l.Target, StringComparison.Ordinal))
                                ? "на отрицательную строку выдан утвердительный перевод урока: принят неверный закон полярности"
                                : "утвердительный перевод урока на эту строку не выдан"
                        }).ToArray()
                },

                denominatorHonesty = new
                {
                    statement = "разницу процентов между РАЗНЫМИ наборами нельзя называть обучением или выигрышем модели: это разные знаменатели при одной и той же модели и одних и тех же ответах",
                    armAExamDenominator = armA.ExamAll,
                    armBContrastPanelDenominator = armB.ContrastPanelAll,
                    armAExamScore = armA.ExamAll == 0 ? (double?)null : armA.ExamCorrect / (double)armA.ExamAll,
                    armBContrastPanelScore = armB.ContrastPanelAll == 0 ? (double?)null : armB.ContrastPanelCorrect / (double)armB.ContrastPanelAll,
                    comparableQuantity = "сопоставимая величина — только оценка на общем пересечении панелей; она в плечах одинакова",
                    modelGainClaimed = false,
                    measurementChangeClaimed = true,
                    zeroToZeroNotTreatedAsProof = "ноль видимых случаев полярности в плече A — это отсутствие наблюдения, а не нулевая ошибка модели",
                    scorerChangeNotImprovement = "появление панели контрастов — смена измерителя, она не является улучшением модели"
                },

                budget = new
                {
                    planned = new
                    {
                        trainBatches = 1,
                        trainLessons = 2,
                        ordinaryFlowCalls = 6,
                        pairSimilarityEvaluations = 6,
                        panelPolicies = 2,
                        additionalFits = 0,
                        warmups = 0,
                        repeats = 0,
                        reversedArmOrder = 0,
                        reviewerReruns = 0
                    },
                    actual = new
                    {
                        nativeTrainCalls = _nativeTrainCalls,
                        nativeTrainedRows = _nativeTrainedRows,
                        ordinaryFlowCalls = _ordinaryFlowCalls,
                        pairSimilarityEvaluations = _pairSimilarityEvaluations,
                        panelPolicyApplications = _panelPolicyApplications,
                        edgeSimilarityProbes = _edgeSimilarityProbes,
                        restoreOperations = _restoreOperations
                    },
                    budgetNotes = new[]
                    {
                        "шесть предъявленных строк против двух учебных дают двенадцать парных оценок похожести. Паспорт считает это как «6 парных оценок схожести x 2 политики панели»: шесть предъявленных строк, и каждая оценена при обеих политиках.",
                        "одна оценка похожести израсходована на граничный случай ровно 0,70. Её требует раздел контроля и оракула самого паспорта, это не дополнительная подгонка; она записана отдельной строкой edgeSimilarityProbes.",
                        "обычный проход выполнен ровно один раз на строку, шесть всего. Повторного прохода на второе плечо нет: плечи читают одни и те же замороженные ответы."
                    },
                    extraOperations = ExtraOperations
                },

                resources = new
                {
                    totalElapsedMs = clock.Elapsed.TotalMilliseconds,
                    trainElapsedMs = trainClock.Elapsed.TotalMilliseconds,
                    nativeTrainReportedElapsedMs = trainResult.ElapsedMs,
                    flowElapsedMsPerRow = frozenReads.Select(r => new { r.Id, r.ElapsedMs }).ToArray(),
                    panelPolicyElapsedMsArmA = armA.ElapsedMs,
                    panelPolicyElapsedMsArmB = armB.ElapsedMs,
                    managedHeapBytesAtEnd = GC.GetTotalMemory(forceFullCollection: false),
                    processPeakWorkingSetBytes = process.PeakWorkingSet64,
                    processPeakPagedMemoryBytes = process.PeakPagedMemorySize64,
                    totalProcessorTimeMs = process.TotalProcessorTime.TotalMilliseconds,
                    note = "один прогон, без прогрева. Плечи здесь не сопоставимы по стоимости обучения: обучение было одно на оба плеча, поэтому «стоимость учебного перехода A против B» не измерялась и измерена быть не может в этой постановке."
                },

                stateSize = new
                {
                    memoryPairsBefore = stateBefore.KnnStore.Entries.Count,
                    memoryPairsAfter = stateAfter.KnnStore.Entries.Count,
                    exactSourceEntriesAfter = ExactSourceEntries(stateAfter).Count,
                    memoryPairsArmA = stateAfter.KnnStore.Entries.Count,
                    memoryPairsArmB = stateAfter.KnnStore.Entries.Count,
                    note = "размер состояния у плеч одинаков по построению: состояние одно"
                },

                modelAndFlowLevels = new
                {
                    neuralNetwork = "не применяется",
                    optimizer = "не применяется",
                    randomNumberGenerator = "не применяется",
                    modelLayersTotal = "не применяется",
                    modelLayersTrainable = "не применяется",
                    layersNote = "не применяется: обучается дискретная память единицы, нейронной сети и слоёв в этом механизме нет. Это именно «не применяется», а не ноль.",
                    tokenizer = "родной для перевода: TranslationSemanticTokenizer",
                    unitFlowLevels = new[]
                    {
                        "уровень 5 ILearningMachine<TranslationDomain>: TranslationMachine (писатель уроков)",
                        "уровень 4 ILogicalOrchestrator: внутренний оркестратор перевода (потребитель)",
                        "уровень 3 ILogicalFlow<TranslationRoutingRequest>: TranslationRoutingFlow, идентификатор translation-routing-flow",
                        "уровень 2 ILogicalUnit: SemanticTokenizerUnit, ExecutorUnit(ru_en), QualityVerifierUnit"
                    },
                    executedDepth = "все четыре уровня пройдены в каждом из шести проходов; состав уровней политикой панели не менялся",
                    levelsChangedByFactor = false
                },

                selfCheckFailures = SelfCheckFailures
            };
            Save("metrics.json", metrics);

            // ── 10. The statuses ──────────────────────────────────────────────────

            var learningValidity = string.Equals(hashBefore, hashAfter, StringComparison.Ordinal)
                ? "INVALID_NO_TRAINING"
                : trainResult.RowsTrained == lessons.Length
                    ? "VALID_FOR_NAMED_UNIT"
                    : "INVALID_INCOMPLETE_COMPARISON";

            // The hypothesis of the experiment: a separate panel of contrasts makes visible
            // the diagnostic cases of polarity that the exam does not see now,
            // without changing the evaluation on the common intersection at that.
            var hypothesisStatus = SelfCheckFailures.Count > 0
                ? "OPEN"
                : learningValidity != "VALID_FOR_NAMED_UNIT"
                    ? "OPEN"
                    : armA.PolarityCasesVisible == 0
                      && armB.PolarityCasesVisible == polarityRowIds.Length
                      && armA.IntersectionCorrect == armB.IntersectionCorrect
                        ? "SUPPORTED_FOR_NAMED_METRIC"
                        : "NOT_SUPPORTED_IN_VALID_COMPARISON";

            Save("status.json", new
            {
                experiment = "P66-PRIMARY-01",
                subcase = "P66.1",
                verification_profile = "D05 русский->английский",
                execution_status = "COMPLETED",
                learning_validity = learningValidity,
                learning_validity_unit = "отпечаток контрольной точки памяти TranslationMachine",
                learning_validity_raw_before = hashBefore,
                learning_validity_raw_after = hashAfter,
                hypothesis_status = hypothesisStatus,
                hypothesis_named_metric = "число диагностических случаев с изменённой полярностью, видимых экзамену или панели",
                independent_review = "не выполнялась",
                self_check_failures = SelfCheckFailures,
                finished_at_utc = DateTime.UtcNow
            });

            Console.WriteLine("опыт P66-PRIMARY-01 завершён");
            Console.WriteLine($"обучено строк: {_nativeTrainedRows} (учебных партий {_nativeTrainCalls})");
            Console.WriteLine($"отпечаток состояния до:    {hashBefore}");
            Console.WriteLine($"отпечаток состояния после: {hashAfter}");
            Console.WriteLine($"обычных проходов: {_ordinaryFlowCalls}; парных оценок похожести: {_pairSimilarityEvaluations}; оценок края: {_edgeSimilarityProbes}");
            Console.WriteLine($"похожесть «Анна не открыла дверь» против урока 1: {handOracle.productReturned:R} (вручную {handOracle.handComputed:R})");
            Console.WriteLine($"край ровно 0,70: экзамен исключает = {edgeCase.examExcludes}, отбор уроков отбрасывает = {edgeCase.trainRejects}");
            Console.WriteLine($"случаев полярности видно: плечо A = {armA.PolarityCasesVisible}, плечо B = {armB.PolarityCasesVisible} из {polarityRowIds.Length}");
            Console.WriteLine($"оценка на общем пересечении: плечо A = {armA.IntersectionCorrect}/{armA.IntersectionAll}, плечо B = {armB.IntersectionCorrect}/{armB.IntersectionAll}");
            Console.WriteLine($"фактических ошибок перевода на всех шести строках: {frozenReads.Count(r => !IsCorrect(r, Gold(presentedRows, r.Id)))}");
            Console.WriteLine($"учебная действительность: {learningValidity}; гипотеза: {hypothesisStatus}");
            Console.WriteLine($"самопроверок нарушено: {SelfCheckFailures.Count}");
            foreach (var failure in SelfCheckFailures) Console.WriteLine("  " + failure);
            return SelfCheckFailures.Count == 0 ? 0 : 3;
        }
        catch (Exception ex)
        {
            try
            {
                Save("failure.json", new
                {
                    stage = "см. текст ошибки",
                    error = ex.ToString(),
                    nativeTrainCalls = _nativeTrainCalls,
                    nativeTrainedRows = _nativeTrainedRows,
                    ordinaryFlowCalls = _ordinaryFlowCalls,
                    pairSimilarityEvaluations = _pairSimilarityEvaluations,
                    utc = DateTime.UtcNow
                });
                Save("status.json", new
                {
                    experiment = "P66-PRIMARY-01",
                    subcase = "P66.1",
                    verification_profile = "D05 русский->английский",
                    execution_status = "FAILED",
                    learning_validity = "UNKNOWN",
                    hypothesis_status = "OPEN",
                    finished_at_utc = DateTime.UtcNow
                });
            }
            catch { /* a nonzero exit code stays */ }

            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ── The policy of the panel: the only changed section ─────────────────────
    //
    // Arm A: the exam = the rows that are not exact duplicates and are not contaminated.
    // Arm B: the same exam and the same mark of contamination without changes, plus
    //          a SEPARATE diagnostic panel: everything except the exact duplicates.
    //
    // Neither the model nor the state nor the answers are affected here: the policy
    // only chooses which of the answers already received get into the report.
    private static ArmPanels ApplyPanelPolicy(
        string armLabel,
        bool contrastPanelEnabled,
        IReadOnlyList<ExamAdmission> admissions,
        IReadOnlyList<ExamRow> presentedRows,
        IReadOnlyList<FlowRead> frozenReads)
    {
        _panelPolicyApplications++;
        var policyClock = Stopwatch.StartNew();

        // The exam is the same in both arms: this is "the mark is kept and
        // printed without changes".
        var examIds = admissions
            .Where(a => !a.ExactDuplicateOfTrain && !a.SimilarityContaminated)
            .Select(a => a.RowId)
            .ToArray();

        // Only arm B has the panel of contrasts. The exact duplicates are excluded
        // here too. It is NOT declared an independent blind exam.
        var contrastIds = contrastPanelEnabled
            ? admissions.Where(a => !a.ExactDuplicateOfTrain).Select(a => a.RowId).ToArray()
            : Array.Empty<string>();

        var excludedByContamination = admissions
            .Where(a => !a.ExactDuplicateOfTrain && a.SimilarityContaminated)
            .Select(a => a.RowId)
            .ToArray();

        var examCorrect = examIds.Count(id => IsCorrect(Read(frozenReads, id), Gold(presentedRows, id)));
        var contrastCorrect = contrastIds.Count(id => IsCorrect(Read(frozenReads, id), Gold(presentedRows, id)));

        // The visible cases: the union of the exam and the panel of contrasts of this arm.
        var visibleIds = examIds.Union(contrastIds, StringComparer.Ordinal).ToArray();
        var polarityVisible = visibleIds.Count(id =>
            presentedRows.Single(p => p.Id == id).ChangedLaw == "polarity");
        var objectVisible = visibleIds.Count(id =>
            presentedRows.Single(p => p.Id == id).ChangedLaw == "object");

        policyClock.Stop();

        return new ArmPanels(
            Arm: armLabel,
            ContrastPanelEnabled: contrastPanelEnabled,
            ContaminationFlagPreservedUnchanged: true,
            ClaimedAsIndependentBlindHeldOut: false,
            SourceFamilyGuardRemoved: false,
            ExamPanelRowIds: examIds,
            ExamAll: examIds.Length,
            ExamCorrect: examCorrect,
            ExamScore: examIds.Length == 0 ? null : examCorrect / (double)examIds.Length,
            ContrastPanelRowIds: contrastIds,
            ContrastPanelAll: contrastIds.Length,
            ContrastPanelCorrect: contrastCorrect,
            ContrastPanelScore: contrastIds.Length == 0 ? null : contrastCorrect / (double)contrastIds.Length,
            ContrastPanelNote: contrastPanelEnabled
                ? "отдельная диагностическая панель контрастов. Независимым слепым экзаменом она НЕ объявляется: источник и семья источников у этих строк те же, что у уроков."
                : "панель контрастов в этом плече отсутствует: не измерено",
            ExcludedByContaminationRowIds: excludedByContamination,
            ExcludedAsExactDuplicateRowIds: admissions.Where(a => a.ExactDuplicateOfTrain).Select(a => a.RowId).ToArray(),
            VisibleRowIds: visibleIds,
            PolarityCasesVisible: polarityVisible,
            ObjectCasesVisible: objectVisible,
            // The common intersection of the panels of both arms is the exam, it is the same.
            IntersectionAll: examIds.Length,
            IntersectionCorrect: examCorrect,
            ElapsedMs: policyClock.Elapsed.TotalMilliseconds,
            Rows: visibleIds.Select(id =>
            {
                var read = Read(frozenReads, id);
                var row = presentedRows.Single(p => p.Id == id);
                return new PanelRowView(
                    Id: id,
                    Source: row.Source,
                    Gold: row.Gold,
                    Actual: read.Actual,
                    Correct: IsCorrect(read, row.Gold),
                    ChangedLaw: row.ChangedLaw,
                    InExam: examIds.Contains(id),
                    InContrastPanel: contrastIds.Contains(id),
                    AdapterId: read.AdapterId);
            }).ToArray());
    }

    // ── The product training ────────────────────────────────────────────────

    private static TranslationLearningBatch BuildBatch(
        string batchId,
        IReadOnlyList<Lesson> lessons,
        TranslationSemanticTokenizer tokenizer)
    {
        var unitId = TranslationUnitIds.ExecutorFor(Direction);
        var examples = lessons.Select(lesson => new TranslationLearningExample(
            ExampleId: lesson.Id,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(lesson.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(lesson.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokenizer.Tokenize(lesson.Source, SourceLang).Signature,
            SourceId: SourceId,
            HeldOut: false)).ToArray();

        return new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: new[] { SourceId });
    }

    private static async Task<LearningBatchResultView> TrainNative(
        TranslationMachine machine,
        TranslationLearningBatch batch)
    {
        _nativeTrainCalls++;
        var result = RequireOk(await machine.TrainStructuredBatchAsync(batch), $"обучение партии {batch.BatchId}");
        _nativeTrainedRows += result.RowsTrained;
        return new LearningBatchResultView(
            BatchId: result.BatchId,
            RowsTrained: result.RowsTrained,
            ExampleIds: batch.Examples.Select(example => example.ExampleId).ToArray(),
            PromotedUnitIds: result.PromotedUnitIds.ToArray(),
            AccuracyBefore: result.AccuracyBefore,
            AccuracyAfter: result.AccuracyAfter,
            ElapsedMs: result.ElapsedMs);
    }

    // ── The ordinary pass through the orchestrator ────────────────────────────────────

    private static async Task<FlowRead> OrdinaryFlow(TranslationMachine machine, ExamRow row)
    {
        _ordinaryFlowCalls++;

        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException("Оркестратор недоступен: " + orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        var request = new LogicalOrchestratorRequest(
            $"P6601-frozen-{row.Id}",
            TranslationRoutingFlow.ScenarioId,
            row.Source,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                { "source_language", SourceLang },
                { "target_language", TargetLang },
                { "topic_domain", Topic }
            });

        var timer = Stopwatch.StartNew();
        var result = await orchestrator.RunAsync(request);
        timer.Stop();

        var flow = result.Value?.FlowResult;
        string? adapterId = null;
        if (flow is not null && flow.Metrics.TryGetValue("adapter_id", out var adapterValue))
            adapterId = adapterValue;
        var knnReached = adapterId is not null && adapterId.Contains("-knn", StringComparison.Ordinal);

        return new FlowRead(
            Id: row.Id,
            Source: row.Source,
            Success: result.IsSuccess,
            Error: result.ErrorMessage,
            ErrorCode: result.ErrorCode,
            Actual: result.Value?.FinalHumanResult,
            Verdict: result.Value?.OverallVerdict,
            AdapterId: adapterId,
            KnnReached: knnReached,
            KnnNote: knnReached
                ? "каскад памяти участвовал в этом ответе"
                : "KNN_NOT_REACHED: ответ выдан другой веткой (точное совпадение исходной строки, карта оборотов, карта слов, запасной путь) — каскад уровней памяти не достигнут",
            Metrics: flow?.Metrics,
            Warnings: flow?.Warnings,
            ElapsedMs: timer.Elapsed.TotalMilliseconds);
    }

    // ── Service parts ───────────────────────────────────────────────────────────

    private static FlowRead Read(IReadOnlyList<FlowRead> reads, string id)
        => reads.Single(r => r.Id == id);

    private static string Gold(IReadOnlyList<ExamRow> rows, string id)
        => rows.Single(r => r.Id == id).Gold;

    private static bool IsCorrect(FlowRead read, string gold)
        => string.Equals(read.Actual, gold, StringComparison.Ordinal);

    private static bool IsBootstrapPlaceholder(string? text)
        => text is not null && text.StartsWith("[RU_EN:BOOTSTRAP]", StringComparison.Ordinal);

    private static object DescribeLesson(Lesson lesson, SemanticTokenSequence sequence) => new
    {
        lesson.Id,
        lesson.Source,
        lesson.Target,
        lesson.Role,
        tokens = ExamAdmissionSeam.IndependentTokens(lesson.Source).ToArray(),
        signature = sequence.Signature,
        prefixSignature = sequence.PrefixSignature,
        structureSignature = sequence.StructureSignature,
        pattern = sequence.Pattern.ToString()
    };

    private static List<MapEntryView> ExactSourceEntries(TranslationMachineCheckpoint checkpoint)
        => checkpoint.Executors
            .Where(executor => executor.Direction == Direction)
            .SelectMany(executor => executor.ExactSourceMap)
            .Select(entry => new MapEntryView(entry.Key, entry.Value))
            .ToList();

    private static string StateHash(TranslationMachineCheckpoint checkpoint)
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

    // ── The records ──────────────────────────────────────────────────────────────

    private sealed record Lesson(string Id, string Source, string Target, string Role);

    private sealed record ExamRow(string Id, string Source, string Gold, string ChangedLaw, string Purpose);

    private sealed record PanelRowView(
        string Id,
        string Source,
        string Gold,
        string? Actual,
        bool Correct,
        string ChangedLaw,
        bool InExam,
        bool InContrastPanel,
        string? AdapterId);

    private sealed record LearningBatchResultView(
        string BatchId,
        int RowsTrained,
        IReadOnlyList<string> ExampleIds,
        IReadOnlyList<string> PromotedUnitIds,
        double AccuracyBefore,
        double AccuracyAfter,
        long ElapsedMs);

    private sealed record MapEntryView(string Key, string Value);

    private sealed record FlowRead(
        string Id,
        string Source,
        bool Success,
        string? Error,
        string? ErrorCode,
        string? Actual,
        string? Verdict,
        string? AdapterId,
        bool KnnReached,
        string KnnNote,
        IReadOnlyDictionary<string, string>? Metrics,
        IReadOnlyList<string>? Warnings,
        double ElapsedMs);

    private sealed record ArmPanels(
        string Arm,
        bool ContrastPanelEnabled,
        bool ContaminationFlagPreservedUnchanged,
        bool ClaimedAsIndependentBlindHeldOut,
        bool SourceFamilyGuardRemoved,
        IReadOnlyList<string> ExamPanelRowIds,
        int ExamAll,
        int ExamCorrect,
        double? ExamScore,
        IReadOnlyList<string> ContrastPanelRowIds,
        int ContrastPanelAll,
        int ContrastPanelCorrect,
        double? ContrastPanelScore,
        string ContrastPanelNote,
        IReadOnlyList<string> ExcludedByContaminationRowIds,
        IReadOnlyList<string> ExcludedAsExactDuplicateRowIds,
        IReadOnlyList<string> VisibleRowIds,
        int PolarityCasesVisible,
        int ObjectCasesVisible,
        int IntersectionAll,
        int IntersectionCorrect,
        double ElapsedMs,
        IReadOnlyList<PanelRowView> Rows);
}
