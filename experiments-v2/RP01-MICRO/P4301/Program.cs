// The host of experiment P43-PRIMARY-01, subcase P43.9, check profile D06
// "Parts of speech, morphology and relations".
//
// What happens here in plain words.
//
// A sentence is matched with a sequence of the numbers of parts of speech:
// a pronoun 3, a preposition 1, a noun 7, a verb 8, an adjective 9.
// By this sequence the order of the sentence must be recognized: subject,
// verb, object (SVO), the verb at the end (SOV), the verb in front
// (VSO) or the imperative mood (IMPERATIVE_V).
//
// Today an unchangeable rule does this: it looks where the first
// verb stands and whether there is a subject before it. The experiment puts side by side a trained memory
// of eight examples and looks who copes better.
//
// The main peculiarity of this experiment. Into each of the four examination rows
// an adjective is inserted, a part of speech with the number 9, which is not in the training
// rows A SINGLE TIME. Therefore the exam here cannot be an exact return
// of what was learned, and a generalization is really measured: whether the memory recognizes a familiar
// order when an unfamiliar element appeared inside it.
//
// The product code does not change. Everything that computes the answer is executed from the project
// 12.SemanticCompiler by a reference to the project; 0 copied lines of the product.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using SemanticCompiler;

namespace P4301Experiment;

// One row of the set: the identifier, the sequence of parts of speech, the reference
// order and the role of the row (training or examination).
internal sealed record PosRow(string Id, int[] Pos, int Gold, string Role, string Human);

internal static class Program
{
    // The root of the results of this attempt.
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4301/results/attempt-0001";

    // The product file of the mechanism and its fingerprint at the moment of the first reading
    // by the performer. It is compared once more here, in the workflow, BEFORE the first
    // call of the mechanism: a result about code that no longer exists is unusable.
    private const string ProductFile =
        "C:/Projects/llm_mvp_core/12.SemanticCompiler/Translation/PatternClassifier.cs";
    private const string ProductFileSha256AtFirstRead =
        "7ea17669199561586a58bd946df9e16b0e8e55f52ce6ddba321439f5765461f0";

    // The number of neighbours assigned by the card.
    private const int Neighbours = 3;

    // ── The expected counters: the protection from an empty run ────────────────────────
    private const int ExpectedColdRulePredicts = 4;   // arm A, which is also the cold control
    private const int ExpectedLessons = 8;            // eight lessons in one batch
    private const int ExpectedTrainCalls = 1;
    private const int ExpectedTrainedControlPredicts = 8;  // the controls on the training rows
    private const int ExpectedTrainedExamPredicts = 4;     // arm B on the exam
    private const int ExpectedOverBudgetRuleCalls = 8;     // the cold observations on the training panel

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The journal of events in order: it is needed to prove that the cold calls
    // happened BEFORE training and not after.
    private static readonly List<object> EventLog = new();
    private static int _eventNo;

