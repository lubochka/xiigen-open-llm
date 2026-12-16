// Experiment KNN-DOMAIN-PRINCIPLES-01. The only entry of the run.
//
// What it does: for each of the five profiles it creates a frozen encoder,
// trains the KNN memory of project 18 on four lessons (S0), then on eight (S1),
// and answers one and the same exam of eight queries with all the assigned
// arms. Arm A is an empty array of functions, that is, the former ranking.
// The other arms add the assigned domain functions.
//
// The answer is always taken from the trained memory. A function does not write the answer: it only
// changes the score of a candidate already found.
namespace Kdp01Probe;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

// One row of the set in the form in which the card gave it.
internal sealed record FixtureRow(string Id, string Instruction, string Prefix, string Output, string? Parent = null, string? Completed = null);

internal static class Program
{
    private const string Profiles = "CS,EN,RU,HE,OR";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var resultRoot = args.Length > 0 ? args[0] : "results/attempt-01";
        Directory.CreateDirectory(resultRoot);
        var progress = Path.Combine(resultRoot, "progress.log");
        var started = Stopwatch.StartNew();

        void Say(string message)
        {
            var line = $"{DateTime.Now:HH:mm:ss} {message}";
            Console.WriteLine(line);
            File.AppendAllText(progress, line + Environment.NewLine, Encoding.UTF8);
        }

        var answers = 0;
        var raw = new List<object>();
        var qualification = new List<object>();
        var nativeComparison = new List<object>();
        var restoreComparison = new List<object>();
        var apiChecks = new List<object>();

