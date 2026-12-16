// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The workflow of experiment P47-PRIMARY-01, subcase P47.1.
//
// WHAT HAPPENS HERE, IN ONE PARAGRAPH FOR A PERSON. The product cache stores
// rows of the form "address → label of the next predicate". The address is the vector
// of a file: the share of every predicate among all predicates of this file. Because of
// this all transitions of ONE file receive ONE address, and at the reading
// the transition that was recorded earlier wins; the others become
// unreachable. The experiment builds two independent memories from the same
// twelve transitions and tells them apart by exactly one thing: in arm A the address stays
// the vector of the file (a tail of six zeros), in arm B the mark of the current
// predicate is added to the address. Then both memories are asked the same
// questions, and the answers are compared with the reference.
//
// THE CHAIN OF REAL TRAINING: the product writer `Add` → a changed
// state of the product memory (it is read by reflection and exported into a file) →
// the ordinary product consumer `Lookup` plus the fallback path by the pairs
// of neighbours. The reference answer is not substituted into the answer of the mechanism anywhere: it
// is used only to compare an answer already received.
//
// THIS IS AN EXPERIMENTAL HOST and not product code: it is permitted
// exceptions, interception and a simple journal. The product requirements for the return
// of values and for a comment on every line do not extend to it, but
// explanations of meaning are placed everywhere where a decision is not obvious.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P4701Experiment;

// One training or check record of the set: the project, the file, the sequence.
internal sealed record SetFile(string ProjectId, string FileId, int[] Predicates);

// One transition inside a file: the current predicate and the one that follows it.
internal sealed record TransitionPair(string ProjectId, string FileId, int Index, int Current, int Next);

// One question to the memory and everything that the mechanism answered to it.
internal sealed record QueryRecord(
    string Panel,
    string Arm,
    string ProjectId,
    string FileId,
    int Current,
    int Expected,
    bool ExactAddressPresentInState,
    bool CacheFound,
    int CachePrediction,
    bool FallbackUsed,
    int FallbackPrediction,
    int FinalPrediction,
    bool Correct,
    bool Refusal);

// One collision of addresses at writing.
internal sealed record CollisionRecord(
    string Arm,
    string FileId,
    int NewPairIndex,
    int NewPairCurrent,
    int NewPairNext,
    int OccupantStoreIndex,
    int OccupantNext,
    bool Destructive,
    string Explanation);

internal static class Program
{
    // ── The vocabulary of the set SEQ-CODE. A local codec of the set, NOT the product
    // identifiers: the card assigns it directly in order to do without
    // a code parser. ─────────────────────────────────────────────────────
    private static readonly string[] SeqCodeNames =
        ["NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT"];

    // ── The training files. The order of giving is fixed: f1, f2, f3, f4. ─────────
    private static readonly SetFile[] TrainFiles =
    [
        new("A", "f1", [0, 1, 0, 1]),
        new("A", "f2", [2, 3, 2, 3]),
        new("B", "f3", [0, 3, 0, 3]),
        new("B", "f4", [4, 5, 4, 5]),
    ];

    // ── The check files: they do not intersect the training ones by the source. ───────
    private static readonly SetFile[] TestFiles =
    [
        new("A", "t1", [0, 1]),
        new("A", "t2", [2, 3]),
        new("B", "t3", [0, 3]),
        new("B", "t4", [4, 5]),
    ];

    // ── The reference panel: exactly four requests. Each is addressed by its own
    // check file; the current predicate of a request is the first predicate of this
    // file, the reference answer is the second. ─────────────────────────────────────
    private static readonly (string FileId, int Current, int Expected)[] ExamQueries =
    [
        ("t1", 0, 1),
        ("t2", 2, 3),
        ("t3", 0, 3),
        ("t4", 4, 5),
    ];

    // The assigned budget of calls. An excess or a shortfall is a refusal of the run.
    private const int BudgetAdds = 24;
    private const int BudgetLookups = 36;

    // The threshold of proximity of the product cache. The same value as in `E30PredicateCache`.
    private const float Threshold = 0.85f;

    // The counters of the budget.
    private static int _addCalls;
    private static int _lookupCalls;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static int Main(string[] args)
    {
        var resultRoot = args.Length > 0
            ? args[0]
            : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4701/results/attempt-0001";
        var repository = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";

        Directory.CreateDirectory(resultRoot);
        Directory.CreateDirectory(Path.Combine(resultRoot, "states"));

        try
        {
            return Run(resultRoot, repository);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ОТКАЗ РАБОЧЕГО ПРОЦЕССА: " + ex);
            return 1;
        }
    }

