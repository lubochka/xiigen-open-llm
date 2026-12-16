// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of the ninety-fourth experiment. Passport P94-PRIMARY-01, subcase
// "many→many by the cardinality of the set" (denoted as P94.1 in the card).
// The subject topic of the training is orchestration: the choice of the intent and the route of a request.
//
// What is checked in human terms. The product trainable unit of nearest
// neighbours learns on four lessons: "review and test" requires two skills,
// "review only" and "test only" one each, "nothing" none. Then it is
// asked the same four questions and a fifth one that was not in the training,
// the permuted "test and review". One differing factor: what a lesson puts
// into the memory as its answer. Arm A puts only the first reference of the set, arm B
// the whole set. The neighbour search must stay the same at that, because the vector
// of a lesson is built from the text and the features and does not see the answer at all.
//
// COPIES OF THE PRODUCT LOGIC (a verbatim sequence of calls; the product
// code itself was not copied and not changed, it is attached by a reference to the project):
//   1. The fields of the training example of the memory:
//      21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, lines 14-20
//      (ExampleId, Input, Output, PredicateIds, DomainTags, EvidenceIds).
//      The three arrays of features are passed empty deliberately: otherwise the right answer
//      could get into the vector of the lesson.
//   2. The assembly of the policy of owning the answer:
//      21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs, line 221
//      (KnnAnswerSnapshot.FromCopy).
//   3. The order of the arguments of the training with an explicit policy:
//      21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, lines 160-169
//      (name, role, topic, lessons, choice of the training text, ownership policy,
//      width of the vector 64, number of neighbours 1, threshold of confidence 0).
//   4. The envelope of the request and the execution flags:
//      00.Core/LogicalContracts.cs, lines 70-77 (LogicalUnitRequest) and
//      lines 15-67 (LogicalExecutionFlags). The predicate features are not passed
//      into the request at all.
//
// WHY THERE IS REAL TRAINING HERE AND WHY I CALL IT TRAINING.
// Inside one call of the training of the unit a real word-piece vocabulary
// is trained on the training text (KnnLogicalUnit.cs, lines 250-252) and a real
// neighbour index is built (lines 255-282). This is not a "preparation of the inputs":
// the table of merges is learned here and nowhere else. Two arms are two real
// trainings, eight acceptances of lessons. Parsing text into tokens for every question
// is NOT training, and this is checked by a fingerprint (BpeTokenizer.cs,
// lines 653-659: a pass over the table of merges without writing into it).

namespace P9401Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;

// One lesson of the assigned set: the identifier, the training text and the full reference.
internal sealed record Lesson(string Id, string Text, OutputRef[] FullSet);

// One question of the check panel.
internal sealed record ExamItem(string Id, string Text, OutputRef[] Gold, bool SeenInTraining);

// The outcomes of one arm in an explicit record: they are read further on without dynamic access.
internal sealed record ArmStats(
    string Arm,
    int SetExact,
    int HitRefs,
    int GoldRefs,
    int ReturnedRefs,
    double Recall,
    double Precision,
    int NodeCalls);

internal static class Program
{
    // The common settings of writing the observations: indentation and readable Cyrillic.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static async Task<int> Main(string[] args)
    {
        // The directory of the observations is passed by the entry point of the experiment.
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Нужен один аргумент: каталог наблюдений.");
            return 2;
        }

        var resultRoot = args[0];
        var runId = "P9401-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var totalClock = Stopwatch.StartNew();

        // The lessons assigned by the passport. The composition of the set is not changed by the performer.
        var review = new OutputRef("review", "skill");
        var test = new OutputRef("test", "skill");
        var lessons = new[]
        {
            new Lesson("e1-review-and-test", "review and test", new[] { review, test }),
            new Lesson("e2-review-only", "review only", new[] { review }),
            new Lesson("e3-test-only", "test only", new[] { test }),
            new Lesson("e4-nothing", "nothing", Array.Empty<OutputRef>())
        };

