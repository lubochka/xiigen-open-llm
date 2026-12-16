// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Reflection;
using ExperimentsV2;

namespace LlmFromScratch.Tests;

// ─────────────────────────────────────────────────────────────────────────────
// A PERMANENT TEST: the current predicate must take part in the address of the memory
// of the next transition.
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS
// The project has a prompter memory, "which action will come next in the code".
// It works like a notebook: an answer lies at an address, and on a question the row
// with the most similar address is taken. The defect was that ONLY the portrait of the file served as
// the address, that is, the shares of the kinds of actions in this file. There is one portrait for the whole file, while
// there are many questions to the file: "what comes after a null reference check?" and "what comes after
// a return of a value?" got into ONE row of the notebook. Several
// answers were written, but it was always the earliest that answered: the others became unreachable.
// The repair adds to the address the mark "and which action is it now?".
//
// WHERE THE DATA COME FROM
// Exactly the data of the experiment "the memory address of the cache that predicts the next predicate"
// (the experiment number P47-PRIMARY-01, the subcase P47.1): four training files, twelve
// transitions, four exam requests. The experiment showed: the training controls
// 8 out of 12 against 12 out of 12, destructive address collisions 4 against 0, not one
// right row lost.
//
// TWO INDEPENDENT SUPPORTS OF THIS TEST
// 1. The exact data of the experiment (checks 1-7). The writer and the reader of the memory here
//    are the real product ones: `PredicateCache.Add` and `PredicateCache.Lookup` with
//    the unchanged similarity threshold 0.85. The assembly of the address is taken from the product.
// 2. The real path of the product (check 8). Through reflection the private
//    pair producer `E30PredicateCache.ExtractPairsWithVecs` is called on a real
//    C# text parsed by the real code parser. This proves that
//    the repair is really connected in the working path and does not just lie next to it.
//
// AN HONEST CAVEAT ABOUT THE PORTRAIT OF THE FILE
// The product entry of building the portrait, `PredicateCache.BuildVector(string)`,
// accepts a TEXT and parses it with the real code parser. The dictionary of the experiment's
// set (0 is a null reference check, 1 is a return of a value, 2 is a load,
// 3 is a save, 4 is a call, 5 is an await) is a local dictionary of the experiment and not
// product numbers, and the real parser does not give out such sequences from a text.
// Therefore for the exact data of the experiment the portrait is computed here by a local
// copy of the same arithmetic (22 positions, screening out the numbers outside the bounds, division by
// the sum), exactly the same way as the experiment itself did it, with a full header. The real
// product assembly of the portrait from a text is checked separately, in check 8.
//
// WHAT THIS TEST DOES NOT PROVE
// It does not prove product readiness: this is a fix of an experimental
// consumer. It does not prove a load of the memory in a new process: this
// memory has no saving of the state at all. It does not prove isolation between
// projects: in the experiment the similarity of foreign addresses is 0.833333 with the threshold 0.85, that is,
// the separation rests on the threshold and not on the construction of the address, and it is not
// asserted here.
// ─────────────────────────────────────────────────────────────────────────────

public sealed class PredicateTransitionAddressLearningTests
{
    // The number of positions of the file portrait. The product constant `new float[22]`
    // in the file 35.ExperimentsV2/Infrastructure/PredicateCache.cs, line 35.
    private const int FileVectorSlots = 22;

    // The similarity threshold. The product default is taken and does NOT change:
    // fitting the threshold is forbidden by the condition of the transfer.
    private const float SimilarityThreshold = 0.85f;

    // ── The local dictionary of the experiment's set (not product designations) ──────────
    private const int NullCheck = 0;  // a null reference check
    private const int Return    = 1;  // a return of a value
    private const int Load      = 2;  // a load
    private const int Save      = 3;  // a save
    private const int Call      = 4;  // a call
    private const int Await     = 5;  // an await

    // The human names of the numbers are needed so that the failure messages are readable.
    private static string Name(int predicate) => predicate switch
    {
        NullCheck => "проверка на пустую ссылку",
        Return    => "возврат значения",
        Load      => "загрузка",
        Save      => "сохранение",
        Call      => "вызов",
        Await     => "ожидание",
        -1        => "отказ памяти",
        _         => $"номер {predicate}",
    };

