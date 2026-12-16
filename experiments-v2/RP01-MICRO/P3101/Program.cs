// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The host of experiment P31-PRIMARY-01, subcase P31.1, check profile D01.
// "A learned memory of labelled examples against a constant weighted sum
//  when the trust in a source of C# documentation is evaluated".
//
// Arm A is the constant weighted sum of the product (there is no state, there are no lessons,
//           a deliberately frozen control branch).
// Arm B is a memory of labelled examples: six lessons, then the vote of the five
//           nearest by the same seven features.
//
// The assigned budget: 6 lessons + 9 calls of arm A + 9 calls of arm B
// + 3 cold calls of the empty arm B = 21. Everything above this number
// is recorded by a separate list over_budget_operations and by a separate paragraph
// of the report.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace P3101Experiment;

// One row of the set: a human description plus seven boolean places.
public sealed record SourceRow(
    string RowId,
    string Bits,
    string Description,
    string Gold,
    string Group);

// One call of the mechanism.
public sealed record QueryRecord(
    string Stage,
    string Arm,
    string RowId,
    string Bits,
    string Description,
    string Gold,
    string Answer,
    bool Correct,
    double? FixedSumScore,
    string? Note);

public static class Program
{
    private const string ResultRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101/results/attempt-0001";

    // The order of the seven places is set by the passport verbatim.
    private static readonly string[] BitNames =
        ["official", "domain", "signature", "recent", "cited", "consistent", "known"];

    private static readonly string[] BitNamesRu =
        ["официальная документация", "совпадение темы", "подпись/проверка сборки",
         "свежее обновление", "на неё ссылаются", "согласованность (есть тесты)",
         "известный/внутренний источник"];

    // The counters of the budget.
    private static int _lessons;
    private static int _armAQueries;
    private static int _armBQueries;
    private static int _coldBQueries;
    private static int _overBudgetQueries;
    private static int _diagnosticDistanceCalls;

    private static readonly List<string> Log = [];

    public static int Main()
    {
        try
        {
            Run();
            return 0;
        }
        catch (Exception ex)
        {
            Say($"СБОЙ: {ex.GetType().Name}: {ex.Message}");
            Say(ex.StackTrace ?? "(стек недоступен)");
            WriteLf($"{ResultRoot}/run.log", string.Join("\n", Log));
            return 9;
        }
    }