        // The panel assigned by the passport: four training questions and the fifth
        // permuted one, which was not in the training.
        var exam = new[]
        {
            new ExamItem("x1", "review and test", new[] { review, test }, true),
            new ExamItem("x2", "review only", new[] { review }, true),
            new ExamItem("x3", "test only", new[] { test }, true),
            new ExamItem("x4", "nothing", Array.Empty<OutputRef>(), true),
            new ExamItem("x5", "test and review", new[] { review, test }, false)
        };

        // ── The twin of the word-piece vocabulary ───────────────────────────
        // Trained on the same text that the unit joins inside itself
        // (KnnLogicalUnit.cs, line 251). This is NOT the private state of the unit:
        // its vocabulary cannot be reached from outside. The twin is needed for exactly two
        // things: to explain why the fifth question gets into the first lesson, and
        // to prove by a fingerprint that parsing text into tokens trains nothing.
        var trainingText = string.Join(Environment.NewLine, lessons.Select(lesson => lesson.Text));
        var replica = new BpeTokenizer();
        replica.Train(trainingText, vocabSize: 320);
        var replicaVocabSize = replica.VocabSize;
        var replicaShaBeforeReads = replica.ComputeStateSha256();

        // The parsing of all training and all check texts by the twin: only reading.
        var tokenRows = new List<object>();
        foreach (var lesson in lessons)
        {
            var tokens = replica.Encode(lesson.Text);
            tokenRows.Add(new
            {
                происхождение = "урок",
                опознаватель = lesson.Id,
                текст = lesson.Text,
                токенов = tokens.Count,
                токены = tokens,
                ячейки_токенного_яруса = tokens.Select(token => Math.Abs(token) % 32).ToArray()
            });
        }

        foreach (var item in exam)
        {
            var tokens = replica.Encode(item.Text);
            tokenRows.Add(new
            {
                происхождение = "вопрос панели",
                опознаватель = item.Id,
                текст = item.Text,
                токенов = tokens.Count,
                токены = tokens,
                ячейки_токенного_яруса = tokens.Select(token => Math.Abs(token) % 32).ToArray()
            });
        }

        var replicaShaAfterReads = replica.ComputeStateSha256();

        // ── The cold state before the trained unit is registered ─────────────
        // Empty training is forbidden by the product contract itself: a set of lessons
        // is obligatory (KnnLogicalUnit.cs, line 179, code TRAINING_EXAMPLES_REQUIRED).
        // The card directly forbids a fake empty unit. Therefore the cold
        // answer is an observation of the host's infrastructure and not a prediction of the model.
        var coldRows = exam
            .Select(item => new
            {
                вопрос = item.Id,
                текст = item.Text,
                ответ_потребителя = "NO_TRAINED_UNIT",
                это_предсказание_модели = false,
                совпало_с_эталоном = false
            })
            .ToArray();

        // The check of the refusal of the default ownership policy. An over-budget
        // observation, it makes no accesses to the memory: the refusal returns earlier
        // than the first row of the set is read (KnnLogicalUnit.cs, lines 139-140).
        var defaultPolicyProbe = KnnLogicalUnit<string, TypedResultSet>.Train(
            "p9401-default-policy-probe",
            "intent-route-selector",
            "orchestration",
            lessons
                .Select(lesson => new LogicalKnnTrainingExample<string, TypedResultSet>(
                    lesson.Id,
                    lesson.Text,
                    TypedResultSetStorage.ForArm(StorageArm.FullOrderedSet, lesson.FullSet),
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>()))
                .ToList(),
            text => text);

        var defaultPolicyRow = new
        {
            что_проверяли = "обучение без явной политики владения ответом",
            прошло = defaultPolicyProbe.IsSuccess,
            код_отказа = defaultPolicyProbe.IsSuccess ? "нет отказа" : defaultPolicyProbe.ErrorCode,
            сообщение = defaultPolicyProbe.IsSuccess ? "нет отказа" : defaultPolicyProbe.ErrorMessage
        };