    // One question to the memory: in which file, of which project, which action is it now
    // and which action must be named next.
    private sealed record Question(string File, string Project, int Current, int Expected);

    // One answer of the memory to one question.
    private sealed record Answer(Question Question, int Predicted, bool Found)
    {
        public bool Ok => Predicted == Question.Expected;

        // A readable string for the failure message.
        public string Human =>
            $"файл {Question.File} (проект {Question.Project}), сейчас "
            + $"{Name(Question.Current)} -> ожидалось {Name(Question.Expected)}, "
            + $"память ответила {Name(Predicted)}";
    }

    // The four training files of the experiment in the same order of submission. The order is important:
    // it is precisely what determined whose early record occupied the common address.
    private static readonly (string File, string Project, int[] Sequence)[] TrainingFiles =
    [
        ("f1", "A", [NullCheck, Return, NullCheck, Return]),
        ("f2", "A", [Load, Save, Load, Save]),
        ("f3", "B", [NullCheck, Save, NullCheck, Save]),
        ("f4", "B", [Call, Await, Call, Await]),
    ];

    // The four exam files of the experiment. They do not overlap with the training ones by source.
    private static readonly (string File, string Project, int[] Sequence)[] ExamFiles =
    [
        ("t1", "A", [NullCheck, Return]),
        ("t2", "A", [Load, Save]),
        ("t3", "B", [NullCheck, Save]),
        ("t4", "B", [Call, Await]),
    ];

    // The four rows that were corrected in the experiment, by name: in all
    // four the old rule repeated the answer of the FIRST transition of its file.
    private static readonly Question[] FourNamedRows =
    [
        new("f1", "A", Return, NullCheck),  // f1: after a return of a value -> a null reference check
        new("f2", "A", Save,   Load),       // f2: after a save              -> a load
        new("f3", "B", Save,   NullCheck),  // f3: after a save              -> a null reference check
        new("f4", "B", Await,  Call),       // f4: after an await            -> a call
    ];

    // ── The assembly of the address: the product one and the former one ────────────────────────────────

    // The product assembly of the transition address, if the product already has it.
    // It is looked for by name, so the test file compiles the same way both before the repair
    // and after it: before the repair the method does not exist, and the test fails on the VALUES and not on
    // the compilation.
    private static readonly MethodInfo? ProductionAddressBuilder =
        typeof(E30PredicateCache).GetMethod(
            "BuildTransitionAddress",
            BindingFlags.Public | BindingFlags.Static,
            null,
            [typeof(float[]), typeof(int)],
            null);

    // The address that the product builds now. While there is no product assembly, the product
    // in fact uses one portrait of a file for all its pairs: this is precisely
    // the defect recorded in the file 35.ExperimentsV2/Experiments/E30PredicateCache.cs,
    // line 100 (one `BuildVector` per file) and lines 45 and 50 (the write and the read
    // by this one address).
    private static float[] ProductionAddress(float[] fileVector, int currentPredicate)
        => ProductionAddressBuilder is null
            ? fileVector
            : (float[])ProductionAddressBuilder.Invoke(
                null, new object[] { fileVector, currentPredicate })!;

    // The former address rule kept as a reference sample: the address equals
    // the portrait of the file, the current action is not a part of it. It stays in the test
    // forever, so that it is visible that the data set really shows
    // the defect and so that the test does not turn into an empty one.
    private static float[] FileOnlyAddress(float[] fileVector, int currentPredicate)
        => fileVector;

    // ── A local copy of the arithmetic of the file portrait ─────────────────────────────
    // It repeats `PredicateCache.BuildVector`, lines 35-41, line by line: an array of exactly
    // 22 positions, screening out the numbers outside the bounds, adding one per occurrence,
    // dividing each position by the sum. Only the call of the code parser is not carried over:
    // the set of the experiment gives the sequences of actions directly.
    private static float[] BuildFilePortrait(IReadOnlyList<int> predicates)
    {
        var vec = new float[FileVectorSlots];
        if (predicates.Count == 0) return vec;
        foreach (var p in predicates) if (p >= 0 && p < FileVectorSlots) vec[p]++;
        float total = vec.Sum();
        if (total > 0) for (int i = 0; i < FileVectorSlots; i++) vec[i] /= total;
        return vec;
    }

