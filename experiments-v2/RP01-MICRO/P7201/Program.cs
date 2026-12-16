// Experiment P72-PRIMARY-01, subcase P72.1 ("the condition of the project in the memory of transitions,
// training only on the training files"), check profile D08 ("the sequence
// of Unit/Flow actions"), the data set SEQ-CODE.
//
// What the experiment is about in human language.
//   The memory of transitions "current action -> next action" is being trained.
//   Arm A remembers all transitions by one common table: the key is only the current action.
//   Arm B remembers the same transitions separately by project: the key is project + action.
//   Everything else is the same: the same 12 training pairs in the same order, the same exam,
//   the same gate of an unknown project before the memory is called, an idle fallback path,
//   the same number of presentations (12 per arm) and the same number of queries.
//
// The host is isolated. The product project is not attached and does not change: only two
// private methods of the mechanism are copied verbatim,
// 35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs: BuildBigram (lines 96–106)
// and the local function Predict (lines 38–46). The copies are marked by markers, and the host
// itself during the run compares its copies with the source and arm B with arm A.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P7201;

internal static class Program
{
    // ----- the default paths (the script passes them explicitly) -----
    private const string DefaultResults = @"C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\P7201\results\attempt-0001";
    private const string DefaultCard = @"C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\cards\P72-project-conditioning.md";
    private const string DefaultOrigin = @"C:\Projects\llm_mvp_core\35.ExperimentsV2\Experiments\E28ProjectAdaptor.cs";
    private const string DefaultSelf = @"C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\P7201\Program.cs";

    // The typed vocabulary of the set SEQ-CODE. The numbers are the local code of the set.
    private static readonly string[] Vocab = { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" };

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        IncludeFields = true,                                  // a protection from an empty {} with fields
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // Russian text without \uXXXX
    };

    private static string Name(int code) => code >= 0 && code < Vocab.Length ? Vocab[code] : "вне словаря";

    // =====================================================================
    //  Arm A is a verbatim copy of the mechanism. The key of the memory: only the current predicate.
    // =====================================================================