        // ── The two arms ────────────────────────────────────────────────────
        var armRows = new List<object>();
        var armSummaries = new List<object>();
        var armStats = new List<ArmStats>();
        var repeatRows = new List<object>();
        var totalNodeCalls = 0;
        var totalRetrievals = 0;
        var extraRetrievals = 0;
        var perArmAnswers = new Dictionary<string, List<(string ItemId, string Neighbour, double Confidence, string Answer)>>(StringComparer.Ordinal);

        foreach (var arm in new[] { StorageArm.FirstRefOnly, StorageArm.FullOrderedSet })
        {
            var armName = arm == StorageArm.FirstRefOnly ? "A" : "B";
            var armMeaning = arm == StorageArm.FirstRefOnly
                ? "хранит только первую ссылку набора урока"
                : "хранит весь набор урока, упорядоченный по опознавателю";

            // The registry of the nodes of the arm: one safe node per skill.
            var registry = new NodeRegistry();
            registry.Register("review");
            registry.Register("test");

            // Copy 2: the policy of owning the answer. The default policy will refuse
            // here, because the answer is a record with a nested array and not a
            // string and not a number (IKnnAnswerSnapshot.cs, lines 232-247 and 267-296).
            var snapshot = KnnAnswerSnapshot.FromCopy<TypedResultSet>(TypedResultSetStorage.Copy);

            // Copy 1: the fields of the training example of the memory. The answer of a lesson passes through
            // the storage adapter; this is the only differing factor.
            var examples = lessons
                .Select(lesson => new LogicalKnnTrainingExample<string, TypedResultSet>(
                    lesson.Id,
                    lesson.Text,
                    TypedResultSetStorage.ForArm(arm, lesson.FullSet),
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>()))
                .ToList();

            // Copy 3: the real training of the product unit. Inside it
            // a real word-piece vocabulary is trained and a real neighbour index
            // is built.
            var allocationBefore = GC.GetTotalAllocatedBytes(precise: true);
            var trainClock = Stopwatch.StartNew();
            var trained = KnnLogicalUnit<string, TypedResultSet>.Train(
                "p9401-typed-many-results-" + armName,
                "intent-route-selector",
                "orchestration",
                examples,
                text => text,
                answerSnapshot: snapshot,
                vectorDimensions: 64,
                k: 1,
                confidenceFloor: 0.0);
            trainClock.Stop();
            var allocationAfterTrain = GC.GetTotalAllocatedBytes(precise: true);

            // A refusal of the training stops the experiment honestly and does not turn into zeros.
            if (!trained.IsSuccess)
            {
                Console.Error.WriteLine("Обучение плеча " + armName + " не прошло: "
                    + trained.ErrorCode + " " + trained.ErrorMessage);
                return 3;
            }

            var unit = trained.Value!;
            var manifest = unit.Manifest;

            // Copy 4: the envelope of the request and the default execution flags.
            var flags = new LogicalExecutionFlags();
            var emptyMetadata = new Dictionary<string, object>();

            var answersOfArm = new List<(string ItemId, string Neighbour, double Confidence, string Answer)>();
            var armNodeCalls = 0;
            var setExact = 0;
            var hitRefs = 0;
            var returnedRefs = 0;
            var goldRefs = 0;
            var queryClock = Stopwatch.StartNew();

            foreach (var item in exam)
            {
                goldRefs += item.Gold.Length;

                var request = new LogicalUnitRequest<string>(
                    runId,
                    manifest.UnitId,
                    manifest.UnitRole,
                    manifest.DomainTag,
                    item.Text,
                    flags,
                    emptyMetadata);

                var executed = await unit.ExecuteAsync(request).ConfigureAwait(false);
                totalRetrievals++;

                // A refusal of the output is kept as a refusal and not as zero accuracy.
                if (!executed.IsSuccess)
                {
                    armRows.Add(new
                    {
                        плечо = armName,
                        вопрос = item.Id,
                        текст = item.Text,
                        исход = "отказ выдачи",
                        код = executed.ErrorCode,
                        сообщение = executed.ErrorMessage
                    });
                    continue;
                }

                var result = executed.Value!;
                var answer = result.Output;

                // The edge of the panel: an empty set must stay an array, not null.
                var explicitEmpty = answer.Refs is not null && answer.Refs.Length == 0;
                var becameNull = answer.Refs is null;

                // The delivery of every reference of the answer to the registered node.
                var journalBefore = registry.Journal.Count;
                var callsOfAnswer = registry.Deliver(answer);
                armNodeCalls += callsOfAnswer;
                totalNodeCalls += callsOfAnswer;

                // The match of the set as a whole and of the references separately.
                var exact = SameSet(answer, item.Gold);
                if (exact) setExact++;
                var goldKeys = Keys(item.Gold);
                var answerKeys = Keys(answer.Refs ?? Array.Empty<OutputRef>());
                var hits = answerKeys.Count(key => goldKeys.Contains(key));
                hitRefs += hits;
                returnedRefs += answerKeys.Length;

                var neighbour = result.EvidenceIds.Length > 0 ? result.EvidenceIds[0] : "нет";
                answersOfArm.Add((item.Id, neighbour, result.Confidence, Describe(answer)));

                armRows.Add(new
                {
                    плечо = armName,
                    смысл_плеча = armMeaning,
                    вопрос = item.Id,
                    текст = item.Text,
                    был_в_обучении = item.SeenInTraining,
                    эталон = Describe(new TypedResultSet(item.Gold)),
                    фактический_ответ = Describe(answer),
                    мощность_эталона = item.Gold.Length,
                    мощность_ответа = answer.Refs?.Length ?? -1,
                    типы_ответа = (answer.Refs ?? Array.Empty<OutputRef>()).Select(r => r.Kind).ToArray(),
                    набор_совпал_целиком = exact,
                    попавших_ссылок = hits,
                    лишних_ссылок = answerKeys.Length - hits,
                    пропущенных_ссылок = goldKeys.Length - hits,
                    пустой_набор_остался_явно_пустым = explicitEmpty,
                    пустой_набор_превратился_в_null = becameNull,
                    выбранный_сосед = neighbour,
                    уверенность = result.Confidence,
                    предупреждения = result.Warnings,
                    предметные_метки_ответа = result.DomainTags,
                    ссылок_на_доказательства = result.EvidenceIds.Length,
                    фактически_вызванных_узлов = callsOfAnswer,
                    журнал_этого_ответа = registry.Journal.Skip(journalBefore).ToArray(),
                    маршрут_ответа = item.SeenInTraining
                        ? "точный возврат выученной строки, а не обобщение"
                        : "ближайший сосед на вопросе, которого в обучении не было"
                });
            }

            queryClock.Stop();
            var allocationAfterQueries = GC.GetTotalAllocatedBytes(precise: true);

            // An over-budget repeat of the fifth question: the proof that
            // the memory does not change between readings.
            var repeatRequest = new LogicalUnitRequest<string>(
                runId,
                manifest.UnitId,
                manifest.UnitRole,
                manifest.DomainTag,
                exam[4].Text,
                flags,
                emptyMetadata);
            var repeated = await unit.ExecuteAsync(repeatRequest).ConfigureAwait(false);
            totalRetrievals++;
            extraRetrievals++;
            var repeatCalls = 0;
            if (repeated.IsSuccess)
            {
                repeatCalls = registry.Deliver(repeated.Value!.Output);
                armNodeCalls += repeatCalls;
                totalNodeCalls += repeatCalls;
            }

            var first = answersOfArm.FirstOrDefault(row => row.ItemId == exam[4].Id);
            repeatRows.Add(new
            {
                плечо = armName,
                вопрос = exam[4].Id,
                первый_ответ = first.Answer ?? "нет",
                повторный_ответ = repeated.IsSuccess ? Describe(repeated.Value!.Output) : "отказ",
                первая_уверенность = first.Confidence,
                повторная_уверенность = repeated.IsSuccess ? repeated.Value!.Confidence : -1,
                первый_сосед = first.Neighbour ?? "нет",
                повторный_сосед = repeated.IsSuccess && repeated.Value!.EvidenceIds.Length > 0
                    ? repeated.Value!.EvidenceIds[0]
                    : "нет",
                совпало_полностью = repeated.IsSuccess
                    && string.Equals(first.Answer, Describe(repeated.Value!.Output), StringComparison.Ordinal)
                    && Math.Abs(first.Confidence - repeated.Value!.Confidence) < 1e-12,
                фактически_вызванных_узлов = repeatCalls
            });

            perArmAnswers[armName] = answersOfArm;

            // The outcomes of the arm in an explicit record: further on they are read without dynamic access.
            armStats.Add(new ArmStats(
                armName,
                setExact,
                hitRefs,
                goldRefs,
                returnedRefs,
                goldRefs == 0 ? 0.0 : Math.Round((double)hitRefs / goldRefs, 4),
                returnedRefs == 0 ? 0.0 : Math.Round((double)hitRefs / returnedRefs, 4),
                armNodeCalls));

            armSummaries.Add(new
            {
                плечо = armName,
                смысл_плеча = armMeaning,
                опись_обученной_модели = new
                {
                    единица = manifest.UnitId,
                    роль = manifest.UnitRole,
                    тема_обучения = manifest.DomainTag,
                    уроков = manifest.TrainingExampleCount,
                    ширина_вектора = manifest.VectorDimensions,
                    соседей = manifest.K,
                    порог_уверенности = manifest.ConfidenceFloor,
                    словарь_кусочков_слов = manifest.TokenizerKind,
                    указатель_соседей = manifest.VectorIndexKind,
                    составные_части = manifest.IngredientIds
                },
                наборов_совпало_целиком = setExact,
                всего_вопросов = exam.Length,
                попавших_ссылок = hitRefs,
                эталонных_ссылок = goldRefs,
                выданных_ссылок = returnedRefs,
                полнота_по_ссылкам = goldRefs == 0 ? 0.0 : Math.Round((double)hitRefs / goldRefs, 4),
                точность_по_ссылкам = returnedRefs == 0 ? 0.0 : Math.Round((double)hitRefs / returnedRefs, 4),
                фактически_вызванных_узлов_всего = armNodeCalls,
                лишних_выходов_без_узла = registry.Unregistered.Count,
                время_обучения_мс = Math.Round(trainClock.Elapsed.TotalMilliseconds, 3),
                время_обучения_по_описи_мс = Math.Round(manifest.TrainingTimeMs, 3),
                выделено_байт_на_обучение = allocationAfterTrain - allocationBefore,
                выделено_байт_по_описи_обучения = manifest.ManagedAllocationBytes,
                время_пяти_вопросов_мс = Math.Round(queryClock.Elapsed.TotalMilliseconds, 3),
                выделено_байт_на_пять_вопросов = allocationAfterQueries - allocationAfterTrain,
                журнал_узлов_целиком = registry.Journal
            });
        }

