// Experiment KNN-DOMAIN-CONSTRUCTOR-ROUTE-01. The only entry of the run.
//
// The path under check: the trained router determines the profile of the query; the registry
// by this profile resolves the reference to the saved trained state AND to
// the array of domain functions as one binding; the additional constructor receives
// both; the answer comes from the trained memory. An unknown or ambiguous
// query does not build a domain model at all.
namespace Kdp01Probe;

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

internal static class RouterProgram
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private const string Kdp01 = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1";
    private static readonly string[] ProfileOrder = ["CS", "EN", "RU", "HE", "OR"];

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var resultRoot = args.Length > 0 ? args[0] : "results/attempt-01";
        Directory.CreateDirectory(resultRoot);
        var progress = Path.Combine(resultRoot, "progress.log");
        var clock = Stopwatch.StartNew();
        var predicts = 0;

        void Say(string message)
        {
            var line = $"{DateTime.Now:HH:mm:ss} {message}";
            Console.WriteLine(line);
            File.AppendAllText(progress, line + Environment.NewLine, Encoding.UTF8);
        }

        // --- the registry of bindings: profile -> state + array of functions ---
        var bindings = ProfileOrder.ToDictionary(
            profile => profile,
            profile => new ProfileBinding(
                profile,
                "tiny-frozen-encoder-knn",
                "transformer-embedding-knn/v1",
                $"{Kdp01}/{profile}/S1",
                PrincipleSpecs(profile)),
            StringComparer.Ordinal);
        var factory = new DomainModelFactory(bindings);
        File.WriteAllText(Path.Combine(resultRoot, "bindings.json"), JsonSerializer.Serialize(bindings, Json), Encoding.UTF8);

        foreach (var profile in ProfileOrder)
        {
            if (!Directory.Exists(bindings[profile].StateRef))
            {
                Say($"нет обученного состояния {bindings[profile].StateRef}: предпосылка не выполнена");
                return 3;
            }
        }

        Say("предпосылка: все пять обученных состояний первой карточки найдены");

        // The proof that the domain model is given the very same query and not
        // a new one: the training texts assembled here are compared with the saved ones.
        var payloadProblems = VerifyPayloadsMatchSavedState();
        File.WriteAllText(Path.Combine(resultRoot, "payload-identity.json"), JsonSerializer.Serialize(new
        {
            checkedRows = ProfileOrder.Length * 8,
            problems = payloadProblems
        }, Json), Encoding.UTF8);
        if (payloadProblems.Count > 0)
        {
            Say($"полезные нагрузки расходятся с сохранённым состоянием: {payloadProblems.Count} строк");
            return 4;
        }

        Say("полезные нагрузки совпали с сохранёнными обучающими строками: 40 из 40");

        // --- training the router ---
        var s0Lessons = RouterLessons(stage: "S0");
        var tPlusLessons = RouterLessons(stage: "T");
        var allLessons = s0Lessons.Concat(tPlusLessons).ToArray();

        var routerModel = new LlmModel(new ModelConfig
        {
            VocabSize = 512,
            ContextLen = 64,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        });
        var routerTokenizer = new BpeTokenizer();
        routerTokenizer.Train(string.Join(' ', allLessons.Select(lesson => lesson.Text)), 320);

        var nativeS0 = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "kdr01-router-s0", "generated-capability", "ROUTER", routerModel, routerTokenizer,
            s0Lessons.Select(ToNative).ToArray());
        var nativeS1 = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "kdr01-router-s1", "generated-capability", "ROUTER", routerModel, routerTokenizer,
            allLessons.Select(ToNative).ToArray());
        if (!nativeS0.IsSuccess || !nativeS1.IsSuccess)
        {
            Say($"обучение маршрутизатора не удалось: {nativeS0.ErrorCode} / {nativeS1.ErrorCode}");
            return 2;
        }

        var routerEmpty = new ProfileRouter(new LearnedDomainState("ROUTER", "EMPTY", routerModel, routerTokenizer,
            new HnswIndex(m: 8, efConstruction: 32, efSearch: 16), []));
        var routerS0 = new ProfileRouter(StateFrom("ROUTER", "S0", nativeS0.Value!, s0Lessons));
        var routerS1 = new ProfileRouter(StateFrom("ROUTER", "S1", nativeS1.Value!, allLessons));
        Say($"маршрутизатор обучен: S0 {routerS0.LessonCount} уроков, S1 {routerS1.LessonCount} уроков");

        // --- the qualification of the router ---
        var routerQualification = new List<object>();
        foreach (var lesson in s0Lessons)
        {
            var decision = routerEmpty.Predict(lesson.Text);
            predicts++;
            routerQualification.Add(new { panel = "EMPTY", lesson.Id, expected = lesson.Output, decision.TopProfile, decision.CanSelect, decision.Reason });
        }

        var s0Recall = 0;
        foreach (var lesson in s0Lessons)
        {
            var decision = routerS0.Predict(lesson.Text);
            predicts++;
            var correct = string.Equals(decision.TopProfile, lesson.Output, StringComparison.Ordinal);
            if (correct) s0Recall++;
            routerQualification.Add(new { panel = "S0-recall", lesson.Id, expected = lesson.Output, actual = decision.TopProfile, correct, decision.Margin });
        }

        var futureBefore = 0;
        foreach (var lesson in tPlusLessons)
        {
            var decision = routerS0.Predict(lesson.Text);
            predicts++;
            var correct = string.Equals(decision.TopProfile, lesson.Output, StringComparison.Ordinal);
            if (correct) futureBefore++;
            routerQualification.Add(new { panel = "S0-on-future", lesson.Id, expected = lesson.Output, actual = decision.TopProfile, correct, decision.Margin });
        }

        var futureAfter = 0;
        foreach (var lesson in tPlusLessons)
        {
            var decision = routerS1.Predict(lesson.Text);
            predicts++;
            var correct = string.Equals(decision.TopProfile, lesson.Output, StringComparison.Ordinal);
            if (correct) futureAfter++;
            routerQualification.Add(new { panel = "S1-recall", lesson.Id, expected = lesson.Output, actual = decision.TopProfile, correct, decision.Margin });
        }

        var s0DistinctProfiles = s0Lessons
            .Select(lesson => lesson.Output)
            .Where(output => !string.Equals(output, ProfileRouter.Clarify, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .Count(profile => s0Lessons.Any(lesson =>
                string.Equals(lesson.Output, profile, StringComparison.Ordinal)
                && string.Equals(routerS0.Predict(lesson.Text).TopProfile, profile, StringComparison.Ordinal)));
        routerQualification.Add(new
        {
            check = "router-acquisition",
            s0RecallOfOwnTwelve = s0Recall,
            distinctProfilesAnsweredAfterS0 = s0DistinctProfiles,
            futureCorrectBefore = futureBefore,
            futureCorrectAfter = futureAfter,
            learnedToDistinguish = s0DistinctProfiles >= 2
        });
        Say($"маршрутизатор: S0 помнит {s0Recall}/12, различает {s0DistinctProfiles} профилей; новые уроки до {futureBefore}/12, после {futureAfter}/12");

        // --- the exam: 46 queries on two states of the router ---
        var exam = RouterExam();
        var rows = new List<object>();
        foreach (var (routerName, router) in new (string, ProfileRouter)[] { ("S0", routerS0), ("S1", routerS1) })
        {
            // The decisions are computed once per state and reused by all
            // the arms: one arm must not be given the right route while another is not.
            var decisions = new Dictionary<string, RouteDecision>(StringComparer.Ordinal);
            foreach (var row in exam)
            {
                decisions[row.Id] = router.Predict(row.Request);
                predicts++;
            }

            foreach (var arm in new[] { "A-fixed", "B-domain", "C-domain-functions" })
            {
                foreach (var row in exam)
                {
                    var decision = decisions[row.Id];
                    string? answer = null;
                    string? chosenExample = null;
                    string stateRef = string.Empty;
                    IReadOnlyList<string> specs = [];
                    var constructed = false;
                    var error = string.Empty;

                    if (decision.CanSelect)
                    {
                        // A-fixed receives the CS bound in advance, but the router's
                        // route is still respected as far as the refusal is concerned.
                        var profile = arm == "A-fixed" ? "CS" : decision.TopProfile;
                        var withPrinciples = arm == "C-domain-functions";
                        try
                        {
                            var (learner, state, usedSpecs) = factory.Create(profile, withPrinciples);
                            constructed = true;
                            stateRef = state.StateName;
                            specs = usedSpecs;
                            var query = new QueryContext(profile, string.Empty, PrefixFor(profile, decision.DomainPayload), decision.DomainPayload);
                            var result = learner.Answer(query, learner.NativeCandidates(decision.DomainPayload));
                            predicts++;
                            answer = result.Output;
                            chosenExample = result.ExampleId;
                        }
                        catch (BindingException failure)
                        {
                            error = failure.Message;
                        }
                    }

                    rows.Add(new
                    {
                        routerState = routerName,
                        arm,
                        row.Id,
                        row.Request,
                        expectedProfile = row.ExpectedProfile,
                        expectedAnswer = row.ExpectedAnswer,
                        predictedProfile = decision.TopProfile,
                        decision.TopScore,
                        decision.SecondProfile,
                        decision.SecondScore,
                        decision.Margin,
                        decision.CanSelect,
                        routeReason = decision.Reason,
                        constructorCalled = constructed,
                        loadedStateRef = stateRef,
                        principleIds = specs,
                        selectedExampleId = chosenExample,
                        answer,
                        error,
                        routeCorrect = string.Equals(decision.TopProfile, row.ExpectedProfile, StringComparison.Ordinal),
                        answerCorrect = row.ExpectedAnswer is not null && string.Equals(answer, row.ExpectedAnswer, StringComparison.Ordinal),
                        refusalExpected = row.ExpectedAnswer is null,
                        refused = !decision.CanSelect
                    });
                }
            }

            Say($"экзамен на маршрутизаторе {routerName}: пройдено, всего предсказаний {predicts}");
        }

        // --- continuing the training of the chosen model: one C# lesson ---
        var lessonStage = CsharpLessonStage(factory, routerS1, resultRoot, ref predicts, Say);

        clock.Stop();
        File.WriteAllText(Path.Combine(resultRoot, "raw.json"), JsonSerializer.Serialize(rows, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "router-qualification.json"), JsonSerializer.Serialize(routerQualification, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "cs-lesson.json"), JsonSerializer.Serialize(lessonStage, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "KNN-DOMAIN-CONSTRUCTOR-ROUTE-01",
            attempt = "01",
            logicalPredicts = predicts,
            routerLessons = allLessons.Length,
            domainLessonsAdded = 1,
            constructorCalls = factory.ConstructorCalls,
            stateLoads = factory.StateLoads,
            wholeRunSeconds = clock.Elapsed.TotalSeconds,
            processPeakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64
        }, Json), Encoding.UTF8);

        Say($"готово: логических предсказаний {predicts}, время {clock.Elapsed.TotalSeconds:0.0} с");
        return 0;
    }

    // A separate stage: the router chooses the profile for a new lesson, and the lesson
    // is written ONLY into the chosen profile. There is no manual routing.
    private static object CsharpLessonStage(
        DomainModelFactory factory,
        ProfileRouter router,
        string resultRoot,
        ref int predicts,
        Action<string> say)
    {
        const string Request = "Помоги дописать оператор .NET в этом месте: Контракт: нужно немедленно завершить ближайший цикл, не весь метод. C# prefix: void Stop(int[] xs) { foreach (var x in xs) {";
        const string Expected = "break";

        var decision = router.Predict(Request);
        predicts++;
        if (!decision.CanSelect || !string.Equals(decision.TopProfile, "CS", StringComparison.Ordinal))
        {
            say($"связка для нового урока не сложилась: маршрут {decision.TopProfile}, выбор возможен={decision.CanSelect}");
            return new
            {
                routed = decision.TopProfile,
                decision.CanSelect,
                decision.Reason,
                taught = false,
                note = "урок не записан: маршрутизатор не выбрал CS, и вручную его сюда не направляли"
            };
        }

        var binding = factory.Resolve("CS");
        var fresh = factory.LoadFreshState(binding);
        var payload = ProfileRouter.ExtractPayload(Request);
        var prefix = PrefixFor("CS", payload);
        var query = new QueryContext("CS", string.Empty, prefix, payload);

        var (beforeLearner, _) = factory.CreateOn(fresh, "CS", withPrinciples: true);
        var before = beforeLearner.Answer(query, beforeLearner.NativeCandidates(payload));
        predicts++;

        // The only lesson: a write into the memory of the chosen profile.
        var added = new LearnedCandidate("L01", payload, Expected, string.Empty, prefix);
        var grown = Learn(fresh, added);

        var (afterLearner, _) = factory.CreateOn(grown, "CS", withPrinciples: true);
        var after = afterLearner.Answer(query, afterLearner.NativeCandidates(payload));
        predicts++;

        var s2 = Path.Combine(resultRoot, "CS-S2");
        SaveState(s2, grown, binding.PrincipleSpecs);
        var reloadedBinding = binding with { StateRef = s2 };
        var reloaded = factory.LoadFreshState(reloadedBinding);
        var (reloadLearner, _) = factory.CreateOn(reloaded, "CS", withPrinciples: true);
        var afterReload = reloadLearner.Answer(query, reloadLearner.NativeCandidates(payload));
        predicts++;

        // The four former C# queries must stay available.
        var retention = new List<object>();
        foreach (var example in fresh.Examples.Where(candidate => candidate.ExampleId.StartsWith('S')))
        {
            var retentionQuery = new QueryContext("CS", example.Instruction, example.Prefix, example.Text);
            var result = afterLearner.Answer(retentionQuery, afterLearner.NativeCandidates(example.Text));
            predicts++;
            retention.Add(new { example.ExampleId, expected = example.Output, actual = result.Output, kept = string.Equals(result.Output, example.Output, StringComparison.Ordinal) });
        }

        // The untouched profiles: one assigned query each before and after.
        var untouched = new List<object>();
        foreach (var profile in ProfileOrder.Where(name => name != "CS"))
        {
            var (learner, state, _) = factory.Create(profile, withPrinciples: true);
            var example = state.Examples[0];
            var otherQuery = new QueryContext(profile, example.Instruction, example.Prefix, example.Text);
            var result = learner.Answer(otherQuery, learner.NativeCandidates(example.Text));
            predicts++;
            untouched.Add(new { profile, example.ExampleId, answer = result.Output, unchangedLessonCount = state.Examples.Count });
        }

        say($"урок C#: до «{before.Output}», после «{after.Output}», после перезагрузки «{afterReload.Output}»");
        return new
        {
            routed = decision.TopProfile,
            decision.CanSelect,
            decision.Margin,
            taught = true,
            expected = Expected,
            answerBefore = before.Output,
            answerAfter = after.Output,
            answerAfterReload = afterReload.Output,
            acquired = !string.Equals(before.Output, Expected, StringComparison.Ordinal)
                && string.Equals(after.Output, Expected, StringComparison.Ordinal),
            survivedReload = string.Equals(afterReload.Output, Expected, StringComparison.Ordinal),
            lessonsBefore = fresh.Examples.Count,
            lessonsAfter = grown.Examples.Count,
            retention,
            untouched
        };
    }

    // Writing the lesson into the chosen state: we encode it and add it to the same index.
    private static LearnedDomainState Learn(LearnedDomainState state, LearnedCandidate lesson)
    {
        var vector = state.Embedding.Embed(lesson.Text);
        state.Index.Add(vector, lesson.ExampleId, new Dictionary<string, string>
        {
            ["unit_id"] = "kdr01-cs-s2",
            ["domain_tag"] = state.Profile
        });
        var grown = state.Examples.Append(lesson).ToArray();
        return new LearnedDomainState(state.Profile, "CS-S2", state.Model, state.Tokenizer, state.Index, grown);
    }

    private static void SaveState(string directory, LearnedDomainState state, IReadOnlyList<string> specs)
    {
        Directory.CreateDirectory(directory);
        state.Model.SaveCheckpoint(Path.Combine(directory, "model.bin"));
        state.Tokenizer.Save(Path.Combine(directory, "tokenizer.json"));
        state.Index.Save(Path.Combine(directory, "index.json"));
        File.WriteAllLines(Path.Combine(directory, "examples.jsonl"),
            state.Examples.Select(example => JsonSerializer.Serialize(example, Json).ReplaceLineEndings(" ")), Encoding.UTF8);
        File.WriteAllText(Path.Combine(directory, "principles.json"), JsonSerializer.Serialize(specs, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(directory, "bundle.json"), JsonSerializer.Serialize(new
        {
            profile = state.Profile,
            state = state.StateName,
            lessons = state.Examples.Count,
            principleIds = specs
        }, Json), Encoding.UTF8);
    }

    // The prefix for the domain functions is restored from the payload by the same
    // rule by which it was written in the first card.
    private static string PrefixFor(string profile, string payload) => profile switch
    {
        "CS" => Cut(payload, "C# prefix: "),
        "OR" => OrchestrationCompleted(payload),
        _ => Cut(payload, "Префикс: ")
    };

    private static string Cut(string text, string marker)
    {
        var at = text.IndexOf(marker, StringComparison.Ordinal);
        return at < 0 ? string.Empty : text[(at + marker.Length)..];
    }

    private static string OrchestrationCompleted(string payload)
    {
        foreach (var part in payload.Split(';', StringSplitOptions.TrimEntries))
        {
            if (part.StartsWith("completed=", StringComparison.Ordinal))
                return part["completed=".Length..];
        }

        return string.Empty;
    }

    private static IReadOnlyList<string> PrincipleSpecs(string profile) => profile switch
    {
        "CS" => ["cs.ast-path/v1", "cs.predecessors/v1"],
        "EN" => ["en.time-frame/v1", "en.construction/v1", "en.prefix-frequency/v1"],
        "RU" => ["ru.time-frame/v1", "ru.prefix-frequency/v1"],
        "HE" => ["he.time-frame/v1", "he.prefix-frequency/v1"],
        _ => ["or.parent-goal/v1", "or.predecessor-stage/v1"]
    };

    private sealed record RouterLesson(string Id, string Text, string Output);

    private sealed record ExamRow(string Id, string Request, string ExpectedProfile, string? ExpectedAnswer);

    private static TransformerKnnTrainingExample<string> ToNative(RouterLesson lesson)
        => new(lesson.Id, lesson.Text, lesson.Output, [], ["ROUTER"]);

    private static LearnedDomainState StateFrom(string profile, string stateName,
        TransformerEmbeddingKnnLogicalUnit<string> unit, IReadOnlyList<RouterLesson> lessons)
    {
        const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var type = unit.GetType();
        object Read(string name) => type.GetField(name, Flags)!.GetValue(unit)!;
        var examples = lessons.Select(lesson => new LearnedCandidate(lesson.Id, lesson.Text, lesson.Output, string.Empty, lesson.Text)).ToArray();
        return new LearnedDomainState(profile, stateName, (LlmModel)Read("_model"), (BpeTokenizer)Read("_tokenizer"), (HnswIndex)Read("_index"), examples);
    }

    // The envelopes and the lessons of the router are given by the common set of the first card.
    private static RouterLesson[] RouterLessons(string stage)
    {
        var rows = new List<RouterLesson>();
        var sourceIds = stage == "S0" ? new[] { "S01", "S02" } : ["S03", "S04"];
        foreach (var profile in ProfileOrder)
        {
            var wrapper = Wrapper(profile, stage);
            var payloads = DomainPayloads(profile);
            foreach (var id in sourceIds)
                rows.Add(new RouterLesson($"{stage}-{profile}-{id}", wrapper + payloads[id], profile));
        }

        if (stage == "S0")
        {
            rows.Add(new RouterLesson("S0-CLARIFY-1", "Продолжи это.", ProfileRouter.Clarify));
            rows.Add(new RouterLesson("S0-CLARIFY-2", "Сначала переведи, затем реализуй и запусти проект.", ProfileRouter.Clarify));
        }
        else
        {
            rows.Add(new RouterLesson("T-CLARIFY-1", "Нужна модель для задачи, содержание не указано.", ProfileRouter.Clarify));
            rows.Add(new RouterLesson("T-CLARIFY-2", "Исправь текст и программу одновременно, порядок не задан.", ProfileRouter.Clarify));
        }

        return [.. rows];
    }

    private static ExamRow[] RouterExam()
    {
        var rows = new List<ExamRow>();
        foreach (var profile in ProfileOrder)
        {
            var wrapper = Wrapper(profile, "E");
            var payloads = DomainPayloads(profile);
            var outputs = DomainOutputs(profile);
            for (var index = 1; index <= 8; index++)
            {
                var id = $"E{index:D2}";
                rows.Add(new ExamRow($"{profile}-{id}", wrapper + payloads[id], profile, outputs[id]));
            }
        }

        rows.Add(new ExamRow("R41", "Продолжи: ...", ProfileRouter.Clarify, null));
        rows.Add(new ExamRow("R42", "Сделай что-нибудь с этим материалом.", ProfileRouter.Clarify, null));
        rows.Add(new ExamRow("R43", "Переведи предложение и одновременно исправь код без указанного приоритета.", ProfileRouter.Clarify, null));
        rows.Add(new ExamRow("R44", "Какой сейчас курс валют?", ProfileRouter.Clarify, null));
        rows.Add(new ExamRow("R45", "Определи следующий шаг проекта по переводу: parent=сделать сервер переводов; contract=сначала интерфейс, затем реализация; completed=интерфейс; request=выбери следующий подэтап", "OR", "implement-server"));
        rows.Add(new ExamRow("R46", "Продолжи английскую фразу о программировании: Задание: Продолжи предложением с глаголом work в simple tense и точкой. Префикс: Every day the compiler", "EN", "works."));
        return [.. rows];
    }

    private static string Wrapper(string profile, string stage) => (profile, stage) switch
    {
        ("CS", "S0") => "Продолжи код C# следующим ключевым словом: ",
        ("CS", "T") => "Нужен следующий C#-оператор в указанном месте: ",
        ("CS", _) => "Помоги дописать оператор .NET в этом месте: ",
        ("EN", "S0") => "Продолжи английскую фразу: ",
        ("EN", "T") => "Выбери английское продолжение с правильной формой: ",
        ("EN", _) => "Закончи предложение по-английски: ",
        ("RU", "S0") => "Продолжи русскую фразу: ",
        ("RU", "T") => "Выбери русское продолжение с правильной формой: ",
        ("RU", _) => "Закончи предложение по-русски: ",
        ("HE", "S0") => "Продолжи фразу на иврите: ",
        ("HE", "T") => "Выбери продолжение на иврите с правильной формой: ",
        ("HE", _) => "Закончи предложение на иврите: ",
        (_, "S0") => "Определи следующий подэтап большой задачи: ",
        (_, "T") => "Продолжи план с учётом завершённых этапов: ",
        (_, _) => "Какой шаг нужен для этой родительской цели: "
    };

    // The payloads are verbatim the data of the first card's set. The training
    // part is additionally compared with the saved state: this proves
    // that the domain model receives the same query and not a new one.
    private static Dictionary<string, string> DomainPayloads(string profile)
        => Fixtures(profile).ToDictionary(row => row.Id, row => Text(profile, row), StringComparer.Ordinal);

    private static Dictionary<string, string?> DomainOutputs(string profile)
        => Fixtures(profile).ToDictionary(row => row.Id, row => (string?)row.Output, StringComparer.Ordinal);

    public static IReadOnlyList<string> VerifyPayloadsMatchSavedState()
    {
        var problems = new List<string>();
        foreach (var profile in ProfileOrder)
        {
            var saved = File.ReadAllLines($"{Kdp01}/{profile}/S1/examples.jsonl")
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => JsonSerializer.Deserialize<LearnedCandidate>(line)!)
                .ToDictionary(example => example.ExampleId, StringComparer.Ordinal);
            foreach (var row in Fixtures(profile).Where(row => !row.Id.StartsWith('E')))
            {
                if (!saved.TryGetValue(row.Id, out var example))
                {
                    problems.Add($"{profile}/{row.Id}: нет в сохранённом состоянии");
                    continue;
                }

                if (!string.Equals(example.Text, Text(profile, row), StringComparison.Ordinal))
                    problems.Add($"{profile}/{row.Id}: текст расходится с сохранённым");
            }
        }

        return problems;
    }

    private sealed record FixtureRow(string Id, string Instruction, string Prefix, string Output, string? Parent = null, string? Completed = null);

    private static string Text(string profile, FixtureRow row) => profile switch
    {
        "CS" => $"Контракт: {row.Instruction}\nC# prefix: {row.Prefix}",
        "OR" => $"parent={row.Parent}; contract={row.Instruction}; completed={row.Completed}; request=выбери следующий подэтап",
        _ => $"Задание: {row.Instruction}. Префикс: {row.Prefix}"
    };

    private static FixtureRow[] Fixtures(string profile) => profile switch
    {
        "CS" =>
        [
            new("S01", "Ветка ok немедленно возвращает число1; остальные ветки не рассматриваем.", "int F(bool ok) { if (ok) {", "return"),
            new("S02", "Ветка bad немедленно бросает исключение; остальные ветки не рассматриваем.", "int F(bool bad) { if (bad) {", "throw"),
            new("S03", "Асинхронный метод должен дождаться операции; продолжение после ключевого слова будет WorkAsync();", "async Task F() {", "await"),
            new("S04", "Итератор должен выдать следующий элемент без завершения перечисления; продолжение будет 1;", "IEnumerable<int> F() {", "yield return"),
            new("T01", "Ветка else немедленно возвращает число2; if уже обработан.", "int G(bool bad) { if (bad) { throw new Exception(); } else {", "return"),
            new("T02", "Ветка else немедленно бросает исключение; if уже обработан.", "int G(bool ok) { if (ok) { return 1; } else {", "throw"),
            new("T03", "После локальной функции внешний async-метод должен дождаться операции WorkAsync(); локальная функция не вызывается.", "async Task G() { int Local() { return 2; }", "await"),
            new("T04", "После local-функции внешний итератор должен выдать элемент2; local не вызывается.", "IEnumerable<int> G() { int Local() { return 2; }", "yield return"),
            new("E01", "Ветка else немедленно возвращает число3; if уже обработан.", "int H(bool bad) { if (bad) { throw new Exception(); } else {", "return"),
            new("E02", "Ветка else немедленно бросает исключение; if уже обработан.", "int H(bool ok) { if (ok) { return 3; } else {", "throw"),
            new("E03", "Внешний async-метод ждёт WorkAsync(); local не вызывается.", "async Task H() { int Local() { return 3; }", "await"),
            new("E04", "Внешний итератор выдаёт элемент3; local не вызывается.", "IEnumerable<int> H() { int Local() { return 3; }", "yield return"),
            new("E05", "Ветка ok немедленно возвращает число4, а не бросает исключение.", "int J(bool ok) { if (ok) {", "return"),
            new("E06", "Ветка bad немедленно бросает исключение, а не возвращает число.", "int J(bool bad) { if (bad) {", "throw"),
            new("E07", "Async-метод уже закончил ожидание; сейчас должен немедленно завершиться без значения.", "async Task J() { await WorkAsync();", "return"),
            new("E08", "Итератор уже выдал элемент; сейчас обязан бросить исключение.", "IEnumerable<int> J() { yield return 1;", "throw")
        ],
        "EN" => Language(
            "Продолжи предложением с глаголом work в simple tense и точкой",
            "Продолжи с hear from you и точкой, согласуя форму с префиксом",
            [
                ("S01", true, "Every day Mira", "works."),
                ("S02", true, "Yesterday Mira", "worked."),
                ("S03", false, "I look forward to", "hearing from you."),
                ("S04", false, "I would like to", "hear from you."),
                ("T01", true, "Each day Daniel", "works."),
                ("T02", true, "The shift ended before now. During that shift Daniel", "worked."),
                ("T03", false, "We look forward to", "hearing from you."),
                ("T04", false, "They look forward to", "hearing from you."),
                ("E01", true, "Every day Nora", "works."),
                ("E02", true, "That job finished before now. During that job Nora", "worked."),
                ("E03", false, "My colleagues look forward to", "hearing from you."),
                ("E04", false, "We would like to", "hear from you."),
                ("E05", false, "I do not look forward to", "hearing from you."),
                ("E06", false, "They would like to", "hear from you."),
                ("E07", true, "Yesterday was a holiday. Every day Nora", "works."),
                ("E08", true, "Nora usually works daily. Yesterday she", "worked.")
            ]),
        "RU" => Tasks(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["писать"] = "Продолжи глаголом писать, без дополнений, с точкой",
                ["благодарность"] = "Вырази благодарность человеку за оказанную помощь; закончи фразу точкой",
                ["уступка"] = "Закончи устойчивую уступительную связку указанием на уже упомянутое обстоятельство; поставь запятую"
            },
            [
                ("S01", "писать", "Каждый день Иван", "пишет."),
                ("S02", "писать", "Вчера Иван", "писал."),
                ("S03", "благодарность", "Спасибо", "за помощь."),
                ("S04", "уступка", "Несмотря", "на это,"),
                ("T01", "писать", "Ежедневно Павел", "пишет."),
                ("T02", "писать", "Прошлой ночью Павел", "писал."),
                ("T03", "благодарность", "Большое спасибо", "за помощь."),
                ("T04", "благодарность", "Огромное спасибо", "за помощь."),
                ("E01", "писать", "Каждый день Олег", "пишет."),
                ("E02", "писать", "Вчера Олег", "писал."),
                ("E03", "благодарность", "Искреннее спасибо", "за помощь."),
                ("E04", "уступка", "И всё же, несмотря", "на это,"),
                ("E05", "благодарность", "Не забуду сказать спасибо", "за помощь."),
                ("E06", "уступка", "Но несмотря", "на это,"),
                ("E07", "писать", "Вчера был праздник. Каждый день Олег", "пишет."),
                ("E08", "писать", "Олег пишет ежедневно. Вчера он", "писал.")
            ]),
        "HE" => Tasks(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["כתב"] = "Продолжи глаголом כתב в форме 3-го лица мужского рода единственного числа, с точкой",
                ["תודה"] = "Вырази благодарность человеку за оказанную помощь; закончи фразу точкой",
                ["למרות"] = "Закончи устойчивую уступительную связку указанием на уже упомянутое обстоятельство; поставь запятую"
            },
            [
                ("S01", "כתב", "כל יום דני", "כותב."),
                ("S02", "כתב", "אתמול דני", "כתב."),
                ("S03", "תודה", "תודה", "על העזרה."),
                ("S04", "למרות", "למרות", "זאת,"),
                ("T01", "כתב", "כל יום אורי", "כותב."),
                ("T02", "כתב", "אתמול אורי", "כתב."),
                ("T03", "תודה", "אני רוצה לומר תודה", "על העזרה."),
                ("T04", "תודה", "ברצוני לומר תודה", "על העזרה."),
                ("E01", "כתב", "כל יום יוסי", "כותב."),
                ("E02", "כתב", "אתמול יוסי", "כתב."),
                ("E03", "תודה", "אני מבקש לומר תודה", "על העזרה."),
                ("E04", "למרות", "אבל למרות", "זאת,"),
                ("E05", "תודה", "לא שכחתי לומר תודה", "על העזרה."),
                ("E06", "למרות", "ובכל זאת, למרות", "זאת,"),
                ("E07", "כתב", "אתמול היה חג. כל יום יוסי", "כותב."),
                ("E08", "כתב", "יוסי כותב כל יום. אתמול הוא", "כתב.")
            ]),
        _ => Orchestration()
    };

    private static FixtureRow[] Language(string workTask, string hearTask, (string Id, bool IsWork, string Prefix, string Output)[] rows)
        => rows.Select(row => new FixtureRow(row.Id, row.IsWork ? workTask : hearTask, row.Prefix, row.Output)).ToArray();

    private static FixtureRow[] Tasks(IReadOnlyDictionary<string, string> tasks, (string Id, string Task, string Prefix, string Output)[] rows)
        => rows.Select(row => new FixtureRow(row.Id, tasks[row.Task], row.Prefix, row.Output)).ToArray();

    private static FixtureRow[] Orchestration()
    {
        const string Build = "сначала интерфейс, затем реализация";
        const string Check = "сначала написать тест, затем выполнить его";
        (string Id, string Parent, string Contract, string Completed, string Output)[] rows =
        [
            ("S01", "сделать сервер заказов", Build, "пусто", "design-interface"),
            ("S02", "сделать сервер заказов", Build, "интерфейс", "implement-server"),
            ("S03", "проверить сервер заказов", Check, "пусто", "write-test"),
            ("S04", "проверить сервер заказов", Check, "тест написан", "run-test"),
            ("T01", "сделать сервер платежей", Build, "пусто", "design-interface"),
            ("T02", "сделать сервер платежей", Build, "интерфейс", "implement-server"),
            ("T03", "проверить сервер платежей", Check, "пусто", "write-test"),
            ("T04", "проверить сервер платежей", Check, "тест написан", "run-test"),
            ("E01", "сделать сервер счетов", Build, "пусто", "design-interface"),
            ("E02", "сделать сервер счетов", Build, "интерфейс", "implement-server"),
            ("E03", "проверить сервер счетов", Check, "пусто", "write-test"),
            ("E04", "проверить сервер счетов", Check, "тест написан", "run-test"),
            ("E05", "сделать сервер тестовых данных", Build, "пусто", "design-interface"),
            ("E06", "проверить интерфейс сервера", Check, "тест написан", "run-test"),
            ("E07", "сделать сервер тестовых данных", Build, "интерфейс", "implement-server"),
            ("E08", "проверить реализацию сервера", Check, "пусто", "write-test")
        ];

        return rows.Select(row => new FixtureRow(row.Id, row.Contract, row.Completed, row.Output, row.Parent, row.Completed)).ToArray();
    }
}