    // <<< `КОПИЯ-A-BUILDBIGRAM-НАЧАЛО` (the beginning of this copy, source: E28ProjectAdaptor.cs, lines 96–106)
    private static Dictionary<int, Dictionary<int, int>> BuildBigramArmA(
        IEnumerable<(int Current, int Next)> pairs)
    {
        var model = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (cur, nxt) in pairs)
        {
            if (!model.TryGetValue(cur, out var d)) model[cur] = d = new();
            d[nxt] = d.GetValueOrDefault(nxt, 0) + 1;
        }
        return model;
    }
    // `КОПИЯ-A-BUILDBIGRAM-КОНЕЦ` (the end of this copy) >>>

    // <<< `КОПИЯ-A-PREDICT-НАЧАЛО` (the beginning of this copy, source: E28ProjectAdaptor.cs, lines 38–46)
    private static int PredictArmA(Dictionary<int, Dictionary<int, int>> model, int current,
                Dictionary<int, Dictionary<int, int>> fallback)
    {
        if (model.TryGetValue(current, out var d) && d.Count > 0)
            return d.MaxBy(kv => kv.Value).Key;
        if (fallback.TryGetValue(current, out var df) && df.Count > 0)
            return df.MaxBy(kv => kv.Value).Key;
        return 0;
    }
    // `КОПИЯ-A-PREDICT-КОНЕЦ` (the end of this copy) >>>

    // =====================================================================
    //  Arm B is the same code with a single change: the key is compound
    //  (the identifier of the project + the current predicate). The expression of the choice
    //  MaxBy(kv => kv.Value) and the return did not change.
    // =====================================================================

    // <<< `КОПИЯ-B-BUILDBIGRAM-НАЧАЛО` (the beginning of this copy)
    private static Dictionary<(string Project, int Current), Dictionary<int, int>> BuildBigramArmB(
        IEnumerable<(string Project, int Current, int Next)> pairs)
    {
        var model = new Dictionary<(string Project, int Current), Dictionary<int, int>>();
        foreach (var (prj, cur, nxt) in pairs)
        {
            if (!model.TryGetValue((prj, cur), out var d)) model[(prj, cur)] = d = new();
            d[nxt] = d.GetValueOrDefault(nxt, 0) + 1;
        }
        return model;
    }
    // `КОПИЯ-B-BUILDBIGRAM-КОНЕЦ` (the end of this copy) >>>

    // <<< `КОПИЯ-B-PREDICT-НАЧАЛО` (the beginning of this copy)
    private static int PredictArmB(Dictionary<(string Project, int Current), Dictionary<int, int>> model, (string Project, int Current) current,
                Dictionary<(string Project, int Current), Dictionary<int, int>> fallback)
    {
        if (model.TryGetValue(current, out var d) && d.Count > 0)
            return d.MaxBy(kv => kv.Value).Key;
        if (fallback.TryGetValue(current, out var df) && df.Count > 0)
            return df.MaxBy(kv => kv.Value).Key;
        return 0;
    }
    // `КОПИЯ-B-PREDICT-КОНЕЦ` (the end of this copy) >>>

    // =====================================================================
    //  The readings
    // =====================================================================

    internal sealed class FixtureFile
    {
        public string Role { get; set; }
        public string FileId { get; set; }
        public string Project { get; set; }
        public int[] Predicates { get; set; }
        public string[] PredicateNames { get; set; }
    }

    internal sealed class PairRow
    {
        public int Index { get; set; }
        public string FileId { get; set; }
        public string Project { get; set; }
        public int Current { get; set; }
        public int Next { get; set; }
        public string CurrentName { get; set; }
        public string NextName { get; set; }
    }

    internal sealed class EntryDump
    {
        public int Next { get; set; }
        public string NextName { get; set; }
        public int Count { get; set; }
    }

    internal sealed class KeyDump
    {
        public string Key { get; set; }
        public string Project { get; set; }
        public int Current { get; set; }
        public string CurrentName { get; set; }
        public List<EntryDump> EntriesInNativeOrder { get; set; } = new();
        public int MaxCount { get; set; }
        public bool TieAtMax { get; set; }
        public int FirstEntryInNativeOrder { get; set; }
        public int WinnerOfMaxBy { get; set; }
        public bool WinnerIsFirstInNativeOrder { get; set; }
    }

    internal sealed class ArmState
    {
        public string Arm { get; set; }
        public string Stage { get; set; }
        public string KeyKind { get; set; }
        public int KeyCount { get; set; }
        public int EntryCount { get; set; }
        public int CounterSum { get; set; }
        public List<KeyDump> Keys { get; set; } = new();
        public string NativeSerialization { get; set; }
        public int NativeSerializationBytes { get; set; }
        public string SerializationNote { get; set; }
    }

    internal sealed class CallRow
    {
        public int Seq { get; set; }
        public string Arm { get; set; }
        public string Stage { get; set; }
        public string Project { get; set; }
        public int Current { get; set; }
        public string CurrentName { get; set; }
        public bool UnknownProjectGateRefused { get; set; }
        public bool NativePredictInvoked { get; set; }
        public bool FallbackArgumentIsSameMemory { get; set; }
        public int? NativeAnswer { get; set; }
        public string NativeAnswerName { get; set; }
        public bool EntryFound { get; set; }
        public string Outcome { get; set; }
        public int? Gold { get; set; }
        public string GoldName { get; set; }
        public bool Match { get; set; }
        public bool NativeValueEqualsGoldIgnoringFound { get; set; }
        public string Note { get; set; }
    }

    internal sealed class Cost
    {
        public double WallMs { get; set; }
        public double CpuMs { get; set; }
        public long AllocatedBytes { get; set; }
        private readonly Stopwatch _sw = new();
        private long _cpu0;
        private long _alloc0;
        public void Begin()
        {
            var p = Process.GetCurrentProcess();
            p.Refresh();
            _cpu0 = p.TotalProcessorTime.Ticks;
            _alloc0 = GC.GetAllocatedBytesForCurrentThread();
            _sw.Restart();
        }
        public void End()
        {
            _sw.Stop();
            var p = Process.GetCurrentProcess();
            p.Refresh();
            CpuMs += (p.TotalProcessorTime.Ticks - _cpu0) / (double)TimeSpan.TicksPerMillisecond;
            AllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - _alloc0;
            WallMs += _sw.Elapsed.TotalMilliseconds;
        }
    }

    internal sealed class Counter { public int N; }

    // =====================================================================
    //  The start
    // =====================================================================

    private static int Main(string[] args)
    {
        string R = args.Length > 0 ? args[0] : DefaultResults;
        string cardPath = args.Length > 1 ? args[1] : DefaultCard;
        string originPath = args.Length > 2 ? args[2] : DefaultOrigin;
        string selfPath = args.Length > 3 ? args[3] : DefaultSelf;

        // The Russian text of the journal of the run must be readable: the encoding of the output is explicit.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }

        Directory.CreateDirectory(R);
        var readback = new List<string>();
        var stageLog = new List<string>();

        try
        {
            return Execute(R, cardPath, originPath, selfPath, readback, stageLog);
        }
        catch (Exception ex)
        {
            // A failure is saved as a failure: a nonzero return code, the text of the error, the stage.
            var fail = new
            {
                experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
                execution_status = "FAILED",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                stage_log = stageLog,
                readback_log = readback,
                error_type = ex.GetType().FullName,
                error_message = ex.Message,
                error_stack = ex.StackTrace
            };
            File.WriteAllText(Path.Combine(R, "status.json"),
                JsonSerializer.Serialize(fail, JsonOpts), new UTF8Encoding(false));
            Console.WriteLine("ОШИБКА: " + ex.Message);
            return 1;
        }
    }

    private static int Execute(string R, string cardPath, string originPath, string selfPath,
        List<string> readback, List<string> stageLog)
    {
        var startedUtc = DateTime.UtcNow;
        var totalWatch = Stopwatch.StartNew();
        Console.WriteLine("Опыт P72-PRIMARY-01, подслучай P72.1, профиль D08, набор SEQ-CODE.");
        Console.WriteLine("Плечо A — одна общая память переходов. Плечо B — память, разделённая по проекту.");

        // ------------------------------------------------------------------
        // 1. The data of the set SEQ-CODE. They must not be changed.
        // ------------------------------------------------------------------
        var trainFiles = new[]
        {
            new FixtureFile { Role = "TRAIN", FileId = "f1", Project = "A", Predicates = new[] { 0, 1, 0, 1 } },
            new FixtureFile { Role = "TRAIN", FileId = "f2", Project = "A", Predicates = new[] { 2, 3, 2, 3 } },
            new FixtureFile { Role = "TRAIN", FileId = "f3", Project = "B", Predicates = new[] { 0, 3, 0, 3 } },
            new FixtureFile { Role = "TRAIN", FileId = "f4", Project = "B", Predicates = new[] { 4, 5, 4, 5 } }
        };
        var examFiles = new[]
        {
            new FixtureFile { Role = "EXAM", FileId = "t1", Project = "A", Predicates = new[] { 0, 1 } },
            new FixtureFile { Role = "EXAM", FileId = "t2", Project = "A", Predicates = new[] { 2, 3 } },
            new FixtureFile { Role = "EXAM", FileId = "t3", Project = "B", Predicates = new[] { 0, 3 } },
            new FixtureFile { Role = "EXAM", FileId = "t4", Project = "B", Predicates = new[] { 4, 5 } }
        };
        foreach (var f in trainFiles.Concat(examFiles))
            f.PredicateNames = f.Predicates.Select(Name).ToArray();

        // The pairs are only between neighbours inside a file; we do not cross the boundary of a file.
        var trainPairs = new List<PairRow>();
        foreach (var f in trainFiles)
            for (int i = 0; i + 1 < f.Predicates.Length; i++)
                trainPairs.Add(new PairRow
                {
                    Index = trainPairs.Count + 1,
                    FileId = f.FileId,
                    Project = f.Project,
                    Current = f.Predicates[i],
                    Next = f.Predicates[i + 1],
                    CurrentName = Name(f.Predicates[i]),
                    NextName = Name(f.Predicates[i + 1])
                });
        if (trainPairs.Count != 12)
            throw new Exception($"Ожидалось 12 учебных пар, получено {trainPairs.Count}");
        stageLog.Add($"учебных пар построено: {trainPairs.Count}");

        // The reference queries. The identifier of the project comes in the input of the query.
        var goldQueries = new (string Project, int Current, int Gold)[]
        {
            ("A", 0, 1), ("A", 2, 3), ("B", 0, 3), ("B", 4, 5)
        };
        // The set of the training projects for the gate of an unknown project.
        var trainProjects = trainFiles.Select(f => f.Project).Distinct().OrderBy(x => x).ToHashSet();
        stageLog.Add("учебные проекты для гейта: " + string.Join(",", trainProjects));

        // ------------------------------------------------------------------
        // 2. The fingerprints and the comparison of the copies with the source.
        // ------------------------------------------------------------------
        string cardSha = Sha256File(cardPath);
        string originSha = Sha256File(originPath);
        string selfSha = Sha256File(selfPath);
        var originLines = File.ReadAllLines(originPath);
        var selfLines = File.ReadAllLines(selfPath);

        var srcBuild = Slice(originLines, 96, 106);     // BuildBigram
        var srcPredict = Slice(originLines, 38, 46);    // the local function Predict
        var copyABuild = Between(selfLines, "КОПИЯ-A-BUILDBIGRAM-НАЧАЛО", "КОПИЯ-A-BUILDBIGRAM-КОНЕЦ");
        var copyAPredict = Between(selfLines, "КОПИЯ-A-PREDICT-НАЧАЛО", "КОПИЯ-A-PREDICT-КОНЕЦ");
        var copyBBuild = Between(selfLines, "КОПИЯ-B-BUILDBIGRAM-НАЧАЛО", "КОПИЯ-B-BUILDBIGRAM-КОНЕЦ");
        var copyBPredict = Between(selfLines, "КОПИЯ-B-PREDICT-НАЧАЛО", "КОПИЯ-B-PREDICT-КОНЕЦ");

        var copyCheck = new
        {
            note = "Сравнение построчное после снятия отступов. Отличия перечислены полностью.",
            arm_a_buildbigram_vs_source_lines_96_106 = DiffLines(srcBuild, copyABuild),
            arm_a_predict_vs_source_lines_38_46 = DiffLines(srcPredict, copyAPredict),
            arm_b_buildbigram_vs_arm_a = DiffLines(copyABuild, copyBBuild),
            arm_b_predict_vs_arm_a = DiffLines(copyAPredict, copyBPredict),
            source_fragment_buildbigram = srcBuild,
            source_fragment_predict = srcPredict,
            host_fragment_arm_a_buildbigram = copyABuild,
            host_fragment_arm_a_predict = copyAPredict,
            host_fragment_arm_b_buildbigram = copyBBuild,
            host_fragment_arm_b_predict = copyBPredict
        };
        stageLog.Add("сверка копий с исходником выполнена");

        // ------------------------------------------------------------------
        // 3. The state BEFORE training and 4 cold predictions.
        // ------------------------------------------------------------------
        var costTrainA = new Cost();
        var costTrainB = new Cost();
        var costPredictA = new Cost();
        var costPredictB = new Cost();

        long retainedBaseline = GC.GetTotalMemory(true);

        var coldMemA = new Dictionary<int, Dictionary<int, int>>();
        var coldMemB = new Dictionary<(string Project, int Current), Dictionary<int, int>>();
        int stateReads = 0;

        var beforeA = DumpA("A", "BEFORE_TRAINING", coldMemA, out string nativeBeforeA);
        stateReads++;
        var beforeB = DumpB("B", "BEFORE_TRAINING", coldMemB, out string nativeBeforeB);
        stateReads++;
        Console.WriteLine($"До обучения: ключей в плече A = {beforeA.KeyCount}, в плече B = {beforeB.KeyCount}.");

        var calls = new List<CallRow>();
        int seq = 0;

        // The conflicting queries are checked separately: (A,0) and (B,0).
        var conflictQueries = new (string Project, int Current)[] { ("A", 0), ("B", 0) };
        costPredictA.Begin();
        foreach (var q in conflictQueries)
            calls.Add(CallA(++seq, "COLD_CONFLICT", q.Project, q.Current, GoldOf(goldQueries, q.Project, q.Current), coldMemA, trainProjects));
        costPredictA.End();
        costPredictB.Begin();
        foreach (var q in conflictQueries)
            calls.Add(CallB(++seq, "COLD_CONFLICT", q.Project, q.Current, GoldOf(goldQueries, q.Project, q.Current), coldMemB, trainProjects));
        costPredictB.End();
        stageLog.Add("холодных предсказаний выполнено: 4");

        // ------------------------------------------------------------------
        // 4. Training: 12 presentations per arm, only the training files.
        // ------------------------------------------------------------------
        var presentA = new Counter();
        var presentB = new Counter();

        costTrainA.Begin();
        var memA = BuildBigramArmA(CountedA(trainPairs, presentA));
        costTrainA.End();
        long retainedAfterA = GC.GetTotalMemory(true);

        costTrainB.Begin();
        var memB = BuildBigramArmB(CountedB(trainPairs, presentB));
        costTrainB.End();
        long retainedAfterB = GC.GetTotalMemory(true);

        if (presentA.N != 12 || presentB.N != 12)
            throw new Exception($"Предъявлений ожидалось 12+12, получено {presentA.N}+{presentB.N}");
        Console.WriteLine($"Обучение: предъявлений A = {presentA.N}, B = {presentB.N}, всего {presentA.N + presentB.N}.");

        var afterA = DumpA("A", "AFTER_TRAINING", memA, out string nativeAfterA);
        stateReads++;
        var afterB = DumpB("B", "AFTER_TRAINING", memB, out string nativeAfterB);
        stateReads++;
        Console.WriteLine($"После обучения: A — ключей {afterA.KeyCount}, записей {afterA.EntryCount}, сумма счётчиков {afterA.CounterSum}.");
        Console.WriteLine($"После обучения: B — ключей {afterB.KeyCount}, записей {afterB.EntryCount}, сумма счётчиков {afterB.CounterSum}.");
        if (afterA.CounterSum != 12 || afterB.CounterSum != 12)
            throw new Exception($"Сумма счётчиков должна быть 12 в каждом плече; получено A={afterA.CounterSum}, B={afterB.CounterSum}");

        // ------------------------------------------------------------------
        // 5. The exam: 4 reference queries per arm.
        // ------------------------------------------------------------------
        costPredictA.Begin();
        foreach (var g in goldQueries)
            calls.Add(CallA(++seq, "EXAM", g.Project, g.Current, g.Gold, memA, trainProjects));
        costPredictA.End();
        costPredictB.Begin();
        foreach (var g in goldQueries)
            calls.Add(CallB(++seq, "EXAM", g.Project, g.Current, g.Gold, memB, trainProjects));
        costPredictB.End();
        stageLog.Add("экзаменационных вызовов выполнено: 8");

        // ------------------------------------------------------------------
        // 6. An unknown project: (C,0) in every arm.
        // ------------------------------------------------------------------
        costPredictA.Begin();
        calls.Add(CallA(++seq, "UNKNOWN_PROJECT", "C", 0, null, memA, trainProjects));
        costPredictA.End();
        costPredictB.Begin();
        calls.Add(CallB(++seq, "UNKNOWN_PROJECT", "C", 0, null, memB, trainProjects));
        costPredictB.End();
        stageLog.Add("вызовов с неизвестным проектом выполнено: 2");

        // ------------------------------------------------------------------
        // 7. The control of the lessons: all 12 training pairs as queries, in every arm.
        // ------------------------------------------------------------------
        costPredictA.Begin();
        foreach (var p in trainPairs)
            calls.Add(CallA(++seq, "TRAIN_CONTROL", p.Project, p.Current, p.Next, memA, trainProjects));
        costPredictA.End();
        costPredictB.Begin();
        foreach (var p in trainPairs)
            calls.Add(CallB(++seq, "TRAIN_CONTROL", p.Project, p.Current, p.Next, memB, trainProjects));
        costPredictB.End();
        stageLog.Add("контрольных вызовов по урокам выполнено: 24");

        if (calls.Count != 38)
            throw new Exception($"Бюджет вызовов предсказания: ожидалось 38, фактически {calls.Count}");
        Console.WriteLine($"Вызовов предсказания всего: {calls.Count} (бюджет 38). Чтений состояния: {stateReads} (в бюджет не входят).");

        // ------------------------------------------------------------------
        // 8. The derived readings. We make no new calls.
        // ------------------------------------------------------------------
        int CorrectIn(string arm, string stage) => calls.Count(c => c.Arm == arm && c.Stage == stage && c.Match);
        int TotalIn(string arm, string stage) => calls.Count(c => c.Arm == arm && c.Stage == stage);

        // The ceiling of a constant answer: the most frequent reference divided by the number of tasks.
        var examGolds = goldQueries.Select(g => g.Gold).ToList();
        var controlGolds = trainPairs.Select(p => p.Next).ToList();
        var examCeil = Ceiling(examGolds);
        var controlCeil = Ceiling(controlGolds);

        // The acquired and the lost rows of B relative to A.
        var gained = new List<string>();
        var lost = new List<string>();
        foreach (var stage in new[] { "COLD_CONFLICT", "EXAM", "TRAIN_CONTROL" })
        {
            var aRows = calls.Where(c => c.Arm == "A" && c.Stage == stage).ToList();
            var bRows = calls.Where(c => c.Arm == "B" && c.Stage == stage).ToList();
            for (int i = 0; i < aRows.Count && i < bRows.Count; i++)
            {
                string label = $"{stage} #{i + 1}: запрос ({aRows[i].Project},{aRows[i].CurrentName}) эталон {aRows[i].GoldName}; A={aRows[i].NativeAnswerName}, B={bRows[i].NativeAnswerName}";
                if (!aRows[i].Match && bRows[i].Match) gained.Add(label);
                if (aRows[i].Match && !bRows[i].Match) lost.Add(label);
            }
        }

        // The conflicting and the non-conflicting keys by the actual composition of the lessons.
        var keyProjects = trainPairs.GroupBy(p => p.Current)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Project).Distinct().OrderBy(x => x).ToArray());
        var conflictingKeys = keyProjects.Where(k => k.Value.Length > 1).Select(k => k.Key).OrderBy(x => x).ToArray();
        var singleProjectKeys = keyProjects.Where(k => k.Value.Length == 1).Select(k => k.Key).OrderBy(x => x).ToArray();

        // A feasible replacement of the missing control "the same law in both projects":
        // on the non-conflicting keys both arms must answer identically.
        var substitute = new List<object>();
        foreach (var k in singleProjectKeys)
        {
            string prj = keyProjects[k][0];
            var a = calls.FirstOrDefault(c => c.Arm == "A" && c.Stage == "TRAIN_CONTROL" && c.Project == prj && c.Current == k);
            var b = calls.FirstOrDefault(c => c.Arm == "B" && c.Stage == "TRAIN_CONTROL" && c.Project == prj && c.Current == k);
            substitute.Add(new
            {
                query = $"({prj},{Name(k)})",
                arm_a_answer = a?.NativeAnswerName,
                arm_b_answer = b?.NativeAnswerName,
                same_answer = a != null && b != null && a.NativeAnswer == b.NativeAnswer,
                source_rows = new[] { a?.Seq, b?.Seq }
            });
        }

        // An exact hit of the key: the exam rests on keys already learned.
        int examExactKeyHitsA = calls.Count(c => c.Arm == "A" && c.Stage == "EXAM" && c.EntryFound);
        int examExactKeyHitsB = calls.Count(c => c.Arm == "B" && c.Stage == "EXAM" && c.EntryFound);

        var proc = Process.GetCurrentProcess();
        proc.Refresh();

        // ------------------------------------------------------------------
        // 9. Writing the readings with an obligatory reading back.
        // ------------------------------------------------------------------
        var before = new
        {
            experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
            started_utc = startedUtc.ToString("o"),
            fingerprints = new
            {
                card_path = cardPath, card_sha256 = cardSha,
                origin_path = originPath, origin_sha256 = originSha,
                host_program_path = selfPath, host_program_sha256 = selfSha,
                copied_source_lines = "BuildBigram 96–106; Predict 38–46"
            },
            fixture = new
            {
                vocab = Vocab,
                train_files = trainFiles,
                exam_files = examFiles,
                train_pairs = trainPairs,
                train_pair_count = trainPairs.Count,
                gold_queries = goldQueries.Select(g => new { project = g.Project, current = g.Current, current_name = Name(g.Current), gold = g.Gold, gold_name = Name(g.Gold) }),
                train_projects_for_gate = trainProjects,
                exam_files_fed_to_learner = 0,
                exam_pairs_fed_to_learner = 0,
                leakage_note = "В обучение переданы только 12 пар из файлов f1..f4; файлы t1..t4 в обучение не передавались.",
                train_exam_fileid_disjoint = !trainFiles.Select(f => f.FileId).Intersect(examFiles.Select(f => f.FileId)).Any()
            },
            state_before_training = new[] { beforeA, (object)beforeB },
            cold_predictions = calls.Where(c => c.Stage == "COLD_CONFLICT").ToList(),
            state_reads_so_far = stateReads
        };
        WriteJson(Path.Combine(R, "before.json"), before, new[] { "experiment", "fixture", "state_before_training", "cold_predictions" }, readback);

        var arms = new
        {
            experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
            single_factor = "Ключ памяти переходов: плечо A — только текущий предикат; плечо B — идентификатор проекта + текущий предикат.",
            identical_in_both_arms = new[]
            {
                "те же 12 учебных пар в фиксированном порядке f1,f2,f3,f4",
                "гейт неизвестного проекта выполняется ДО обращения к памяти",
                "запасной путь холостой: третьим параметром передана та же самая память",
                "12 предъявлений на плечо, 19 вызовов предсказания на плечо",
                "признак «запись найдена» добавлен только в показания и не меняет родное поведение"
            },
            copy_verification = copyCheck,
            presentations = new { arm_a = presentA.N, arm_b = presentB.N, total = presentA.N + presentB.N },
            state_after_training = new[] { afterA, (object)afterB },
            native_serialization_before = new { arm_a = nativeBeforeA, arm_b = nativeBeforeB },
            native_serialization_after = new { arm_a = nativeAfterA, arm_b = nativeAfterB }
        };
        WriteJson(Path.Combine(R, "arms.json"), arms, new[] { "single_factor", "copy_verification", "state_after_training" }, readback);

        var after = new
        {
            experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
            predict_calls_total = calls.Count,
            budget_planned = 38,
            state_reads_not_counted_in_budget = stateReads,
            calls,
            state_after_training = new[] { afterA, (object)afterB }
        };
        WriteJson(Path.Combine(R, "after.json"), after, new[] { "calls", "predict_calls_total" }, readback);

        var metrics = new
        {
            experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
            domain = "Оркестрация (порядок действий Unit/Flow)",
            accuracy = new
            {
                cold_conflict = new { arm_a = $"{CorrectIn("A", "COLD_CONFLICT")}/{TotalIn("A", "COLD_CONFLICT")}", arm_b = $"{CorrectIn("B", "COLD_CONFLICT")}/{TotalIn("B", "COLD_CONFLICT")}" },
                exam = new { arm_a = $"{CorrectIn("A", "EXAM")}/{TotalIn("A", "EXAM")}", arm_b = $"{CorrectIn("B", "EXAM")}/{TotalIn("B", "EXAM")}" },
                train_control = new { arm_a = $"{CorrectIn("A", "TRAIN_CONTROL")}/{TotalIn("A", "TRAIN_CONTROL")}", arm_b = $"{CorrectIn("B", "TRAIN_CONTROL")}/{TotalIn("B", "TRAIN_CONTROL")}" },
                unknown_project = new
                {
                    arm_a_refused = calls.Count(c => c.Arm == "A" && c.Stage == "UNKNOWN_PROJECT" && c.UnknownProjectGateRefused),
                    arm_b_refused = calls.Count(c => c.Arm == "B" && c.Stage == "UNKNOWN_PROJECT" && c.UnknownProjectGateRefused),
                    note = "Гейт предписан одинаковым в обоих плечах, поэтому ошибочное принятие чужой области этим опытом не измеряется."
                }
            },
            constant_answer_ceiling = new
            {
                exam = new { most_frequent_gold = Name(examCeil.Label), hits = examCeil.Hits, total = examGolds.Count, ceiling = $"{examCeil.Hits}/{examGolds.Count}" },
                train_control = new { most_frequent_gold = Name(controlCeil.Label), hits = controlCeil.Hits, total = controlGolds.Count, ceiling = $"{controlCeil.Hits}/{controlGolds.Count}" }
            },
            gained_rows_b_over_a = gained,
            lost_rows_b_over_a = lost,
            tie_behaviour_arm_a = afterA.Keys.Where(k => k.TieAtMax).Select(k => new
            {
                key = k.Key, current_name = k.CurrentName,
                entries_in_native_order = k.EntriesInNativeOrder,
                winner = Name(k.WinnerOfMaxBy),
                winner_is_first_in_native_order = k.WinnerIsFirstInNativeOrder
            }),
            key_conflict_map = keyProjects.OrderBy(k => k.Key).Select(k => new { current = k.Key, current_name = Name(k.Key), projects = k.Value, conflicting = k.Value.Length > 1 }),
            conflicting_keys = conflictingKeys.Select(Name),
            single_project_keys = singleProjectKeys.Select(Name),
            missing_control_same_next_law_in_both_projects = new
            {
                status = "не измерено — в назначенном наборе нет такой строки",
                reason = "Общие ключи NULL_CHECK и SAVE конфликтуют между проектами, а неконфликтные ключи принадлежат каждый своему проекту.",
                executable_substitute = "На неконфликтных ключах оба плеча отвечают одинаково.",
                substitute_rows = substitute
            },
            exact_key_hit_disclosure = new
            {
                exam_rows_with_existing_key_arm_a = examExactKeyHitsA,
                exam_rows_with_existing_key_arm_b = examExactKeyHitsB,
                exam_total = TotalIn("A", "EXAM"),
                note = "Экзаменационные файлы исходно непересекающиеся, но их типизированные ключи переходов тождественны учебным. Это возврат выученного закона при столкновении ключей двух проектов, а не обобщение на невиданные ключи."
            },
            resources = new
            {
                training_transition_cost = new
                {
                    arm_a = new { wall_ms = Math.Round(costTrainA.WallMs, 4), cpu_ms = Math.Round(costTrainA.CpuMs, 4), allocated_bytes = costTrainA.AllocatedBytes },
                    arm_b = new { wall_ms = Math.Round(costTrainB.WallMs, 4), cpu_ms = Math.Round(costTrainB.CpuMs, 4), allocated_bytes = costTrainB.AllocatedBytes },
                    b_minus_a = new { wall_ms = Math.Round(costTrainB.WallMs - costTrainA.WallMs, 4), cpu_ms = Math.Round(costTrainB.CpuMs - costTrainA.CpuMs, 4), allocated_bytes = costTrainB.AllocatedBytes - costTrainA.AllocatedBytes }
                },
                predict_cost = new
                {
                    arm_a = new { wall_ms = Math.Round(costPredictA.WallMs, 4), cpu_ms = Math.Round(costPredictA.CpuMs, 4), allocated_bytes = costPredictA.AllocatedBytes, calls = calls.Count(c => c.Arm == "A") },
                    arm_b = new { wall_ms = Math.Round(costPredictB.WallMs, 4), cpu_ms = Math.Round(costPredictB.CpuMs, 4), allocated_bytes = costPredictB.AllocatedBytes, calls = calls.Count(c => c.Arm == "B") }
                },
                retained_memory_bytes = new
                {
                    baseline_before_any_arm = retainedBaseline,
                    after_arm_a_training = retainedAfterA,
                    after_arm_b_training = retainedAfterB,
                    delta_arm_a = retainedAfterA - retainedBaseline,
                    delta_arm_b = retainedAfterB - retainedAfterA,
                    method = "GC.GetTotalMemory(true) последовательно; плечи не изолированы друг от друга."
                },
                process_peak_working_set_bytes = proc.PeakWorkingSet64,
                process_working_set_bytes = proc.WorkingSet64,
                serialized_state_bytes = new
                {
                    arm_a = afterA.NativeSerializationBytes,
                    arm_b = afterB.NativeSerializationBytes,
                    note = "Плечо A — родная сериализация словаря с целым ключом. Плечо B — тот же формат с ключом «проект|предикат», потому что стандартный сериализатор .NET не пишет словарь с ключом-кортежем. Разница в байтах частично отражает текстовую форму составного ключа."
                },
                model_layers = "не применимо: это память счётчиков переходов, а не нейронная сеть",
                unit_flow_levels = "не применимо: уровни Unit/Flow в изолированном хосте не исполняются; механизм взят как два приватных метода",
                timing_caveat = "Разницу времени фактору не приписываем: один порядок прогона, прогрев среды не контролировался."
            },
            budget = new
            {
                planned_presentations = 24, actual_presentations = presentA.N + presentB.N,
                planned_predict_calls = 38, actual_predict_calls = calls.Count,
                state_reads = stateReads,
                over_budget_operations = Array.Empty<string>()
            }
        };
        WriteJson(Path.Combine(R, "metrics.json"), metrics, new[] { "accuracy", "constant_answer_ceiling", "resources", "budget" }, readback);

        bool learned = afterA.KeyCount > beforeA.KeyCount && afterB.KeyCount > beforeB.KeyCount
                       && afterA.CounterSum == 12 && afterB.CounterSum == 12;
        int examA = CorrectIn("A", "EXAM");
        int examB = CorrectIn("B", "EXAM");
        int ctrlA = CorrectIn("A", "TRAIN_CONTROL");
        int ctrlB = CorrectIn("B", "TRAIN_CONTROL");
        bool improved = examB > examA || ctrlB > ctrlA;

        var status = new
        {
            experiment = "P72-PRIMARY-01 / P72.1 / D08 / SEQ-CODE",
            execution_status = "COMPLETED",
            learning_validity = learned ? "VALID_FOR_NAMED_UNIT" : "INVALID_ZERO_TO_ZERO",
            learning_unit = "память переходов «текущее действие -> следующее действие», скопированная из E28ProjectAdaptor (BuildBigram + Predict)",
            raw_before_after = new
            {
                arm_a = new { keys_before = beforeA.KeyCount, keys_after = afterA.KeyCount, counter_sum_after = afterA.CounterSum, exam_before = $"{CorrectIn("A", "COLD_CONFLICT")}/{TotalIn("A", "COLD_CONFLICT")} на конфликтных запросах", exam_after = $"{examA}/4", train_control_after = $"{ctrlA}/12" },
                arm_b = new { keys_before = beforeB.KeyCount, keys_after = afterB.KeyCount, counter_sum_after = afterB.CounterSum, exam_before = $"{CorrectIn("B", "COLD_CONFLICT")}/{TotalIn("B", "COLD_CONFLICT")} на конфликтных запросах", exam_after = $"{examB}/4", train_control_after = $"{ctrlB}/12" }
            },
            hypothesis_status = learned && improved ? "SUPPORTED_FOR_NAMED_METRIC" : (learned ? "NOT_SUPPORTED_IN_VALID_COMPARISON" : "OPEN"),
            hypothesis_metric = "точность следующего действия на экзамене и на контроле уроков в наборе SEQ-CODE",
            stage_log = stageLog,
            readback_log = readback,
            files_written = new[] { "before.json", "arms.json", "after.json", "metrics.json", "status.json" },
            total_wall_ms = Math.Round(totalWatch.Elapsed.TotalMilliseconds, 3),
            finished_utc = DateTime.UtcNow.ToString("o"),
            git_commands_run = "нет",
            not_proven = new[]
            {
                "обобщение на невиданные ключи переходов",
                "контроль «одинаковый закон следующего шага в обоих проектах» (в наборе нет такой строки)",
                "ошибочное принятие чужой области (гейт предписан одинаковым)",
                "причина разницы времени (прогрев среды не контролировался)",
                "поведение запасного пути (он холостой по наряду)"
            }
        };
        File.WriteAllText(Path.Combine(R, "status.json"), JsonSerializer.Serialize(status, JsonOpts), new UTF8Encoding(false));
        var backStatus = File.ReadAllText(Path.Combine(R, "status.json"), Encoding.UTF8);
        if (backStatus.Trim().Length < 10 || backStatus.Trim() == "{}")
            throw new Exception("status.json записан пустым");
        readback.Add($"status.json: bytes={new FileInfo(Path.Combine(R, "status.json")).Length}, непустой=True");

        Console.WriteLine("--- итог ---");
        Console.WriteLine($"Экзамен: A = {examA}/4, B = {examB}/4; потолок постоянного ответа {examCeil.Hits}/4.");
        Console.WriteLine($"Контроль уроков: A = {ctrlA}/12, B = {ctrlB}/12; потолок постоянного ответа {controlCeil.Hits}/12.");
        Console.WriteLine($"Приобретено строк: {gained.Count}; потеряно: {lost.Count}.");
        foreach (var line in readback) Console.WriteLine("обратное чтение: " + line);
        Console.WriteLine("Готово. Код возврата 0.");
        return 0;
    }

    // =====================================================================
    //  Auxiliary
    // =====================================================================

    private static int? GoldOf((string Project, int Current, int Gold)[] gold, string project, int current)
    {
        foreach (var g in gold) if (g.Project == project && g.Current == current) return g.Gold;
        return null;
    }

    private static IEnumerable<(int Current, int Next)> CountedA(IEnumerable<PairRow> rows, Counter c)
    {
        foreach (var r in rows) { c.N++; yield return (r.Current, r.Next); }
    }

    private static IEnumerable<(string Project, int Current, int Next)> CountedB(IEnumerable<PairRow> rows, Counter c)
    {
        foreach (var r in rows) { c.N++; yield return (r.Project, r.Current, r.Next); }
    }

    // One prediction call in arm A. The gate of an unknown project stands before the memory.
    private static CallRow CallA(int seq, string stage, string project, int current, int? gold,
        Dictionary<int, Dictionary<int, int>> mem, HashSet<string> trainProjects)
    {
        var row = NewRow(seq, "A", stage, project, current, gold);
        if (!trainProjects.Contains(project))
        {
            MarkGateRefusal(row);
            return row;
        }
        bool found = mem.TryGetValue(current, out var d) && d.Count > 0;   // only for the readings
        int answer = PredictArmA(mem, current, mem);                        // the native call
        FillAnswer(row, answer, found, ReferenceEquals(mem, mem));
        return row;
    }

    // One prediction call in arm B. The gate is the same; the key is compound.
    private static CallRow CallB(int seq, string stage, string project, int current, int? gold,
        Dictionary<(string Project, int Current), Dictionary<int, int>> mem, HashSet<string> trainProjects)
    {
        var row = NewRow(seq, "B", stage, project, current, gold);
        if (!trainProjects.Contains(project))
        {
            MarkGateRefusal(row);
            return row;
        }
        bool found = mem.TryGetValue((project, current), out var d) && d.Count > 0;
        int answer = PredictArmB(mem, (project, current), mem);
        FillAnswer(row, answer, found, ReferenceEquals(mem, mem));
        return row;
    }

    private static CallRow NewRow(int seq, string arm, string stage, string project, int current, int? gold) => new()
    {
        Seq = seq, Arm = arm, Stage = stage, Project = project, Current = current,
        CurrentName = Name(current), Gold = gold,
        GoldName = gold.HasValue ? Name(gold.Value) : "эталон не задан"
    };

    private static void MarkGateRefusal(CallRow row)
    {
        row.UnknownProjectGateRefused = true;
        row.NativePredictInvoked = false;
        row.FallbackArgumentIsSameMemory = true;
        row.NativeAnswer = null;
        row.NativeAnswerName = "нет ответа: отказ до обращения к памяти";
        row.EntryFound = false;
        row.Outcome = "REFUSAL_UNKNOWN_PROJECT";
        row.Match = false;
        row.NativeValueEqualsGoldIgnoringFound = false;
        row.Note = "проект вне учебного множества {A,B}; память не опрашивалась";
    }

    private static void FillAnswer(CallRow row, int answer, bool found, bool sameMemoryFallback)
    {
        row.NativePredictInvoked = true;
        row.FallbackArgumentIsSameMemory = sameMemoryFallback;
        row.NativeAnswer = answer;
        row.EntryFound = found;
        row.NativeAnswerName = found
            ? Name(answer)
            : $"нет записи; родное значение {answer} — это отсутствие записи, а не предсказание {Name(answer)}";
        row.Outcome = found ? "PREDICTION" : "REFUSAL_NO_ENTRY";
        row.Match = row.Gold.HasValue && found && answer == row.Gold.Value;
        row.NativeValueEqualsGoldIgnoringFound = row.Gold.HasValue && answer == row.Gold.Value;
        row.Note = found
            ? "запись найдена; ответ выбран родным выражением MaxBy(kv => kv.Value)"
            : "записи нет: отказ. Родной код возвращает 0, и 0 — законная метка NULL_CHECK, поэтому отказ отличён признаком «найдено»";
    }

    private static ArmState DumpA(string arm, string stage, Dictionary<int, Dictionary<int, int>> mem, out string nativeJson)
    {
        var st = new ArmState { Arm = arm, Stage = stage, KeyKind = "только текущий предикат (int)" };
        foreach (var kv in mem)   // the native order of enumeration
        {
            var kd = new KeyDump
            {
                Key = kv.Key.ToString(),
                Project = "не применимо: в плече A ключ не содержит проект",
                Current = kv.Key,
                CurrentName = Name(kv.Key)
            };
            FillKey(kd, kv.Value);
            st.Keys.Add(kd);
        }
        Finish(st);
        nativeJson = JsonSerializer.Serialize(mem, JsonOpts);   // the native serialization of a dictionary
        st.NativeSerialization = nativeJson;
        st.NativeSerializationBytes = Encoding.UTF8.GetByteCount(nativeJson);
        st.SerializationNote = "Родная сериализация словаря Dictionary<int, Dictionary<int,int>> стандартным сериализатором .NET.";
        return st;
    }

    private static ArmState DumpB(string arm, string stage, Dictionary<(string Project, int Current), Dictionary<int, int>> mem, out string nativeJson)
    {
        var st = new ArmState { Arm = arm, Stage = stage, KeyKind = "составной ключ (идентификатор проекта + текущий предикат)" };
        var projected = new Dictionary<string, Dictionary<int, int>>();
        foreach (var kv in mem)
        {
            var kd = new KeyDump
            {
                Key = $"{kv.Key.Project}|{kv.Key.Current}",
                Project = kv.Key.Project,
                Current = kv.Key.Current,
                CurrentName = Name(kv.Key.Current)
            };
            FillKey(kd, kv.Value);
            st.Keys.Add(kd);
            projected[kd.Key] = kv.Value;
        }
        Finish(st);
        nativeJson = JsonSerializer.Serialize(projected, JsonOpts);
        st.NativeSerialization = nativeJson;
        st.NativeSerializationBytes = Encoding.UTF8.GetByteCount(nativeJson);
        st.SerializationNote = "Стандартный сериализатор .NET не пишет словарь с ключом-кортежем, поэтому ключ записан строкой «проект|предикат»; счётчики и порядок перечисления родные.";
        return st;
    }

    private static void FillKey(KeyDump kd, Dictionary<int, int> entries)
    {
        foreach (var e in entries)   // the native order of enumerating the records
            kd.EntriesInNativeOrder.Add(new EntryDump { Next = e.Key, NextName = Name(e.Key), Count = e.Value });
        if (entries.Count > 0)
        {
            kd.MaxCount = entries.Values.Max();
            kd.TieAtMax = entries.Values.Count(v => v == kd.MaxCount) > 1;
            kd.FirstEntryInNativeOrder = kd.EntriesInNativeOrder[0].Next;
            kd.WinnerOfMaxBy = entries.MaxBy(kv => kv.Value).Key;   // the same expression as in the mechanism
            kd.WinnerIsFirstInNativeOrder = kd.WinnerOfMaxBy == kd.FirstEntryInNativeOrder;
        }
    }

    private static void Finish(ArmState st)
    {
        st.KeyCount = st.Keys.Count;
        st.EntryCount = st.Keys.Sum(k => k.EntriesInNativeOrder.Count);
        st.CounterSum = st.Keys.Sum(k => k.EntriesInNativeOrder.Sum(e => e.Count));
    }

    private static (int Label, int Hits) Ceiling(List<int> golds)
    {
        if (golds.Count == 0) return (-1, 0);
        var g = golds.GroupBy(x => x).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).First();
        return (g.Key, g.Count());
    }

    private static string[] Slice(string[] lines, int from1, int to1)
    {
        var list = new List<string>();
        for (int i = from1; i <= to1 && i <= lines.Length; i++) list.Add(lines[i - 1]);
        return list.ToArray();
    }

    private static string[] Between(string[] lines, string startMarker, string endMarker)
    {
        int s = -1, e = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            if (s < 0 && lines[i].Contains(startMarker)) { s = i + 1; continue; }
            if (s >= 0 && lines[i].Contains(endMarker)) { e = i; break; }
        }
        if (s < 0 || e < 0) throw new Exception($"Маркеры копии не найдены: {startMarker}");
        var list = new List<string>();
        for (int i = s; i < e; i++) list.Add(lines[i]);
        return list.ToArray();
    }

    private static object DiffLines(string[] left, string[] right)
    {
        var diffs = new List<object>();
        int n = Math.Max(left.Length, right.Length);
        for (int i = 0; i < n; i++)
        {
            string l = i < left.Length ? left[i].Trim() : "<строки нет>";
            string r = i < right.Length ? right[i].Trim() : "<строки нет>";
            if (l != r) diffs.Add(new { line = i + 1, left = l, right = r });
        }
        return new
        {
            left_line_count = left.Length,
            right_line_count = right.Length,
            identical_after_indent_normalization = diffs.Count == 0,
            differing_line_count = diffs.Count,
            differing_lines = diffs
        };
    }

    private static string Sha256File(string path)
    {
        if (!File.Exists(path)) return "ФАЙЛ ОТСУТСТВУЕТ: " + path;
        using var sha = System.Security.Cryptography.SHA256.Create();
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(fs)).ToLowerInvariant();
    }

    // Writing with an obligatory reading back: an empty {} in the readings is a defect.
    private static void WriteJson(string path, object payload, string[] expectedProps, List<string> readback)
    {
        string json = JsonSerializer.Serialize(payload, JsonOpts);
        File.WriteAllText(path, json, new UTF8Encoding(false));
        string back = File.ReadAllText(path, Encoding.UTF8);
        using var doc = JsonDocument.Parse(back);   // the check of parsing
        bool nonEmpty = back.Trim().Length > 2 && back.Trim() != "{}";
        var missing = expectedProps.Where(p => !back.Contains("\"" + p + "\"")).ToList();
        long bytes = new FileInfo(path).Length;
        readback.Add($"{Path.GetFileName(path)}: bytes={bytes}, непустой={nonEmpty}, отсутствующие_поля={(missing.Count == 0 ? "нет" : string.Join(",", missing))}");
        if (!nonEmpty || missing.Count > 0)
            throw new Exception($"Обратное чтение не прошло: {path}; отсутствуют поля: {string.Join(",", missing)}");
    }
}