    private static int Run(string resultRoot, string repository)
    {
        var wall = Stopwatch.StartNew();

        // ── Step 1. A repeated comparison of the product sources already INSIDE the workflow,
        // before the first call of the mechanism. The launcher compares them
        // before the build; here the check is repeated so that a file is not replaced between the build and
        // the run. ───────────────────────────────────────
        var pins = new (string Relative, string Sha256)[]
        {
            ("35.ExperimentsV2/Infrastructure/PredicateCache.cs",
             "f369dda4bd0540dfea3af1016bd0df1a19337eb83753e3935ee78165c00b178b"),
            ("35.ExperimentsV2/Experiments/E30PredicateCache.cs",
             "291784f0af4fce68ba67a53f44fc92533f4273d82f8dcf6f06a8ad8be568f00f"),
            ("35.ExperimentsV2/ExperimentsV2.csproj",
             "f7d6f65311c740f6d69a9d5988d617865b094b0fb45ce52edbbc15df8b7784ed"),
        };

        var pinRows = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in pins)
        {
            var full = Path.Combine(repository, relative);
            var actual = Sha256OfFile(full);
            var match = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            if (!match) allPinsMatch = false;
            pinRows.Add(new
            {
                путь = relative,
                отпечаток_при_первом_чтении = expected,
                отпечаток_на_прогоне = actual,
                совпал = match,
            });
        }

        // The reference lines of the code: if the fingerprint matched, they must be in place.
        var cacheText = File.ReadAllText(
            Path.Combine(repository, "35.ExperimentsV2/Infrastructure/PredicateCache.cs"));
        var runnerText = File.ReadAllText(
            Path.Combine(repository, "35.ExperimentsV2/Experiments/E30PredicateCache.cs"));
        var anchors = new (string Where, string Line)[]
        {
            ("PredicateCache.cs", "public void Add(float[] vec, int predicted) => _store.Add((vec, predicted));"),
            ("PredicateCache.cs", "public (bool Found, int Prediction) Lookup(float[] query)"),
            ("PredicateCache.cs", "if (sim > bestSim) { bestSim = sim; bestPred = pred; }"),
            ("PredicateCache.cs", "return bestSim >= _threshold ? (true, bestPred) : (false, -1);"),
            ("PredicateCache.cs", "var vec = new float[22];"),
            ("PredicateCache.cs", "if (total > 0) for (int i = 0; i < 22; i++) vec[i] /= total;"),
            ("E30PredicateCache.cs", "var cache = new PredicateCache(threshold: 0.85f);"),
            ("E30PredicateCache.cs", "foreach (var p in trainPairs) cache.Add(p.Vec, p.Next);"),
            ("E30PredicateCache.cs", "private static Dictionary<int, Dictionary<int, int>> BuildBigram("),
            ("E30PredicateCache.cs", "? d.MaxBy(kv => kv.Value).Key : -1;"),
        };
        var anchorRows = new List<object>();
        var anchorsFound = 0;
        foreach (var (where, line) in anchors)
        {
            var text = where == "PredicateCache.cs" ? cacheText : runnerText;
            var found = text.Contains(line, StringComparison.Ordinal);
            if (found) anchorsFound++;
            anchorRows.Add(new { файл = where, строка = line, найдена = found });
        }

        WriteJson(Path.Combine(resultRoot, "source-hashes.json"), new
        {
            опыт = "P47-PRIMARY-01",
            подслучай = "P47.1",
            сверка_выполнена = "внутри рабочего процесса, до первого обращения к механизму",
            продуктовые_файлы = pinRows,
            все_отпечатки_совпали = allPinsMatch,
            опорные_строки = anchorRows,
            опорных_строк_найдено = $"{anchorsFound} из {anchors.Length}",
        });

        if (!allPinsMatch || anchorsFound != anchors.Length)
        {
            Console.Error.WriteLine(
                "ОСТАНОВКА: продуктовый исходник не совпал с закреплённым снимком " +
                $"(отпечатки совпали: {allPinsMatch}, опорных строк {anchorsFound} из {anchors.Length}).");
            return 8;
        }
        Console.WriteLine($"продуктовые исходники сверены: отпечатков {pins.Length} из {pins.Length}, " +
                          $"опорных строк {anchorsFound} из {anchors.Length}");