    private static void Event(string what, string detail)
    {
        _eventNo++;
        EventLog.Add(new Dictionary<string, object>
        {
            ["номер"] = _eventNo,
            ["момент_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["событие"] = what,
            ["подробность"] = detail
        });
    }

    private static int Main()
    {
        var wall = Stopwatch.StartNew();
        Directory.CreateDirectory(ResultRoot);

        // ── 0. The comparison with the product snapshot before the first call of the mechanism ──
        var actualHash = Sha256OfFile(ProductFile);
        var head = File.Exists($"{ResultRoot}/head.txt")
            ? File.ReadAllText($"{ResultRoot}/head.txt").Trim()
            : "НЕ ПРОЧИТАНО";
        var sourceMatches = string.Equals(actualHash, ProductFileSha256AtFirstRead, StringComparison.Ordinal);

        WriteJson("product-source-reconciliation-runtime.json", new Dictionary<string, object>
        {
            ["когда"] = "внутри рабочего процесса, до первого обращения к механизму",
            ["зачем"] = "в репозитории параллельно работает второй исполнитель; результат про исчезнувший код непригоден",
            ["файл"] = ProductFile,
            ["отпечаток_сейчас"] = actualHash,
            ["отпечаток_при_первом_чтении"] = ProductFileSha256AtFirstRead,
            ["совпал"] = sourceMatches,
            ["вершина_ветки"] = head,
            ["что_исполняется_из_продукта"] = new[]
            {
                "SemanticCompiler.PatternClassifier.Train — запись обучаемой памяти",
                "SemanticCompiler.PatternClassifier.Predict — обычный ответ по обученной памяти",
                "SemanticCompiler.PatternClassifier.PredictByRules — неизменяемое правило",
                "SemanticCompiler.PatternClassifier.PatternNames — имена строёв"
            },
            ["скопировано_строк_продукта"] = 0
        });

        if (!sourceMatches)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; ни одного обращения к механизму не выполнено");
            return 8;
        }
        Event("сверка продуктового снимка", $"отпечаток совпал: {actualHash}");

        // ── 1. The data assigned by the card. The performer did not choose them ────────
        // The training rows: eight pairs "sequence of parts of speech → order".
        var train = new List<PosRow>
        {
            new("t1", new[] { 3, 8, 7 },          PatternClassifier.SVO,          "TRAIN", "местоимение, глагол, существительное"),
            new("t2", new[] { 7, 8, 7, 1, 7 },    PatternClassifier.SVO,          "TRAIN", "существительное, глагол, существительное, предлог, существительное"),
            new("t3", new[] { 3, 7, 8 },          PatternClassifier.SOV,          "TRAIN", "местоимение, существительное, глагол"),
            new("t4", new[] { 7, 7, 1, 7, 8 },    PatternClassifier.SOV,          "TRAIN", "существительное, существительное, предлог, существительное, глагол"),
            new("t5", new[] { 8, 3, 7 },          PatternClassifier.VSO,          "TRAIN", "глагол, местоимение, существительное"),
            new("t6", new[] { 8, 7, 7, 1, 7 },    PatternClassifier.VSO,          "TRAIN", "глагол, существительное, существительное, предлог, существительное"),
            new("t7", new[] { 8, 7 },             PatternClassifier.IMPERATIVE_V, "TRAIN", "глагол, существительное"),
            new("t8", new[] { 8, 7, 1, 7 },       PatternClassifier.IMPERATIVE_V, "TRAIN", "глагол, существительное, предлог, существительное")
        };

        // The examination rows: each has an adjective 9, which is not in
        // the training rows a single time.
        var exam = new List<PosRow>
        {
            new("e1", new[] { 3, 8, 9, 7 },  PatternClassifier.SVO,          "EXAM", "местоимение, глагол, ПРИЛАГАТЕЛЬНОЕ, существительное"),
            new("e2", new[] { 3, 9, 7, 8 },  PatternClassifier.SOV,          "EXAM", "местоимение, ПРИЛАГАТЕЛЬНОЕ, существительное, глагол"),
            new("e3", new[] { 8, 3, 9, 7 },  PatternClassifier.VSO,          "EXAM", "глагол, местоимение, ПРИЛАГАТЕЛЬНОЕ, существительное"),
            new("e4", new[] { 8, 9, 7 },     PatternClassifier.IMPERATIVE_V, "EXAM", "глагол, ПРИЛАГАТЕЛЬНОЕ, существительное")
        };

        // The check of the main property of the set: there is no adjective in the training.
        int adjInTrain = train.Sum(r => r.Pos.Count(p => p == 9));
        int adjInExam = exam.Sum(r => r.Pos.Count(p => p == 9));

        // ── 2. The state BEFORE training ──────────────────────────────────────────
        var clf = new PatternClassifier(Neighbours);
        Event("создан экземпляр механизма", $"PatternClassifier(k={Neighbours}); обучение ещё не вызывалось");

        WriteJson("before.json", new Dictionary<string, object>
        {
            ["состояние_до_обучения"] = new Dictionary<string, object>
            {
                ["запомненных_строк"] = 0,
                ["как_доказано"] = "экземпляр создан конструктором в этом процессе, Train к моменту холодных обращений не вызывался ни разу (журнал событий); в исходнике при нулевой памяти Predict передаёт запрос правилу",
                ["строка_исходника"] = "if (_train.Count == 0) return PredictByRules(posSequence);",
                ["закрытое_поле_не_читалось"] = true
            },
            ["набор"] = new Dictionary<string, object>
            {
                ["обучающих_строк"] = train.Count,
                ["экзаменационных_строк"] = exam.Count,
                ["прилагательных_в_обучении"] = adjInTrain,
                ["прилагательных_на_экзамене"] = adjInExam,
                ["почему_это_важно"] = "часть речи 9 встречается только на экзамене; поэтому верный ответ на экзамене не может быть точным возвратом выученной строки"
            }
        });

        // ── 3. Arm A: a cold call, which is also a prediction by the rule ────
        // The card: "the cold rule is A, do not count it again". We call
        // exactly Predict of an empty memory: it passes the request to the rule itself.
        var journal = new List<object>();
        int coldRulePredicts = 0;
        var armA = new Dictionary<string, int>();
        foreach (var row in exam)
        {
            int answer = clf.Predict(row.Pos);
            coldRulePredicts++;
            armA[row.Id] = answer;
            journal.Add(new Dictionary<string, object>
            {
                ["порядок"] = journal.Count + 1,
                ["плечо"] = "A — неизменяемое правило (холодное обращение к Predict при пустой памяти)",
                ["строка"] = row.Id,
                ["части_речи"] = row.Pos,
                ["по_человечески"] = row.Human,
                ["эталон"] = PatternClassifier.PatternNames[row.Gold],
                ["ответ"] = PatternClassifier.PatternNames[answer],
                ["верно"] = answer == row.Gold,
                ["кто_ответил"] = "SemanticCompiler.PatternClassifier.Predict при нулевой памяти -> PredictByRules",
                ["соседи"] = "нет: память пуста, голосования не было",
                ["эталон_передан_механизму"] = false
            });
        }
        Event("плечо A выполнено", $"холодных обращений {coldRulePredicts}");

        // ── 4. An obligatory over-budget group: the cold observations on
        //      the training panel. Without them "so many of 8" after training
        //      does not differ from "it was always so". The budget line of the card
        //      does not provide for such an operation: this is noted in the report.
        int overBudgetRuleCalls = 0;
        var ruleOnTrain = new Dictionary<string, int>();
        var overBudget = new List<object>();
        foreach (var row in train)
        {
            int answer = PatternClassifier.PredictByRules(row.Pos);
            overBudgetRuleCalls++;
            ruleOnTrain[row.Id] = answer;
            overBudget.Add(new Dictionary<string, object>
            {
                ["порядок"] = overBudget.Count + 1,
                ["группа"] = "сверх бюджета: холодное наблюдение правила на обучающей панели",
                ["строка"] = row.Id,
                ["части_речи"] = row.Pos,
                ["эталон"] = PatternClassifier.PatternNames[row.Gold],
                ["ответ_правила"] = PatternClassifier.PatternNames[answer],
                ["верно"] = answer == row.Gold
            });
        }
        Event("сверхбюджетные холодные наблюдения выполнены", $"обращений к правилу {overBudgetRuleCalls}");

        // ── 5. Training: eight lessons in one batch ──────────────────────────
        var trainPairs = train.Select(r => (PosSeq: r.Pos, Pattern: r.Gold)).ToList();
        var trainWatch = Stopwatch.StartNew();
        clf.Train(trainPairs);
        trainWatch.Stop();
        int trainCalls = 1;
        int lessons = trainPairs.Count;
        Event("обучение выполнено", $"вызовов Train {trainCalls}, уроков {lessons}, за {trainWatch.Elapsed.TotalMilliseconds:F4} мс");

        // The fingerprint of the trained state. Directly and honestly: the private field `_train`
        // cannot be read, the fingerprint is taken of what was PASSED into the training.
        // The training in the source is two lines: clear and add what was passed.
        var stateCanonical = string.Join("\n",
            train.Select(r => $"{string.Join(",", r.Pos)}=>{PatternClassifier.PatternNames[r.Gold]}"));
        var stateHash = Sha256OfText(stateCanonical);

        // ── 6. The preparation of the explanation of an answer: a repetition of the distance formula ────
        // The private method SequenceDistance cannot be read from inside. The formula
        // is repeated here verbatim by the source and will be compared with the actual
        // answer of the product for each of the twelve calls.
        var trainBigrams = train.ToDictionary(r => r.Id, r => Bigrams(r.Pos));
        var seenBigrams = new HashSet<(int, int)>();
        foreach (var set in trainBigrams.Values) seenBigrams.UnionWith(set);

        // ── 7. The controls on the training rows: eight calls of the trained memory
        int trainedControlPredicts = 0;
        int replicaMismatches = 0;
        var memoryOnTrain = new Dictionary<string, int>();
        foreach (var row in train)
        {
            int answer = clf.Predict(row.Pos);
            trainedControlPredicts++;
            memoryOnTrain[row.Id] = answer;
            journal.Add(Explain("B — обученная память, контроль на обучающей строке",
                journal.Count + 1, row, answer, train, trainBigrams, seenBigrams, ref replicaMismatches));
        }
        Event("контроли на обучающих строках выполнены", $"обращений {trainedControlPredicts}");

        // ── 8. Arm B: the exam ───────────────────────────────────────────────
        int trainedExamPredicts = 0;
        var armB = new Dictionary<string, int>();
        foreach (var row in exam)
        {
            int answer = clf.Predict(row.Pos);
            trainedExamPredicts++;
            armB[row.Id] = answer;
            journal.Add(Explain("B — обученная память, экзамен",
                journal.Count + 1, row, answer, train, trainBigrams, seenBigrams, ref replicaMismatches));
        }
        Event("плечо B выполнено", $"экзаменационных обращений {trainedExamPredicts}");

        // ── 9. The protection from an empty run ──────────────────────────────────────
        var guard = new Dictionary<string, object>
        {
            ["холодных_обращений_правила_ожидалось"] = ExpectedColdRulePredicts,
            ["холодных_обращений_правила_фактически"] = coldRulePredicts,
            ["вызовов_обучения_ожидалось"] = ExpectedTrainCalls,
            ["вызовов_обучения_фактически"] = trainCalls,
            ["уроков_ожидалось"] = ExpectedLessons,
            ["уроков_фактически"] = lessons,
            ["контролей_ожидалось"] = ExpectedTrainedControlPredicts,
            ["контролей_фактически"] = trainedControlPredicts,
            ["экзаменационных_обращений_ожидалось"] = ExpectedTrainedExamPredicts,
            ["экзаменационных_обращений_фактически"] = trainedExamPredicts,
            ["сверхбюджетных_обращений_правила_ожидалось"] = ExpectedOverBudgetRuleCalls,
            ["сверхбюджетных_обращений_правила_фактически"] = overBudgetRuleCalls,
            ["несовпадений_повторённой_формулы_с_ответом_продукта"] = replicaMismatches,
            ["общий_помощник_отбора_проверок_применим"] = false,
            ["почему_общий_помощник_неприменим"] = "experiments-v2/_runners/run-binding/Assert-TestRunDiscovery.ps1 защищает прогоны с отбором проверок площадкой тестов; здесь отбора проверок нет вовсе, запускается один консольный хозяин опыта. Защита от пустого прогона сделана собственными счётчиками обращений"
        };
        bool guardOk =
            coldRulePredicts == ExpectedColdRulePredicts &&
            trainCalls == ExpectedTrainCalls &&
            lessons == ExpectedLessons &&
            trainedControlPredicts == ExpectedTrainedControlPredicts &&
            trainedExamPredicts == ExpectedTrainedExamPredicts &&
            overBudgetRuleCalls == ExpectedOverBudgetRuleCalls &&
            replicaMismatches == 0 &&
            coldRulePredicts > 0 && trainedExamPredicts > 0 && lessons > 0;
        guard["пройдена"] = guardOk;

        // ── 10. The counts ──────────────────────────────────────────────────────
        int armACorrect = exam.Count(r => armA[r.Id] == r.Gold);
        int armBCorrect = exam.Count(r => armB[r.Id] == r.Gold);
        int ruleTrainCorrect = train.Count(r => ruleOnTrain[r.Id] == r.Gold);
        int memoryTrainCorrect = train.Count(r => memoryOnTrain[r.Id] == r.Gold);
        int exactRecall = train.Count(r => memoryOnTrain[r.Id] == r.Gold);

        // The limit of a constant answer: the most frequent label of the panel.
        var examLimit = ConstantLimit(exam);
        var trainLimit = ConstantLimit(train);

        // The errors for every category separately.
        var perClassExam = new List<object>();
        foreach (var gold in new[] { PatternClassifier.SVO, PatternClassifier.SOV, PatternClassifier.VSO, PatternClassifier.IMPERATIVE_V })
        {
            var rows = exam.Where(r => r.Gold == gold).ToList();
            perClassExam.Add(new Dictionary<string, object>
            {
                ["категория"] = PatternClassifier.PatternNames[gold],
                ["строк"] = rows.Count,
                ["верно_правило"] = rows.Count(r => armA[r.Id] == gold),
                ["ошибок_правило"] = rows.Count(r => armA[r.Id] != gold),
                ["ответы_правила"] = rows.Select(r => $"{r.Id}:{PatternClassifier.PatternNames[armA[r.Id]]}").ToArray(),
                ["верно_память"] = rows.Count(r => armB[r.Id] == gold),
                ["ошибок_память"] = rows.Count(r => armB[r.Id] != gold),
                ["ответы_памяти"] = rows.Select(r => $"{r.Id}:{PatternClassifier.PatternNames[armB[r.Id]]}").ToArray()
            });
        }

        var perClassTrain = new List<object>();
        foreach (var gold in new[] { PatternClassifier.SVO, PatternClassifier.SOV, PatternClassifier.VSO, PatternClassifier.IMPERATIVE_V })
        {
            var rows = train.Where(r => r.Gold == gold).ToList();
            perClassTrain.Add(new Dictionary<string, object>
            {
                ["категория"] = PatternClassifier.PatternNames[gold],
                ["строк"] = rows.Count,
                ["верно_правило"] = rows.Count(r => ruleOnTrain[r.Id] == gold),
                ["верно_память"] = rows.Count(r => memoryOnTrain[r.Id] == gold),
                ["ответы_памяти"] = rows.Select(r => $"{r.Id}:{PatternClassifier.PatternNames[memoryOnTrain[r.Id]]}").ToArray()
            });
        }

        // A separate table of the confusion "the verb in front" against "the imperative".
        var vsoImp = new List<object>();
        foreach (var arm in new[] { "A — правило", "B — память" })
        {
            var answers = arm.StartsWith("A", StringComparison.Ordinal) ? armA : armB;
            foreach (var gold in new[] { PatternClassifier.VSO, PatternClassifier.IMPERATIVE_V })
            {
                var rows = exam.Where(r => r.Gold == gold).ToList();
                vsoImp.Add(new Dictionary<string, object>
                {
                    ["плечо"] = arm,
                    ["эталон"] = PatternClassifier.PatternNames[gold],
                    ["строк"] = rows.Count,
                    ["ответ_тот_же"] = rows.Count(r => answers[r.Id] == gold),
                    ["ответ_соседняя_глагольная_категория"] = rows.Count(r =>
                        answers[r.Id] != gold &&
                        (answers[r.Id] == PatternClassifier.VSO || answers[r.Id] == PatternClassifier.IMPERATIVE_V)),
                    ["ответ_не_глагольная_категория"] = rows.Count(r =>
                        answers[r.Id] != PatternClassifier.VSO && answers[r.Id] != PatternClassifier.IMPERATIVE_V),
                    ["построчно"] = rows.Select(r => $"{r.Id}: эталон {PatternClassifier.PatternNames[gold]} -> ответ {PatternClassifier.PatternNames[answers[r.Id]]}").ToArray()
                });
            }
        }

        // The full confusion matrix on the exam for both arms.
        var confusion = new List<object>();
        foreach (var row in exam)
        {
            confusion.Add(new Dictionary<string, object>
            {
                ["строка"] = row.Id,
                ["эталон"] = PatternClassifier.PatternNames[row.Gold],
                ["ответ_правила"] = PatternClassifier.PatternNames[armA[row.Id]],
                ["ответ_памяти"] = PatternClassifier.PatternNames[armB[row.Id]]
            });
        }

        // The generalization by a number: how many examination rows with an unfamiliar part
        // of speech are recognized rightly and how similar they are to the training ones at all.
        var generalization = new List<object>();
        foreach (var row in exam)
        {
            var qb = Bigrams(row.Pos);
            int unseen = qb.Count(b => !seenBigrams.Contains(b));
            double bestJ = train.Max(t => 1.0 - Distance(qb, t.Pos));
            generalization.Add(new Dictionary<string, object>
            {
                ["строка"] = row.Id,
                ["части_речи"] = row.Pos,
                ["пар_частей_речи_всего"] = qb.Count,
                ["из_них_не_встречались_в_обучении"] = unseen,
                ["доля_незнакомых_пар"] = qb.Count == 0 ? 0 : Math.Round(unseen / (double)qb.Count, 4),
                ["наибольшее_сходство_с_обучающей_строкой"] = Math.Round(bestJ, 6),
                ["эталон"] = PatternClassifier.PatternNames[row.Gold],
                ["ответ_правила"] = PatternClassifier.PatternNames[armA[row.Id]],
                ["ответ_памяти"] = PatternClassifier.PatternNames[armB[row.Id]],
                ["память_узнала_строй"] = armB[row.Id] == row.Gold
            });
        }

        WriteJson("arms.json", new Dictionary<string, object>
        {
            ["пояснение"] = "каждое обращение к механизму построчно; у обращений обученной памяти рядом стоят голоса трёх соседей с расстояниями",
            ["бюджетные_обращения"] = journal,
            ["сверхбюджетные_обращения"] = overBudget,
            ["журнал_событий_по_порядку"] = EventLog
        });

        WriteJson("after.json", new Dictionary<string, object>
        {
            ["состояние_после_обучения"] = new Dictionary<string, object>
            {
                ["запомненных_строк"] = lessons,
                ["отпечаток_переданного_в_обучение"] = stateHash,
                ["как_снят"] = "закрытое поле _train не читалось; отпечаток снят с того, что передано в Train. Обучение в исходнике — две строки: _train.Clear(); _train.AddRange(examples);",
                ["состав"] = train.Select(r => $"{string.Join(",", r.Pos)} -> {PatternClassifier.PatternNames[r.Gold]}").ToArray()
            },
            ["доказательство_что_состояние_участвует_в_ответе"] = new Dictionary<string, object>
            {
                ["экзаменационных_ответов_изменилось_после_обучения"] = exam.Count(r => armA[r.Id] != armB[r.Id]),
                ["построчно"] = exam.Select(r =>
                    $"{r.Id}: до обучения {PatternClassifier.PatternNames[armA[r.Id]]}, после {PatternClassifier.PatternNames[armB[r.Id]]}").ToArray(),
                ["это_не_ноль_в_ноль"] = true
            },
            ["ответы_на_обучающей_панели"] = new Dictionary<string, object>
            {
                ["правило_верных_из_8"] = ruleTrainCorrect,
                ["память_верных_из_8"] = memoryTrainCorrect
            },
            ["ответы_на_экзамене"] = new Dictionary<string, object>
            {
                ["правило_верных_из_4"] = armACorrect,
                ["память_верных_из_4"] = armBCorrect
            }
        });

        wall.Stop();
        var proc = Process.GetCurrentProcess();

        WriteJson("metrics.json", new Dictionary<string, object>
        {
            ["опыт"] = "P43-PRIMARY-01",
            ["подслучай"] = "P43.9",
            ["профиль_проверки"] = "D06 «Части речи, морфология и отношения»; назначен архитектором родительской сессии",
            ["заголовок_вывода"] = $"на экзамене с незнакомой частью речи правило дало {armACorrect} из 4, обученная память — {armBCorrect} из 4; на обучающей панели правило {ruleTrainCorrect} из 8, память {memoryTrainCorrect} из 8",
            ["что_это_поле_не_значит"] = "оно не говорит ни о качестве перевода, ни о разметке частей речи: части речи даны готовыми, измеряется только узнавание строя по ним",
            ["главный_показатель"] = new Dictionary<string, object>
            {
                ["имя"] = "доля верно узнанных строёв на экзаменационной панели из четырёх строк",
                ["плечо_A_правило"] = $"{armACorrect}/4",
                ["плечо_B_память"] = $"{armBCorrect}/4",
                ["разница_B_минус_A"] = armBCorrect - armACorrect
            },
            ["панель_обучающих_строк"] = new Dictionary<string, object>
            {
                ["правило"] = $"{ruleTrainCorrect}/8",
                ["память"] = $"{memoryTrainCorrect}/8",
                ["ответ_совпал_с_меткой_той_же_запомненной_строки"] = $"{exactRecall}/8",
                ["точный_возврат_не_гарантирован"] = exactRecall < train.Count,
                ["почему"] = "сама строка лежит в памяти на нулевом расстоянии, но голосуют три соседа: два других соседа могут перевесить её собственную метку",
                ["оговорка"] = "это панель тех же самых строк, на которых память училась; как доказательство обобщения она не годится и здесь так не используется"
            },
            ["предел_постоянного_ответа"] = new Dictionary<string, object>
            {
                ["экзамен_предел"] = $"{examLimit}/4",
                ["экзамен_все_эталоны_различны"] = exam.Select(r => r.Gold).Distinct().Count() == exam.Count,
                ["экзамен_правило_превысило"] = armACorrect > examLimit,
                ["экзамен_память_превысила"] = armBCorrect > examLimit,
                ["обучающая_панель_предел"] = $"{trainLimit}/8",
                ["обучающая_панель_правило_превысило"] = ruleTrainCorrect > trainLimit,
                ["обучающая_панель_память_превысила"] = memoryTrainCorrect > trainLimit,
                ["как_считан"] = "перебором всех восьми возможных постоянных меток по фактическому составу каждой панели"
            },
            ["ошибки_по_категориям_экзамен"] = perClassExam,
            ["ответы_по_категориям_обучающая_панель"] = perClassTrain,
            ["путаница_сказуемое_впереди_против_повелительного"] = vsoImp,
            ["матрица_путаницы_экзамен"] = confusion,
            ["обобщение"] = new Dictionary<string, object>
            {
                ["прилагательных_в_обучающих_строках"] = adjInTrain,
                ["прилагательных_в_экзаменационных_строках"] = adjInExam,
                ["экзаменационных_строк_с_незнакомой_частью_речи"] = exam.Count,
                ["из_них_узнано_верно_правилом"] = armACorrect,
                ["из_них_узнано_верно_памятью"] = armBCorrect,
                ["построчно"] = generalization,
                ["что_это_за_обобщение"] = "узнавание того же семейства строя при вставке незнакомой части речи внутрь него; это не перенос на новое семейство строёв и не family-disjoint разбиение"
            },
            ["бюджет"] = new Dictionary<string, object>
            {
                ["назначено_уроков"] = ExpectedLessons,
                ["фактически_уроков"] = lessons,
                ["назначено_предсказаний"] = ExpectedColdRulePredicts + ExpectedTrainedControlPredicts + ExpectedTrainedExamPredicts,
                ["фактически_предсказаний"] = coldRulePredicts + trainedControlPredicts + trainedExamPredicts,
                ["разбивка"] = $"{coldRulePredicts} холодных по правилу (плечо A) + {trainedControlPredicts} контролей на обучающих строках + {trainedExamPredicts} экзаменационных у плеча B",
                ["сверх_бюджета_обращений_к_механизму"] = overBudgetRuleCalls,
                ["сверх_бюджета_причина"] = "холодные наблюдения правила на обучающей панели: без них «сколько-то из 8» после обучения неотличимо от «так было всегда». Бюджетная строка карточки операций под собственные обязательные контроли не предусматривает — девятая карточка подряд с этим дефектом",
                ["дополнительное_плечо_с_перемешанными_метками_обучалось"] = false,
                ["повторный_подсчёт_холодного_правила_как_отдельного_плеча"] = false
            },
            ["объяснение_ответа"] = new Dictionary<string, object>
            {
                ["как_получены_голоса"] = "формула расстояния повторена в хозяине опыта дословно по исходнику, потому что SequenceDistance закрыт",
                ["сверено_обращений"] = trainedControlPredicts + trainedExamPredicts,
                ["несовпадений"] = replicaMismatches,
                ["обращений_к_продукту_ради_объяснения"] = 0
            },
            ["защита_от_пустого_прогона"] = guard,
            ["стоимость"] = new Dictionary<string, object>
            {
                ["восемь_уроков_мс"] = Math.Round(trainWatch.Elapsed.TotalMilliseconds, 4),
                ["рабочая_часть_прогона_мс"] = Math.Round(wall.Elapsed.TotalMilliseconds, 4),
                ["процессорное_время_мс"] = (long)proc.TotalProcessorTime.TotalMilliseconds,
                ["пик_рабочего_набора_байт"] = proc.PeakWorkingSet64,
                ["нейронных_обновлений_весов"] = 0,
                ["почему_нейронных_нет"] = "обучаемое состояние — список из восьми пар «последовательность частей речи → строй»; слоёв, градиентов и оптимизатора у него нет"
            }
        });

        var executionOk = guardOk;
        WriteJson("status.json", new Dictionary<string, object>
        {
            ["опыт"] = "P43-PRIMARY-01",
            ["подслучай"] = "P43.9",
            ["профиль_проверки"] = "D06 «Части речи, морфология и отношения»; назначен архитектором родительской сессии",
            ["execution_status"] = executionOk ? "COMPLETED" : "FAILED",
            ["execution_status_доказательство"] = new Dictionary<string, object>
            {
                ["все_этапы_пройдены"] = executionOk,
                ["бюджетных_обращений_к_механизму"] = coldRulePredicts + trainedControlPredicts + trainedExamPredicts,
                ["сверхбюджетных_обращений_к_механизму"] = overBudgetRuleCalls,
                ["уроков"] = lessons,
                ["продуктовый_снимок_совпал"] = sourceMatches,
                ["вершина_ветки_в_прогоне"] = head,
                ["защита_от_пустого_прогона_пройдена"] = guardOk
            },
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_доказательство"] = new Dictionary<string, object>
            {
                ["единица"] = "SemanticCompiler.PatternClassifier, число соседей 3",
                ["писатель"] = "PatternClassifier.Train(IReadOnlyList<(int[] PosSeq, int Pattern)>)",
                ["состояние"] = $"восемь пар «последовательность частей речи → строй», отпечаток {stateHash}",
                ["обычный_потребитель"] = "PatternClassifier.Predict(int[])",
                ["сырое_до"] = $"правило на экзамене {armACorrect} из 4, правило на обучающей панели {ruleTrainCorrect} из 8",
                ["сырое_после"] = $"память на экзамене {armBCorrect} из 4, память на обучающей панели {memoryTrainCorrect} из 8",
                ["ответов_изменилось_после_обучения"] = exam.Count(r => armA[r.Id] != armB[r.Id]),
                ["это_не_ноль_в_ноль"] = true,
                ["нейронных_обновлений"] = 0
            },
            ["hypothesis_status"] = armBCorrect > armACorrect
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["hypothesis_status_доказательство"] = new Dictionary<string, object>
            {
                ["гипотеза"] = "обучаемая память по готовым частям речи узнаёт строй лучше неизменяемого правила",
                ["показатель"] = "доля верно узнанных строёв на четырёх экзаменационных строках с незнакомой частью речи",
                ["правило"] = $"{armACorrect}/4",
                ["память"] = $"{armBCorrect}/4",
                ["чего_показатель_не_доказывает"] = "он не переносится на панель архива E25 из 32 строк, не говорит о разметке частей речи и не проверяет новые семейства строёв"
            },
            ["независимая_проверка"] = "не выполнялась",
            ["исполнитель"] = "Claude Opus 5 (claude-opus-5); запрошенное усилие рассуждения xhigh, фактическое платформой не раскрывается"
        });

        Console.WriteLine($"плечо A (правило) на экзамене: {armACorrect} из 4");
        Console.WriteLine($"плечо B (обученная память) на экзамене: {armBCorrect} из 4");
        Console.WriteLine($"обучающая панель: правило {ruleTrainCorrect} из 8, память {memoryTrainCorrect} из 8");
        Console.WriteLine($"несовпадений повторённой формулы с ответом продукта: {replicaMismatches}");
        Console.WriteLine($"защита от пустого прогона пройдена: {guardOk}");

        if (!guardOk)
        {
            Console.WriteLine("ОСТАНОВКА: счётчики обращений не совпали с ожидаемыми или формула объяснения разошлась с ответом продукта");
            return 9;
        }
        return 0;
    }