        foreach (var profile in Profiles.Split(','))
        {
            Say($"профиль {profile}: подготовка");
            var rows = Fixtures(profile);
            var train = rows.Where(row => row.Id.StartsWith('S') || row.Id.StartsWith('T')).ToArray();
            var exam = rows.Where(row => row.Id.StartsWith('E')).ToArray();
            var s0Rows = train.Where(row => row.Id.StartsWith('S')).ToArray();
            var tPlusRows = train.Where(row => row.Id.StartsWith('T')).ToArray();

            // The frozen encoder is created once per profile and serves
            // both states: the same weights are read in all the arms.
            var model = new LlmModel(new ModelConfig
            {
                VocabSize = 512,
                ContextLen = 64,
                HiddenDim = 16,
                NumLayers = 1,
                NumHeads = 4,
                NumKvHeads = 2,
                FfnHiddenDim = 32
            });
            var tokenizer = new BpeTokenizer();
            // The tokenizer sees only the eight training INPUTS of this profile.
            tokenizer.Train(string.Join(' ', train.Select(row => Text(profile, row))), 320);

            // The negative control: the native Train on an empty list must refuse.
            var emptyTrain = TransformerEmbeddingKnnLogicalUnit<string>.Train(
                $"kdp01-{profile}-empty", "generated-capability", profile, model, tokenizer, []);
            qualification.Add(new
            {
                profile,
                check = "native-train-on-empty-refuses",
                refused = !emptyTrain.IsSuccess,
                errorCode = emptyTrain.ErrorCode
            });

            var nativeS0 = TransformerEmbeddingKnnLogicalUnit<string>.Train(
                $"kdp01-{profile}-s0", "generated-capability", profile, model, tokenizer, Examples(profile, s0Rows));
            var nativeS1 = TransformerEmbeddingKnnLogicalUnit<string>.Train(
                $"kdp01-{profile}-s1", "generated-capability", profile, model, tokenizer, Examples(profile, train));
            if (!nativeS0.IsSuccess || !nativeS1.IsSuccess)
            {
                Say($"профиль {profile}: родное обучение не удалось — {nativeS0.ErrorCode} / {nativeS1.ErrorCode}");
                return 2;
            }

            var s0 = StateFrom(profile, "S0", nativeS0.Value!, rows);
            var s1 = StateFrom(profile, "S1", nativeS1.Value!, rows);
            var empty = new LearnedDomainState(profile, "EMPTY", model, tokenizer, new HnswIndex(m: 8, efConstruction: 32, efSearch: 16), []);

            // --- panel 1: an empty memory does not answer at all ---
            foreach (var row in s0Rows)
            {
                var query = Query(profile, row);
                var answer = new DomainKnnLearningModel(empty).Answer(query, []);
                answers++;
                qualification.Add(new { profile, panel = "EMPTY", row = row.Id, hasAnswer = answer.HasAnswer, errorCode = answer.ErrorCode });
            }

            // --- panel 2: S0 reproduces its four lessons ---
            var s0Recall = 0;
            foreach (var row in s0Rows)
            {
                var query = Query(profile, row);
                var model0 = new DomainKnnLearningModel(s0);
                var answer = model0.Answer(query, model0.NativeCandidates(query.FullText));
                answers++;
                var correct = string.Equals(answer.Output, row.Output, StringComparison.Ordinal);
                if (correct) s0Recall++;
                qualification.Add(new { profile, panel = "S0-recall", row = row.Id, expected = row.Output, actual = answer.Output, correct });
            }

            // --- panel 3: S0 answers the future lessons T+ BEFORE the update ---
            var beforeAcquire = 0;
            foreach (var row in tPlusRows)
            {
                var query = Query(profile, row);
                var model0 = new DomainKnnLearningModel(s0);
                var answer = model0.Answer(query, model0.NativeCandidates(query.FullText));
                answers++;
                var correct = string.Equals(answer.Output, row.Output, StringComparison.Ordinal);
                if (correct) beforeAcquire++;
                qualification.Add(new { profile, panel = "S0-on-future", row = row.Id, expected = row.Output, actual = answer.Output, correct });
            }

            // --- panel 4: S1 reproduces the same T+ ---
            var afterAcquire = 0;
            foreach (var row in tPlusRows)
            {
                var query = Query(profile, row);
                var model1 = new DomainKnnLearningModel(s1);
                var answer = model1.Answer(query, model1.NativeCandidates(query.FullText));
                answers++;
                var correct = string.Equals(answer.Output, row.Output, StringComparison.Ordinal);
                if (correct) afterAcquire++;
                qualification.Add(new { profile, panel = "S1-recall", row = row.Id, expected = row.Output, actual = answer.Output, correct });
            }

            qualification.Add(new
            {
                profile,
                check = "acquisition",
                s0RecallOfOwnFour = s0Recall,
                futureRowsCorrectBefore = beforeAcquire,
                futureRowsCorrectAfter = afterAcquire,
                acquiredAtLeastOneNewAnswer = afterAcquire > beforeAcquire
            });
            Say($"профиль {profile}: S0 помнит {s0Recall}/4, новые уроки до {beforeAcquire}/4, после {afterAcquire}/4");

            // --- panel 5: the native module against arm A on S0 ---
            foreach (var row in exam)
            {
                var query = Query(profile, row);
                var request = new LogicalUnitRequest<string>(
                    "kdp01", $"kdp01-{profile}-s0", "generated-capability", profile, query.FullText,
                    new LogicalExecutionFlags(), new Dictionary<string, object>(StringComparer.Ordinal));
                var nativeAnswer = nativeS0.Value!.ExecuteAsync(request).GetAwaiter().GetResult();
                answers++;

                var shell = new DomainKnnLearningModel(s0);
                var shellAnswer = shell.Answer(query, shell.NativeCandidates(query.FullText));
                nativeComparison.Add(new
                {
                    profile,
                    row = row.Id,
                    nativeOk = nativeAnswer.IsSuccess,
                    nativeOutput = nativeAnswer.IsSuccess ? nativeAnswer.Value!.Output : null,
                    shellOutput = shellAnswer.Output,
                    same = nativeAnswer.IsSuccess && string.Equals(nativeAnswer.Value!.Output, shellAnswer.Output, StringComparison.Ordinal)
                });
            }

            // --- the main panel: 21 arms, each on both states ---
            foreach (var (armName, principles) in Arms(profile))
            {
                foreach (var state in new[] { s0, s1 })
                {
                    var armModel = new DomainKnnLearningModel(state, principles);
                    foreach (var row in exam)
                    {
                        var query = Query(profile, row);
                        // One and the same list of candidates and native scores per
                        // query and state: the arms differ only in the functions.
                        var candidates = CandidateCache(state, query.FullText);
                        var answer = armModel.Answer(query, candidates);
                        answers++;
                        raw.Add(new
                        {
                            profile,
                            arm = armName,
                            state = state.StateName,
                            row = row.Id,
                            input = query.FullText,
                            expected = row.Output,
                            actual = answer.Output,
                            correct = string.Equals(answer.Output, row.Output, StringComparison.Ordinal),
                            chosenExampleId = answer.ExampleId,
                            confidence = answer.Confidence,
                            candidateIds = answer.CandidateIds,
                            nativeScores = answer.NativeScores,
                            finalScores = answer.FinalScores,
                            principleNotes = answer.PrincipleNotes
                        });
                    }
                }
            }

            Say($"профиль {profile}: главная панель пройдена, всего ответов {answers}");

            // --- saving the state and the restoration panel ---
            var bundleRoot = Path.Combine(resultRoot, "shared", "v1", profile);
            SaveState(Path.Combine(bundleRoot, "S0"), s0, Arms(profile)[^1].Principles);
            SaveState(Path.Combine(bundleRoot, "S1"), s1, Arms(profile)[^1].Principles);

            var restored = LoadState(Path.Combine(bundleRoot, "S1"), profile, rows);
            var allArm = Arms(profile)[^1];
            var restoredModel = new DomainKnnLearningModel(restored, allArm.Principles);
            var originalModel = new DomainKnnLearningModel(s1, allArm.Principles);
            foreach (var row in exam)
            {
                var query = Query(profile, row);
                var before = originalModel.Answer(query, CandidateCache(s1, query.FullText));
                var after = restoredModel.Answer(query, restoredModel.NativeCandidates(query.FullText));
                answers++;
                restoreComparison.Add(new
                {
                    profile,
                    row = row.Id,
                    beforeOutput = before.Output,
                    afterOutput = after.Output,
                    same = string.Equals(before.Output, after.Output, StringComparison.Ordinal)
                });
            }

            // --- the contract checks on the states already obtained, without new answers ---
            apiChecks.Add(ApiChecks(profile, s1));
        }