    // The transitions of a file: from a sequence of actions the pairs
    // "now -> next" are obtained.
    private static IEnumerable<Question> Transitions(
        (string File, string Project, int[] Sequence) file)
    {
        for (int i = 0; i < file.Sequence.Length - 1; i++)
            yield return new Question(
                file.File, file.Project, file.Sequence[i], file.Sequence[i + 1]);
    }

    // The result of one full run of the memory with the given assembly of the address.
    private sealed record MemoryRun(
        List<Answer> Retention,          // the readings of the twelve training transitions
        List<Answer> Exam,               // the four exam readings
        int Writes,                      // how many real records were made
        int DistinctAddresses,           // how many distinct addresses are occupied
        int Collisions,                  // how many records landed on an occupied address
        int DestructiveCollisions,       // of them, with ANOTHER answer in the early record
        HashSet<int> AddressLengths);    // all the lengths of addresses encountered

    // A full run: training by real product records, then reading
    // by the real product consumer. The reference answer is nowhere substituted into the answer
    // of the memory: it takes part only in the comparison of an answer already received.
    private static MemoryRun RunMemory(Func<float[], int, float[]> address)
    {
        // The real product memory with the unchanged similarity threshold.
        var cache = new PredicateCache(threshold: SimilarityThreshold);

        // The list of the already occupied addresses together with the answer of the EARLIEST record:
        // it is precisely the early record that covers the address with an equal similarity.
        var occupied = new List<(float[] Address, int FirstAnswer)>();

        int writes = 0, collisions = 0, destructive = 0;
        var lengths = new HashSet<int>();

        // ── The training: twelve real records ──────────────────────────
        foreach (var file in TrainingFiles)
        {
            // The portrait of a file is computed once per file, the same way as in the product.
            var portrait = BuildFilePortrait(file.Sequence);

            foreach (var q in Transitions(file))
            {
                // The address is built FOR EACH pair: this is precisely the difference under check.
                var addr = address(portrait, q.Current);
                lengths.Add(addr.Length);

                // The accounting of collisions: whether the address matched an already occupied one and whether the early
                // record carries another answer.
                int existing = occupied.FindIndex(e => SameAddress(e.Address, addr));
                if (existing >= 0)
                {
                    collisions++;
                    if (occupied[existing].FirstAnswer != q.Expected) destructive++;
                }
                else occupied.Add((addr, q.Expected));

                // The real product writer.
                cache.Add(addr, q.Expected);
                writes++;
            }
        }

        // ── Reading the training transitions: the retention of what was learned ─────────────────
        var retention = new List<Answer>();
        foreach (var file in TrainingFiles)
        {
            var portrait = BuildFilePortrait(file.Sequence);
            foreach (var q in Transitions(file))
            {
                var query = address(portrait, q.Current);
                lengths.Add(query.Length);
                var (found, predicted) = cache.Lookup(query);
                retention.Add(new Answer(q, predicted, found));
            }
        }

        // ── Reading the exam requests ────────────────────────────────
        var exam = new List<Answer>();
        foreach (var file in ExamFiles)
        {
            var portrait = BuildFilePortrait(file.Sequence);
            foreach (var q in Transitions(file))
            {
                var query = address(portrait, q.Current);
                lengths.Add(query.Length);
                var (found, predicted) = cache.Lookup(query);
                exam.Add(new Answer(q, predicted, found));
            }
        }

        return new MemoryRun(
            retention, exam, writes, occupied.Count, collisions, destructive, lengths);
    }

    // An exact match of addresses: first the length, then each position.
    private static bool SameAddress(float[] a, float[] b)
        => a.Length == b.Length && a.SequenceEqual(b);

    // A readable list of wrong answers for the failure message.
    private static string Failures(IEnumerable<Answer> answers)
        => string.Join("; ", answers.Where(a => !a.Ok).Select(a => a.Human));