        // ── Is the neighbour search frozen ──────────────────────────────────
        // The pairs "chosen neighbour, confidence" are compared for every question.
        var retrievalRows = new List<object>();
        var retrievalIdentical = true;
        foreach (var item in exam)
        {
            var a = perArmAnswers["A"].FirstOrDefault(row => row.ItemId == item.Id);
            var b = perArmAnswers["B"].FirstOrDefault(row => row.ItemId == item.Id);
            var same = string.Equals(a.Neighbour, b.Neighbour, StringComparison.Ordinal)
                && Math.Abs(a.Confidence - b.Confidence) < 1e-12;
            if (!same) retrievalIdentical = false;
            retrievalRows.Add(new
            {
                вопрос = item.Id,
                сосед_в_плече_A = a.Neighbour ?? "нет",
                сосед_в_плече_B = b.Neighbour ?? "нет",
                уверенность_в_плече_A = a.Confidence,
                уверенность_в_плече_B = b.Confidence,
                совпало = same
            });
        }

        // ── The threshold of degeneration and the trivial rule ──────────────
        var constants = new (string Name, OutputRef[] Value)[]
        {
            ("всегда оба умения", new[] { review, test }),
            ("всегда только review", new[] { review }),
            ("всегда только test", new[] { test }),
            ("всегда пустой набор", Array.Empty<OutputRef>())
        };