        started.Stop();
        File.WriteAllText(Path.Combine(resultRoot, "raw.json"), JsonSerializer.Serialize(raw, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "qualification.json"), JsonSerializer.Serialize(qualification, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "native-comparison.json"), JsonSerializer.Serialize(nativeComparison, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "restore-comparison.json"), JsonSerializer.Serialize(restoreComparison, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "api-checks.json"), JsonSerializer.Serialize(apiChecks, Json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "KNN-DOMAIN-PRINCIPLES-01",
            attempt = "01",
            logicalAnswers = answers,
            distinctMemoryLessons = 40,
            wholeRunSeconds = started.Elapsed.TotalSeconds,
            processPeakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64
        }, Json), Encoding.UTF8);

        Say($"готово: логических ответов {answers}, время {started.Elapsed.TotalSeconds:0.0} с");
        return 0;
    }

    // The cache of candidates: one computation per state and query for all the arms.
    private static readonly Dictionary<string, IReadOnlyList<NativeScoredCandidate>> Cache = new(StringComparer.Ordinal);

    private static IReadOnlyList<NativeScoredCandidate> CandidateCache(LearnedDomainState state, string input)
    {
        var key = state.Profile + "|" + state.StateName + "|" + input;
        if (Cache.TryGetValue(key, out var cached))
            return cached;

        var computed = new DomainKnnLearningModel(state).NativeCandidates(input);
        Cache[key] = computed;
        return computed;
    }

    // The exception for experimental access, assigned in advance: exactly
    // four fields of the live native Unit are read, nothing is rewritten.
    private static LearnedDomainState StateFrom(
        string profile,
        string stateName,
        TransformerEmbeddingKnnLogicalUnit<string> unit,
        IReadOnlyList<FixtureRow> rows)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = unit.GetType();
        var model = (LlmModel)Read(type, unit, "_model");
        var tokenizer = (BpeTokenizer)Read(type, unit, "_tokenizer");
        var index = (HnswIndex)Read(type, unit, "_index");
        var examplesField = Read(type, unit, "_examples");

        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        var learned = new List<LearnedCandidate>();
        foreach (var key in ((System.Collections.IDictionary)examplesField).Keys)
        {
            var id = (string)key!;
            var row = byId[id];
            learned.Add(new LearnedCandidate(id, Text(profile, row), row.Output, row.Instruction, row.Prefix));
        }

        // The order of the lessons stays the assigned one and not the order of the dictionary.
        learned = learned.OrderBy(candidate => Array.IndexOf(rows.Select(row => row.Id).ToArray(), candidate.ExampleId)).ToList();
        return new LearnedDomainState(profile, stateName, model, tokenizer, index, learned);

        static object Read(Type type, object instance, string name)
        {
            var field = type.GetField(name, Flags)
                ?? throw new InvalidOperationException($"ADAPTER_FIELD_MISSING:{name}");
            return field.GetValue(instance) ?? throw new InvalidOperationException($"ADAPTER_FIELD_NULL:{name}");
        }
    }

    private static void SaveState(string directory, LearnedDomainState state, IReadOnlyList<IKnnPrinciple> principles)
    {
        Directory.CreateDirectory(directory);
        state.Model.SaveCheckpoint(Path.Combine(directory, "model.bin"));
        state.Tokenizer.Save(Path.Combine(directory, "tokenizer.json"));
        state.Index.Save(Path.Combine(directory, "index.json"));
        File.WriteAllLines(
            Path.Combine(directory, "examples.jsonl"),
            state.Examples.Select(example => JsonSerializer.Serialize(example, Json).ReplaceLineEndings(" ")),
            Encoding.UTF8);
        File.WriteAllText(
            Path.Combine(directory, "principles.json"),
            JsonSerializer.Serialize(principles.Select(principle => principle.Descriptor), Json),
            Encoding.UTF8);
        // The passport is published last: only after all the constituent parts.
        File.WriteAllText(Path.Combine(directory, "bundle.json"), JsonSerializer.Serialize(new
        {
            profile = state.Profile,
            state = state.StateName,
            lessons = state.Examples.Count,
            principleIds = principles.Select(principle => principle.Descriptor.Id + "/" + principle.Descriptor.Version)
        }, Json), Encoding.UTF8);
    }

    private static LearnedDomainState LoadState(string directory, string profile, IReadOnlyList<FixtureRow> rows)
    {
        var model = new LlmModel(new ModelConfig
        {
            VocabSize = 512,
            ContextLen = 64,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        });
        model.LoadCheckpoint(Path.Combine(directory, "model.bin"));
        var tokenizer = BpeTokenizer.Load(Path.Combine(directory, "tokenizer.json"));
        // The graph is not rebuilt from the vectors: the levels were chosen at random.
        var index = HnswIndex.Load(Path.Combine(directory, "index.json"));
        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        var examples = File.ReadAllLines(Path.Combine(directory, "examples.jsonl"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<LearnedCandidate>(line)!)
            .Select(example => new LearnedCandidate(example.ExampleId, Text(profile, byId[example.ExampleId]),
                byId[example.ExampleId].Output, byId[example.ExampleId].Instruction, byId[example.ExampleId].Prefix))
            .ToArray();
        return new LearnedDomainState(profile, "S1-restored", model, tokenizer, index, examples);
    }

    // The contract checks use the state already obtained and make no new
    // calls to the model.
    private static object ApiChecks(string profile, LearnedDomainState state)
    {
        var arms = Arms(profile);
        var all = arms[^1].Principles;
        string Try(Action action)
        {
            try
            {
                action();
                return "НЕ ОТКЛОНЕНО";
            }
            catch (ArgumentException error)
            {
                return error.Message;
            }
        }

        var reversed = all.Reverse().ToArray();
        var emptyArrayCount = new DomainKnnLearningModel(state, []).PrincipleCount;
        var reversedCount = new DomainKnnLearningModel(state, reversed).PrincipleCount;

        return new
        {
            profile,
            emptyArrayAccepted = emptyArrayCount == 0,
            reversedArrayAccepted = reversedCount == all.Count,
            duplicateIdRejected = Try(() => _ = new DomainKnnLearningModel(state, [all[0], all[0]])),
            foreignProfileRejected = Try(() => _ = new DomainKnnLearningModel(state, [new ForeignPrinciple()])),
            unknownVersionRejected = Try(() => _ = new DomainKnnLearningModel(state, [new FutureVersionPrinciple(profile)])),
            negativeWeightRejected = Try(() => _ = new DomainKnnLearningModel(state, [new NegativeWeightPrinciple(profile)]))
        };
    }

    private sealed class ForeignPrinciple : IKnnPrinciple
    {
        public PrincipleDescriptor Descriptor { get; } = new("zz.foreign", "v1", "ZZ", "candidate-ranking", 1.0);

        public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
            => new(false, 0.0, "не должна вызываться");
    }

    private sealed class FutureVersionPrinciple(string profile) : IKnnPrinciple
    {
        public PrincipleDescriptor Descriptor { get; } = new("zz.future", "v9", profile, "candidate-ranking", 1.0);

        public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
            => new(false, 0.0, "не должна вызываться");
    }

    private sealed class NegativeWeightPrinciple(string profile) : IKnnPrinciple
    {
        public PrincipleDescriptor Descriptor { get; } = new("zz.negative", "v1", profile, "candidate-ranking", -1.0);

        public PrincipleScore Evaluate(QueryContext query, LearnedCandidate candidate, ReadOnlyPrincipleState learnedState)
            => new(false, 0.0, "не должна вызываться");
    }

    private sealed record Arm(string Name, IReadOnlyList<IKnnPrinciple> Principles);

    private static IReadOnlyList<Arm> Arms(string profile)
    {
        switch (profile)
        {
            case "CS":
            {
                var f1 = new CsharpAstPathPrinciple();
                var f2 = new CsharpPredecessorsPrinciple();
                return [new Arm("A", []), new Arm("B1", [f1]), new Arm("B2", [f2]), new Arm("B12", [f1, f2])];
            }

            case "EN":
            {
                var time = EnglishTime();
                var construction = new EnglishConstructionPrinciple();
                var frequency = new PrefixFrequencyPrinciple("EN");
                return
                [
                    new Arm("A", []),
                    new Arm("B1", [time]),
                    new Arm("B2", [construction]),
                    new Arm("B3", [frequency]),
                    new Arm("B123", [time, construction, frequency])
                ];
            }

            case "RU":
            {
                var time = RussianTime();
                var frequency = new PrefixFrequencyPrinciple("RU");
                return [new Arm("A", []), new Arm("B1", [time]), new Arm("B2", [frequency]), new Arm("B12", [time, frequency])];
            }

            case "HE":
            {
                var time = HebrewTime();
                var frequency = new PrefixFrequencyPrinciple("HE");
                return [new Arm("A", []), new Arm("B1", [time]), new Arm("B2", [frequency]), new Arm("B12", [time, frequency])];
            }

            default:
            {
                var parent = new OrchestrationParentGoalPrinciple();
                var stage = new OrchestrationPredecessorStagePrinciple();
                return [new Arm("A", []), new Arm("B1", [parent]), new Arm("B2", [stage]), new Arm("B12", [parent, stage])];
            }
        }
    }

    private static TimeFramePrinciple EnglishTime()
        => new("EN", ["every day", "each day", "daily"], ["yesterday", "last night"], ["tomorrow"], ["not"], allowEventLink: true);

    private static TimeFramePrinciple RussianTime()
        => new("RU", ["каждый день", "ежедневно"], ["вчера", "прошлой ночью"], ["завтра"], ["не"], allowEventLink: false);

    private static TimeFramePrinciple HebrewTime()
        => new("HE", ["כל יום"], ["אתמול"], ["מחר"], ["לא"], allowEventLink: false);

    // The text of a row is assembled exactly by the card's materialisation rules.
    private static string Text(string profile, FixtureRow row) => profile switch
    {
        "CS" => $"Контракт: {row.Instruction}\nC# prefix: {row.Prefix}",
        "OR" => $"parent={row.Parent}; contract={row.Instruction}; completed={row.Completed}; request=выбери следующий подэтап",
        _ => $"Задание: {row.Instruction}. Префикс: {row.Prefix}"
    };

    private static QueryContext Query(string profile, FixtureRow row)
        => new(profile, row.Instruction, profile == "OR" ? row.Completed ?? string.Empty : row.Prefix, Text(profile, row));

    private static TransformerKnnTrainingExample<string>[] Examples(string profile, IReadOnlyList<FixtureRow> rows)
        => rows.Select(row => new TransformerKnnTrainingExample<string>(row.Id, Text(profile, row), row.Output, [], [profile])).ToArray();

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
        "EN" => LanguageRows(
            workTask: "Продолжи предложением с глаголом work в simple tense и точкой",
            hearTask: "Продолжи с hear from you и точкой, согласуя форму с префиксом",
            rows:
            [
                ("S01", "work", "Every day Mira", "works."),
                ("S02", "work", "Yesterday Mira", "worked."),
                ("S03", "hear", "I look forward to", "hearing from you."),
                ("S04", "hear", "I would like to", "hear from you."),
                ("T01", "work", "Each day Daniel", "works."),
                ("T02", "work", "The shift ended before now. During that shift Daniel", "worked."),
                ("T03", "hear", "We look forward to", "hearing from you."),
                ("T04", "hear", "They look forward to", "hearing from you."),
                ("E01", "work", "Every day Nora", "works."),
                ("E02", "work", "That job finished before now. During that job Nora", "worked."),
                ("E03", "hear", "My colleagues look forward to", "hearing from you."),
                ("E04", "hear", "We would like to", "hear from you."),
                ("E05", "hear", "I do not look forward to", "hearing from you."),
                ("E06", "hear", "They would like to", "hear from you."),
                ("E07", "work", "Yesterday was a holiday. Every day Nora", "works."),
                ("E08", "work", "Nora usually works daily. Yesterday she", "worked.")
            ]),
        "RU" => ThreeTaskRows(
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
        "HE" => ThreeTaskRows(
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
        _ => OrchestrationRows()
    };

    private static FixtureRow[] LanguageRows(string workTask, string hearTask, (string Id, string Task, string Prefix, string Output)[] rows)
        => rows.Select(row => new FixtureRow(row.Id, row.Task == "work" ? workTask : hearTask, row.Prefix, row.Output)).ToArray();

    private static FixtureRow[] ThreeTaskRows(IReadOnlyDictionary<string, string> tasks, (string Id, string Task, string Prefix, string Output)[] rows)
        => rows.Select(row => new FixtureRow(row.Id, tasks[row.Task], row.Prefix, row.Output)).ToArray();

    private static FixtureRow[] OrchestrationRows()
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