    // ─────────────────────────────────────────────────────────────────────────
    // Check 1. The retention of what was learned: twelve transitions out of twelve.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void AddressWithCurrentPredicate_HoldsAllTwelveLearnedTransitions()
    {
        var run = RunMemory(ProductionAddress);

        // All twelve real training records took place.
        Assert.Equal(12, run.Writes);

        // All twelve training transitions are read back correctly.
        int correct = run.Retention.Count(a => a.Ok);
        Assert.True(
            correct == 12,
            $"Удержание выученного: верно {correct} из 12. Неверные строки: "
            + $"{Failures(run.Retention)}. Пока текущее действие не входит в адрес, "
            + "разные вопросы к одному файлу попадают в одну строку памяти и "
            + "отвечает самая ранняя запись.");

        // There must be no refusals of the memory: an address is always found.
        Assert.Empty(run.Retention.Where(a => !a.Found));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 2. The exam: four requests out of four.
    // HONESTLY: this check does NOT distinguish the old and the new rule: in the experiment both
    // arms gave 4 out of 4, because the old rule had no room left on this panel.
    // Here it stands as a protection against a worsening and not as a proof
    // of a gain.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void AddressWithCurrentPredicate_AnswersAllFourExamQueries()
    {
        var run = RunMemory(ProductionAddress);

        int correct = run.Exam.Count(a => a.Ok);
        Assert.True(
            correct == 4,
            $"Экзамен: верно {correct} из 4. Неверные строки: {Failures(run.Exam)}.");

        Assert.Empty(run.Exam.Where(a => !a.Found));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 3. Destructive address collisions disappear: 4 against 0.
    // Harmless matches of the same answers are NOT declared errors.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void AddressWithCurrentPredicate_RemovesTheFourDestructiveCollisions()
    {
        var oldRule = RunMemory(FileOnlyAddress);
        var current = RunMemory(ProductionAddress);

        // The reference sample: the former rule really gives four
        // destructive collisions on these data.
        Assert.Equal(4, oldRule.DestructiveCollisions);

        // The repair: not one destructive collision.
        Assert.True(
            current.DestructiveCollisions == 0,
            $"Разрушительных коллизий адресов {current.DestructiveCollisions} "
            + "вместо 0. Разрушительная коллизия — это когда занявшая адрес ранняя "
            + "запись несёт ДРУГОЙ ответ, и правильная запись становится "
            + "недостижимой.");

        // There is now one address for each pair "the file and the current action": 8 instead of 4.
        Assert.Equal(4, oldRule.DistinctAddresses);
        Assert.Equal(8, current.DistinctAddresses);

        // The four remaining matches are harmless: they repeat an already written
        // answer (the third transition of each file matches the first). This is not an error.
        Assert.Equal(4, current.Collisions);
        Assert.Equal(8, oldRule.Collisions);

        // Not one row is lost: there are still twelve records.
        Assert.Equal(12, current.Writes);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 4. Not one formerly right answer is lost.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void AddressWithCurrentPredicate_KeepsEveryAnswerTheOldRuleAlreadyGotRight()
    {
        var oldRule = RunMemory(FileOnlyAddress);
        var current = RunMemory(ProductionAddress);

        // The formerly right rows are the eight that the old rule already answered correctly.
        var previouslyCorrect = oldRule.Retention.Where(a => a.Ok).Select(a => a.Question).ToList();
        Assert.Equal(8, previouslyCorrect.Count);

        // Each of them must stay right.
        var lost = new List<string>();
        foreach (var q in previouslyCorrect)
        {
            var now = current.Retention.First(a => a.Question == q);
            if (!now.Ok) lost.Add(now.Human);
        }

        Assert.True(
            lost.Count == 0,
            $"Потеряно прежде верных строк: {lost.Count}. Это: {string.Join("; ", lost)}.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 5. The four corrected rows by name.
    // This is the main check of the transfer: it is precisely these four questions that the old rule
    // answered with the answer of the first transition of their file.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void FourNamedRows_WrongUnderTheOldRule_AreAnsweredCorrectlyNow()
    {
        var oldRule = RunMemory(FileOnlyAddress);
        var current = RunMemory(ProductionAddress);

        var stillWrong = new List<string>();
        foreach (var expectedRow in FourNamedRows)
        {
            // The row must be present in the set: otherwise the data have diverged from the experiment.
            var before = oldRule.Retention.First(a => a.Question == expectedRow);
            var after  = current.Retention.First(a => a.Question == expectedRow);

            // The reference sample: with the old rule this row was wrong.
            Assert.False(
                before.Ok,
                $"Ожидалось, что при старом правиле строка «{before.Human}» неверна, "
                + "но она верна. Значит набор данных больше не показывает дефект.");

            // The repair: now it is right.
            if (!after.Ok) stillWrong.Add(after.Human);
        }

        Assert.True(
            stillWrong.Count == 0,
            $"Из четырёх поимённо исправляемых строк остались неверными "
            + $"{stillWrong.Count}: {string.Join("; ", stillWrong)}.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 6. The reference sample of the defect: the former rule gives 8 out of 12.
    // This check holds both before the repair and after it. It exists so that
    // check 1 cannot become empty: if the data set stops showing
    // the defect, this will be visible here at once.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void OldFileOnlyRule_StillShowsTheDefectOnExactlyThisData()
    {
        var oldRule = RunMemory(FileOnlyAddress);

        Assert.Equal(12, oldRule.Writes);
        Assert.Equal(8, oldRule.Retention.Count(a => a.Ok));
        Assert.Equal(4, oldRule.Retention.Count(a => !a.Ok));

        // On the exam the old rule also gives 4 out of 4: there is no distinction here.
        Assert.Equal(4, oldRule.Exam.Count(a => a.Ok));

        // Each of the four wrong rows is the answer of the first transition of the file.
        foreach (var expectedRow in FourNamedRows)
            Assert.False(oldRule.Retention.First(a => a.Question == expectedRow).Ok);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 7. All the addresses of one run have one length.
    // The similarity measure `CosineSim` loops over the length of the FIRST vector, so
    // an address of another length in the same store would mean reading beyond the bounds of the array.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void EveryAddressInOneRun_HasExactlyOneLength()
    {
        var current = RunMemory(ProductionAddress);

        Assert.True(
            current.AddressLengths.Count == 1,
            "В одном прогоне встретились адреса разной длины: "
            + $"{string.Join(", ", current.AddressLengths.OrderBy(x => x))}. "
            + "Мера похожести идёт по длине первого вектора, поэтому разные длины "
            + "в одном хранилище дают чтение за границей массива.");

        // With the product assembly connected the length must be 44: 22 positions
        // of the file portrait and 22 positions of the block of the current action.
        if (ProductionAddressBuilder is not null)
            Assert.Equal(44, current.AddressLengths.Single());
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 8. The repair is connected in the real path of the product.
    // Through reflection the private pair producer is called on a real
    // C# text parsed by the real code parser. The requirement: inside one file
    // different current actions must give DIFFERENT addresses, and the same
    // current actions one and the same address.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void ProductionPairProducer_GivesOneAddressPerCurrentPredicate()
    {
        // Two real C# files. Each gives a sequence of actions in
        // which there are several DIFFERENT current actions.
        const string readerSource = """
            public sealed class Reader
            {
                public int Read(string? source)
                {
                    if (source == null) { return 0; }
                    var length = source.Length;
                    Log(length);
                    return length;
                }

                private static void Log(int value) { }
            }
            """;

        const string writerSource = """
            public sealed class Writer
            {
                public int Save(string? payload)
                {
                    if (payload == null) { return 0; }
                    var prepared = payload.Trim();
                    Store(prepared);
                    return prepared.Length;
                }

                private static void Store(string value) { }
            }
            """;

        var files = new List<(string Path, string Text)>
        {
            ("Reader.cs", readerSource),
            ("Writer.cs", writerSource),
        };

        // The private pair producer of the product. It exists both before the repair and after it,
        // so this check fails precisely on the VALUES.
        var producer = typeof(E30PredicateCache).GetMethod(
            "ExtractPairsWithVecs", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(producer);

        var produced = producer!.Invoke(null, new object[] { files });
        Assert.NotNull(produced);

        // The pairs are read by reflection: the type of a pair is private, we read the fields by names.
        var rows = new List<(int Index, float[] Vec, int Current, int Next)>();
        int index = 0;
        foreach (var item in (System.Collections.IEnumerable)produced!)
        {
            var type    = item!.GetType();
            var vec     = (float[])type.GetProperty("Vec")!.GetValue(item)!;
            var current = (int)type.GetProperty("Current")!.GetValue(item)!;
            var next    = (int)type.GetProperty("Next")!.GetValue(item)!;
            rows.Add((index++, vec, current, next));
        }

        Assert.NotEmpty(rows);

        // The pairs of one file go in a row, so the file is determined by the portrait:
        // inside a file the portrait is one and the same. We group by the number of the file, taking
        // as the boundary the place where the length or the content of the unchanging part changes.
        // Simpler and more reliable: we check pairwise all the rows of one set
        // "the same file" through the equality of the first 22 positions of the address.
        int filesWithTwoDistinctCurrents = 0;
        var sameFileGroups = rows
            .GroupBy(r => string.Join(",", r.Vec.Take(FileVectorSlots)))
            .ToList();

        foreach (var group in sameFileGroups)
        {
            var list = group.ToList();
            var distinctCurrents = list.Select(r => r.Current).Distinct().ToList();
            if (distinctCurrents.Count >= 2) filesWithTwoDistinctCurrents++;

            foreach (var a in list)
                foreach (var b in list)
                {
                    if (a.Index == b.Index) continue;

                    if (a.Current == b.Current)
                        Assert.True(
                            SameAddress(a.Vec, b.Vec),
                            "Один файл и одно текущее действие "
                            + $"({Name(a.Current)}) дали РАЗНЫЕ адреса. Тогда одно и "
                            + "то же выученное соответствие легло бы в две строки памяти.");
                    else
                        Assert.True(
                            !SameAddress(a.Vec, b.Vec),
                            "Один файл, но разные текущие действия "
                            + $"({Name(a.Current)} и {Name(b.Current)}) дали ОДИН адрес. "
                            + "Значит текущее действие не участвует в адресе: разные "
                            + "вопросы к файлу попадут в одну строку памяти и ответит "
                            + "самая ранняя запись.");
                }
        }

        // A protection against an empty check: at least one file must give two different
        // current actions, otherwise there was nothing to compare.
        Assert.True(
            filesWithTwoDistinctCurrents >= 1,
            "Ни один файл набора не дал двух разных текущих действий, поэтому "
            + "проверка подключения ничего не проверила. Нужен другой текст файла.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Check 9. A number of the current action outside the range is recorded and not
    // silently discarded.
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void CurrentPredicateOutOfRange_IsReportedNotSilentlyDropped()
    {
        Assert.NotNull(ProductionAddressBuilder);

        // The flag "the number fitted into the block" must be available to the caller,
        // otherwise such a number cannot be counted and shown in the report.
        var encodable = typeof(E30PredicateCache).GetMethod(
            "IsCurrentPredicateEncodable",
            BindingFlags.Public | BindingFlags.Static,
            null,
            [typeof(int)],
            null);
        Assert.NotNull(encodable);

        // A number inside the mechanism's own range fits.
        Assert.True((bool)encodable!.Invoke(null, new object[] { Save })!);

        // The numbers outside the range 0..21 do not fit and must be visible as
        // a separate case.
        Assert.False((bool)encodable.Invoke(null, new object[] { 22 })!);
        Assert.False((bool)encodable.Invoke(null, new object[] { -1 })!);

        // The address still keeps the same length, and the block of the current action stays zero:
        // the row is not lost, but no false distinction appears either.
        var portrait = BuildFilePortrait(TrainingFiles[0].Sequence);
        var address  = ProductionAddress(portrait, 99);
        Assert.Equal(44, address.Length);
        for (int i = FileVectorSlots; i < address.Length; i++)
            Assert.Equal(0f, address[i]);
    }
}