        var constantRows = constants
            .Select(constant => new
            {
                постоянный_ответ = constant.Name,
                совпало_наборов = exam.Count(item => SameSet(new TypedResultSet(constant.Value), item.Gold)),
                из_вопросов = exam.Length
            })
            .ToArray();

        var degeneracyCeiling = constantRows.Max(row => row.совпало_наборов);

        var trivialRows = exam
            .Select(item =>
            {
                var answer = TrivialKeywordRule.Answer(item.Text);
                return new
                {
                    вопрос = item.Id,
                    текст = item.Text,
                    ответ_тривиального_правила = Describe(answer),
                    эталон = Describe(new TypedResultSet(item.Gold)),
                    набор_совпал_целиком = SameSet(answer, item.Gold)
                };
            })
            .ToArray();

        var trivialExact = trivialRows.Count(row => row.набор_совпал_целиком);

        // ── Writing the observations ────────────────────────────────────────
        var armA = armStats.Single(stats => string.Equals(stats.Arm, "A", StringComparison.Ordinal));
        var armB = armStats.Single(stats => string.Equals(stats.Arm, "B", StringComparison.Ordinal));
        totalClock.Stop();
        var peak = Process.GetCurrentProcess().PeakWorkingSet64;

        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            прогон = runId,
            что_это = "состояние до регистрации обученной единицы в хозяине опыта",
            почему_не_пустая_единица = "пустое обучение запрещено продуктовым договором (KnnLogicalUnit.cs строка 179, код TRAINING_EXAMPLES_REQUIRED); поддельную пустую единицу карточка запрещает",
            холодных_наблюдений = coldRows.Length,
            совпало_наборов_холодно = 0,
            холодные_наблюдения = coldRows,
            сверхбюджетная_проверка_политики_по_умолчанию = defaultPolicyRow,
            двойник_словаря_кусочков_слов = new
            {
                зачем = "объяснить выбор соседа на переставленном вопросе и доказать, что разбор текста в токены ничего не обучает",
                это_состояние_единицы = false,
                учебный_текст = trainingText,
                заказанный_объём_словаря = 320,
                фактический_объём_словаря = replicaVocabSize,
                отпечаток_до_разборов = replicaShaBeforeReads,
                отпечаток_после_девяти_разборов = replicaShaAfterReads,
                отпечатки_совпали = string.Equals(replicaShaBeforeReads, replicaShaAfterReads, StringComparison.Ordinal),
                разборы = tokenRows
            }
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            прогон = runId,
            построчные_наблюдения_плеч = armRows,
            сверхбюджетные_повторы = repeatRows,
            сверка_поиска_соседа = retrievalRows,
            поиск_соседа_совпал_во_всех_вопросах = retrievalIdentical,
            постоянные_ответы_порог_вырождения = constantRows,
            тривиальное_правило_по_строкам = trivialRows
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            прогон = runId,
            итоги_плеч = armSummaries
        });

        WriteJson(Path.Combine(resultRoot, "metrics.json"), new
        {
            прогон = runId,
            паспорт = "P94-PRIMARY-01",
            подслучай = "много→много по мощности набора (в карточке P94.1)",
            профиль_проверки = new
            {
                выбранный = "D07 «Выбор намерения и маршрута»",
                предметная_тема = "оркестрация",
                кто_назначил = "исполнитель опыта; действующий блок паспорта профиль не назначает"
            },
            заголовок_вывода = "измерено сохранение мощности типизированного набора результатов от памяти урока до вызова узлов при неизменном поиске соседа",
            что_это_поле_не_значит = "это не доказательство выученной способности различать запросы: тривиальное правило из двух ключевых слов даёт тот же счёт на этой панели",
            точность = new
            {
                холодно_наборов_из_5 = 0,
                плечо_A_наборов_из_5 = armA.SetExact,
                плечо_B_наборов_из_5 = armB.SetExact,
                порог_вырождения_наборов_из_5 = degeneracyCeiling,
                порог_вырождения_чем_достигается = "постоянный ответ «всегда оба умения»",
                тривиальное_правило_наборов_из_5 = trivialExact,
                тривиальное_правило_какое = "есть слово review → ссылка review; есть слово test → ссылка test"
            },
            ссылки = new
            {
                плечо_A_полнота = armA.Recall,
                плечо_A_точность = armA.Precision,
                плечо_B_полнота = armB.Recall,
                плечо_B_точность = armB.Precision
            },
            вызовы_узлов = new
            {
                плечо_A = armA.NodeCalls,
                плечо_B = armB.NodeCalls,
                всего = totalNodeCalls,
                потолок_карточки = 16
            },
            обучение = new
            {
                настоящих_тренировок = 2,
                уроков_на_тренировку = lessons.Length,
                приёмов_уроков_всего = 2 * lessons.Length,
                что_именно_обучается = "словарь кусочков слов на учебном тексте (KnnLogicalUnit.cs строка 252) и память соседей (строки 255-282)",
                нейронных_обновлений = 0,
                почему_ноль = "у этой единицы нет весов модели, LoRA и оптимизатора; обучается дискретная память",
                разбор_текста_в_токены_обучает = false,
                чем_доказано = "отпечаток состояния словаря-двойника до и после девяти разборов совпал"
            },
            заморожено = new
            {
                что = "поиск соседа: словарь кусочков слов, указатель соседей, выбранный сосед и уверенность",
                совпало_во_всех_вопросах = retrievalIdentical,
                чем_доказано = "попарное сравнение «выбранный сосед, уверенность» по каждому из пяти вопросов между плечами",
                оговорка = "источник случайности указателя соседей общий и неинициализированный (HnswIndex.cs строка 41), поэтому уровни узлов в плечах заведомо разные; совпадение ответов доказано измерением, а не устройством"
            },
            бюджет = new
            {
                назначено_уроков = 4,
                назначено_холодных_наблюдений = 5,
                назначено_настоящих_обращений = 10,
                фактических_обращений_всего = totalRetrievals,
                сверхбюджетных_обращений = extraRetrievals,
                сверхбюджетные_группы = new[]
                {
                    "1 проверка отказа политики владения по умолчанию (обращений к памяти нет)",
                    "2 повтора пятого вопроса (по одному на плечо) для доказательства неизменности памяти",
                    "9 разборов текста двойником словаря (это не обращения к памяти)",
                    "5 вычислений тривиального правила и 4 постоянных ответа (местный расчёт, обращений к памяти нет)"
                },
                замечание_о_бюджетной_строке = "бюджетная строка паспорта снова не предусматривает операций под его собственные обязательные контроли: доказательство неизменности памяти и проверка политики владения требуют обращений, которых в 10 назначенных нет"
            },
            слои_и_уровни = new
            {
                слоёв_модели_всего = "не применимо: у этой единицы нет нейронных слоёв",
                обучаемых_слоёв = "не применимо по той же причине",
                разрешённый_уровень_иерархии_обучения = "ILogicalUnit<TInput,TOutput>",
                исполненная_глубина = "один уровень: единица вызвана напрямую, без потока и без распорядителя",
                внутренние_детали_не_уровни = "словарь кусочков слов, указатель соседей, политика владения ответом и переходник хранения названы внутренними деталями, а не архитектурными уровнями"
            },
            стоимость = new
            {
                всего_секунд_в_программе = Math.Round(totalClock.Elapsed.TotalSeconds, 3),
                пик_рабочего_набора_процесса_байт = peak,
                причинность = "порядок сборки и общий источник случайности указателя соседей влияют на граф; причина разницы во времени между плечами не установлена"
            },
            защита_от_пустого_прогона = new
            {
                холодно_совпало = 0,
                после_обучения_совпало_в_плече_B = armB.SetExact,
                это_не_ноль_в_ноль = true
            }
        });

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            прогон = runId,
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            hypothesis_status = retrievalIdentical && armB.SetExact > armA.SetExact
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            независимая_проверка = "не выполнялась"
        });

        // A human summary into the output stream of the run.
        Console.WriteLine("Девяносто четвёртый опыт: сохранение мощности типизированного набора результатов.");
        Console.WriteLine("Холодно до обучения: 0 наборов из 5 (обученной единицы в хозяине нет).");
        Console.WriteLine("Плечо A, хранит только первую ссылку: " + armA.SetExact + " наборов из 5.");
        Console.WriteLine("Плечо B, хранит весь набор: " + armB.SetExact + " наборов из 5.");
        Console.WriteLine("Порог вырождения панели: " + degeneracyCeiling + " из 5 (постоянный ответ «всегда оба умения»).");
        Console.WriteLine("Тривиальное правило по двум ключевым словам: " + trivialExact + " из 5 — столько же, сколько плечо B.");
        Console.WriteLine("Поиск соседа совпал во всех вопросах: " + (retrievalIdentical ? "да" : "НЕТ"));
        Console.WriteLine("Отпечаток словаря-двойника до и после разборов совпал: "
            + (string.Equals(replicaShaBeforeReads, replicaShaAfterReads, StringComparison.Ordinal) ? "да" : "НЕТ"));
        Console.WriteLine("Фактический объём выученного словаря кусочков слов: " + replicaVocabSize + " при заказанных 320.");
        Console.WriteLine("Вызовов узлов всего: " + totalNodeCalls + " при потолке 16.");
        Console.WriteLine("Обращений к памяти: " + totalRetrievals + " (назначено 10, сверх бюджета " + extraRetrievals + ").");

        return 0;
    }

    // The keys of the set for the comparison: the identifier and the type together.
    private static string[] Keys(OutputRef[] refs)
    {
        return refs
            .Select(reference => reference.OutputId + "|" + reference.Kind)
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToArray();
    }

    // The match of the set as a whole: both the identifiers and the types, regardless of the order.
    private static bool SameSet(TypedResultSet answer, OutputRef[] gold)
    {
        var left = Keys(answer.Refs ?? Array.Empty<OutputRef>());
        var right = Keys(gold);
        return left.SequenceEqual(right, StringComparer.Ordinal);
    }

    // A human description of the set for the report and the journals.
    private static string Describe(TypedResultSet value)
    {
        var refs = value.Refs ?? Array.Empty<OutputRef>();
        if (refs.Length == 0)
            return "пустой набор";

        return string.Join(", ", refs.Select(reference => reference.OutputId + ":" + reference.Kind));
    }

    // Writing the observations with a line feed without a carriage return.
    private static void WriteJson(string path, object value)
    {
        var text = JsonSerializer.Serialize(value, JsonOptions);
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        File.WriteAllText(path, normalized + "\n", new UTF8Encoding(false));
    }
}