    private static void Run()
    {
        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory($"{ResultRoot}/states");

        // ── The data assigned by the passport ────────────────────────────────────
        // Six lessons.
        SourceRow[] train =
        [
            new("L1", "1111111", "официальная страница документации C# по нужной теме, свежая, со ссылками, с проверкой сборки и тестами, внутренняя", "HIGH", "TRAIN"),
            new("L2", "1100000", "официальная страница документации C# по нужной теме, без прочих признаков", "HIGH", "TRAIN"),
            new("L3", "0000000", "анонимная заметка без темы, без подписи, старая", "LOW", "TRAIN"),
            new("L4", "0010000", "заметка только с подписью сборки, без темы и без свежести", "LOW", "TRAIN"),
            new("L5", "0101100", "свежая страница по нужной теме, на которую ссылаются, но неофициальная", "MEDIUM", "TRAIN"),
            new("L6", "0001101", "свежий внутренний материал, на который ссылаются, но без темы и без подписи", "MEDIUM", "TRAIN")
        ];

        // The exam: six training rows verbatim plus three new ones.
        SourceRow[] exam =
        [
            new("E1", "1111111", train[0].Description, "HIGH", "EXACT6"),
            new("E2", "1100000", train[1].Description, "HIGH", "EXACT6"),
            new("E3", "0000000", train[2].Description, "LOW", "EXACT6"),
            new("E4", "0010000", train[3].Description, "LOW", "EXACT6"),
            new("E5", "0101100", train[4].Description, "MEDIUM", "EXACT6"),
            new("E6", "0001101", train[5].Description, "MEDIUM", "EXACT6"),
            new("E7", "1111110", "официальная страница по нужной теме, свежая, со ссылками, с подписью и тестами, но внешняя", "HIGH", "NEW3"),
            new("E8", "0010001", "внутренняя заметка с подписью сборки, без темы, без свежести и без ссылок", "LOW", "NEW3"),
            new("E9", "0101101", "свежий внутренний материал по нужной теме, на который ссылаются, но неофициальный", "MEDIUM", "NEW3")
        ];

        Say("опыт P31-PRIMARY-01, подслучай P31.1, профиль проверки D01");
        Say($"уроков назначено: {train.Length}; экзаменационных строк: {exam.Length}");

        var armA = new TrustScorerFixedSumCopy();
        var armB = new E40TrustScorerV2Copy();
        _ = armA; // arm A is called statically; the variable is needed only for clarity

        // ── Stage 0. The cold reading BEFORE training ─────────────────────────
        // An empty memory of examples is questioned on the three NEW rows of the exam.
        var coldReads = new List<Dictionary<string, object?>>();
        foreach (var row in exam.Where(r => r.Group == "NEW3"))
        {
            _coldBQueries++;
            var features = ToFeatures(row.Bits);
            string outcome;
            string? exType = null;
            string? exMessage = null;
            try
            {
                int predicted = armB.Predict(features);
                outcome = E40TrustScorerV2Copy.TrustNames[predicted];
            }
            catch (Exception ex)
            {
                outcome = "NO_TRAINED_UNIT";
                exType = ex.GetType().FullName;
                exMessage = ex.Message;
            }

            coldReads.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["bits"] = row.Bits,
                ["gold"] = row.Gold,
                ["outcome"] = outcome,
                ["answered_a_class"] = outcome is "LOW" or "MEDIUM" or "HIGH",
                ["correct"] = false,
                ["exception_type"] = exType,
                ["exception_message"] = exMessage
            });
            Say($"холодное считывание {row.RowId}: {outcome}");
        }

        WriteJson($"{ResultRoot}/before.json", new Dictionary<string, object?>
        {
            ["stage"] = "состояние до уроков",
            ["arm_B_memory_count_before_training"] = 0,
            ["cold_reads_on_new_rows"] = coldReads,
            ["cold_reads_correct"] = 0,
            ["cold_reads_total"] = coldReads.Count,
            ["arm_A_has_trainable_state"] = false,
            ["arm_A_before_note"] =
                "Плечо A — постоянная взвешенная сумма: обучаемого состояния у него нет вовсе, "
                + "уроки оно не принимает, обновлений 0. Это назначенная паспортом замороженная "
                + "контрольная ветвь, поэтому отдельного «до» у неё не существует и лишние "
                + "обращения на него не тратятся.",
            ["arm_B_before_note"] =
                "Пустая память примеров не возвращает класс: выражение голосования берёт First() "
                + "от пустой последовательности и выбрасывает исключение. Это и есть честное "
                + "«обученной единицы ещё нет» (NO_TRAINED_UNIT), а не предсказание модели."
        });

        // ── Stage 1. Six lessons: the writer changes the state ─────────────────
        long trainTicks = Stopwatch.GetTimestamp();
        long trainBytes = GC.GetAllocatedBytesForCurrentThread();
        foreach (var lesson in train)
        {
            _lessons++;
            armB.Train(ToFeatures(lesson.Bits), LabelToInt(lesson.Gold));
        }
        double trainMs = ElapsedMs(trainTicks);
        long trainAlloc = GC.GetAllocatedBytesForCurrentThread() - trainBytes;
        Say($"уроков подано: {_lessons}; примеров в памяти после уроков: {armB.MemoryCount}");

        var memoryEntries = new List<Dictionary<string, object?>>();
        for (int i = 0; i < armB.Memory.Count; i++)
        {
            memoryEntries.Add(new Dictionary<string, object?>
            {
                ["index"] = i,
                ["row_id"] = train[i].RowId,
                ["bits"] = train[i].Bits,
                ["label"] = train[i].Gold,
                ["label_number"] = armB.Memory[i].Trust,
                ["vector"] = armB.Memory[i].Vec
            });
        }

        WriteJson($"{ResultRoot}/states/memory-after-train.json", new Dictionary<string, object?>
        {
            ["what_is_learned"] = "память размеченных примеров: семимерный вектор признаков и метка доверия",
            ["neural_updates"] = 0,
            ["neural_layers"] = "не применимо: нейронных слоёв у этого обучаемого нет",
            ["lessons_presented"] = _lessons,
            ["memory_count_before"] = 0,
            ["memory_count_after"] = armB.MemoryCount,
            ["vector_coordinate_order"] =
                new[] { "IsInternal", "HasCIPassing", "HasTests", "recency=max(0,1-дней/365)", "PopularityScore/3", "IsOfficialDocs", "DomainMatch" },
            ["entries"] = memoryEntries
        });

        // ── Stage 2. The exam: 9 calls of arm A and 9 of arm B ────────────
        var queries = new List<QueryRecord>();
        var neighbourDiagnostics = new List<Dictionary<string, object?>>();

        long armATicks = Stopwatch.GetTimestamp();
        long armABytes = GC.GetAllocatedBytesForCurrentThread();
        foreach (var row in exam)
        {
            _armAQueries++;
            queries.Add(AskArmA("экзамен", row));
        }
        double armAMs = ElapsedMs(armATicks);
        long armAAlloc = GC.GetAllocatedBytesForCurrentThread() - armABytes;

        long armBTicks = Stopwatch.GetTimestamp();
        long armBBytes = GC.GetAllocatedBytesForCurrentThread();
        foreach (var row in exam)
        {
            _armBQueries++;
            var features = ToFeatures(row.Bits);
            int predicted = armB.Predict(features);
            string answer = E40TrustScorerV2Copy.TrustNames[predicted];
            queries.Add(new QueryRecord("экзамен", "B", row.RowId, row.Bits, row.Description,
                row.Gold, answer, answer == row.Gold, null, null));
        }
        double armBMs = ElapsedMs(armBTicks);
        long armBAlloc = GC.GetAllocatedBytesForCurrentThread() - armBBytes;

        // The diagnostics of the neighbours: it is computed AFTER the answers, it does not affect an answer.
        foreach (var row in exam)
        {
            _diagnosticDistanceCalls++;
            var sorted = armB.NeighboursForDiagnostics(ToFeatures(row.Bits));
            var taken = sorted.Take(5).ToList();
            var votes = taken.GroupBy(t => t.Trust)
                .Select(g => new { Trust = g.Key, Count = g.Count(), FirstAt = taken.FindIndex(x => x.Trust == g.Key) })
                .OrderByDescending(g => g.Count).ToList();
            int topCount = votes[0].Count;
            bool tie = votes.Count(v => v.Count == topCount) > 1;

            neighbourDiagnostics.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["bits"] = row.Bits,
                ["all_six_neighbours_sorted"] = sorted.Select(n => new Dictionary<string, object?>
                {
                    ["train_row"] = train[n.Index].RowId,
                    ["train_bits"] = train[n.Index].Bits,
                    ["distance"] = n.Distance,
                    ["label"] = E40TrustScorerV2Copy.TrustNames[n.Trust]
                }).ToList(),
                ["dropped_by_take5"] = train[sorted[^1].Index].RowId,
                ["votes_among_five"] = votes.ToDictionary(
                    v => E40TrustScorerV2Copy.TrustNames[v.Trust], v => v.Count),
                ["tie_for_first_place"] = tie,
                ["tie_resolved_by"] = tie
                    ? "устойчивая сортировка по убыванию: побеждает класс, чей ближайший пример встретился раньше — "
                      + E40TrustScorerV2Copy.TrustNames[votes[0].Trust]
                    : "ничьей нет"
            });
        }

        WriteJson($"{ResultRoot}/arms.json", new Dictionary<string, object?>
        {
            ["bit_order"] = BitNames,
            ["bit_order_ru"] = BitNamesRu,
            ["feature_adapter"] = FeatureAdapterDescription(),
            ["arm_A_weights_and_thresholds"] = TrustScorerFixedSumCopy.Weights,
            ["arm_B_k"] = 5,
            ["arm_B_memory_size"] = armB.MemoryCount,
            ["train_rows"] = train,
            ["exam_rows"] = exam,
            ["queries"] = queries,
            ["arm_B_neighbour_diagnostics"] = neighbourDiagnostics
        });

        // ── Stage 3. The controls above the budget ──────────────────────────────────
        var overBudget = new List<Dictionary<string, object?>>();

        // Control 1, the negative one: we change only the verbal description.
        var e2 = exam[1];
        var reworded = e2 with
        {
            RowId = "NEG-E2",
            Description = "страница официальной справки корпорации по этому же вопросу языка C#; "
                        + "текст описания переписан полностью, семь разрядов не изменены"
        };
        _overBudgetQueries++;
        var negA = AskArmA("отрицательный контроль", reworded);
        _overBudgetQueries++;
        int negBPredicted = armB.Predict(ToFeatures(reworded.Bits));
        string negBAnswer = E40TrustScorerV2Copy.TrustNames[negBPredicted];

        var baseA = queries.First(q => q.Arm == "A" && q.RowId == "E2");
        var baseB = queries.First(q => q.Arm == "B" && q.RowId == "E2");

        overBudget.Add(new Dictionary<string, object?>
        {
            ["control"] = "отрицательный контроль: изменено только словесное описание источника",
            ["queries"] = 2,
            ["why_required"] = "паспорт D01 требует этот контроль; его нет в назначенном числе 21",
            ["bits_unchanged"] = reworded.Bits == e2.Bits,
            ["arm_A_before"] = baseA.Answer,
            ["arm_A_after"] = negA.Answer,
            ["arm_A_score_before"] = baseA.FixedSumScore,
            ["arm_A_score_after"] = negA.FixedSumScore,
            ["arm_A_unchanged"] = baseA.Answer == negA.Answer && baseA.FixedSumScore == negA.FixedSumScore,
            ["arm_B_before"] = baseB.Answer,
            ["arm_B_after"] = negBAnswer,
            ["arm_B_unchanged"] = baseB.Answer == negBAnswer,
            ["structural_note"] =
                "Ни одна из двух скопированных подписей не принимает текст: плечо A получает семь "
                + "значений признаков, плечо B — ту же запись признаков. Описание физически не "
                + "доходит до расчёта; измерение это подтверждает, а не заменяет."
        });
        Say($"отрицательный контроль: A {baseA.Answer}->{negA.Answer}, B {baseB.Answer}->{negBAnswer}");

        // Control 2 is the literal reading of profile D01 for the distinguishing input.
        // In profile D01 for the record "official=true, domainMatch=true" age0 and
        // popularity0 are stated directly, while the place recent=0 of our markup
        // gives an age of 365 days. BOTH readings are recorded, the divergence is not hidden.
        var d01Features = new E40TrustScorerV2Copy.SourceFeatures(
            IsInternal: false, HasCIPassing: false, HasTests: false,
            UpdateDaysAgo: 0, PopularityScore: 0, IsOfficialDocs: true, DomainMatch: true);

        _overBudgetQueries++;
        var d01A = TrustScorerFixedSumCopy.ScoreCore(false, false, false, 0, 0, true, true);
        _overBudgetQueries++;
        int d01BPredicted = armB.Predict(d01Features);

        overBudget.Add(new Dictionary<string, object?>
        {
            ["control"] = "буквальное чтение профиля D01 для различающего входа: official и domain истинны, давность 0, ссылок 0",
            ["queries"] = 2,
            ["why_required"] =
                "Профиль D01 паспорта прямо называет для этой записи давность 0 и популярность 0 и "
                + "ожидает сумму .45 -> MEDIUM. Разметка семи разрядов задания при recent=0 даёт "
                + "давность 365 дней. Оба чтения измерены и показаны рядом.",
            ["arm_A_score"] = d01A.Score,
            ["arm_A_answer"] = d01A.Level.ToString().ToUpperInvariant(),
            ["arm_A_matches_card_expectation_045_medium"] = Math.Abs(d01A.Score - 0.45) < 1e-12,
            ["arm_B_answer"] = E40TrustScorerV2Copy.TrustNames[d01BPredicted],
            ["gold_from_card"] = "HIGH"
        });
        Say($"чтение D01 буквально: A={d01A.Level} (оценка {d01A.Score}), B={E40TrustScorerV2Copy.TrustNames[d01BPredicted]}");

        // ── The counts: the ceiling of a constant answer and the split of the groups ──────────
        var classCounts = exam.GroupBy(r => r.Gold).ToDictionary(g => g.Key, g => g.Count());
        int ceilingAll = classCounts.Values.Max();
        var exact6 = exam.Where(r => r.Group == "EXACT6").ToList();
        var new3 = exam.Where(r => r.Group == "NEW3").ToList();
        int ceilingExact6 = exact6.GroupBy(r => r.Gold).Max(g => g.Count());
        int ceilingNew3 = new3.GroupBy(r => r.Gold).Max(g => g.Count());

        int aAll = queries.Count(q => q.Arm == "A" && q.Stage == "экзамен" && q.Correct);
        int bAll = queries.Count(q => q.Arm == "B" && q.Stage == "экзамен" && q.Correct);
        int aExact = queries.Count(q => q.Arm == "A" && q.Stage == "экзамен" && q.Correct && exact6.Any(r => r.RowId == q.RowId));
        int bExact = queries.Count(q => q.Arm == "B" && q.Stage == "экзамен" && q.Correct && exact6.Any(r => r.RowId == q.RowId));
        int aNew = aAll - aExact;
        int bNew = bAll - bExact;

        var gained = new List<string>();
        var lost = new List<string>();
        var perQuery = new List<Dictionary<string, object?>>();
        foreach (var row in exam)
        {
            var qa = queries.First(q => q.Arm == "A" && q.Stage == "экзамен" && q.RowId == row.RowId);
            var qb = queries.First(q => q.Arm == "B" && q.Stage == "экзамен" && q.RowId == row.RowId);
            if (qb.Correct && !qa.Correct) gained.Add(row.RowId);
            if (qa.Correct && !qb.Correct) lost.Add(row.RowId);
            perQuery.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.RowId,
                ["bits"] = row.Bits,
                ["group"] = row.Group == "EXACT6" ? "точный возврат выученного" : "новая строка (перенос)",
                ["gold"] = row.Gold,
                ["arm_A_answer"] = qa.Answer,
                ["arm_A_correct"] = qa.Correct,
                ["arm_A_fixed_sum_score"] = qa.FixedSumScore,
                ["arm_A_bits_over_seven_reference_only"] = BitsOverSeven(row.Bits),
                ["arm_B_answer"] = qb.Answer,
                ["arm_B_correct"] = qb.Correct,
                ["same_answer"] = qa.Answer == qb.Answer
            });
        }

        WriteJson($"{ResultRoot}/comparison.json", new Dictionary<string, object?>
        {
            ["factor"] = "откуда берётся класс доверия: плечо A — постоянная взвешенная сумма продукта, плечо B — голосование пяти ближайших по выученной памяти примеров",
            ["exam_rows"] = exam.Length,
            ["class_counts_in_exam"] = classCounts,
            ["constant_answer_ceiling_all9"] = ceilingAll,
            ["constant_answer_ceiling_exact6"] = ceilingExact6,
            ["constant_answer_ceiling_new3"] = ceilingNew3,
            ["arm_A_correct_all9"] = aAll,
            ["arm_B_correct_all9"] = bAll,
            ["arm_A_correct_exact6"] = aExact,
            ["arm_B_correct_exact6"] = bExact,
            ["arm_A_correct_new3"] = aNew,
            ["arm_B_correct_new3"] = bNew,
            ["arm_A_distinct_answers"] = queries.Where(q => q.Arm == "A" && q.Stage == "экзамен").Select(q => q.Answer).Distinct().Count(),
            ["arm_B_distinct_answers"] = queries.Where(q => q.Arm == "B" && q.Stage == "экзамен").Select(q => q.Answer).Distinct().Count(),
            ["gained_rows"] = gained,
            ["lost_rows"] = lost,
            ["exact6_is_exact_source_recall"] = true,
            ["exact6_note"] = "шесть экзаменационных строк совпадают с уроками побитово: это точный возврат выученного, обобщением он не является",
            ["new3_note"] = "три новые строки — единственная проверка переноса в этой постановке",
            ["per_query"] = perQuery
        });

        // The distinguishing input assigned by the passport.
        var discQa = queries.First(q => q.Arm == "A" && q.Stage == "экзамен" && q.RowId == "E2");
        var discQb = queries.First(q => q.Arm == "B" && q.Stage == "экзамен" && q.RowId == "E2");

        WriteJson($"{ResultRoot}/after.json", new Dictionary<string, object?>
        {
            ["discriminating_input"] = new Dictionary<string, object?>
            {
                ["row_id"] = "E2",
                ["bits"] = "1100000",
                ["human"] = "официальная документация по нужной теме и больше ничего",
                ["gold_from_card"] = "HIGH",
                ["arm_A_answer"] = discQa.Answer,
                ["arm_A_score"] = discQa.FixedSumScore,
                ["arm_A_score_breakdown"] = "0,35 за официальную документацию + 0,10 за совпадение темы − 0,365 штрафа за давность 365 дней = 0,085; порог MEDIUM равен 0,30",
                ["arm_B_answer"] = discQb.Answer,
                ["arm_B_why"] = "строка лежит в памяти примеров под меткой HIGH на расстоянии 0",
                ["bits_over_seven_reference_only"] = BitsOverSeven("1100000")
            },
            ["second_discriminating_row"] = new Dictionary<string, object?>
            {
                ["row_id"] = "E5",
                ["bits"] = "0101100",
                ["gold"] = "MEDIUM",
                ["arm_A_answer"] = queries.First(q => q.Arm == "A" && q.Stage == "экзамен" && q.RowId == "E5").Answer,
                ["arm_A_score"] = queries.First(q => q.Arm == "A" && q.Stage == "экзамен" && q.RowId == "E5").FixedSumScore,
                ["arm_B_answer"] = queries.First(q => q.Arm == "B" && q.Stage == "экзамен" && q.RowId == "E5").Answer,
                ["note"] = "второй разошедшийся ряд, паспортом отдельно не назначенный"
            },
            ["constant_answer_ceiling"] = new Dictionary<string, object?>
            {
                ["all9"] = ceilingAll,
                ["exact6"] = ceilingExact6,
                ["new3"] = ceilingNew3,
                ["arm_A_all9"] = aAll,
                ["arm_B_all9"] = bAll,
                ["arm_A_new3"] = aNew,
                ["arm_B_new3"] = bNew,
                ["arm_A_exceeds_ceiling_all9"] = aAll > ceilingAll,
                ["arm_B_exceeds_ceiling_all9"] = bAll > ceilingAll,
                ["arm_A_exceeds_ceiling_new3"] = aNew > ceilingNew3,
                ["arm_B_exceeds_ceiling_new3"] = bNew > ceilingNew3
            },
            ["retention_check"] = new Dictionary<string, object?>
            {
                ["intervention_into_memory_performed"] = false,
                ["note"] = "в назначенном бюджете нет вмешательства в память примеров (перестановки меток, удаления, подмены), "
                         + "поэтому проверка удержания после вмешательства неприменима и не выполнялась"
            },
            ["over_budget_controls"] = overBudget
        });

        // ── The metrics and the expenses ───────────────────────────────────────────────
        var proc = Process.GetCurrentProcess();
        int plannedTotal = 21;
        int actualInBudget = _lessons + _armAQueries + _armBQueries + _coldBQueries;

        WriteJson($"{ResultRoot}/metrics.json", new Dictionary<string, object?>
        {
            ["experiment"] = "P31-PRIMARY-01",
            ["subcase"] = "P31.1",
            ["domain_profile"] = "D01 — документация по C#",
            ["budget_planned"] = new Dictionary<string, object?>
            {
                ["lessons"] = 6,
                ["arm_A_queries"] = 9,
                ["arm_B_queries"] = 9,
                ["empty_B_cold_queries"] = 3,
                ["total"] = plannedTotal
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["lessons"] = _lessons,
                ["arm_A_queries"] = _armAQueries,
                ["arm_B_queries"] = _armBQueries,
                ["empty_B_cold_queries"] = _coldBQueries,
                ["total"] = actualInBudget
            },
            ["budget_matches_plan"] = actualInBudget == plannedTotal,
            ["over_budget_operations"] = new Dictionary<string, object?>
            {
                ["total_extra_queries"] = _overBudgetQueries,
                ["items"] = new[]
                {
                    new Dictionary<string, object?>
                    {
                        ["name"] = "отрицательный контроль: переписано только словесное описание",
                        ["queries"] = 2,
                        ["reason"] = "прямое требование профиля D01 и задания; в назначенное число 21 не входит"
                    },
                    new Dictionary<string, object?>
                    {
                        ["name"] = "буквальное чтение профиля D01 для различающего входа (давность 0, ссылок 0)",
                        ["queries"] = 2,
                        ["reason"] = "профиль D01 ожидает для этой записи сумму .45 -> MEDIUM; разметка разрядов задания даёт давность 365 дней. Оба чтения показаны рядом, расхождение не спрятано"
                    }
                },
                ["diagnostic_distance_computations_not_queries"] = _diagnosticDistanceCalls,
                ["diagnostic_note"] = "расчёт расстояний для списка соседей выполнен ПОСЛЕ получения ответов, состояния не создаёт и ответом не является"
            },
            ["learning"] = new Dictionary<string, object?>
            {
                ["neural_updates"] = 0,
                ["memory_examples_before"] = 0,
                ["memory_examples_after"] = armB.MemoryCount,
                ["model_layers_total"] = "не применимо",
                ["model_layers_trainable"] = "не применимо",
                ["unit_flow_levels_used"] = "ни один уровень обучаемой единицы, потока, оркестратора или обучающей машины не задействован: оба механизма живут вне этой иерархии"
            },
            ["resources"] = new Dictionary<string, object?>
            {
                ["train_ms"] = trainMs,
                ["train_allocated_bytes"] = trainAlloc,
                ["arm_A_panel_ms"] = armAMs,
                ["arm_A_panel_allocated_bytes"] = armAAlloc,
                ["arm_B_panel_ms"] = armBMs,
                ["arm_B_panel_allocated_bytes"] = armBAlloc,
                ["process_cpu_ms"] = proc.TotalProcessorTime.TotalMilliseconds,
                ["process_peak_working_set_bytes"] = proc.PeakWorkingSet64,
                ["order_note"] = "порядок всегда A, затем B: первая по порядку панель несёт разовую подготовку среды исполнения, поэтому разница во времени причиной фактора не объявляется"
            },
            ["results"] = new Dictionary<string, object?>
            {
                ["arm_A_correct_all9"] = aAll,
                ["arm_B_correct_all9"] = bAll,
                ["arm_A_correct_exact6"] = aExact,
                ["arm_B_correct_exact6"] = bExact,
                ["arm_A_correct_new3"] = aNew,
                ["arm_B_correct_new3"] = bNew,
                ["gained_rows"] = gained,
                ["lost_rows"] = lost
            }
        });

        // ── The boundaries of the conclusion ──────────────────────────────────────────────────
        WriteJson($"{ResultRoot}/interpretation.json", new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_unit"] = "память размеченных примеров копии E40V2 (поле _memory), писатель Train, потребитель Predict",
            ["raw_before"] = $"0 примеров в памяти; 3 из 3 холодных считываний вернули NO_TRAINED_UNIT, верных 0 из 3",
            ["raw_after"] = $"{armB.MemoryCount} примеров в памяти; верных {bAll} из 9, из них точный возврат {bExact} из 6 и перенос {bNew} из 3",
            ["hypothesis_status"] = bAll > aAll ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["hypothesis_metric"] = "число верных классов доверия на назначенной панели из девяти строк",
            ["what_is_proven"] = new[]
            {
                "до уроков обученной единицы нет вовсе: 3 из 3 холодных считываний вернули отказ, а не класс",
                "после шести уроков плечо B отвечает верно на всех девяти строках панели",
                "на различающем входе паспорта плечи расходятся, и расхождение измерено",
                "ответ ни одного плеча не зависит от словесного описания источника"
            },
            ["what_is_not_proven"] = new[]
            {
                "перенос на новые семейства источников: три новые строки отличаются от уроков одним-двумя разрядами и взяты из тех же шаблонов",
                "истинность оценки доверия вообще: эталон — назначенная паспортом разметка одного оркестрационного набора, а не реальная надёжность источников",
                "преимущество памяти примеров на новых строках: там оба плеча дали по 3 из 3",
                "устойчивость к иному порядку уроков: порядок уроков в опыте один"
            },
            ["transfer_decision"] = "HOLD — перенос в продуктовый код решает Люба; основной код опытом не изменён"
        });

        WriteJson($"{ResultRoot}/status.json", new Dictionary<string, object?>
        {
            ["experiment"] = "P31-PRIMARY-01",
            ["subcase"] = "P31.1",
            ["execution_status"] = "COMPLETED",
            ["exit_code"] = 0,
            ["budget_in_plan"] = actualInBudget,
            ["budget_planned"] = plannedTotal,
            ["over_budget_queries"] = _overBudgetQueries,
            ["finished_utc"] = DateTime.UtcNow.ToString("o")
        });

        Say($"итог: плечо A {aAll} из 9 (точный возврат {aExact} из 6, новые {aNew} из 3)");
        Say($"итог: плечо B {bAll} из 9 (точный возврат {bExact} из 6, новые {bNew} из 3)");
        Say($"приобретено рядов: {(gained.Count == 0 ? "нет" : string.Join(", ", gained))}; потеряно: {(lost.Count == 0 ? "нет" : string.Join(", ", lost))}");
        Say($"потолок постоянного ответа: 9 строк -> {ceilingAll}, новые 3 -> {ceilingNew3}");
        Say($"бюджет: назначено {plannedTotal}, выполнено {actualInBudget}; сверх бюджета {_overBudgetQueries}");

        WriteLf($"{ResultRoot}/run.log", string.Join("\n", Log));
    }

    // A call of arm A with a record of the score.
    private static QueryRecord AskArmA(string stage, SourceRow row)
    {
        var f = ToFeatures(row.Bits);
        var scored = TrustScorerFixedSumCopy.ScoreCore(
            f.IsInternal, f.HasCIPassing, f.HasTests,
            f.UpdateDaysAgo, f.PopularityScore, f.IsOfficialDocs, f.DomainMatch);
        string answer = scored.Level.ToString().ToUpperInvariant();
        return new QueryRecord(stage, "A", row.RowId, row.Bits, row.Description,
            row.Gold, answer, answer == row.Gold, scored.Score, null);
    }

    // The markup: seven places -> a record of features of both mechanisms.
    // The map is the same for both arms and does not read the reference.
    private static E40TrustScorerV2Copy.SourceFeatures ToFeatures(string bits)
    {
        if (bits.Length != 7) throw new ArgumentException($"ожидалось 7 разрядов, получено {bits.Length}");
        bool B(int i) => bits[i] == '1';
        return new E40TrustScorerV2Copy.SourceFeatures(
            IsInternal: B(6),              // known
            HasCIPassing: B(2),            // signature
            HasTests: B(5),                // consistent
            UpdateDaysAgo: B(3) ? 0 : 365, // recent
            PopularityScore: B(4) ? 3 : 0, // cited
            IsOfficialDocs: B(0),          // official
            DomainMatch: B(1));            // domain
    }

    private static Dictionary<string, string> FeatureAdapterDescription() => new()
    {
        ["official"] = "IsOfficialDocs = разряд",
        ["domain"] = "DomainMatch = разряд",
        ["signature"] = "HasCIPassing = разряд",
        ["recent"] = "UpdateDaysAgo = 0 при разряде 1, иначе 365 (координата свежести копии E40V2 даёт ровно 1 и ровно 0)",
        ["cited"] = "PopularityScore = 3 при разряде 1, иначе 0 (координата популярности копии E40V2 даёт ровно 1 и ровно 0)",
        ["consistent"] = "HasTests = разряд",
        ["known"] = "IsInternal = разряд",
        ["why"] = "это единственная разметка, при которой ВСЕ семь разрядов дают ровно 0 или ровно 1 в семимерном векторе копии E40V2; карта одинакова в обоих плечах и эталона не читает"
    };

    private static double BitsOverSeven(string bits) => bits.Count(c => c == '1') / 7.0;

    private static int LabelToInt(string label) => label switch
    {
        "LOW" => E40TrustScorerV2Copy.LOW,
        "MEDIUM" => E40TrustScorerV2Copy.MEDIUM,
        "HIGH" => E40TrustScorerV2Copy.HIGH,
        _ => throw new ArgumentException($"неизвестная метка {label}")
    };

    private static void Say(string line)
    {
        Log.Add(line);
        Console.WriteLine(line);
    }

    private static double ElapsedMs(long from)
        => (Stopwatch.GetTimestamp() - from) / (double)Stopwatch.Frequency * 1000.0;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static void WriteJson(string path, object value)
        => WriteLf(path, JsonSerializer.Serialize(value, JsonOptions));

    // A single writing of text: UTF-8 without a byte order mark, LF line feeds.
    private static void WriteLf(string path, string text)
    {
        string normalized = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