        // ── Step 2. Building twelve transitions from the training files. ─────
        var trainPairs = new List<TransitionPair>();
        foreach (var file in TrainFiles)
            for (int i = 0; i < file.Predicates.Length - 1; i++)
                trainPairs.Add(new TransitionPair(
                    file.ProjectId, file.FileId, i, file.Predicates[i], file.Predicates[i + 1]));

        if (trainPairs.Count != 12)
        {
            Console.Error.WriteLine($"ОСТАНОВКА: ожидалось 12 обучающих переходов, построено {trainPairs.Count}.");
            return 9;
        }

        // The vectors of the files are built once: inside a file the address of arm A is one and
        // the same for all its transitions, and this is the subject of the experiment.
        var trainVectors = TrainFiles.ToDictionary(
            f => f.FileId, f => PredicateCacheAddressCopy.BuildFileVector(f.Predicates));
        var testVectors = TestFiles.ToDictionary(
            f => f.FileId, f => PredicateCacheAddressCopy.BuildFileVector(f.Predicates));
        var testById = TestFiles.ToDictionary(f => f.FileId, f => f);

        // ── Step 3. The limits of a constant answer counted from the panels themselves. ─
        var examCeiling = ConstantAnswerCeiling(ExamQueries.Select(q => q.Expected).ToList());
        var controlCeiling = ConstantAnswerCeiling(trainPairs.Select(p => p.Next).ToList());

        // ── Step 4. The cold panel: the memory and the fallback path are still empty. ───────
        // It is executed on the instance of the memory of arm A BEFORE its twelve records.
        var armACache = new ExperimentsV2.PredicateCache(threshold: Threshold);
        var emptyBigram = InvokeBuildBigram(new List<(int, int)>());
        DumpState(Path.Combine(resultRoot, "states/arm-a-before-fit.json"), "A", "до обучения", armACache);
        DumpState(Path.Combine(resultRoot, "states/arm-b-before-fit.json"), "B", "до обучения",
                  new ExperimentsV2.PredicateCache(threshold: Threshold));