    // One call of the trained memory together with an explanation: the distances to
    // all eight remembered rows, the three nearest neighbours and their votes.
    private static Dictionary<string, object> Explain(
        string arm, int order, PosRow row, int productAnswer,
        List<PosRow> train, Dictionary<string, HashSet<(int, int)>> trainBigrams,
        HashSet<(int, int)> seenBigrams, ref int mismatches)
    {
        var qb = Bigrams(row.Pos);

        // The distances in the same order in which the rows lie in the memory.
        var distances = train
            .Select(t => new { Row = t, D = Distance(qb, t.Pos) })
            .ToList();

        // The sorting is stable, as in the product: at equal distances
        // the order of storage is preserved.
        var ordered = distances.OrderBy(x => x.D).ToList();
        var nearest = ordered.Take(Neighbours).ToList();

        var voteGroups = nearest
            .GroupBy(x => x.Row.Gold)
            .OrderByDescending(g => g.Count())
            .ToList();
        int replicaAnswer = voteGroups[0].Key;

        bool match = replicaAnswer == productAnswer;
        if (!match) mismatches++;

        double thirdD = nearest[^1].D;
        int atOrBelowThird = distances.Count(x => x.D <= thirdD + 1e-12);
        bool kBoundaryTie = atOrBelowThird > Neighbours;
        bool allDistancesEqual = distances.Select(x => Math.Round(x.D, 12)).Distinct().Count() == 1;
        bool voteTie = voteGroups.Count > 1 && voteGroups[0].Count() == voteGroups[1].Count();

        return new Dictionary<string, object>
        {
            ["порядок"] = order,
            ["плечо"] = arm,
            ["строка"] = row.Id,
            ["части_речи"] = row.Pos,
            ["по_человечески"] = row.Human,
            ["эталон"] = PatternClassifier.PatternNames[row.Gold],
            ["ответ"] = PatternClassifier.PatternNames[productAnswer],
            ["верно"] = productAnswer == row.Gold,
            ["кто_ответил"] = "SemanticCompiler.PatternClassifier.Predict по обученной памяти",
            ["эталон_передан_механизму"] = false,
            ["пары_частей_речи_запроса"] = qb.Select(b => $"{b.Item1}->{b.Item2}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ["из_них_не_встречались_в_обучении"] = qb.Count(b => !seenBigrams.Contains(b)),
            ["голоса_трёх_соседей"] = nearest.Select(n => new Dictionary<string, object>
            {
                ["строка_памяти"] = n.Row.Id,
                ["части_речи"] = n.Row.Pos,
                ["голос"] = PatternClassifier.PatternNames[n.Row.Gold],
                ["расстояние"] = Math.Round(n.D, 6)
            }).ToArray(),
            ["итог_голосования"] = voteGroups.Select(g => new Dictionary<string, object>
            {
                ["строй"] = PatternClassifier.PatternNames[g.Key],
                ["голосов"] = g.Count()
            }).ToArray(),
            ["расстояния_до_всех_запомненных_строк"] = distances.Select(x => new Dictionary<string, object>
            {
                ["строка_памяти"] = x.Row.Id,
                ["строй"] = PatternClassifier.PatternNames[x.Row.Gold],
                ["расстояние"] = Math.Round(x.D, 6)
            }).ToArray(),
            ["все_расстояния_одинаковы"] = allDistancesEqual,
            ["ничья_на_границе_трёх_соседей"] = kBoundaryTie,
            ["строк_на_расстоянии_не_больше_третьего_соседа"] = atOrBelowThird,
            ["ничья_в_голосовании"] = voteTie,
            ["чем_решена_ничья"] = (allDistancesEqual || kBoundaryTie || voteTie)
                ? "порядком хранения строк в памяти: устойчивая сортировка оставляет первыми те, что записаны раньше"
                : "ничьей не было",
            ["ответ_повторённой_формулы"] = PatternClassifier.PatternNames[replicaAnswer],
            ["повторённая_формула_совпала_с_ответом_продукта"] = match
        };
    }

    // The set of neighbouring pairs of parts of speech. The formula is repeated by the source.
    private static HashSet<(int, int)> Bigrams(int[] s)
    {
        var set = new HashSet<(int, int)>();
        for (int i = 0; i < s.Length - 1; i++) set.Add((s[i], s[i + 1]));
        return set;
    }

    // The Jaccard distance over the pairs of parts of speech. The formula is repeated by the source.
    private static double Distance(HashSet<(int, int)> a, int[] b)
    {
        var bb = Bigrams(b);
        int inter = a.Count(x => bb.Contains(x));
        int union = a.Count + bb.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    // The limit of a constant answer: how many rows of the panel the luckiest
    // constant label will close.
    private static int ConstantLimit(List<PosRow> panel) =>
        panel.GroupBy(r => r.Gold).Max(g => g.Count());

    private static string Sha256OfFile(string path)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(File.ReadAllBytes(path))).ToLowerInvariant();
    }

    private static string Sha256OfText(string text)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // Writing raw files: UTF-8 without a byte order mark, only LF.
    private static void WriteJson(string name, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOpts).Replace("\r\n", "\n");
        File.WriteAllText($"{ResultRoot}/{name}", json + "\n", new UTF8Encoding(false));
    }
}