        var coldRecords = new List<QueryRecord>();
        foreach (var (fileId, current, expected) in ExamQueries)
        {
            var address = PredicateCacheAddressCopy.BuildAddressArmA(testVectors[fileId]);
            coldRecords.Add(Ask("холодная", "A (пустая память)", testById[fileId], current, expected,
                                address, armACache, emptyBigram));
        }

        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            панель = "холодная: эталонные запросы до единой записи",
            что_доказывает = "пустая память отказывает, и запасной путь тоже пуст, поэтому любое попадание после обучения создано именно записью",
            исполнена_на = "экземпляре памяти плеча A до его двенадцати записей, адресами плеча A",
            применимо_к_плечу_B = "состояния до обучения у обоих плеч совпадают (ноль записей, один и тот же отпечаток); из прочитанного кода потребителя следует, что перебор пустого списка оставляет наибольшую близость равной -1 и отказ возвращается при любой форме адреса. Прямым измерением на адресах плеча B это не проверялось: бюджет холодной панели — ровно четыре обращения",
            верных = coldRecords.Count(r => r.Correct),
            всего = coldRecords.Count,
            отказов = coldRecords.Count(r => r.Refusal),
            записи = coldRecords,
        });
        Console.WriteLine($"холодная панель: верных {coldRecords.Count(r => r.Correct)} из {coldRecords.Count}, " +
                          $"отказов {coldRecords.Count(r => r.Refusal)}");

        // ── Step 5. Two arms. The states are built independently and anew. ───────
        var armA = FitAndAsk("A", armACache, trainPairs, trainVectors, testVectors, testById,
                             (vec, cur) => PredicateCacheAddressCopy.BuildAddressArmA(vec), resultRoot);
        var armB = FitAndAsk("B", new ExperimentsV2.PredicateCache(threshold: Threshold),
                             trainPairs, trainVectors, testVectors, testById,
                             PredicateCacheAddressCopy.BuildAddressArmB, resultRoot);

        // ── Step 6. The protection from an empty run. ───────────────────────────────
        var guard = new List<string>();
        if (_addCalls != BudgetAdds) guard.Add($"записей {_addCalls}, назначено {BudgetAdds}");
        if (_lookupCalls != BudgetLookups) guard.Add($"обращений к потребителю {_lookupCalls}, назначено {BudgetLookups}");
        if (armA.StateAfterFingerprint == armA.StateBeforeFingerprint) guard.Add("состояние плеча A не изменилось записью");
        if (armB.StateAfterFingerprint == armB.StateBeforeFingerprint) guard.Add("состояние плеча B не изменилось записью");
        if (armA.StoreCountAfter != 12) guard.Add($"в памяти плеча A {armA.StoreCountAfter} записей вместо 12");
        if (armB.StoreCountAfter != 12) guard.Add($"в памяти плеча B {armB.StoreCountAfter} записей вместо 12");
        if (armA.BigramFingerprint != armB.BigramFingerprint) guard.Add("запасной путь у плеч различается");
        if (guard.Count > 0)
        {
            Console.Error.WriteLine("ОСТАНОВКА защиты от пустого прогона: " + string.Join("; ", guard));
            return 9;
        }

        // ── Step 7. A reference table of the proximity of the addresses. It is computed by THE HOST
        // of the experiment and not by the product: it explains why the consumer separated or
        // did not separate the addresses, but it is never an answer of an arm. ─────────
        var armADistinct = DistinctAddresses(armA.Addresses);
        var armBDistinct = DistinctAddresses(armB.Addresses);

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            панель = "после обучения: обе памяти наполнены теми же двенадцатью переходами",
            плечо_A = SummaryOf(armA, examCeiling, controlCeiling),
            плечо_B = SummaryOf(armB, examCeiling, controlCeiling),
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            опыт = "P47-PRIMARY-01",
            словарь_набора = SeqCodeNames.Select((n, i) => new { номер = i, имя = n }),
            обучающие_переходы = trainPairs.Select(p => new
            {
                файл = p.FileId, проект = p.ProjectId, позиция = p.Index,
                текущий = $"{p.Current} ({SeqCodeNames[p.Current]})",
                следующий = $"{p.Next} ({SeqCodeNames[p.Next]})",
            }),
            холодная_панель = coldRecords,
            плечо_A = new
            {
                форма_адреса = "вектор файла (22 разряда) + хвост из шести нулей",
                записи = armA.Records, коллизии = armA.Collisions,
                различных_адресов = armADistinct.Count,
                справочная_близость_адресов = PairwiseCosineTable(armADistinct),
            },
            плечо_B = new
            {
                форма_адреса = "вектор файла (22 разряда) + одногорячая отметка текущего предиката на шести позициях",
                записи = armB.Records, коллизии = armB.Collisions,
                различных_адресов = armBDistinct.Count,
                справочная_близость_адресов = PairwiseCosineTable(armBDistinct),
            },
        });

        // ── Step 8. The comparison of the arms by name: what is acquired and what is lost. ─
        var gained = new List<object>();
        var lost = new List<object>();
        foreach (var panel in new[] { "эталонная", "контрольная" })
        {
            var a = armA.Records.Where(r => r.Panel == panel).ToList();
            var b = armB.Records.Where(r => r.Panel == panel).ToList();
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i].Correct == b[i].Correct) continue;
                var row = new
                {
                    панель = panel,
                    файл = a[i].FileId,
                    проект = a[i].ProjectId,
                    текущий = $"{a[i].Current} ({SeqCodeNames[a[i].Current]})",
                    эталон = $"{a[i].Expected} ({SeqCodeNames[a[i].Expected]})",
                    ответ_A = Label(a[i].FinalPrediction),
                    ответ_B = Label(b[i].FinalPrediction),
                };
                if (b[i].Correct) gained.Add(row); else lost.Add(row);
            }
        }

        // ── Step 9. The resources. What was not measured is written so. ─────────────
        var process = Process.GetCurrentProcess();
        WriteJson(Path.Combine(resultRoot, "timing.json"), new
        {
            весь_прогон_мс = Math.Round(wall.Elapsed.TotalMilliseconds, 3),
            плечо_A_запись_мс = Math.Round(armA.FitMs, 3),
            плечо_A_чтение_мс = Math.Round(armA.AskMs, 3),
            плечо_B_запись_мс = Math.Round(armB.FitMs, 3),
            плечо_B_чтение_мс = Math.Round(armB.AskMs, 3),
            плечо_A_выделено_байт = armA.AllocatedBytes,
            плечо_B_выделено_байт = armB.AllocatedBytes,
            как_измерено_выделение = "GC.GetAllocatedBytesForCurrentThread, разность до и после плеча; это выделение потока, а не занятая память",
            пик_рабочего_набора_процесса_байт = process.PeakWorkingSet64,
            процессорное_время_процесса_мс = Math.Round(process.TotalProcessorTime.TotalMilliseconds, 3),
            не_измерено = new[]
            {
                "пик рабочего набора по каждому плечу в отдельности: процесс один, разделить пик между плечами нечем",
                "потребление диска и сети: обращений нет",
                "время сборки проекта: записывается запускателем в build.log, отдельным замером здесь не разбиралось",
            },
        });

        // ── Step 10. The final numbers. ─────────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "metrics.json"), new
        {
            опыт = "P47-PRIMARY-01",
            подслучай = "P47.1",
            вопрос = "вернёт ли различение добавление текущего предиката в адрес памяти кэша предсказания следующего предиката",
            единственный_множитель = "форма адреса памяти: плечо A — вектор файла и хвост из шести нулей; плечо B — тот же вектор файла и одногорячая отметка текущего предиката",
            длина_адреса_в_обоих_плечах = PredicateCacheAddressCopy.AddressDimensions,
            следующий_предикат_в_адрес_не_входит = true,
            бюджет = new
            {
                записей_назначено = BudgetAdds, записей_фактически = _addCalls,
                обращений_к_потребителю_назначено = BudgetLookups, обращений_фактически = _lookupCalls,
                разбор = "4 холодных + по 4 эталонных и 12 контрольных в каждом плече",
                сошлось = _addCalls == BudgetAdds && _lookupCalls == BudgetLookups,
            },
            предел_постоянного_ответа = new
            {
                эталонная_панель = new
                {
                    цели = ExamQueries.Select(q => $"{q.Expected} ({SeqCodeNames[q.Expected]})"),
                    самая_частая_цель = $"{examCeiling.Label} ({SeqCodeNames[examCeiling.Label]})",
                    предел = $"{examCeiling.Count} из {ExamQueries.Length}",
                    предел_долей = Math.Round(examCeiling.Count / (double)ExamQueries.Length, 4),
                    смысл = "ответчик, всегда выдающий одну и ту же самую частую цель, получил бы именно столько; результат на этом уровне различением НЕ является",
                },
                контрольная_панель = new
                {
                    самая_частая_цель = $"{controlCeiling.Label} ({SeqCodeNames[controlCeiling.Label]})",
                    предел = $"{controlCeiling.Count} из {trainPairs.Count}",
                    предел_долей = Math.Round(controlCeiling.Count / (double)trainPairs.Count, 4),
                },
            },
            холодная_панель = new
            {
                верных = coldRecords.Count(r => r.Correct),
                всего = coldRecords.Count,
                отказов = coldRecords.Count(r => r.Refusal),
                ошибочных_ответов = coldRecords.Count(r => !r.Correct && !r.Refusal),
                это_значение_до_для_обоих_плеч = true,
            },
            плечо_A = SummaryOf(armA, examCeiling, controlCeiling),
            плечо_B = SummaryOf(armB, examCeiling, controlCeiling),
            изменение = new
            {
                эталонная_панель = $"{armA.Records.Count(r => r.Panel == "эталонная" && r.Correct)} → {armB.Records.Count(r => r.Panel == "эталонная" && r.Correct)} из {ExamQueries.Length}",
                контрольная_панель = $"{armA.Records.Count(r => r.Panel == "контрольная" && r.Correct)} → {armB.Records.Count(r => r.Panel == "контрольная" && r.Correct)} из {trainPairs.Count}",
                коллизий_адресов = $"{armA.Collisions.Count} → {armB.Collisions.Count}",
                разрушительных_коллизий = $"{armA.Collisions.Count(c => c.Destructive)} → {armB.Collisions.Count(c => c.Destructive)}",
                различных_адресов = $"{armADistinct.Count} → {armBDistinct.Count}",
                приобретено_поимённо = gained,
                потеряно_поимённо = lost,
            },
        });

        Console.WriteLine($"плечо A: эталон {armA.Records.Count(r => r.Panel == "эталонная" && r.Correct)} из 4, " +
                          $"контроли {armA.Records.Count(r => r.Panel == "контрольная" && r.Correct)} из 12, " +
                          $"коллизий {armA.Collisions.Count} (разрушительных {armA.Collisions.Count(c => c.Destructive)})");
        Console.WriteLine($"плечо B: эталон {armB.Records.Count(r => r.Panel == "эталонная" && r.Correct)} из 4, " +
                          $"контроли {armB.Records.Count(r => r.Panel == "контрольная" && r.Correct)} из 12, " +
                          $"коллизий {armB.Collisions.Count} (разрушительных {armB.Collisions.Count(c => c.Destructive)})");
        Console.WriteLine($"предел постоянного ответа: эталон {examCeiling.Count} из 4, контроли {controlCeiling.Count} из 12");
        Console.WriteLine($"бюджет: записей {_addCalls} из {BudgetAdds}, обращений {_lookupCalls} из {BudgetLookups}");
        return 0;
    }

    // The result of one arm.
    private sealed class ArmResult
    {
        public required string Arm { get; init; }
        public required List<QueryRecord> Records { get; init; }
        public required List<CollisionRecord> Collisions { get; init; }
        public required List<float[]> Addresses { get; init; }
        public required string StateBeforeFingerprint { get; init; }
        public required string StateAfterFingerprint { get; init; }
        public required string BigramFingerprint { get; init; }
        public required int StoreCountAfter { get; init; }
        public required double FitMs { get; init; }
        public required double AskMs { get; init; }
        public required long AllocatedBytes { get; init; }
    }

    // The filling of the memory and the questioning of both panels for one arm.
    private static ArmResult FitAndAsk(
        string arm,
        ExperimentsV2.PredicateCache cache,
        List<TransitionPair> trainPairs,
        Dictionary<string, float[]> trainVectors,
        Dictionary<string, float[]> testVectors,
        Dictionary<string, SetFile> testById,
        Func<float[], int, float[]> addressOf,
        string resultRoot)
    {
        var beforeFingerprint = StateFingerprint(cache);
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        var collisions = new List<CollisionRecord>();
        var addresses = new List<float[]>();

        // ── The writing. The real product writer, not a single substitution. ───
        var fitWatch = Stopwatch.StartNew();
        for (int i = 0; i < trainPairs.Count; i++)
        {
            var pair = trainPairs[i];
            var address = addressOf(trainVectors[pair.FileId], pair.Current);
            addresses.Add(address);

            // Before the writing we look whether exactly this address is already taken. This is a fact about
            // the state and not about the product arithmetic: the very
            // numbers of the address are compared.
            var store = ReadStore(cache);
            var occupant = -1;
            for (int s = 0; s < store.Count; s++)
                if (SameAddress(store[s].Item1, address)) { occupant = s; break; }

            cache.Add(address, pair.Next);
            _addCalls++;

            if (occupant >= 0)
            {
                var occupantNext = store[occupant].Item2;
                var destructive = occupantNext != pair.Next;
                collisions.Add(new CollisionRecord(
                    arm, pair.FileId, i, pair.Current, pair.Next, occupant, occupantNext, destructive,
                    destructive
                        ? $"адрес уже занят записью с ответом {Label(occupantNext)}; потребитель сравнивает строго «больше», поэтому при равной близости отвечает ранняя запись, а новая с ответом {Label(pair.Next)} становится недостижимой"
                        : $"адрес уже занят записью с тем же ответом {Label(occupantNext)}; новая запись недостижима, но ответ от этого не меняется"));
            }
        }
        fitWatch.Stop();

        var afterFingerprint = StateFingerprint(cache);
        var storeCountAfter = cache.StoreCount;
        DumpState(Path.Combine(resultRoot, $"states/arm-{arm.ToLowerInvariant()}-after-fit.json"),
                  arm, "после обучения", cache);

        // ── The fallback path. It is built by the real product writer through
        // reflection from the same twelve pairs and is the same in both arms. ───────
        var bigram = InvokeBuildBigram(trainPairs.Select(p => (p.Current, p.Next)).ToList());
        var bigramFingerprint = BigramFingerprint(bigram);

        // ── The reading. First the reference panel, then the control one. ────────────
        var askWatch = Stopwatch.StartNew();
        var records = new List<QueryRecord>();
        foreach (var (fileId, current, expected) in ExamQueries)
            records.Add(Ask("эталонная", arm, testById[fileId], current, expected,
                            addressOf(testVectors[fileId], current), cache, bigram));

        foreach (var pair in trainPairs)
            records.Add(Ask("контрольная", arm,
                            new SetFile(pair.ProjectId, pair.FileId, []),
                            pair.Current, pair.Next,
                            addressOf(trainVectors[pair.FileId], pair.Current), cache, bigram));
        askWatch.Stop();

        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        return new ArmResult
        {
            Arm = arm,
            Records = records,
            Collisions = collisions,
            Addresses = addresses,
            StateBeforeFingerprint = beforeFingerprint,
            StateAfterFingerprint = afterFingerprint,
            BigramFingerprint = bigramFingerprint,
            StoreCountAfter = storeCountAfter,
            FitMs = fitWatch.Elapsed.TotalMilliseconds,
            AskMs = askWatch.Elapsed.TotalMilliseconds,
            AllocatedBytes = allocatedAfter - allocatedBefore,
        };
    }

    // One question to the ordinary product consumer plus the fallback path.
    // The reference answer is passed here ONLY for the comparison and does not get into the mechanism.
    private static QueryRecord Ask(
        string panel, string arm, SetFile file, int current, int expected,
        float[] address, ExperimentsV2.PredicateCache cache,
        Dictionary<int, Dictionary<int, int>> bigram)
    {
        var store = ReadStore(cache);
        var exactPresent = store.Any(e => SameAddress(e.Item1, address));

        var (found, prediction) = cache.Lookup(address);
        _lookupCalls++;

        var fallbackUsed = !found;
        var fallbackPrediction = fallbackUsed
            ? PredicateCacheAddressCopy.ReadBigramFallback(bigram, current)
            : -1;
        var final = found ? prediction : fallbackPrediction;

        return new QueryRecord(
            panel, arm, file.ProjectId, file.FileId, current, expected,
            exactPresent, found, found ? prediction : -1,
            fallbackUsed, fallbackPrediction, final,
            final == expected, final < 0);
    }

    // The summary of one arm for the files of the outcomes.
    private static object SummaryOf(ArmResult arm, (int Label, int Count) examCeiling, (int Label, int Count) controlCeiling)
    {
        var exam = arm.Records.Where(r => r.Panel == "эталонная").ToList();
        var control = arm.Records.Where(r => r.Panel == "контрольная").ToList();
        return new
        {
            плечо = arm.Arm,
            эталонная_панель = new
            {
                верных = exam.Count(r => r.Correct), всего = exam.Count,
                предел_постоянного_ответа = $"{examCeiling.Count} из {exam.Count}",
                предел_превышен = exam.Count(r => r.Correct) > examCeiling.Count,
                отказов = exam.Count(r => r.Refusal),
                ошибочных_ответов = exam.Count(r => !r.Correct && !r.Refusal),
                промахов_памяти = exam.Count(r => !r.CacheFound),
                ушло_в_запасной_путь = exam.Count(r => r.FallbackUsed),
                ответы_рядом_с_эталоном = exam.Select(r => new
                {
                    файл = r.FileId, проект = r.ProjectId,
                    текущий = Label(r.Current), эталон = Label(r.Expected),
                    ответ = Label(r.FinalPrediction), верно = r.Correct,
                }),
            },
            контрольная_панель = new
            {
                верных = control.Count(r => r.Correct), всего = control.Count,
                предел_постоянного_ответа = $"{controlCeiling.Count} из {control.Count}",
                предел_превышен = control.Count(r => r.Correct) > controlCeiling.Count,
                отказов = control.Count(r => r.Refusal),
                ошибочных_ответов = control.Count(r => !r.Correct && !r.Refusal),
                промахов_памяти = control.Count(r => !r.CacheFound),
                ушло_в_запасной_путь = control.Count(r => r.FallbackUsed),
                ответы_рядом_с_эталоном = control.Select(r => new
                {
                    файл = r.FileId, проект = r.ProjectId,
                    текущий = Label(r.Current), эталон = Label(r.Expected),
                    ответ = Label(r.FinalPrediction), верно = r.Correct,
                }),
            },
            коллизий_адресов = arm.Collisions.Count,
            разрушительных_коллизий = arm.Collisions.Count(c => c.Destructive),
            состояние = new
            {
                отпечаток_до = arm.StateBeforeFingerprint,
                отпечаток_после = arm.StateAfterFingerprint,
                изменилось = arm.StateBeforeFingerprint != arm.StateAfterFingerprint,
                записей_после = arm.StoreCountAfter,
            },
            отпечаток_запасного_пути = arm.BigramFingerprint,
        };
    }

    // ── Service parts ───────────────────────────────────────────────────────────

    // The limit of a constant answer: how much an answerer would receive that always gives
    // the most frequent target of the panel. At an equality of frequencies the smaller number is taken.
    private static (int Label, int Count) ConstantAnswerCeiling(List<int> targets)
    {
        var best = targets.GroupBy(t => t)
                          .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                          .First();
        return (best.Key, best.Count());
    }

    private static string Label(int predicate) =>
        predicate < 0 ? "отказ (-1)"
        : predicate < SeqCodeNames.Length ? $"{predicate} ({SeqCodeNames[predicate]})"
        : predicate.ToString(CultureInfo.InvariantCulture);

    // The reading of the private list of the product memory, only for exporting
    // the state and counting the collisions. The accessibility of the product members does not change.
    private static List<(float[], int)> ReadStore(ExperimentsV2.PredicateCache cache)
    {
        var field = typeof(ExperimentsV2.PredicateCache)
            .GetField("_store", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("поле _store у продуктовой памяти не найдено");
        return (List<(float[], int)>)field.GetValue(cache)!;
    }

    // The call of the real product writer of the fallback path through reflection.
    private static Dictionary<int, Dictionary<int, int>> InvokeBuildBigram(List<(int, int)> pairs)
    {
        var method = typeof(ExperimentsV2.E30PredicateCache)
            .GetMethod("BuildBigram", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("метод BuildBigram продуктового класса не найден");
        return (Dictionary<int, Dictionary<int, int>>)method.Invoke(null, [pairs])!;
    }

    private static bool SameAddress(float[] a, float[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    private static List<float[]> DistinctAddresses(List<float[]> addresses)
    {
        var result = new List<float[]>();
        foreach (var a in addresses) if (!result.Any(r => SameAddress(r, a))) result.Add(a);
        return result;
    }

    // A reference cosine proximity computed by THE HOST of the experiment.
    // It is needed only for an explanation in the report: why the consumer separated or
    // did not separate two addresses. It is never an answer of an arm.
    private static double DiagnosticCosine(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++) { dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; }
        var denom = Math.Sqrt(na) * Math.Sqrt(nb);
        return denom < 1e-9 ? 0 : dot / denom;
    }

    private static object PairwiseCosineTable(List<float[]> addresses)
    {
        var rows = new List<object>();
        for (int i = 0; i < addresses.Count; i++)
            for (int j = i + 1; j < addresses.Count; j++)
                rows.Add(new
                {
                    адрес_1 = i, адрес_2 = j,
                    близость = Math.Round(DiagnosticCosine(addresses[i], addresses[j]), 6),
                    порог = Threshold,
                    разделены_потребителем = DiagnosticCosine(addresses[i], addresses[j]) < Threshold,
                });
        return new
        {
            пояснение = "посчитано хозяином опыта для объяснения, ответом плеча не является",
            пары = rows,
        };
    }

    private static string StateFingerprint(ExperimentsV2.PredicateCache cache)
    {
        var store = ReadStore(cache);
        var sb = new StringBuilder();
        foreach (var (vec, pred) in store)
        {
            foreach (var v in vec) sb.Append(v.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            sb.Append("->").Append(pred).Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
    }

    private static string BigramFingerprint(Dictionary<int, Dictionary<int, int>> bigram)
    {
        var sb = new StringBuilder();
        foreach (var current in bigram.Keys.OrderBy(k => k))
        {
            sb.Append(current).Append(':');
            foreach (var next in bigram[current].Keys.OrderBy(k => k))
                sb.Append(next).Append('=').Append(bigram[current][next]).Append(';');
            sb.Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
    }

    private static void DumpState(string path, string arm, string moment, ExperimentsV2.PredicateCache cache)
    {
        var store = ReadStore(cache);
        WriteJson(path, new
        {
            плечо = arm,
            момент = moment,
            единица = "продуктовая память кэша предсказания следующего предиката, 35.ExperimentsV2/Infrastructure/PredicateCache.cs",
            сериализация = "своя: у продуктовой памяти собственного сохранения не существует вовсе",
            записей = store.Count,
            отпечаток = StateFingerprint(cache),
            строки = store.Select((e, i) => new
            {
                номер = i,
                адрес = e.Item1.Select(v => Math.Round(v, 6)),
                ответ = Label(e.Item2),
            }),
        });
    }

    private static string Sha256OfFile(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // Writing a text: UTF-8 without a byte order mark, only LF line feeds.
    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions).Replace("\r\n", "\n") + "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }
}
